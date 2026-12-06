using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Each physical drive with its type, temperature, health, I/O and the volumes on it.</summary>
internal sealed class StorageCollector : IStatsCollector
{
    private readonly DiskMap _disks;

    public StorageCollector(DiskMap disks) => _disks = disks;

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var sensors = hardware.Where(h => h.HardwareType == HardwareType.Storage).ToList();
        var shownLetters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var disk in _disks.Disks.OrderBy(d => d.Index))
        {
            var device = sensors.FirstOrDefault(s => SensorQuery.SameModel(s.Name, disk.Model));
            var info = new List<string> { disk.Kind };
            string io = "";
            double activity = 0;

            if (device != null)
            {
                var temperature = device.FirstOf(SensorType.Temperature);
                if (temperature != null)
                {
                    info.Add(Invariant($"{temperature.Value:0} °C"));
                }

                // Some drives report nonsense here (e.g. -2%), so only show plausible values.
                var life = device.Named(SensorType.Level, "Remaining Life", "Life");
                if (life?.Value is >= 0 and <= 100)
                {
                    info.Add(Invariant($"health {life.Value:0}%"));
                }

                var written = device.Named(SensorType.Data, "Data Written", "Total Bytes Written");
                if (written?.Value is float gigabytes)
                {
                    info.Add($"{UnitFormat.Size(gigabytes * 1073741824.0)} written");
                }

                var read = device.Named(SensorType.Throughput, "Read Rate");
                var write = device.Named(SensorType.Throughput, "Write Rate");
                if (read != null || write != null)
                {
                    io = $"R {UnitFormat.Rate(read?.Value ?? 0)}   W {UnitFormat.Rate(write?.Value ?? 0)}";
                }

                activity = device.Named(SensorType.Load, "Total Activity")?.Value ?? 0;
            }

            var volumes = disk.Letters.Order().Select(Volume).OfType<VolumeRow>().ToList();
            shownLetters.UnionWith(disk.Letters);
            snapshot.Drives.Add(new DriveRow(disk.Model, string.Join("  ·  ", info), io, activity, Invariant($"{activity:0}% active"), volumes));
        }

        // Volumes we couldn't map to a physical disk (e.g. no WMI access) are still shown.
        var unmapped = DriveInfo.GetDrives()
            .Where(d => d.DriveType is DriveType.Fixed or DriveType.Removable && !shownLetters.Contains(d.Name[..2]))
            .Select(d => Volume(d.Name[..2]))
            .OfType<VolumeRow>()
            .ToList();
        if (unmapped.Count > 0)
        {
            snapshot.Drives.Add(new DriveRow("Other volumes", "", "", 0, "", unmapped));
        }
    }

    private static VolumeRow? Volume(string letter)
    {
        try
        {
            var drive = new DriveInfo(letter);
            if (!drive.IsReady || drive.TotalSize <= 0)
            {
                return null;
            }

            double used = drive.TotalSize - drive.TotalFreeSpace;
            string label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? letter : $"{letter} {drive.VolumeLabel}";
            return new VolumeRow(label, used / drive.TotalSize * 100, $"{UnitFormat.Size(used)} / {UnitFormat.Size(drive.TotalSize)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
