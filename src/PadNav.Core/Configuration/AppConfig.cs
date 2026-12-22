using System.Collections.Generic;

namespace PadNav.Core.Configuration;

/// <summary>User settings, stored as JSON in %LOCALAPPDATA%\PadNav\config.json.</summary>
public sealed class AppConfig
{
    // ---- Mouse emulation ----

    /// <summary>Pointer speed in pixels per second with the stick fully pushed.</summary>
    public double CursorSpeed { get; set; } = 1700;

    /// <summary>Response curve exponent; values above 1 give finer control near the centre.</summary>
    public double CursorCurve { get; set; } = 2.2;

    /// <summary>Speed multiplier while LT is held.</summary>
    public double PrecisionFactor { get; set; } = 0.3;

    /// <summary>Radial stick deadzone, 0–1.</summary>
    public double StickDeadzone { get; set; } = 0.18;

    /// <summary>Wheel notches per second with the right stick fully pushed.</summary>
    public double ScrollSpeed { get; set; } = 16;

    public bool InvertScroll { get; set; }

    public bool Rumble { get; set; } = true;

    // ---- Privacy ----

    /// <summary>Hide the PC name and Wi-Fi network name on the stats screen (handy when streaming).</summary>
    public bool HideIdentifiers { get; set; }

    // ---- Remote stats API ----

    /// <summary>
    /// Serve the stats snapshot as read-only JSON over HTTP, for a phone or watch on your private network.
    /// Off by default. There is no authentication, so only listen on a network you trust (see <see cref="RemoteStatsAddress"/>).
    /// </summary>
    public bool RemoteStatsEnabled { get; set; }

    /// <summary>TCP port for the stats API.</summary>
    public int RemoteStatsPort { get; set; } = 8789;

    /// <summary>IPv4 address to listen on. Empty means this PC's Tailscale address (100.64.0.0/10), found automatically.</summary>
    public string RemoteStatsAddress { get; set; } = "";

    // ---- Game detection ----

    /// <summary>Hand the controller to games automatically.</summary>
    public bool AutoGameMode { get; set; } = true;

    /// <summary>Process names (without .exe) that are always treated as games.</summary>
    public List<string> GameProcesses { get; set; } = [];

    /// <summary>Extra folders whose executables count as games (Steam, Epic, EA, Ubisoft, … are found automatically).</summary>
    public List<string> ExtraGameFolders { get; set; } = [];

    /// <summary>Process names never treated as games, even when full screen.</summary>
    public List<string> NonGameProcesses { get; set; } = [.. Defaults.NonGameProcesses];

    /// <summary>Launchers and helpers that live inside game folders but aren't games.</summary>
    public List<string> GameFolderExcludedProcesses { get; set; } = [.. Defaults.GameFolderExcludedProcesses];

    // ---- Launcher ----

    public List<TileConfig> Tiles { get; set; } = Defaults.Tiles();
}
