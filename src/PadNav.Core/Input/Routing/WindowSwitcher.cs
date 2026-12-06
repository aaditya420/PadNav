namespace PadNav.Core.Input.Routing;

/// <summary>
/// Alt+Tab driven by LB/RB: the first press holds Alt, each press steps through windows,
/// and Alt is let go (switching) after a pause, on A, or cancelled with B.
/// </summary>
public sealed class WindowSwitcher
{
    private readonly IInputSink _sink;
    private double _lastStep;

    public WindowSwitcher(IInputSink sink) => _sink = sink;

    public double CommitAfterSeconds { get; init; } = 1.0;

    public bool IsActive { get; private set; }

    public void Step(bool forward, double now)
    {
        if (!IsActive)
        {
            _sink.KeyDown(VirtualKeys.Alt);
            IsActive = true;
        }

        if (forward)
        {
            _sink.Tap(VirtualKeys.Tab);
        }
        else
        {
            _sink.KeyDown(VirtualKeys.Shift);
            _sink.Tap(VirtualKeys.Tab);
            _sink.KeyUp(VirtualKeys.Shift);
        }

        _lastStep = now;
    }

    public void Update(double now)
    {
        if (IsActive && now - _lastStep > CommitAfterSeconds)
        {
            Commit();
        }
    }

    /// <summary>Switch to the highlighted window.</summary>
    public void Commit()
    {
        if (!IsActive)
        {
            return;
        }

        _sink.KeyUp(VirtualKeys.Alt);
        IsActive = false;
    }

    /// <summary>Close the switcher without changing windows.</summary>
    public void Cancel()
    {
        if (!IsActive)
        {
            return;
        }

        _sink.Tap(VirtualKeys.Escape);
        Commit();
    }
}
