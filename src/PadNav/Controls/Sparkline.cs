using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace PadNav.Controls;

/// <summary>Filled line chart of recent values, newest on the right.</summary>
public sealed class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(double[]), typeof(Sparkline), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max), typeof(double), typeof(Sparkline), new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CapacityProperty = DependencyProperty.Register(
        nameof(Capacity), typeof(int), typeof(Sparkline), new FrameworkPropertyMetadata(120, FrameworkPropertyMetadataOptions.AffectsRender));

    public double[]? Values
    {
        get => (double[]?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>Top of the Y axis; 0 = scale to the largest value.</summary>
    public double Max
    {
        get => (double)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>How many samples fit across the width.</summary>
    public int Capacity
    {
        get => (int)GetValue(CapacityProperty);
        set => SetValue(CapacityProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        double w = ActualWidth, h = ActualHeight;
        var values = Values;
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        if (values == null || values.Length < 2 || w <= 0 || h <= 0)
        {
            return;
        }

        double max = Max > 0 ? Max : Math.Max(1, values.Max() * 1.15);
        double step = w / Math.Max(1, Capacity - 1);
        double x0 = w - (values.Length - 1) * step;

        var line = new StreamGeometry();
        var area = new StreamGeometry();
        using (var lc = line.Open())
        using (var ac = area.Open())
        {
            for (int i = 0; i < values.Length; i++)
            {
                var point = new Point(x0 + i * step, h - Math.Clamp(values[i] / max, 0, 1) * (h - 2) - 1);
                if (i == 0)
                {
                    lc.BeginFigure(point, isFilled: false, isClosed: false);
                    ac.BeginFigure(new Point(point.X, h), isFilled: true, isClosed: true);
                    ac.LineTo(point, isStroked: false, isSmoothJoin: false);
                }
                else
                {
                    lc.LineTo(point, isStroked: true, isSmoothJoin: true);
                    ac.LineTo(point, isStroked: false, isSmoothJoin: false);
                }
            }

            ac.LineTo(new Point(w, h), isStroked: false, isSmoothJoin: false);
        }

        line.Freeze();
        area.Freeze();

        var color = Stroke is SolidColorBrush solid ? solid.Color : Colors.White;
        var fill = new LinearGradientBrush(Color.FromArgb(0x55, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B), 90);
        fill.Freeze();
        drawingContext.DrawGeometry(fill, null, area);
        drawingContext.DrawGeometry(null, new Pen(Stroke, 2.5) { LineJoin = PenLineJoin.Round }, line);
    }
}
