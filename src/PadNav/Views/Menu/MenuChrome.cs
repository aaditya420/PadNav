using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PadNav.Views.Menu;

/// <summary>Small reusable bits of the menu chrome: button badges and footer hints.</summary>
internal static class MenuChrome
{
    public static Border Badge(string text, string color, double width) => new()
    {
        Width = width,
        Height = 40,
        CornerRadius = new CornerRadius(20),
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock
        {
            Text = text,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        },
    };

    public static StackPanel Hint(string key, string color, string label, double badgeWidth = 40)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 42, 0) };
        panel.Children.Add(Badge(key, color, badgeWidth));
        panel.Children.Add(new TextBlock { Text = label, FontSize = 22, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        return panel;
    }
}
