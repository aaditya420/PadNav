using System.Collections.Generic;
using LibreHardwareMonitor.Hardware;

namespace PadNav.Core.Telemetry.Collectors;

/// <summary>Fills one area of a <see cref="StatsSnapshot"/>. Collectors run in order on the stats thread.</summary>
internal interface IStatsCollector
{
    /// <param name="snapshot">The snapshot being built.</param>
    /// <param name="hardware">All hardware (sub-hardware flattened), already updated for this tick.</param>
    void Collect(StatsSnapshot snapshot, IReadOnlyList<IHardware> hardware);
}
