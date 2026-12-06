using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using PadNav.Core.Native;

namespace PadNav.Views;

/// <summary>Small click-through notification near the bottom of the screen. Never takes focus.</summary>
public sealed class ToastWindow : Window
{
    private static readonly TimeSpan VisibleFor = TimeSpan.FromSeconds(2.2);
    private static readonly TimeSpan FadeOut = TimeSpan.FromMilliseconds(300);
    private const double BottomOffset = 70;

    private readonly TextBlock _icon;
    private readonly TextBlock _text;
    private readonly DispatcherTimer _hideTimer = new() { Interval = VisibleFor };

    public ToastWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;

        _icon = new TextBlock
        {
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 26,
            Foreground = new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _text = new TextBlock { FontSize = 22, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White };

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_icon);
        row.Children.Add(_text);
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x14, 0x1A, 0x24)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(24, 14, 28, 14),
            Margin = new Thickness(20),
            Child = row,
            Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 0, Opacity = 0.6 },
        };

        _hideTimer.Tick += (_, _) => FadeAway();
        SourceInitialized += (_, _) => WindowInfo.MakeOverlayToolWindow(new WindowInteropHelper(this).Handle);
    }

    public void ShowToast(string message, string glyph)
    {
        _text.Text = message;
        _icon.Text = glyph;
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        if (!IsVisible)
        {
            Show();
        }

        UpdateLayout();
        Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
        Top = SystemParameters.PrimaryScreenHeight - ActualHeight - BottomOffset;
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void FadeAway()
    {
        _hideTimer.Stop();
        var fade = new DoubleAnimation(0, FadeOut);
        fade.Completed += (_, _) =>
        {
            if (Opacity == 0)
            {
                Hide();
            }
        };
        BeginAnimation(OpacityProperty, fade);
    }
}
