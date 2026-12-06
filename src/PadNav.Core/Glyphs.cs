using System;

namespace PadNav.Core;

/// <summary>Segoe Fluent Icons / Segoe MDL2 Assets code points used across the UI.</summary>
public static class Glyphs
{
    public const string Controller = "";
    public const string Mouse = "";
    public const string Warning = "";
    public const string Stats = "";
    public const string Close = "";
    public const string Sleep = "";
    public const string ScreenOff = "";
    public const string Lock = "";
    public const string Restart = "";
    public const string Power = "";
    public const string SignOut = "";

    private const string Fallback = "";

    /// <summary>"E768" → the character, for glyphs given in config. Falls back to a play icon.</summary>
    public static string FromHex(string hex)
    {
        try
        {
            return char.ConvertFromUtf32(Convert.ToInt32(hex, 16));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return Fallback;
        }
    }
}
