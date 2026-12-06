using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Telemetry;

/// <summary>A physical disk and the drive letters on it.</summary>
public sealed record DiskInfo(int Index, string Model, string Kind, IReadOnlyList<string> Letters)
{
    /// <summary>"SSD C:" — used for compact labels such as temperatures.</summary>
    public string ShortLabel =>
        Letters.Count == 0 ? SensorQuery.Shorten(Model) : $"{Kind.Split('·')[0].Trim()} {string.Join(' ', Letters.Order())}";
}

/// <summary>Maps physical disks to their volumes via WMI. Cached because the queries are slow.</summary>
public sealed class DiskMap
{
    private static readonly TimeSpan Refresh = TimeSpan.FromMinutes(5);
    private IReadOnlyList<DiskInfo> _disks = [];
    private DateTime _readAt;

    public IReadOnlyList<DiskInfo> Disks
    {
        get
        {
            if (_readAt == default || DateTime.UtcNow - _readAt > Refresh)
            {
                _disks = Query();
                _readAt = DateTime.UtcNow;
            }

            return _disks;
        }
    }

    public DiskInfo? Find(string model) => Disks.FirstOrDefault(d => SensorQuery.SameModel(d.Model, model));

    private static List<DiskInfo> Query()
    {
        var kinds = QueryKinds();
        var disks = new List<DiskInfo>();
        try
        {
            // SELECT * is required: GetRelated() needs the object's key path.
            using var query = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");
            foreach (var item in query.Get())
            {
                using var disk = (ManagementObject)item;
                int index = Convert.ToInt32(disk["Index"], CultureInfo.InvariantCulture);
                var letters = new List<string>();
                foreach (var partitionItem in disk.GetRelated("Win32_DiskPartition"))
                {
                    using var partition = (ManagementObject)partitionItem;
                    foreach (var volumeItem in partition.GetRelated("Win32_LogicalDisk"))
                    {
                        using var volume = (ManagementObject)volumeItem;
                        letters.Add((string)volume["DeviceID"]);
                    }
                }

                string model = ((string?)disk["Model"] ?? "Disk").Trim();
                disks.Add(new DiskInfo(index, model, kinds.GetValueOrDefault(index, "Disk"), letters));
            }
        }
        catch (ManagementException ex)
        {
            Log.Error("Could not list disks", ex);
        }

        return disks;
    }

    private static Dictionary<int, string> QueryKinds()
    {
        var kinds = new Dictionary<int, string>();
        try
        {
            var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
            using var query = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DeviceId, MediaType, BusType FROM MSFT_PhysicalDisk"));
            foreach (var item in query.Get())
            {
                using (item)
                {
                    if (!int.TryParse(item["DeviceId"]?.ToString(), CultureInfo.InvariantCulture, out int id))
                    {
                        continue;
                    }

                    string media = Convert.ToInt32(item["MediaType"] ?? 0, CultureInfo.InvariantCulture) switch
                    {
                        3 => "HDD",
                        4 => "SSD",
                        5 => "SCM",
                        _ => "Disk",
                    };
                    string bus = Convert.ToInt32(item["BusType"] ?? 0, CultureInfo.InvariantCulture) switch
                    {
                        7 => "USB",
                        8 => "RAID",
                        10 => "SAS",
                        11 => "SATA",
                        17 => "NVMe",
                        _ => "",
                    };
                    kinds[id] = bus.Length > 0 ? $"{media} · {bus}" : media;
                }
            }
        }
        catch (ManagementException ex)
        {
            Log.Error("Could not read disk types", ex);
        }

        return kinds;
    }
}
