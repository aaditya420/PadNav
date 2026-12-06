namespace PadNav.Core.Input.Routing.Modes;

/// <summary>Shortcuts that behave the same in desktop and remote mode.</summary>
internal static class SharedShortcuts
{
    /// <summary>
    /// LB/RB switch windows, RT play/pause, View tap = Task View, Menu tap = Enter,
    /// and (unless the mode uses it) R3 = Start menu.
    /// </summary>
    public static void Apply(in InputFrame frame, IInputSink sink, WindowSwitcher switcher, bool rightStickClickOpensStart)
    {
        if (frame.WasPressed(Btn.RB))
        {
            switcher.Step(forward: true, frame.Time);
        }

        if (frame.WasPressed(Btn.LB))
        {
            switcher.Step(forward: false, frame.Time);
        }

        switcher.Update(frame.Time);

        if (frame.WasPressed(Btn.RT))
        {
            sink.Tap(VirtualKeys.MediaPlayPause);
        }

        if (rightStickClickOpensStart && frame.WasPressed(Btn.RS))
        {
            sink.Tap(VirtualKeys.LWin);
        }

        if (frame.ViewTap)
        {
            sink.Chord(VirtualKeys.LWin, VirtualKeys.Tab);
        }

        if (frame.MenuTap)
        {
            sink.Tap(VirtualKeys.Return);
        }
    }
}
