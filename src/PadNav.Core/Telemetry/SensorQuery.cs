using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry;

/// <summary>Helpers for finding sensors on LibreHardwareMonitor hardware.</summary>
internal static partial class SensorQuery
{
    public static bool IsGpu(this IHardware hardware) =>
        hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;

    public static bool IsBoard(this IHardware hardware) =>
        hardware.HardwareType is HardwareType.SuperIO or HardwareType.Motherboard;

    /// <summary>First sensor of <paramref name="type"/> whose name matches one of <paramref name="names"/> (in order of preference).</summary>
    public static ISensor? Named(this IHardware hardware, SensorType type, params string[] names)
    {
        foreach (var name in names)
        {
            var sensor = hardware.Sensors.FirstOrDefault(s =>
                s.SensorType == type && s.Value.HasValue && s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (sensor != null)
            {
                return sensor;
            }
        }

        return null;
    }

    public static ISensor? FirstOf(this IHardware hardware, SensorType type) =>
        hardware.Sensors.FirstOrDefault(s => s.SensorType == type && s.Value.HasValue);

    public static ISensor? NameContains(this IHardware hardware, SensorType type, params string[] fragments) =>
        hardware.Sensors.FirstOrDefault(s =>
            s.SensorType == type && s.Value.HasValue &&
            fragments.Any(f => s.Name.Contains(f, StringComparison.OrdinalIgnoreCase)));

    public static List<IHardware> Flatten(IEnumerable<IHardware> roots)
    {
        var list = new List<IHardware>();
        void Walk(IHardware h)
        {
            list.Add(h);
            foreach (var sub in h.SubHardware)
            {
                Walk(sub);
            }
        }

        foreach (var root in roots)
        {
            Walk(root);
        }

        return list;
    }

    /// <summary>Sort key that orders "Core #2" before "Core #10".</summary>
    public static string NaturalKey(string text) => Digits().Replace(text, m => m.Value.PadLeft(4, '0'));

    /// <summary>Loose model match: "CT500MX500SSD1" vs "CT500MX500SSD1 " or "WDC WD10EZEX-75WN4A0" vs "WDC WD10EZEX75WN4A0".</summary>
    public static bool SameModel(string a, string b)
    {
        string na = Separators().Replace(a, "").ToUpperInvariant();
        string nb = Separators().Replace(b, "").ToUpperInvariant();
        return na.Length > 0 && nb.Length > 0 && (na.Contains(nb, StringComparison.Ordinal) || nb.Contains(na, StringComparison.Ordinal));
    }

    public static string Shorten(string name, int max = 16) => name.Length <= max ? name : name[..max].TrimEnd() + "…";

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    [GeneratedRegex(@"[\s_-]")]
    private static partial Regex Separators();
}
