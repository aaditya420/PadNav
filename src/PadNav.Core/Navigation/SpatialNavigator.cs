using System;
using System.Collections.Generic;
using PadNav.Core.Input;

namespace PadNav.Core.Navigation;

/// <summary>A rectangle in any consistent coordinate space.</summary>
public readonly record struct NavRect(double X, double Y, double Width, double Height)
{
    public double CenterX => X + Width / 2;

    public double CenterY => Y + Height / 2;
}

/// <summary>Picks the item a D-pad press should move to, TV-style: the nearest item in that direction, favouring straight lines.</summary>
public static class SpatialNavigator
{
    /// <summary>How much sideways distance counts against a candidate compared with forward distance.</summary>
    private const double SidewaysPenalty = 2.2;

    /// <summary>Returns the index of the best item in <paramref name="direction"/>, or -1 if there is none.</summary>
    /// <param name="current">Index of the selected item, or -1 to select the first item.</param>
    /// <param name="items">Bounds of every selectable item, in one coordinate space.</param>
    /// <param name="direction">Up, Down, Left or Right.</param>
    public static int FindNext(int current, IReadOnlyList<NavRect> items, NavKey direction)
    {
        if (items.Count == 0)
        {
            return -1;
        }

        if (current < 0 || current >= items.Count)
        {
            return 0;
        }

        var from = items[current];
        int best = -1;
        double bestScore = double.MaxValue;
        for (int i = 0; i < items.Count; i++)
        {
            if (i == current)
            {
                continue;
            }

            double dx = items[i].CenterX - from.CenterX;
            double dy = items[i].CenterY - from.CenterY;
            (double forward, double sideways) = direction switch
            {
                NavKey.Right => (dx, Math.Abs(dy)),
                NavKey.Left => (-dx, Math.Abs(dy)),
                NavKey.Down => (dy, Math.Abs(dx)),
                NavKey.Up => (-dy, Math.Abs(dx)),
                _ => (0d, 0d),
            };

            if (forward <= 4)
            {
                continue; // not in that direction
            }

            double score = forward + sideways * SidewaysPenalty;
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }
}
