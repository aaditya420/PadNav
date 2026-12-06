namespace PadNav.Core.Input.Routing;

/// <summary>What the controller is being used for right now.</summary>
public enum ControlMode
{
    /// <summary>Virtual mouse and keyboard on the desktop.</summary>
    Desktop,

    /// <summary>TV-remote style (D-pad = arrows, A = Enter) for remote-control apps such as YouTube TV.</summary>
    Remote,

    /// <summary>A game is in front: the controller is left alone.</summary>
    Game,

    /// <summary>The PadNav overlay is open and receives navigation.</summary>
    Overlay,
}

/// <summary>One processed controller tick, after button combos have been taken out.</summary>
/// <param name="State">Controller state with combo buttons masked out.</param>
/// <param name="Pressed">Buttons that went down this tick.</param>
/// <param name="Released">Buttons that went up this tick.</param>
/// <param name="ViewTap">View was pressed and released on its own (not part of a combo).</param>
/// <param name="MenuTap">Menu was pressed and released on its own.</param>
/// <param name="Time">Seconds since the router started.</param>
/// <param name="DeltaTime">Seconds since the previous tick.</param>
public readonly record struct InputFrame(PadState State, Btn Pressed, Btn Released, bool ViewTap, bool MenuTap, double Time, double DeltaTime)
{
    public bool WasPressed(Btn button) => (Pressed & button) != 0;

    public bool WasReleased(Btn button) => (Released & button) != 0;
}
