using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Top processes by CPU (grouped by name, e.g. all chrome.exe together) with their memory use.</summary>
internal sealed class ProcessCollector : IStatsCollector
{
    private const int MaxRows = 7;
    private Dictionary<int, TimeSpan> _previousCpu = [];
    private DateTime _previousAt;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var now = DateTime.UtcNow;
        double wallSeconds = _previousAt == default ? 0 : (now - _previousAt).TotalSeconds;
        _previousAt = now;

        var cpuTimes = new Dictionary<int, TimeSpan>();
        var byName = new Dictionary<string, (double Cpu, long Memory)>(StringComparer.OrdinalIgnoreCase);
        var processes = Process.GetProcesses();
        foreach (var process in processes)
        {
            using (process)
            {
                if (process.Id == 0)
                {
                    continue;
                }

                double cpu = 0;
                long memory = 0;
                try
                {
                    memory = process.WorkingSet64;
                    var total = process.TotalProcessorTime;
                    cpuTimes[process.Id] = total;
                    if (wallSeconds > 0 && _previousCpu.TryGetValue(process.Id, out var before))
                    {
                        cpu = Math.Max(0, (total - before).TotalSeconds / wallSeconds / Environment.ProcessorCount * 100);
                    }
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // Protected or exited process: count what we could read.
                }

                byName.TryGetValue(process.ProcessName, out var sum);
                byName[process.ProcessName] = (sum.Cpu + cpu, sum.Memory + memory);
            }
        }

        _previousCpu = cpuTimes;
        snapshot.ProcessCount = processes.Length;
        snapshot.Processes.AddRange(byName
            .Where(p => p.Key != "Idle")
            .OrderByDescending(p => p.Value.Cpu)
            .ThenByDescending(p => p.Value.Memory)
            .Take(MaxRows)
            .Select(p => new ProcessRow(p.Key, Math.Min(100, p.Value.Cpu),
                p.Value.Cpu.ToString("0.0", CultureInfo.InvariantCulture) + "%", UnitFormat.Size(p.Value.Memory))));
    }
}
