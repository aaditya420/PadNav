namespace PadNav.Core.Input.Routing.Modes;

/// <summary>Handles controller ticks while a particular <see cref="ControlMode"/> is active.</summary>
public interface IControlModeHandler
{
    void Handle(in InputFrame frame);

    /// <summary>Let go of anything held (mouse buttons, Alt, repeats) when leaving the mode.</summary>
    void Reset();
}
