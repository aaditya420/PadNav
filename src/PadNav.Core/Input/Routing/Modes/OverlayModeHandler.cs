using System;

namespace PadNav.Core.Input.Routing.Modes;

/// <summary>While the overlay is open: D-pad/left stick navigate, buttons become <see cref="NavKey"/>s, right stick scrolls.</summary>
public sealed class OverlayModeHandler : IControlModeHandler
{
    private const double ScrollPixelsPerSecond = 1500;
    private const double ScrollPostInterval = 0.033;
    private const double ScrollDeadzone = 0.2;

    private static readonly (Btn Button, NavKey Key)[] ButtonMap =
    [
        (Btn.A, NavKey.A), (Btn.B, NavKey.B), (Btn.X, NavKey.X), (Btn.Y, NavKey.Y),
        (Btn.LB, NavKey.LB), (Btn.RB, NavKey.RB), (Btn.LT, NavKey.LT), (Btn.RT, NavKey.RT),
        (Btn.LS, NavKey.LS), (Btn.RS, NavKey.RS),
    ];

    private readonly IOverlay _overlay;
    private readonly DirectionRepeater _directions = new();
    private double _scroll, _nextScrollPost;

    public OverlayModeHandler(IOverlay overlay) => _overlay = overlay;

    public void Handle(in InputFrame frame)
    {
        _directions.Update(DirectionRepeater.FromState(frame.State, includeLeftStick: true), frame.Time, _overlay.Navigate);

        foreach (var (button, key) in ButtonMap)
        {
            if (frame.WasPressed(button))
            {
                _overlay.Navigate(key);
            }
        }

        if (frame.ViewTap)
        {
            _overlay.Navigate(NavKey.View);
        }

        if (frame.MenuTap)
        {
            _overlay.Navigate(NavKey.Menu);
        }

        // Batch right-stick scrolling to ~30 updates per second.
        double amount = MouseEmulator.ApplyDeadzone(frame.State.RY, ScrollDeadzone);
        if (amount != 0)
        {
            _scroll += -amount * ScrollPixelsPerSecond * frame.DeltaTime;
        }

        if (frame.Time >= _nextScrollPost && Math.Abs(_scroll) > 0.5)
        {
            _overlay.Scroll(_scroll);
            _scroll = 0;
            _nextScrollPost = frame.Time + ScrollPostInterval;
        }
    }

    public void Reset()
    {
        _directions.Reset();
        _scroll = 0;
    }
}
