using System;
using System.Runtime.InteropServices;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;
using Windows.Gaming.Input;
using Windows.System.Power;

namespace PadNav.Core.Input;

/// <summary>
/// Controller battery level. Windows.Gaming.Input gives a real percentage for Bluetooth pads;
/// XInput is the fallback (it often reports "empty" over Bluetooth).
/// </summary>
internal static class BatteryReader
{
    /// <summary>Windows fills the gamepad list asynchronously, so touch it early.</summary>
    public static void WarmUp()
    {
        try
        {
            _ = Gamepad.Gamepads.Count;
        }
        catch (COMException ex)
        {
            Log.Error("Windows.Gaming.Input unavailable", ex);
        }
    }

    public static string Describe(int xinputSlot)
    {
        if (xinputSlot < 0)
        {
            return "No controller";
        }

        string? fromWgi = FromGamingInput();
        if (fromWgi != null)
        {
            return fromWgi;
        }

        if (XInput.XInputGetBatteryInformation(xinputSlot, 0, out var info) != XInput.ERROR_SUCCESS)
        {
            return "Connected";
        }

        return info.BatteryType switch
        {
            1 => "Wired",
            0 or 0xFF => "Connected",
            _ => info.BatteryLevel switch
            {
                0 => "Battery empty",
                1 => "Battery low",
                2 => "Battery medium",
                _ => "Battery full",
            },
        };
    }

    private static string? FromGamingInput()
    {
        try
        {
            foreach (var pad in Gamepad.Gamepads)
            {
                var report = pad.TryGetBatteryReport();
                if (report?.FullChargeCapacityInMilliwattHours is int full && full > 0 &&
                    report.RemainingCapacityInMilliwattHours is int remaining)
                {
                    int percent = Math.Clamp(remaining * 100 / full, 0, 100);
                    return report.Status == BatteryStatus.Charging ? $"Charging {percent}%" : $"Battery {percent}%";
                }
            }
        }
        catch (COMException ex)
        {
            Log.Error("Battery report failed", ex);
        }

        return null;
    }
}
