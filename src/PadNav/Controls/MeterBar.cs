using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PadNav.Controls;

/// <summary>Rounded 0–100 bar. Colour follows the value unless <see cref="Fill"/> is set.</summary>
public sealed class MeterBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(MeterBar), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(MeterBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(MeterBar), new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        bool horizontal = Orientation == Orientation.Horizontal;
        double radius = (horizontal ? h : w) / 2;
        drawingContext.DrawRoundedRectangle(Palette.Track, null, new Rect(0, 0, w, h), radius, radius);

        double fraction = Math.Clamp(double.IsNaN(Value) ? 0 : Value, 0, 100) / 100;
        if (fraction <= 0)
        {
            return;
        }

        var bar = horizontal
            ? new Rect(0, 0, Math.Max(h, w * fraction), h)
            : new Rect(0, h - Math.Max(w, h * fraction), w, Math.Max(w, h * fraction));
        drawingContext.DrawRoundedRectangle(Fill ?? Palette.ForLevel(Value), null, bar, radius, radius);
    }
}
