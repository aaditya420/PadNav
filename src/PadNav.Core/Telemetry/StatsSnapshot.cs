using System;
using System.Collections.Generic;

namespace PadNav.Core.Telemetry;

public sealed record KeyValueRow(string Key, string Value);

public sealed record CoreRow(string Label, double Load, string Text);

public sealed record FanRow(string Name, string Rpm, double Percent, string PercentText);

public sealed record TemperatureRow(string Name, double Value, string Text);

public sealed record VolumeRow(string Label, double UsedPercent, string Text);

public sealed record DriveRow(string Name, string Info, string Io, double Activity, string ActivityText, IReadOnlyList<VolumeRow> Volumes);

public sealed record NetworkRow(string Name, string Down, string Up, string Totals);

public sealed record ProcessRow(string Name, double Cpu, string CpuText, string Memory);

public sealed record SensorRow(string Name, string Value, string Range);

public sealed record SensorGroup(string Title, IReadOnlyList<SensorRow> Rows);

public sealed record HardwareBlock(string Name, string Kind, IReadOnlyList<SensorGroup> Groups);

/// <summary>Everything the stats screen shows, as display-ready values. Built once per second.</summary>
public sealed class StatsSnapshot
{
    public string Subtitle { get; set; } = "";

    public int ProcessCount { get; set; }

    public string CpuName { get; set; } = "CPU";

    public double CpuLoad { get; set; }

    public List<KeyValueRow> CpuDetails { get; } = [];

    public List<CoreRow> Cores { get; } = [];

    public double[] CpuHistory { get; set; } = [];

    public string GpuName { get; set; } = "GPU";

    public double GpuLoad { get; set; }

    public List<KeyValueRow> GpuDetails { get; } = [];

    public double[] GpuHistory { get; set; } = [];

    public string VramText { get; set; } = "—";

    public double VramPercent { get; set; }

    public PcieLink? GpuPcie { get; set; }

    public double MemoryLoad { get; set; }

    public List<KeyValueRow> MemoryDetails { get; } = [];

    public double[] MemoryHistory { get; set; } = [];

    public string CommitText { get; set; } = "—";

    public double CommitPercent { get; set; }

    public List<DriveRow> Drives { get; } = [];

    public List<NetworkRow> Networks { get; } = [];

    public string WifiText { get; set; } = "";

    public double[] NetworkHistory { get; set; } = [];

    public string NetworkPeak { get; set; } = "";

    public List<FanRow> Fans { get; } = [];

    public List<TemperatureRow> Temperatures { get; } = [];

    public List<ProcessRow> Processes { get; } = [];

    public List<HardwareBlock> AllSensors { get; } = [];

    /// <summary>A one-line tip shown under the dashboard (e.g. "run as admin for more sensors").</summary>
    public string? Hint { get; set; }

    public static string Percent(double value) => double.IsNaN(value) ? "—" : FormattableString.Invariant($"{value:0}%");
}
