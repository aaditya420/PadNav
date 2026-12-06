using System.Windows.Media;

namespace PadNav.Controls;

/// <summary>Frozen brushes shared by the custom controls.</summary>
internal static class Palette
{
    public static Brush Track { get; } = Frozen(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));

    public static Brush Green { get; } = Frozen(Color.FromRgb(0x22, 0xC5, 0x5E));

    public static Brush Amber { get; } = Frozen(Color.FromRgb(0xF5, 0x9E, 0x0B));

    public static Brush Red { get; } = Frozen(Color.FromRgb(0xEF, 0x44, 0x44));

    /// <summary>Green below 60, amber below 85, red above — for loads (%) and temperatures (°C) alike.</summary>
    public static Brush ForLevel(double value) => value < 60 ? Green : value < 85 ? Amber : Red;

    public static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
