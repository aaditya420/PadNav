using System;

namespace PadNav.Core.Input.Routing;

/// <summary>Keyboard-style auto-repeat for a held direction: fire once, wait, then repeat quickly.</summary>
public sealed class DirectionRepeater
{
    private const float StickThreshold = 0.6f;
    private NavKey? _held;
    private double _nextRepeat;

    public double InitialDelay { get; init; } = 0.4;

    public double RepeatInterval { get; init; } = 0.09;

    /// <summary>Current direction from the D-pad, or optionally the left stick.</summary>
    public static NavKey? FromState(PadState state, bool includeLeftStick)
    {
        if (state.Has(Btn.Up))
        {
            return NavKey.Up;
        }

        if (state.Has(Btn.Down))
        {
            return NavKey.Down;
        }

        if (state.Has(Btn.Left))
        {
            return NavKey.Left;
        }

        if (state.Has(Btn.Right))
        {
            return NavKey.Right;
        }

        if (!includeLeftStick)
        {
            return null;
        }

        float ax = Math.Abs(state.LX), ay = Math.Abs(state.LY);
        if (Math.Max(ax, ay) <= StickThreshold)
        {
            return null;
        }

        return ax > ay
            ? (state.LX > 0 ? NavKey.Right : NavKey.Left)
            : (state.LY > 0 ? NavKey.Up : NavKey.Down);
    }

    public void Update(NavKey? direction, double now, Action<NavKey> emit)
    {
        if (direction != _held)
        {
            _held = direction;
            if (direction.HasValue)
            {
                emit(direction.Value);
                _nextRepeat = now + InitialDelay;
            }
        }
        else if (direction.HasValue && now >= _nextRepeat)
        {
            emit(direction.Value);
            _nextRepeat = now + RepeatInterval;
        }
    }

    public void Reset() => _held = null;
}
