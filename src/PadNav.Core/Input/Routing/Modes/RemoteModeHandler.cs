namespace PadNav.Core.Input.Routing.Modes;

/// <summary>
/// TV-remote behaviour for apps like YouTube TV: D-pad/left stick = arrows, A = Enter, B = Back (Esc),
/// X = Backspace, Y = keyboard; the right stick still moves the pointer and R3 clicks.
/// </summary>
public sealed class RemoteModeHandler : IControlModeHandler
{
    private readonly IInputSink _sink;
    private readonly IOverlay _overlay;
    private readonly MouseEmulator _mouse;
    private readonly PointerButtons _buttons;
    private readonly DirectionRepeater _arrows = new();
    private readonly WindowSwitcher _switcher;

    public RemoteModeHandler(IInputSink sink, IOverlay overlay, MouseEmulator mouse, PointerButtons buttons, WindowSwitcher switcher)
    {
        _sink = sink;
        _overlay = overlay;
        _mouse = mouse;
        _buttons = buttons;
        _switcher = switcher;
    }

    public void Handle(in InputFrame frame)
    {
        var s = frame.State;
        _arrows.Update(DirectionRepeater.FromState(s, includeLeftStick: true), frame.Time, k => _sink.Tap(VirtualKeys.Arrow(k)));
        _mouse.Move(s.RX, s.RY, precise: false, frame.DeltaTime);

        if (frame.WasPressed(Btn.A))
        {
            if (_switcher.IsActive)
            {
                _switcher.Commit();
            }
            else
            {
                _sink.Tap(VirtualKeys.Return);
            }
        }

        if (frame.WasPressed(Btn.B))
        {
            if (_switcher.IsActive)
            {
                _switcher.Cancel();
            }
            else
            {
                _sink.Tap(VirtualKeys.Escape);
            }
        }

        if (frame.WasPressed(Btn.X))
        {
            _sink.Tap(VirtualKeys.Back);
        }

        if (frame.WasPressed(Btn.Y))
        {
            _overlay.ToggleKeyboard();
        }

        _buttons.Mirror(frame, Btn.RS, MouseButton.Left);
        SharedShortcuts.Apply(frame, _sink, _switcher, rightStickClickOpensStart: false);
    }

    public void Reset()
    {
        _buttons.ReleaseAll();
        _switcher.Commit();
        _arrows.Reset();
        _mouse.Reset();
    }
}
