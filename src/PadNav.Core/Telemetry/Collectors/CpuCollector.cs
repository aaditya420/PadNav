using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>CPU load (total + per core), temperature, clock, power and voltage.</summary>
internal sealed partial class CpuCollector : IStatsCollector, IDisposable
{
    private const string NeedsDriver = "needs driver";
    private const string CpuKey = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0";

    private readonly History _history = new(120);
    private readonly double _baseMhz = Registry.GetValue(CpuKey, "~MHz", 0) is int mhz ? mhz : 0;
    private PerformanceCounter? _performance;
    private (ulong Idle, ulong Total) _previousTimes;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var cpu = hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
        double load = double.NaN;

        if (cpu != null)
        {
            snapshot.CpuName = cpu.Name;
            load = cpu.Named(SensorType.Load, "CPU Total")?.Value ?? double.NaN;
            AddCores(snapshot, cpu);

            var temperature = cpu.Named(SensorType.Temperature, "CPU Package", "Core Max", "Core Average") ?? cpu.FirstOf(SensorType.Temperature);
            var power = cpu.Named(SensorType.Power, "CPU Package") ?? cpu.FirstOf(SensorType.Power);
            var voltage = cpu.Named(SensorType.Voltage, "CPU Core", "Core (SVI2 TFN)") ?? cpu.FirstOf(SensorType.Voltage);
            var clocks = cpu.Sensors
                .Where(s => s.SensorType == SensorType.Clock && s.Value > 0 && s.Name.Contains("Core", StringComparison.Ordinal))
                .Select(s => (double)s.Value!.Value)
                .ToList();
            double clockMhz = clocks.Count > 0 ? clocks.Average() : EffectiveClockMhz();

            snapshot.CpuDetails.Add(new("Temperature", temperature != null ? Invariant($"{temperature.Value:0} °C") : NeedsDriver));
            snapshot.CpuDetails.Add(new("Clock", clockMhz > 0 ? Invariant($"{clockMhz / 1000:0.00} GHz") : "—"));
            snapshot.CpuDetails.Add(new("Power", power?.Value > 0 ? Invariant($"{power.Value:0.0} W") : NeedsDriver));
            if (voltage != null)
            {
                snapshot.CpuDetails.Add(new("Voltage", Invariant($"{voltage.Value:0.000} V")));
            }
        }
        else
        {
            snapshot.CpuName = (Registry.GetValue(CpuKey, "ProcessorNameString", "CPU") as string)?.Trim() ?? "CPU";
        }

        if (double.IsNaN(load))
        {
            load = LoadFromSystemTimes();
        }

        snapshot.CpuLoad = load;
        snapshot.CpuDetails.Add(new("Threads", $"{Environment.ProcessorCount} logical"));
        _history.Add(load);
        snapshot.CpuHistory = _history.ToArray();
    }

    public void Dispose() => _performance?.Dispose();

    private static void AddCores(StatsSnapshot snapshot, IHardware cpu)
    {
        var cores = cpu.Sensors
            .Where(s => s.SensorType == SensorType.Load && s.Value.HasValue && s.Name.StartsWith("CPU Core #", StringComparison.Ordinal))
            .OrderBy(s => SensorQuery.NaturalKey(s.Name));
        foreach (var core in cores)
        {
            // "CPU Core #3" → "3", "CPU Core #3 Thread #2" → "3.2"
            string label = CoreLabel().Replace(core.Name, m => m.Groups[2].Success ? $"{m.Groups[1].Value}.{m.Groups[2].Value}" : m.Groups[1].Value);
            snapshot.Cores.Add(new CoreRow(label, core.Value!.Value, Invariant($"{core.Value:0}%")));
        }
    }

    /// <summary>Driver-free clock: base frequency × "% Processor Performance" (what Task Manager shows as Speed).</summary>
    private double EffectiveClockMhz()
    {
        try
        {
            _performance ??= new PerformanceCounter("Processor Information", "% Processor Performance", "_Total", readOnly: true);
            return _baseMhz * _performance.NextValue() / 100.0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
        {
            Log.Error("Processor performance counter unavailable", ex);
            return 0;
        }
    }

    private double LoadFromSystemTimes()
    {
        if (!Kernel32.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return 0;
        }

        ulong total = kernel.Value + user.Value;
        var previous = _previousTimes;
        _previousTimes = (idle.Value, total);
        if (previous.Total == 0 || total <= previous.Total)
        {
            return 0;
        }

        return Math.Clamp(100.0 * (1 - (double)(idle.Value - previous.Idle) / (total - previous.Total)), 0, 100);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"CPU Core #(\d+)(?: Thread #(\d+))?")]
    private static partial Regex CoreLabel();
}
