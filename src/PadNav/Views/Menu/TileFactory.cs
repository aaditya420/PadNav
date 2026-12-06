using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PadNav.Core;
using PadNav.Core.Configuration;

namespace PadNav.Views.Menu;

/// <summary>Builds the big launcher tiles and power tiles.</summary>
internal static class TileFactory
{
    private static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    private static readonly Color FallbackColor = Color.FromRgb(0x2A, 0x32, 0x40);

    /// <summary>Tile size per Home section; unknown sections use the compact size.</summary>
    public static Size SizeFor(string section) => section switch
    {
        "Watch" => new Size(404, 210),
        "Play" => new Size(404, 142),
        _ => new Size(262, 136),
    };

    public static Button Launcher(TileConfig tile, Style style)
    {
        var size = SizeFor(tile.Section);
        bool narrow = size.Width < 300;
        bool compact = size.Height < 160;

        var color = ParseColor(tile.Color);
        var background = new LinearGradientBrush(Lighten(color, 0.12), Darken(color, 0.35), new Point(0, 0), new Point(1, 1));
        background.Freeze();

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        text.Children.Add(new TextBlock { Text = tile.Title, FontSize = narrow ? 25 : compact ? 32 : 38, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
        if (!string.IsNullOrWhiteSpace(tile.Subtitle))
        {
            text.Children.Add(new TextBlock { Text = tile.Subtitle, FontSize = narrow ? 17 : 20, Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)) });
        }

        var content = new Grid { Margin = new Thickness(compact ? 20 : 28) };
        content.Children.Add(Icon(Glyphs.FromHex(tile.Glyph), narrow ? 36 : compact ? 42 : 52, Brushes.White));
        content.Children.Add(text);

        return new Button
        {
            Style = style,
            Width = size.Width,
            Height = size.Height,
            Margin = new Thickness(0, 0, 28, 28),
            Background = background,
            Content = content,
            Tag = tile,
        };
    }

    /// <summary>A power tile; the subtitle TextBlock is returned so it can show "press again to confirm".</summary>
    public static Button Power(PowerItem item, Style style, Brush background, Brush mutedText, out TextBlock subtitle)
    {
        subtitle = new TextBlock { FontSize = 19, Foreground = mutedText, Text = item.Hint };
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        text.Children.Add(new TextBlock { Text = item.Title, FontSize = 30, FontWeight = FontWeights.SemiBold });
        text.Children.Add(subtitle);

        var content = new Grid { Margin = new Thickness(26) };
        content.Children.Add(Icon(item.Glyph, 46, item.IconBrush));
        content.Children.Add(text);

        return new Button
        {
            Style = style,
            Width = 330,
            Height = 210,
            Margin = new Thickness(0, 0, 28, 28),
            Background = background,
            Content = content,
            Tag = item,
        };
    }

    private static TextBlock Icon(string glyph, double size, Brush brush) => new()
    {
        Text = glyph,
        FontFamily = IconFont,
        FontSize = size,
        Foreground = brush,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
    };

    private static Color ParseColor(string value)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(value);
        }
        catch (System.FormatException)
        {
            return FallbackColor;
        }
    }

    private static Color Lighten(Color c, double f) =>
        Color.FromRgb((byte)(c.R + (255 - c.R) * f), (byte)(c.G + (255 - c.G) * f), (byte)(c.B + (255 - c.B) * f));

    private static Color Darken(Color c, double f) =>
        Color.FromRgb((byte)(c.R * (1 - f)), (byte)(c.G * (1 - f)), (byte)(c.B * (1 - f)));
}
