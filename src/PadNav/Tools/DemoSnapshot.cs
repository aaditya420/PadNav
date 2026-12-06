using System;
using System.Linq;
using PadNav.Core.Telemetry;

namespace PadNav.Tools;

/// <summary>Fixed, realistic sample data for documentation screenshots (no real machine details are published).</summary>
internal static class DemoSnapshot
{
    public static StatsSnapshot Create()
    {
        var s = new StatsSnapshot
        {
            Subtitle = "Living-room PC  ·  Windows 11 Pro 25H2 (26200)  ·  up 3h 12m  ·  286 processes",
            CpuName = "Intel Core i7-9700",
            CpuLoad = 42,
            CpuHistory = Wave(120, 38, 14, 0.21),
            GpuName = "NVIDIA GeForce RTX 3070",
            GpuLoad = 97,
            GpuHistory = Wave(120, 90, 8, 0.13),
            VramText = "6.1 / 8.0 GB  (76%)",
            VramPercent = 76,
            GpuPcie = new PcieLink(16, 16, 3, 3, 4, "NVIDIA driver"),
            MemoryLoad = 58,
            MemoryHistory = Wave(120, 56, 3, 0.05),
            CommitText = "13.8 GB / 24.0 GB",
            CommitPercent = 57,
            WifiText = "Wi-Fi  connected  ·  signal 92%  ·  1201/1201 Mbps link  ·  5 GHz ch 44  ·  802.11ax",
            NetworkHistory = Wave(120, 6_000_000, 5_000_000, 0.31).Select(Math.Abs).ToArray(),
            NetworkPeak = "peak 88.0 Mbps",
            Hint = null,
        };

        s.CpuDetails.AddRange([new("Temperature", "64 °C"), new("Clock", "4.52 GHz"), new("Power", "71.3 W"), new("Voltage", "1.214 V"), new("Threads", "8 logical")]);
        s.Cores.AddRange(new[] { 61, 38, 44, 29, 52, 35, 47, 31 }.Select((load, i) => new CoreRow($"{i + 1}", load, $"{load}%")));
        s.GpuDetails.AddRange(
        [
            new("Temperature", "71 °C  ·  hotspot 84 °C"),
            new("Fan", "1890 RPM  ·  64%"),
            new("Clock", "1920 MHz  ·  mem 7000 MHz"),
            new("Power", "212 W"),
            new("Video / Mem ctl", "0%  ·  38%"),
            new("PCIe now / max", "x16 Gen3 / x16 Gen3"),
        ]);
        s.MemoryDetails.AddRange([new("In use", "9.3 GB"), new("Available", "6.6 GB"), new("Total", "15.9 GB")]);

        s.Drives.AddRange(
        [
            new("Samsung SSD 980 PRO 1TB", "SSD · NVMe  ·  41 °C  ·  health 98%  ·  12.4 TB written", "R 182 MB/s   W 3.1 MB/s", 23, "23% active",
                [new("C: Windows", 44, "412 GB / 931 GB")]),
            new("WDC WD20EZRZ-00Z5HB0", "HDD · SATA  ·  33 °C", "R 0 B/s   W 0 B/s", 0, "0% active",
                [new("D: Games", 66, "1.2 TB / 1.8 TB")]),
            new("Crucial MX500 500GB", "SSD · SATA  ·  36 °C  ·  health 95%  ·  9.8 TB written", "R 0 B/s   W 48.0 KB/s", 1, "1% active",
                [new("E: Media", 81, "378 GB / 465 GB")]),
        ]);
        s.Networks.AddRange(
        [
            new("Wi-Fi", "48.2 Mbps", "2.1 Mbps", "12.4 GB down · 1.1 GB up  ·  link 1.20 Gbps"),
            new("Ethernet", "0 bps", "0 bps", "0 B down · 0 B up  ·  link 1.00 Gbps"),
        ]);
        s.Fans.AddRange(
        [
            new("Board Fan #1", "1180 RPM", 52, "52%"),
            new("Board Fan #2", "940 RPM", 40, "40%"),
            new("GPU Fan 1", "1890 RPM", 64, "64%"),
            new("GPU Fan 2", "1885 RPM", 64, "64%"),
        ]);
        s.Temperatures.AddRange(
        [
            new("CPU Package", 64, "64 °C"), new("CPU Core Max", 68, "68 °C"),
            new("GPU Core", 71, "71 °C"), new("GPU Hot Spot", 84, "84 °C"),
            new("MB CPU", 58, "58 °C"), new("MB Temp #1", 38, "38 °C"),
            new("SSD C:", 41, "41 °C"), new("HDD D:", 33, "33 °C"),
            new("SSD E:", 36, "36 °C"), new("RAM #0", 44, "44 °C"),
        ]);
        s.Processes.AddRange(
        [
            new("Game-Win64-Shipping", 38.2, "38.2%", "4.1 GB"),
            new("chrome", 3.1, "3.1%", "1.2 GB"),
            new("Discord", 1.4, "1.4%", "412 MB"),
            new("PadNav", 0.9, "0.9%", "205 MB"),
            new("explorer", 0.3, "0.3%", "164 MB"),
        ]);

        s.AllSensors.AddRange(
        [
            Block("Intel Core i7-9700", "Cpu",
                ("Load", [("CPU Total", "42.0 %", "3.1 % – 88.4 %"), ("CPU Core Max", "61.0 %", "9.0 % – 100.0 %")]),
                ("Temperature", [("CPU Package", "64.0 °C", "31.0 °C – 79.0 °C"), ("Core Max", "68.0 °C", "32.0 °C – 82.0 °C"), ("Core Average", "60.4 °C", "29.8 °C – 74.1 °C")]),
                ("Clock", [("CPU Core #1", "4589 MHz", "800 MHz – 4700 MHz"), ("CPU Core #2", "4512 MHz", "800 MHz – 4700 MHz")]),
                ("Power", [("CPU Package", "71.3 W", "6.2 W – 118.9 W"), ("CPU Cores", "63.0 W", "3.1 W – 109.4 W")]),
                ("Voltage", [("CPU Core", "1.214 V", "0.702 V – 1.302 V")])),
            Block("NVIDIA GeForce RTX 3070", "GpuNvidia",
                ("Load", [("GPU Core", "97.0 %", "0.0 % – 100.0 %"), ("GPU Memory Controller", "38.0 %", "0.0 % – 61.0 %"), ("GPU Video Engine", "0.0 %", "0.0 % – 12.0 %")]),
                ("Temperature", [("GPU Core", "71.0 °C", "29.0 °C – 74.0 °C"), ("GPU Hot Spot", "84.0 °C", "38.0 °C – 88.0 °C")]),
                ("Fan", [("GPU Fan 1", "1890 RPM", "0 RPM – 2210 RPM"), ("GPU Fan 2", "1885 RPM", "0 RPM – 2205 RPM")]),
                ("Memory (MB)", [("GPU Memory Used", "6246 MB", "412 MB – 7310 MB"), ("GPU Memory Total", "8192 MB", "8192 MB – 8192 MB")])),
            Block("GPU PCIe link", "from NVIDIA driver · narrows at idle to save power",
                ("Link", [("Current width", "x16", ""), ("Max width", "x16", ""), ("Current speed", "Gen 3  (8 GT/s)", ""), ("Max speed (this system)", "Gen 3  (8 GT/s)", ""), ("GPU supports", "Gen 4  (16 GT/s)", "")])),
            Block("Nuvoton NCT6797D", "SuperIO",
                ("Temperature", [("CPU Core", "58.0 °C", "30.0 °C – 76.0 °C"), ("Temperature #1", "38.0 °C", "33.0 °C – 41.0 °C")]),
                ("Fan", [("Fan #1", "1180 RPM", "812 RPM – 1490 RPM"), ("Fan #2", "940 RPM", "760 RPM – 1210 RPM")]),
                ("Fan control", [("Fan #1", "52.0 %", "40.0 % – 70.0 %"), ("Fan #2", "40.0 %", "35.0 % – 60.0 %")])),
            Block("Samsung SSD 980 PRO 1TB", "Storage",
                ("Load", [("Used Space", "44.2 %", "44.1 % – 44.2 %"), ("Total Activity", "23.0 %", "0.0 % – 91.0 %")]),
                ("Temperature", [("Temperature", "41.0 °C", "34.0 °C – 46.0 °C")]),
                ("Throughput", [("Read Rate", "182 MB/s", "0 B/s – 3.1 GB/s"), ("Write Rate", "3.1 MB/s", "0 B/s – 1.8 GB/s")])),
        ]);

        return s;
    }

    private static HardwareBlock Block(string name, string kind, params (string Title, (string Name, string Value, string Range)[] Rows)[] groups) =>
        new(name, kind, groups.Select(g => new SensorGroup(g.Title, g.Rows.Select(r => new SensorRow(r.Name, r.Value, r.Range)).ToList())).ToList());

    private static double[] Wave(int count, double baseline, double amplitude, double frequency) =>
        Enumerable.Range(0, count).Select(i => baseline + amplitude * Math.Sin(i * frequency) * Math.Cos(i * frequency * 0.37)).ToArray();
}
