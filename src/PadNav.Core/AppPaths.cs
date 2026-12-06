using System;
using System.IO;

namespace PadNav.Core;

/// <summary>Per-user locations for settings, logs and browser profiles (%LOCALAPPDATA%\PadNav).</summary>
public static class AppPaths
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PadNav");

    public static string ConfigFile => Path.Combine(DataDirectory, "config.json");

    public static string LogFile => Path.Combine(DataDirectory, "padnav.log");

    public static string ChromeProfilesDirectory => Path.Combine(DataDirectory, "ChromeProfiles");

    /// <summary>While this file exists, every controller state change is written to the log.</summary>
    public static string DebugInputFlag => Path.Combine(DataDirectory, "debug-input");
}
