using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Per-adapter download/upload rates, totals and link speed, plus Wi-Fi details.</summary>
internal sealed class NetworkCollector : IStatsCollector
{
    private const int MaxAdapters = 3;
    private static readonly TimeSpan WifiRefresh = TimeSpan.FromSeconds(5);

    private readonly bool _hideNetworkName;
    private readonly History _history = new(120);
    private readonly Dictionary<string, (long Received, long Sent)> _previous = [];
    private DateTime _previousAt;
    private string _wifi = "";
    private DateTime _wifiAt;

    public NetworkCollector(bool hideNetworkName) => _hideNetworkName = hideNetworkName;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var now = DateTime.UtcNow;
        double seconds = _previousAt == default ? 0 : (now - _previousAt).TotalSeconds;
        _previousAt = now;

        double totalDown = 0;
        var adapters = new List<(NetworkRow Row, double Rate, bool Physical)>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (!IsInteresting(adapter))
            {
                continue;
            }

            IPInterfaceStatistics stats;
            try
            {
                stats = adapter.GetIPStatistics();
            }
            catch (NetworkInformationException)
            {
                continue;
            }

            long received = stats.BytesReceived, sent = stats.BytesSent;
            double down = 0, up = 0;
            if (seconds > 0 && _previous.TryGetValue(adapter.Id, out var last))
            {
                down = Math.Max(0, (received - last.Received) / seconds);
                up = Math.Max(0, (sent - last.Sent) / seconds);
            }

            _previous[adapter.Id] = (received, sent);
            totalDown += down;

            bool physical = adapter.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet;
            string link = adapter.Speed > 0 ? $"  ·  link {UnitFormat.Bits(adapter.Speed / 8.0)}" : "";
            var row = new NetworkRow(adapter.Name, UnitFormat.Bits(down), UnitFormat.Bits(up),
                $"{UnitFormat.Size(received)} down · {UnitFormat.Size(sent)} up{link}");
            adapters.Add((row, down + up, physical));
        }

        snapshot.Networks.AddRange(adapters
            .OrderByDescending(a => a.Physical)
            .ThenByDescending(a => a.Rate)
            .Take(MaxAdapters)
            .Select(a => a.Row));

        _history.Add(totalDown);
        snapshot.NetworkHistory = _history.ToArray();
        snapshot.NetworkPeak = $"peak {UnitFormat.Bits(snapshot.NetworkHistory.DefaultIfEmpty(0).Max())}";

        if (now - _wifiAt > WifiRefresh)
        {
            _wifi = WifiInfo.Read(_hideNetworkName);
            _wifiAt = now;
        }

        snapshot.WifiText = _wifi;
    }

    private static bool IsInteresting(NetworkInterface adapter) =>
        adapter.OperationalStatus == OperationalStatus.Up &&
        adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
        !adapter.Name.StartsWith("vEthernet", StringComparison.OrdinalIgnoreCase) &&
        !adapter.Description.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase);
}
