using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>GPU load, temperatures, fans, clocks, power, VRAM and PCIe link (discrete GPU preferred).</summary>
internal sealed class GpuCollector : IStatsCollector
{
    private const double BusyLoadPercent = 40;

    private readonly History _history = new(120);
    private readonly PcieMonitor _pcie;

    public GpuCollector(PcieMonitor pcie) => _pcie = pcie;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var gpu = hardware.FirstOrDefault(h => h.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd)
                  ?? hardware.FirstOrDefault(h => h.HardwareType == HardwareType.GpuIntel);
        if (gpu == null)
        {
            snapshot.GpuName = "No GPU sensors";
            _history.Add(0);
            snapshot.GpuHistory = _history.ToArray();
            return;
        }

        snapshot.GpuName = gpu.Name;
        double load = gpu.Named(SensorType.Load, "GPU Core", "D3D 3D")?.Value ?? gpu.FirstOf(SensorType.Load)?.Value ?? 0;
        snapshot.GpuLoad = load;
        _history.Add(load);
        snapshot.GpuHistory = _history.ToArray();

        AddDetails(snapshot, gpu);
        AddVram(snapshot, gpu);

        var link = _pcie.Read();
        snapshot.GpuPcie = link;
        if (link != null)
        {
            // Links narrow at idle to save power; only a narrow link under load is worth flagging.
            bool lowUnderLoad = load >= BusyLoadPercent && link.CurrentWidth < link.MaxWidth;
            snapshot.GpuDetails.Add(new(lowUnderLoad ? "PCIe (low!)" : "PCIe now / max", link.Summary));
        }
    }

    private static void AddDetails(StatsSnapshot snapshot, IHardware gpu)
    {
        var temperature = gpu.Named(SensorType.Temperature, "GPU Core") ?? gpu.FirstOf(SensorType.Temperature);
        var hotspot = gpu.NameContains(SensorType.Temperature, "Hot Spot");
        var memoryJunction = gpu.NameContains(SensorType.Temperature, "Memory");
        var fan = gpu.FirstOf(SensorType.Fan);
        var fanPercent = gpu.FirstOf(SensorType.Control);
        var coreClock = gpu.Named(SensorType.Clock, "GPU Core");
        var memoryClock = gpu.Named(SensorType.Clock, "GPU Memory");
        var power = gpu.Named(SensorType.Power, "GPU Package", "GPU Power") ?? gpu.FirstOf(SensorType.Power);
        var video = gpu.NameContains(SensorType.Load, "Video", "Decode");
        var memoryController = gpu.Named(SensorType.Load, "GPU Memory Controller");

        string temperatures = temperature != null ? Invariant($"{temperature.Value:0} °C") : "—";
        if (hotspot != null)
        {
            temperatures += Invariant($"  ·  hotspot {hotspot.Value:0} °C");
        }

        if (memoryJunction != null)
        {
            temperatures += Invariant($"  ·  mem {memoryJunction.Value:0} °C");
        }

        var fanParts = new List<string>();
        if (fan != null)
        {
            fanParts.Add(Invariant($"{fan.Value:0} RPM"));
        }

        if (fanPercent != null)
        {
            fanParts.Add(Invariant($"{fanPercent.Value:0}%"));
        }

        snapshot.GpuDetails.Add(new("Temperature", temperatures));
        snapshot.GpuDetails.Add(new("Fan", fanParts.Count > 0 ? string.Join("  ·  ", fanParts) : "—"));
        snapshot.GpuDetails.Add(new("Clock", coreClock != null
            ? Invariant($"{coreClock.Value:0} MHz") + (memoryClock != null ? Invariant($"  ·  mem {memoryClock.Value:0} MHz") : "")
            : "—"));
        snapshot.GpuDetails.Add(new("Power", power != null ? Invariant($"{power.Value:0} W") : "—"));
        snapshot.GpuDetails.Add(new("Video / Mem ctl", $"{PercentOf(video)}  ·  {PercentOf(memoryController)}"));
    }

    private static void AddVram(StatsSnapshot snapshot, IHardware gpu)
    {
        var used = gpu.Sensors.FirstOrDefault(s =>
            s.SensorType == SensorType.SmallData && s.Value.HasValue &&
            s.Name.Contains("Memory Used", StringComparison.OrdinalIgnoreCase) &&
            !s.Name.Contains("Shared", StringComparison.OrdinalIgnoreCase));
        var total = gpu.NameContains(SensorType.SmallData, "Memory Total");

        if (used != null && total?.Value > 0)
        {
            snapshot.VramPercent = used.Value!.Value / total.Value!.Value * 100;
            snapshot.VramText = Invariant($"{used.Value / 1024:0.0} / {total.Value / 1024:0.0} GB  ({snapshot.VramPercent:0}%)");
        }
        else if (used != null)
        {
            snapshot.VramText = Invariant($"{used.Value / 1024:0.0} GB used");
        }
    }

    private static string PercentOf(ISensor? sensor) => sensor != null ? Invariant($"{sensor.Value:0}%") : "—";

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
