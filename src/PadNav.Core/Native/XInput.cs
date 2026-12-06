using System.Runtime.InteropServices;

namespace PadNav.Core.Native;

internal static class XInput
{
    public const int ERROR_SUCCESS = 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_GAMEPAD
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_STATE
    {
        public uint dwPacketNumber;
        public XINPUT_GAMEPAD Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_VIBRATION
    {
        public ushort wLeftMotorSpeed;
        public ushort wRightMotorSpeed;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_BATTERY_INFORMATION
    {
        public byte BatteryType;
        public byte BatteryLevel;
    }

    /// <summary>Undocumented ordinal 100: like XInputGetState but also reports the Guide (Xbox) button.</summary>
    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    public static extern int XInputGetStateEx(int userIndex, out XINPUT_STATE state);

    [DllImport("xinput1_4.dll")]
    public static extern int XInputGetState(int userIndex, out XINPUT_STATE state);

    [DllImport("xinput1_4.dll")]
    public static extern int XInputSetState(int userIndex, ref XINPUT_VIBRATION vibration);

    [DllImport("xinput1_4.dll")]
    public static extern int XInputGetBatteryInformation(int userIndex, byte deviceType, out XINPUT_BATTERY_INFORMATION information);
}
