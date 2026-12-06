namespace PadNav.Core.Input;

/// <summary>Win32 virtual-key codes used by PadNav.</summary>
public static class VirtualKeys
{
    public const ushort Back = 0x08;
    public const ushort Tab = 0x09;
    public const ushort Return = 0x0D;
    public const ushort Shift = 0x10;
    public const ushort Alt = 0x12;
    public const ushort Escape = 0x1B;
    public const ushort Left = 0x25;
    public const ushort Up = 0x26;
    public const ushort Right = 0x27;
    public const ushort Down = 0x28;
    public const ushort D = 0x44;
    public const ushort LWin = 0x5B;
    public const ushort BrowserBack = 0xA6;
    public const ushort VolumeMute = 0xAD;
    public const ushort VolumeDown = 0xAE;
    public const ushort VolumeUp = 0xAF;
    public const ushort MediaNext = 0xB0;
    public const ushort MediaPrevious = 0xB1;
    public const ushort MediaPlayPause = 0xB3;

    public static ushort Arrow(NavKey direction) => direction switch
    {
        NavKey.Up => Up,
        NavKey.Down => Down,
        NavKey.Left => Left,
        _ => Right,
    };

    /// <summary>Keys that need KEYEVENTF_EXTENDEDKEY.</summary>
    public static bool IsExtended(ushort vk) =>
        vk is >= 0x21 and <= 0x2E or 0x5B or 0x5C or 0x5D or 0x6F or 0x90 or 0xA3 or 0xA5 or >= 0xA6 and <= 0xB7;
}
