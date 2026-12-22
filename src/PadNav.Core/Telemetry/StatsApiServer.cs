using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Telemetry;

/// <summary>
/// Tiny read-only HTTP server for the stats snapshot, for a phone or watch on your private network.
/// Listens only on one IPv4 address — by default this PC's Tailscale address — and only answers GET:
/// <list type="bullet">
/// <item><c>/api/summary</c> — headline numbers plus display-ready sections (small, for a watch)</item>
/// <item><c>/api/stats</c> — the whole snapshot (<c>?all=1</c> adds every sensor)</item>
/// </list>
/// Uses a plain <see cref="TcpListener"/> so no URL reservation or admin rights are needed.
/// </summary>
public sealed class StatsApiServer : IDisposable
{
    private static readonly TimeSpan KeepSampling = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan FirstSnapshotWait = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

    private readonly StatsService _stats;
    private readonly AppConfig _config;
    private readonly CancellationTokenSource _cts = new();
    private TcpListener? _listener;

    public StatsApiServer(StatsService stats, AppConfig config)
    {
        _stats = stats;
        _config = config;
    }

    public void Start() => _ = Task.Run(() => RunAsync(_cts.Token));

    public void Dispose()
    {
        _cts.Cancel();
        _listener?.Stop();
        _cts.Dispose();
    }

    /// <summary>First IPv4 address of an up Tailscale adapter (100.64.0.0/10), or null.</summary>
    public static IPAddress? FindTailscaleAddress() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses.Select(a => a.Address))
            .FirstOrDefault(IsTailscale);

    public static bool IsTailscale(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        byte[] b = address.GetAddressBytes();
        return b[0] == 100 && (b[1] & 0xC0) == 64; // 100.64.0.0/10 (CGNAT range Tailscale uses)
    }

    private async Task RunAsync(CancellationToken ct)
    {
        bool reportedNoAddress = false;
        while (!ct.IsCancellationRequested)
        {
            IPAddress? address = ResolveAddress(out string? problem);
            if (address == null)
            {
                // Log once, not every retry: Tailscale can be off for days.
                if (!reportedNoAddress)
                {
                    Log.Info($"Stats API: {problem}; checking again every {RetryDelay.TotalSeconds:0} s");
                    reportedNoAddress = true;
                }

                await Delay(RetryDelay, ct).ConfigureAwait(false);
                continue;
            }

            reportedNoAddress = false;
            try
            {
                _listener = new TcpListener(address, _config.RemoteStatsPort);
                _listener.Start();
                Log.Info($"Stats API listening on http://{address}:{_config.RemoteStatsPort}/api/summary");
                while (!ct.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                    _ = Task.Run(() => HandleAsync(client, ct), ct);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
            {
                if (ct.IsCancellationRequested)
                {
                    break; // Dispose stopped the listener; not an error.
                }

                // Address went away (Tailscale restarted) or port in use: try again shortly.
                Log.Error($"Stats API listener on {address}:{_config.RemoteStatsPort} stopped", ex);
                _listener?.Stop();
                await Delay(RetryDelay, ct).ConfigureAwait(false);
            }
        }
    }

    private IPAddress? ResolveAddress(out string? problem)
    {
        problem = null;
        if (!string.IsNullOrWhiteSpace(_config.RemoteStatsAddress))
        {
            if (IPAddress.TryParse(_config.RemoteStatsAddress.Trim(), out var configured))
            {
                return configured;
            }

            problem = $"remoteStatsAddress '{_config.RemoteStatsAddress}' is not a valid IP address";
            return null;
        }

        var tailscale = FindTailscaleAddress();
        if (tailscale == null)
        {
            problem = "no Tailscale address (is Tailscale running?)";
        }

        return tailscale;
    }

    private async Task HandleAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                var stream = client.GetStream();
                string? requestLine = await ReadRequestLineAsync(stream, ct).ConfigureAwait(false);
                var (status, body) = Respond(requestLine);
                byte[] payload = Encoding.UTF8.GetBytes(body);
                string head =
                    $"HTTP/1.1 {status}\r\n" +
                    "Content-Type: application/json; charset=utf-8\r\n" +
                    "Cache-Control: no-store\r\n" +
                    $"Content-Length: {payload.Length}\r\n" +
                    "Connection: close\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head), ct).ConfigureAwait(false);
                await stream.WriteAsync(payload, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                // client went away; nothing to do
            }
            catch (Exception ex)
            {
                // Top of a fire-and-forget task: anything else (e.g. a serialisation bug) would otherwise go
                // unobserved. Log it and drop this one connection; the listener keeps serving.
                Log.Error("Stats API request failed", ex);
            }
        }
    }

    /// <summary>Reads the request head (up to 8 KB) and returns its first line.</summary>
    private static async Task<string?> ReadRequestLineAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[8192];
        int total = 0;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        while (total < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(total), timeout.Token).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;
            string text = Encoding.ASCII.GetString(buffer, 0, total);
            if (text.Contains("\r\n\r\n", StringComparison.Ordinal) || text.Contains("\n\n", StringComparison.Ordinal))
            {
                break;
            }
        }

        string head = Encoding.ASCII.GetString(buffer, 0, total);
        int end = head.IndexOf('\n', StringComparison.Ordinal);
        return (end >= 0 ? head[..end] : head).Trim();
    }

    private (string Status, string Body) Respond(string? requestLine)
    {
        string[] parts = (requestLine ?? "").Split(' ');
        if (parts.Length < 2 || parts[0] != "GET")
        {
            return ("405 Method Not Allowed", Error("only GET is supported"));
        }

        string target = parts[1];
        int q = target.IndexOf('?', StringComparison.Ordinal);
        string path = (q >= 0 ? target[..q] : target).TrimEnd('/');
        string query = q >= 0 ? target[(q + 1)..] : "";

        if (path is not ("/api/summary" or "/api/stats" or ""))
        {
            return ("404 Not Found", Error("try /api/summary or /api/stats"));
        }

        if (path == "")
        {
            return ("200 OK", "{\"ok\":true,\"endpoints\":[\"/api/summary\",\"/api/stats\",\"/api/stats?all=1\"]}");
        }

        var snapshot = _stats.GetForRemote(KeepSampling, FirstSnapshotWait);
        if (snapshot == null)
        {
            return ("503 Service Unavailable", Error("stats are starting, try again in a moment"));
        }

        if (path == "/api/summary")
        {
            string host = _config.HideIdentifiers ? "This PC" : Environment.MachineName;
            var summary = StatsApiModel.Summary(snapshot, host, TimeSpan.FromMilliseconds(Environment.TickCount64), DateTimeOffset.Now);
            return ("200 OK", summary.ToJsonString(StatsApiModel.JsonOptions));
        }

        bool all = query.Split('&').Any(p => p is "all=1" or "all=true");
        return ("200 OK", StatsApiModel.Full(snapshot, all).ToJsonString(StatsApiModel.JsonOptions));
    }

    private static string Error(string message) => new JsonObject { ["ok"] = false, ["error"] = message }.ToJsonString();

    /// <summary>Waits, returning early (without throwing) when <paramref name="ct"/> is cancelled.</summary>
    private static async Task Delay(TimeSpan delay, CancellationToken ct) =>
        await Task.Delay(delay, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
