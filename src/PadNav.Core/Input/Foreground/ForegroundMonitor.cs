using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Threading;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Input.Foreground;

/// <summary>
/// Polls the foreground window a few times per second and classifies it: game (controller passes through),
/// remote-control app (D-pad mode), or normal desktop app (mouse mode).
/// </summary>
public sealed class ForegroundMonitor : IForegroundSource, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan LibraryRefresh = TimeSpan.FromMinutes(10);

    private readonly AppConfig _config;
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;
    private readonly Dictionary<uint, string> _pathCache = [];
    private readonly Dictionary<uint, bool> _remoteCache = [];
    private readonly string[] _remoteProfileMarkers;
    private GameDetector _detector;
    private DateTime _detectorBuiltAt;
    private Timer? _timer;
    private int _busy;
    private volatile ForegroundInfo _current = ForegroundInfo.None;

    public ForegroundMonitor(AppConfig config)
    {
        _config = config;
        _remoteProfileMarkers = config.Tiles
            .Where(t => t.Type == TileType.ChromeApp && t.RemoteControl && !string.IsNullOrWhiteSpace(t.ChromeProfile))
            .Select(t => @"ChromeProfiles\" + t.ChromeProfile)
            .ToArray();
        _detector = BuildDetector();
    }

    public event Action? ProcessChanged;

    public ForegroundInfo Current => _current;

    public void Start() => _timer = new Timer(_ => Poll(), null, TimeSpan.Zero, PollInterval);

    public void Dispose() => _timer?.Dispose();

    private GameDetector BuildDetector()
    {
        var detector = new GameDetector(_config, GameLibraries.Discover(_config.ExtraGameFolders));
        _detectorBuiltAt = DateTime.UtcNow;
        Log.Info("Game folders: " + string.Join(" | ", detector.GameRoots));
        return detector;
    }

    private void Poll()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            return;
        }

        try
        {
            IntPtr hwnd = WindowInfo.Foreground;
            uint pid = hwnd == IntPtr.Zero ? 0 : WindowInfo.ProcessId(hwnd);
            if (pid == 0 || pid == _ownProcessId)
            {
                return; // our own overlay doesn't change the decision
            }

            if (DateTime.UtcNow - _detectorBuiltAt > LibraryRefresh)
            {
                _detector = BuildDetector();
            }

            string path = PathOf(pid);
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            bool fullscreen = WindowInfo.IsFullscreen(hwnd);
            bool remote = name == "chrome" && IsRemoteChrome(pid);
            bool game = !remote && _detector.IsGame(path, name, fullscreen);

            var previous = _current;
            _current = new ForegroundInfo(hwnd, pid, name, path, fullscreen, game, remote);

            if (previous.ProcessId != pid)
            {
                if (game || remote || previous.IsGame || previous.IsRemoteApp)
                {
                    Log.Info($"Foreground: {name} (fullscreen={fullscreen}, game={game}, remote={remote})");
                }

                ProcessChanged?.Invoke();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Foreground poll failed", ex);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    private string PathOf(uint pid)
    {
        if (_pathCache.TryGetValue(pid, out var cached) && cached.Length > 0)
        {
            return cached;
        }

        if (_pathCache.Count > 400)
        {
            _pathCache.Clear();
            _remoteCache.Clear();
        }

        return _pathCache[pid] = WindowInfo.ProcessPath(pid);
    }

    /// <summary>Remote-control tiles run Chrome with their own profile folder; recognise that browser process.</summary>
    private bool IsRemoteChrome(uint pid)
    {
        if (_remoteProfileMarkers.Length == 0)
        {
            return false;
        }

        if (_remoteCache.TryGetValue(pid, out bool cached))
        {
            return cached;
        }

        string? commandLine = null;
        try
        {
            using var query = new ManagementObjectSearcher($"SELECT CommandLine FROM Win32_Process WHERE ProcessId = {pid}");
            foreach (var item in query.Get())
            {
                using (item)
                {
                    commandLine = item["CommandLine"] as string;
                }
            }
        }
        catch (ManagementException ex)
        {
            Log.Error("Could not read process command line", ex);
        }

        bool remote = commandLine != null &&
                      _remoteProfileMarkers.Any(m => commandLine.Contains(m, StringComparison.OrdinalIgnoreCase));
        _remoteCache[pid] = remote;
        return remote;
    }
}
