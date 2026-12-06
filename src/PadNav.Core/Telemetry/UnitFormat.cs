using System;
using System.Globalization;

namespace PadNav.Core.Telemetry;

/// <summary>Human-friendly formatting for sizes, rates and sensor values.</summary>
public static class UnitFormat
{
    private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB", "PB"];
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>1536 → "1.5 KB", 734003200 → "700 MB".</summary>
    public static string Size(double bytes)
    {
        int unit = 0;
        while (Math.Abs(bytes) >= 1024 && unit < SizeUnits.Length - 1)
        {
            bytes /= 1024;
            unit++;
        }

        string format = unit == 0 || Math.Abs(bytes) >= 100 ? "0" : "0.0";
        return bytes.ToString(format, Culture) + " " + SizeUnits[unit];
    }

    public static string Gigabytes(double bytes) => (bytes / 1073741824.0).ToString("0.0", Culture) + " GB";

    public static string Rate(double bytesPerSecond) => Size(bytesPerSecond) + "/s";

    /// <summary>Network speed in bits: "12.3 Mbps".</summary>
    public static string Bits(double bytesPerSecond)
    {
        double bits = bytesPerSecond * 8;
        return bits switch
        {
            >= 1e9 => (bits / 1e9).ToString("0.00", Culture) + " Gbps",
            >= 1e6 => (bits / 1e6).ToString("0.0", Culture) + " Mbps",
            >= 1e3 => (bits / 1e3).ToString("0", Culture) + " Kbps",
            _ => bits.ToString("0", Culture) + " bps",
        };
    }

    public static string Uptime(TimeSpan uptime) =>
        uptime.TotalDays >= 1
            ? $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m"
            : $"{uptime.Hours}h {uptime.Minutes}m";

    /// <summary>Formats a sensor value by its LibreHardwareMonitor sensor type name.</summary>
    public static string Sensor(string sensorType, float? value)
    {
        if (!value.HasValue)
        {
            return "—";
        }

        float x = value.Value;
        return sensorType switch
        {
            "Voltage" => x.ToString("0.000", Culture) + " V",
            "Current" => x.ToString("0.00", Culture) + " A",
            "Power" => x.ToString("0.0", Culture) + " W",
            "Clock" => x.ToString("0", Culture) + " MHz",
            "Temperature" => x.ToString("0.0", Culture) + " °C",
            "Load" or "Control" or "Level" or "Humidity" => x.ToString("0.0", Culture) + " %",
            "Frequency" => x.ToString("0", Culture) + " Hz",
            "Fan" => x.ToString("0", Culture) + " RPM",
            "Flow" => x.ToString("0", Culture) + " L/h",
            "Factor" => x.ToString("0.00", Culture),
            "Data" => x.ToString("0.0", Culture) + " GB",
            "SmallData" => x.ToString("0", Culture) + " MB",
            "Throughput" => Rate(x),
            "TimeSpan" => TimeSpan.FromSeconds(x).ToString(@"d\.hh\:mm\:ss", Culture),
            "Energy" => x.ToString("0", Culture) + " mWh",
            "Noise" => x.ToString("0", Culture) + " dBA",
            _ => x.ToString("0.##", Culture),
        };
    }

    /// <summary>"Gen 3  (8 GT/s)".</summary>
    public static string PcieGeneration(int generation)
    {
        if (generation <= 0)
        {
            return "—";
        }

        string rate = generation switch
        {
            1 => "2.5",
            2 => "5",
            3 => "8",
            4 => "16",
            5 => "32",
            6 => "64",
            _ => "?",
        };
        return $"Gen {generation}  ({rate} GT/s)";
    }
}
