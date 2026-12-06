using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using PadNav.Core.Input;
using PadNav.Core.Navigation;

namespace PadNav.Navigation;

/// <summary>Controller selection for WPF elements: an attached "selected" flag plus D-pad movement.</summary>
public static class Selection
{
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.RegisterAttached(
        "IsSelected", typeof(bool), typeof(Selection), new FrameworkPropertyMetadata(false));

    public static bool GetIsSelected(DependencyObject element) => (bool)element.GetValue(IsSelectedProperty);

    public static void SetIsSelected(DependencyObject element, bool value) => element.SetValue(IsSelectedProperty, value);

    /// <summary>The element a D-pad press should move to, or null when there's nothing in that direction.</summary>
    public static T? FindNext<T>(T? current, IReadOnlyList<T> items, NavKey direction, Visual root)
        where T : FrameworkElement
    {
        var visible = items.Where(i => i.IsVisible).ToList();
        var rects = visible.Select(i => Bounds(i, root)).ToList();
        int index = SpatialNavigator.FindNext(current == null ? -1 : visible.IndexOf(current), rects, direction);
        return index < 0 ? null : visible[index];
    }

    private static NavRect Bounds(FrameworkElement element, Visual root)
    {
        var r = element.TransformToAncestor(root).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        return new NavRect(r.X, r.Y, r.Width, r.Height);
    }
}
