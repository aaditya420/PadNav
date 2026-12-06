using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Every fan (RPM + duty %) and the important temperatures, with short readable names.</summary>
internal sealed partial class ThermalCollector : IStatsCollector
{
    private const float MinPlausibleTemperature = 0;
    private const float MaxPlausibleTemperature = 125;

    private readonly DiskMap _disks;

    public ThermalCollector(DiskMap disks) => _disks = disks;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        snapshot.Fans.AddRange(CollectFans(hardware));
        snapshot.Temperatures.AddRange(CollectTemperatures(hardware));
    }

    /// <summary>Motherboard fans first, then GPU fans. Unplugged headers (0 RPM) are hidden; GPU fans always show
    /// because 0 RPM there just means the card's fan-stop mode is on.</summary>
    private static IEnumerable<FanRow> CollectFans(IReadOnlyList<IHardware> hardware)
    {
        var fans = new List<(FanRow Row, int Order)>();
        foreach (var device in hardware)
        {
            bool gpu = device.IsGpu();
            string Label(string name) =>
                gpu || name.StartsWith("GPU", StringComparison.Ordinal) ? name
                : device.IsBoard() ? "Board " + name
                : $"{SensorQuery.Shorten(device.Name)} {name}";

            var speeds = device.Sensors.Where(s => s.SensorType == SensorType.Fan && s.Value.HasValue).ToList();
            var duties = device.Sensors.Where(s => s.SensorType == SensorType.Control && s.Value.HasValue).ToList();

            foreach (var speed in speeds.Where(s => gpu || s.Value > 0))
            {
                var duty = duties.FirstOrDefault(d => d.Name == speed.Name);
                fans.Add((new FanRow(Label(speed.Name), Invariant($"{speed.Value:0} RPM"), duty?.Value ?? 0,
                    duty != null ? Invariant($"{duty.Value:0}%") : ""), gpu ? 1 : 0));
            }

            foreach (var duty in duties.Where(d => d.Value > 0 && speeds.All(s => s.Name != d.Name)))
            {
                fans.Add((new FanRow(Label(duty.Name), "—", duty.Value!.Value, Invariant($"{duty.Value:0}%")), gpu ? 1 : 2));
            }
        }

        return fans.OrderBy(f => f.Order).Select(f => f.Row);
    }

    /// <summary>CPU, GPU, motherboard, drives (by letter) and RAM, most important first.</summary>
    private IEnumerable<TemperatureRow> CollectTemperatures(IReadOnlyList<IHardware> hardware)
    {
        var rows = new List<(TemperatureRow Row, int Order)>();
        void Add(string name, ISensor sensor, int order) =>
            rows.Add((new TemperatureRow(name, sensor.Value!.Value, Invariant($"{sensor.Value:0} °C")), order));

        foreach (var device in hardware)
        {
            var temperatures = device.Sensors
                .Where(s => s.SensorType == SensorType.Temperature && s.Value is > MinPlausibleTemperature and < MaxPlausibleTemperature)
                .ToList();
            if (temperatures.Count == 0)
            {
                continue;
            }

            switch (device.HardwareType)
            {
                case HardwareType.Cpu:
                    foreach (var t in temperatures)
                    {
                        string? name = t.Name switch
                        {
                            "CPU Package" => "CPU Package",
                            "Core Max" => "CPU Core Max",
                            _ when t.Name.StartsWith("Tctl", StringComparison.Ordinal) || t.Name.StartsWith("Tdie", StringComparison.Ordinal) => "CPU " + t.Name,
                            _ => null,
                        };
                        if (name != null)
                        {
                            Add(name, t, 0);
                        }
                    }

                    break;
                case HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel:
                    temperatures.ForEach(t => Add(t.Name.Replace("Memory Junction", "Memory", StringComparison.Ordinal), t, 1));
                    break;
                case HardwareType.SuperIO or HardwareType.Motherboard:
                    temperatures.ForEach(t => Add("MB " + t.Name.Replace("CPU Core", "CPU", StringComparison.Ordinal).Replace("Temperature ", "Temp ", StringComparison.Ordinal), t, 2));
                    break;
                case HardwareType.Storage:
                    Add(_disks.Find(device.Name)?.ShortLabel ?? SensorQuery.Shorten(device.Name), temperatures[0], 3);
                    break;
                case HardwareType.Memory:
                    var slot = DimmSlot().Match(device.Name);
                    Add(slot.Success ? $"RAM #{slot.Groups[1].Value}" : "RAM", temperatures[0], 4);
                    break;
                default:
                    temperatures.ForEach(t => Add($"{SensorQuery.Shorten(device.Name)} {t.Name}", t, 5));
                    break;
            }
        }

        return rows.OrderBy(r => r.Order).Select(r => r.Row);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\(#(\d+)\)")]
    private static partial Regex DimmSlot();
}
