using System;
using System.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Platform;

/// <summary>Sleep, restart, shut down, lock, screen off.</summary>
public static class PowerActions
{
    public static void Sleep() => PowrProf.SetSuspendState(false, false, false);

    public static void Restart() => RunShutdown("/r /t 0");

    /// <summary>Hybrid shutdown, so Fast Startup keeps working.</summary>
    public static void ShutDown() => RunShutdown("/s /hybrid /t 0");

    public static void SignOut() => RunShutdown("/l");

    public static void Lock() => User32.LockWorkStation();

    public static void ScreenOff() =>
        User32.PostMessage(User32.HWND_BROADCAST, User32.WM_SYSCOMMAND, User32.SC_MONITORPOWER, 2);

    public static void CloseWindow(IntPtr hwnd) => WindowInfo.PostClose(hwnd);

    private static void RunShutdown(string arguments) =>
        Process.Start(new ProcessStartInfo("shutdown.exe", arguments) { UseShellExecute = false, CreateNoWindow = true });
}
