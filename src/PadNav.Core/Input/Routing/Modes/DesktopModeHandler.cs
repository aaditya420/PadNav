using System;
using System.Collections.Generic;

namespace PadNav.Core.Input.Routing.Modes;

/// <summary>
/// The controller as a mouse and keyboard: left stick = pointer (LT = precise), right stick = scroll,
/// A/X/L3 = left/right/middle click, B = back, Y = on-screen keyboard, D-pad = arrow keys.
/// </summary>
public sealed class DesktopModeHandler : IControlModeHandler
{
    private const float PrecisionTrigger = 0.3f;

    private static readonly HashSet<string> BrowserLike = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "explorer",
    };

    private readonly IInputSink _sink;
    private readonly IOverlay _overlay;
    private readonly IForegroundSource _foreground;
    private readonly MouseEmulator _mouse;
    private readonly PointerButtons _buttons;
    private readonly DirectionRepeater _arrows = new();
    private readonly WindowSwitcher _switcher;

    public DesktopModeHandler(IInputSink sink, IOverlay overlay, IForegroundSource foreground, MouseEmulator mouse, PointerButtons buttons, WindowSwitcher switcher)
    {
        _sink = sink;
        _overlay = overlay;
        _foreground = foreground;
        _mouse = mouse;
        _buttons = buttons;
        _switcher = switcher;
    }

    public void Handle(in InputFrame frame)
    {
        var s = frame.State;
        _mouse.Move(s.LX, s.LY, precise: s.LT > PrecisionTrigger, frame.DeltaTime);
        _mouse.Scroll(s.RX, s.RY, frame.DeltaTime);

        // A picks the highlighted window while switching, otherwise it's the left mouse button.
        if (frame.WasPressed(Btn.A) && _switcher.IsActive)
        {
            _switcher.Commit();
        }
        else
        {
            _buttons.Mirror(frame, Btn.A, MouseButton.Left);
        }

        _buttons.Mirror(frame, Btn.X, MouseButton.Right);
        _buttons.Mirror(frame, Btn.LS, MouseButton.Middle);

        if (frame.WasPressed(Btn.B))
        {
            if (_switcher.IsActive)
            {
                _switcher.Cancel();
            }
            else
            {
                Back();
            }
        }

        if (frame.WasPressed(Btn.Y))
        {
            _overlay.ToggleKeyboard();
        }

        _arrows.Update(DirectionRepeater.FromState(s, includeLeftStick: false), frame.Time, k => _sink.Tap(VirtualKeys.Arrow(k)));
        SharedShortcuts.Apply(frame, _sink, _switcher, rightStickClickOpensStart: true);
    }

    public void Reset()
    {
        _buttons.ReleaseAll();
        _switcher.Commit();
        _arrows.Reset();
        _mouse.Reset();
    }

    /// <summary>
    /// Browser "back" in browsers and Explorer — also when they're full screen (e.g. a site opened as a
    /// full-screen app window) — and Esc everywhere else.
    /// </summary>
    private void Back() =>
        _sink.Tap(BrowserLike.Contains(_foreground.Current.ProcessName) ? VirtualKeys.BrowserBack : VirtualKeys.Escape);
}
