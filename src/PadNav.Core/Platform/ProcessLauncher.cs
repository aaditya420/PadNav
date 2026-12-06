using System.ComponentModel;
using System.Diagnostics;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Platform;

/// <summary>Starts processes without throwing when the user cancels or the file is missing.</summary>
public static class ProcessLauncher
{
    public static bool TryStart(string file, string? arguments = null) => Start(file, arguments, elevate: false);

    /// <summary>Starts elevated (UAC prompt). Returns false if the prompt was declined.</summary>
    public static bool TryStartElevated(string file, string? arguments = null) => Start(file, arguments, elevate: true);

    private static bool Start(string file, string? arguments, bool elevate)
    {
        try
        {
            var info = new ProcessStartInfo(file, arguments ?? "") { UseShellExecute = true };
            if (elevate)
            {
                info.Verb = "runas";
            }

            using var process = Process.Start(info);
            return true;
        }
        catch (Win32Exception ex)
        {
            Log.Error($"Could not start {file}", ex);
            return false;
        }
    }
}
