using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Platform;

/// <summary>Shows or hides the Windows touch keyboard, falling back to the classic On-Screen Keyboard.</summary>
public static class TouchKeyboard
{
    private static readonly Guid UIHostNoLaunch = new("4ce576fa-83dc-4F88-951c-9d0782b4e376");

    [ComImport]
    [Guid("37c994e7-432b-4834-a2f7-dce1f13b834b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITipInvocation
    {
        void Toggle(IntPtr hwnd);
    }

    /// <summary>Must be called on an STA thread (e.g. the UI thread).</summary>
    public static void Toggle()
    {
        if (TryToggleRunningKeyboard())
        {
            return;
        }

        try
        {
            var tabTip = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), @"microsoft shared\ink\TabTip.exe");
            // Starting TabTip shows the keyboard; otherwise use osk.exe.
            Process.Start(new ProcessStartInfo(File.Exists(tabTip) ? tabTip : "osk.exe") { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            Log.Error("Could not start an on-screen keyboard", ex);
        }
    }

    private static bool TryToggleRunningKeyboard()
    {
        object? instance = null;
        try
        {
            var type = Type.GetTypeFromCLSID(UIHostNoLaunch);
            instance = type == null ? null : Activator.CreateInstance(type);
            if (instance is not ITipInvocation tip)
            {
                return false;
            }

            tip.Toggle(User32.GetDesktopWindow());
            return true;
        }
        catch (COMException)
        {
            return false; // TabTip isn't running yet
        }
        finally
        {
            if (instance != null && Marshal.IsComObject(instance))
            {
                Marshal.ReleaseComObject(instance);
            }
        }
    }
}
