using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Platform;
using PadNav.Core.Telemetry.Collectors;

namespace PadNav.Core.Telemetry;

/// <summary>
/// Reads hardware sensors (LibreHardwareMonitor) and Windows counters once per second while the stats
/// screen is visible, and publishes a <see cref="StatsSnapshot"/>.
/// </summary>
public sealed class StatsService : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly AppConfig _config;
    private readonly object _gate = new();
    private readonly PcieMonitor _pcie = new();
    private readonly CpuCollector _cpu = new();
    private readonly IReadOnlyList<IStatsCollector> _collectors;
    private readonly string _osName = OsName();
    private readonly bool _elevated = Autostart.IsElevated;
    private Computer? _computer;
    private bool _openAttempted;
    private Thread? _thread;
    private volatile bool _active;
    private volatile bool _running = true;
    private volatile StatsSnapshot? _latest;
    private long _remoteUntilTicks; // UTC ticks until which remote (API) readers keep sampling alive

    public StatsService(AppConfig config)
    {
        _config = config;
        var disks = new DiskMap();
        _collectors =
        [
            new ProcessCollector(),
            _cpu,
            new GpuCollector(_pcie),
            new MemoryCollector(),
            new StorageCollector(disks),
            new NetworkCollector(config.HideIdentifiers),
            new ThermalCollector(disks),
            new SensorCatalogCollector(),
        ];
    }

    /// <summary>Raised on the stats thread with each new snapshot.</summary>
    public event Action<StatsSnapshot>? Updated;

    /// <summary>Start or pause sampling (only sample while someone is looking).</summary>
    public void SetActive(bool active)
    {
        _active = active;
        if (active)
        {
            EnsureThread();
        }
    }

    /// <summary>
    /// Latest snapshot for a remote reader (the stats API). Keeps sampling for <paramref name="keepAlive"/>
    /// after the call, and waits up to <paramref name="wait"/> for a first snapshot when none exists yet.
    /// Returns null if no snapshot arrived in time.
    /// </summary>
    public StatsSnapshot? GetForRemote(TimeSpan keepAlive, TimeSpan wait)
    {
        long until = DateTime.UtcNow.Add(keepAlive).Ticks;
        if (until > Interlocked.Read(ref _remoteUntilTicks))
        {
            Interlocked.Exchange(ref _remoteUntilTicks, until);
        }

        EnsureThread();
        var deadline = Stopwatch.StartNew();
        while (_latest == null && deadline.Elapsed < wait)
        {
            Thread.Sleep(50);
        }

        return _latest;
    }

    private bool ShouldSample => _active || DateTime.UtcNow.Ticks < Interlocked.Read(ref _remoteUntilTicks);

    private void EnsureThread()
    {
        lock (_gate)
        {
            if (_thread != null)
            {
                return;
            }

            _thread = new Thread(Loop) { IsBackground = true, Name = "PadNav stats", Priority = ThreadPriority.BelowNormal };
            _thread.Start();
        }
    }

    /// <summary>Takes one snapshot synchronously (rates need two calls about a second apart).</summary>
    public StatsSnapshot CollectNow()
    {
        EnsureOpen();
        return Collect();
    }

    public void Dispose()
    {
        _running = false;
        _thread?.Join(1500);
        lock (_gate)
        {
            _computer?.Close();
            _computer = null;
        }

        _pcie.Dispose();
        _cpu.Dispose();
    }

    private void Loop()
    {
        while (_running)
        {
            if (!ShouldSample)
            {
                Thread.Sleep(150);
                continue;
            }

            var started = Stopwatch.StartNew();
            try
            {
                var snapshot = CollectNow();
                _latest = snapshot;
                Updated?.Invoke(snapshot);
            }
            catch (Exception ex)
            {
                Log.Error("Stats collection failed", ex);
            }

            var remaining = Interval - started.Elapsed;
            if (remaining > TimeSpan.Zero)
            {
                Thread.Sleep(remaining);
            }
        }
    }

    private void EnsureOpen()
    {
        lock (_gate)
        {
            if (_openAttempted)
            {
                return;
            }

            _openAttempted = true;
            try
            {
                var computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = true,
                    IsMemoryEnabled = true,
                    IsMotherboardEnabled = true,
                    IsControllerEnabled = true,
                    IsStorageEnabled = true,
                };
                computer.Open();
                _computer = computer;
                Log.Info("Sensors: " + string.Join(", ", SensorQuery.Flatten(computer.Hardware).Select(h => $"{h.HardwareType}:{h.Name}({h.Sensors.Length})")));
            }
            catch (Exception ex)
            {
                Log.Error("Hardware sensors unavailable", ex);
            }
        }
    }

    private StatsSnapshot Collect()
    {
        var snapshot = new StatsSnapshot();
        List<IHardware> hardware;
        lock (_gate)
        {
            if (_computer != null)
            {
                foreach (var device in _computer.Hardware)
                {
                    device.Update();
                    foreach (var sub in device.SubHardware)
                    {
                        sub.Update();
                    }
                }
            }

            hardware = _computer == null ? [] : SensorQuery.Flatten(_computer.Hardware);
        }

        foreach (var collector in _collectors)
        {
            try
            {
                collector.Collect(snapshot, hardware);
            }
            catch (Exception ex)
            {
                Log.Error($"{collector.GetType().Name} failed", ex);
            }
        }

        string machine = _config.HideIdentifiers ? "This PC" : Environment.MachineName;
        string uptime = UnitFormat.Uptime(TimeSpan.FromMilliseconds(Environment.TickCount64));
        snapshot.Subtitle = $"{machine}  ·  {_osName}  ·  up {uptime}  ·  {snapshot.ProcessCount} processes";
        if (!_elevated)
        {
            snapshot.Hint = "Running without admin: drive health and temperatures are hidden. Use tray → Start with Windows (as admin).";
        }

        return snapshot;
    }

    private static string OsName()
    {
        const string key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        string name = Registry.GetValue(key, "ProductName", "Windows") as string ?? "Windows";
        string version = Registry.GetValue(key, "DisplayVersion", "") as string ?? "";
        string build = Registry.GetValue(key, "CurrentBuildNumber", "") as string ?? "";
        // Windows 11 still reports "Windows 10" in ProductName.
        if (int.TryParse(build, System.Globalization.CultureInfo.InvariantCulture, out int number) && number >= 22000)
        {
            name = name.Replace("Windows 10", "Windows 11", StringComparison.Ordinal);
        }

        return $"{name} {version} ({build})".Replace("  ", " ", StringComparison.Ordinal);
    }
}
