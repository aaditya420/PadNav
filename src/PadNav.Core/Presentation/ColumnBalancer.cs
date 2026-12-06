using System;
using System.Collections.Generic;
using System.Linq;

namespace PadNav.Core.Presentation;

/// <summary>Masonry layout: deals items into columns, always adding to the currently shortest column.</summary>
public static class ColumnBalancer
{
    public static IReadOnlyList<IReadOnlyList<T>> Distribute<T>(IEnumerable<T> items, int columns, Func<T, double> estimatedHeight)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(estimatedHeight);

        var lists = Enumerable.Range(0, columns).Select(_ => new List<T>()).ToArray();
        var heights = new double[columns];
        foreach (var item in items)
        {
            int shortest = Array.IndexOf(heights, heights.Min());
            lists[shortest].Add(item);
            heights[shortest] += estimatedHeight(item);
        }

        return lists;
    }
}
