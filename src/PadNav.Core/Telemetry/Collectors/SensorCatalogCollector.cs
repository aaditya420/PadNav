using System;
using System.Collections.Generic;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>The "All sensors" page: every sensor on every device, grouped by type, with min–max since start.
/// Runs after <see cref="GpuCollector"/> so it can add the PCIe link card.</summary>
internal sealed class SensorCatalogCollector : IStatsCollector
{
    private static readonly string[] TypeOrder =
        ["Load", "Temperature", "Clock", "Power", "Fan", "Control", "Voltage", "Current", "Data", "SmallData", "Throughput", "Level", "Factor"];

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        foreach (var device in hardware)
        {
            var groups = device.Sensors
                .Where(s => s.Value.HasValue)
                .GroupBy(s => s.SensorType.ToString())
                .OrderBy(g => Order(g.Key))
                .Select(g => new SensorGroup(Title(g.Key), g
                    .OrderBy(s => SensorQuery.NaturalKey(s.Name))
                    .Select(s => new SensorRow(s.Name, UnitFormat.Sensor(g.Key, s.Value), Range(g.Key, s)))
                    .ToList()))
                .ToList();
            if (groups.Count > 0)
            {
                snapshot.AllSensors.Add(new HardwareBlock(device.Name, device.HardwareType.ToString(), groups));
            }
        }

        if (snapshot.GpuPcie is { } link)
        {
            int gpuIndex = snapshot.AllSensors.FindIndex(b => b.Kind.StartsWith("Gpu", StringComparison.Ordinal));
            snapshot.AllSensors.Insert(gpuIndex < 0 ? 0 : gpuIndex + 1, PcieBlock(link));
        }
    }

    private static HardwareBlock PcieBlock(PcieLink link)
    {
        var rows = new List<SensorRow>
        {
            new("Current width", $"x{link.CurrentWidth}", ""),
            new("Max width", $"x{link.MaxWidth}", ""),
            new("Current speed", UnitFormat.PcieGeneration(link.CurrentGeneration), ""),
            new("Max speed (this system)", UnitFormat.PcieGeneration(link.MaxGeneration), ""),
        };
        if (link.DeviceMaxGeneration > 0)
        {
            rows.Add(new("GPU supports", UnitFormat.PcieGeneration(link.DeviceMaxGeneration), ""));
        }

        return new HardwareBlock("GPU PCIe link", $"from {link.Source} · narrows at idle to save power", [new SensorGroup("Link", rows)]);
    }

    private static string Range(string type, ISensor sensor) =>
        sensor.Min.HasValue && sensor.Max.HasValue ? $"{UnitFormat.Sensor(type, sensor.Min)} – {UnitFormat.Sensor(type, sensor.Max)}" : "";

    private static int Order(string type)
    {
        int index = Array.IndexOf(TypeOrder, type);
        return index < 0 ? TypeOrder.Length : index;
    }

    private static string Title(string type) => type switch
    {
        "SmallData" => "Memory (MB)",
        "Data" => "Data (GB)",
        "Control" => "Fan control",
        _ => type,
    };
}
