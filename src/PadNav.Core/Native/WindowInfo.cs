using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PadNav.Core.Native;

/// <summary>Friendly wrappers over window and process queries.</summary>
public static class WindowInfo
{
    private static readonly string[] ShellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    public static IntPtr Foreground => User32.GetForegroundWindow();

    public static string ClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        _ = User32.GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string Title(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        _ = User32.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static uint ProcessId(IntPtr hwnd)
    {
        _ = User32.GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    public static bool IsShellWindow(IntPtr hwnd) => Array.IndexOf(ShellClasses, ClassName(hwnd)) >= 0;

    /// <summary>Full path of a process's executable, or "" if it can't be read.</summary>
    public static string ProcessPath(uint pid)
    {
        IntPtr handle = Kernel32.OpenProcess(Kernel32.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (handle == IntPtr.Zero)
        {
            return "";
        }

        try
        {
            var sb = new StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            return Kernel32.QueryFullProcessImageName(handle, 0, sb, ref size) ? sb.ToString() : "";
        }
        finally
        {
            Kernel32.CloseHandle(handle);
        }
    }

    /// <summary>True when a borderless/exclusive window covers its whole monitor (maximized windows don't count).</summary>
    public static bool IsFullscreen(IntPtr hwnd)
    {
        if (IsShellWindow(hwnd) || User32.IsZoomed(hwnd) || !User32.GetWindowRect(hwnd, out var r))
        {
            return false;
        }

        var info = new User32.MONITORINFO { cbSize = Marshal.SizeOf<User32.MONITORINFO>() };
        if (!User32.GetMonitorInfo(User32.MonitorFromWindow(hwnd, User32.MONITOR_DEFAULTTONEAREST), ref info))
        {
            return false;
        }

        var m = info.rcMonitor;
        return r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom;
    }

    /// <summary>Bring a window to the front even when another process owns the foreground.</summary>
    public static void ForceForeground(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !User32.IsWindow(hwnd))
        {
            return;
        }

        if (User32.IsIconic(hwnd))
        {
            User32.ShowWindow(hwnd, User32.SW_RESTORE);
        }

        IntPtr foreground = User32.GetForegroundWindow();
        if (foreground == hwnd)
        {
            return;
        }

        uint foregroundThread = User32.GetWindowThreadProcessId(foreground, out _);
        uint thisThread = Kernel32.GetCurrentThreadId();
        bool attached = foregroundThread != 0 && foregroundThread != thisThread &&
                        User32.AttachThreadInput(thisThread, foregroundThread, true);

        // A synthetic Alt press lifts the foreground lock; the key-up lands on the new window.
        User32.keybd_event(0x12, 0, User32.KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
        User32.SetForegroundWindow(hwnd);
        User32.BringWindowToTop(hwnd);
        User32.keybd_event(0x12, 0, User32.KEYEVENTF_EXTENDEDKEY | User32.KEYEVENTF_KEYUP, UIntPtr.Zero);

        if (attached)
        {
            User32.AttachThreadInput(thisThread, foregroundThread, false);
        }
    }

    /// <summary>Let whatever we launch next take the foreground.</summary>
    public static void AllowAnyForeground() => User32.AllowSetForegroundWindow(-1);

    public static void PostClose(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero && User32.IsWindow(hwnd))
        {
            User32.PostMessage(hwnd, User32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        }
    }

    /// <summary>Make a window click-through, non-activating and hidden from Alt+Tab (used for toasts).</summary>
    public static void MakeOverlayToolWindow(IntPtr hwnd)
    {
        int style = User32.GetWindowLong(hwnd, User32.GWL_EXSTYLE);
        User32.SetWindowLong(hwnd, User32.GWL_EXSTYLE,
            style | User32.WS_EX_NOACTIVATE | User32.WS_EX_TOOLWINDOW | User32.WS_EX_TRANSPARENT);
    }
}
