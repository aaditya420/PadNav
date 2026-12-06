using System.Collections.Generic;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.Hardware;
using PadNav.Core.Native;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Physical memory and commit charge, straight from Windows.</summary>
internal sealed class MemoryCollector : IStatsCollector
{
    private readonly History _history = new(120);

    public void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware)
    {
        var status = new Kernel32.MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<Kernel32.MEMORYSTATUSEX>() };
        if (!Kernel32.GlobalMemoryStatusEx(ref status))
        {
            return;
        }

        double total = status.ullTotalPhys;
        double available = status.ullAvailPhys;
        double used = total - available;
        snapshot.MemoryLoad = used / total * 100;

        double commitLimit = status.ullTotalPageFile;
        double committed = commitLimit - status.ullAvailPageFile;
        snapshot.CommitPercent = commitLimit > 0 ? committed / commitLimit * 100 : 0;
        snapshot.CommitText = $"{UnitFormat.Gigabytes(committed)} / {UnitFormat.Gigabytes(commitLimit)}";

        snapshot.MemoryDetails.Add(new("In use", UnitFormat.Gigabytes(used)));
        snapshot.MemoryDetails.Add(new("Available", UnitFormat.Gigabytes(available)));
        snapshot.MemoryDetails.Add(new("Total", UnitFormat.Gigabytes(total)));

        _history.Add(snapshot.MemoryLoad);
        snapshot.MemoryHistory = _history.ToArray();
    }
}
