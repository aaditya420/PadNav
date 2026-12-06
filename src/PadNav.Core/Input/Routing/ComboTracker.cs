namespace PadNav.Core.Input.Routing;

/// <summary>What <see cref="ComboTracker"/> found in one tick.</summary>
/// <param name="Frame">The tick, with buttons consumed by combos removed.</param>
/// <param name="ToggleOverlay">View + Menu was tapped.</param>
/// <param name="ToggleModeLock">View + Menu was held long enough to lock game/mouse mode.</param>
/// <param name="MediaComboStarted">A View + media combo just began (held mouse buttons should be let go).</param>
public readonly record struct ComboOutcome(InputFrame Frame, bool ToggleOverlay, bool ToggleModeLock, bool MediaComboStarted);

/// <summary>
/// Recognises button combinations that work in every mode, and hides their buttons from normal handling:
/// <list type="bullet">
/// <item>View + Menu: tap toggles the overlay, hold (1 s) toggles the game/mouse mode lock.</item>
/// <item>Hold View + D-pad ↑/↓: volume, ←/→: previous/next track, X: mute, A: play/pause.</item>
/// <item>View or Menu on their own become "taps" when released without taking part in a combo.</item>
/// </list>
/// </summary>
public sealed class ComboTracker
{
    /// <summary>Buttons that act as media keys while View is held.</summary>
    public const Btn MediaButtons = Btn.DPad | Btn.A | Btn.X;

    private readonly IInputSink _sink;
    private bool _viewUsed, _menuUsed, _bothHeld, _lockFired, _mediaCombo;
    private double _bothSince, _nextVolumeStep;
    private int _volumeDirection;
    private Btn _suppressed;

    public ComboTracker(IInputSink sink) => _sink = sink;

    public double LockHoldSeconds { get; init; } = 1.0;

    public double VolumeRepeatDelay { get; init; } = 0.35;

    public double VolumeRepeatInterval { get; init; } = 0.07;

    public ComboOutcome Process(PadState state, Btn pressed, Btn released, double time, double deltaTime)
    {
        if ((pressed & Btn.View) != 0)
        {
            _viewUsed = false;
        }

        if ((pressed & Btn.Menu) != 0)
        {
            _menuUsed = false;
        }

        bool mediaStarted = TrackMediaCombo(state, pressed, time);
        MaskSuppressed(ref state, ref pressed, ref released);

        bool toggleOverlay = false, toggleLock = false, viewTap = false, menuTap = false;
        bool both = state.Has(Btn.View) && state.Has(Btn.Menu);
        if (both && !_bothHeld)
        {
            _bothHeld = true;
            _lockFired = false;
            _bothSince = time;
            _viewUsed = _menuUsed = true;
        }

        if (_bothHeld)
        {
            if (both && !_lockFired && time - _bothSince >= LockHoldSeconds)
            {
                _lockFired = true;
                toggleLock = true;
            }

            if (!state.Has(Btn.View) && !state.Has(Btn.Menu))
            {
                _bothHeld = false;
                toggleOverlay = !_lockFired;
            }
        }
        else
        {
            viewTap = (released & Btn.View) != 0 && !_viewUsed;
            menuTap = (released & Btn.Menu) != 0 && !_menuUsed;
        }

        var frame = new InputFrame(state, pressed, released, viewTap, menuTap, time, deltaTime);
        return new ComboOutcome(frame, toggleOverlay, toggleLock, mediaStarted);
    }

    private bool TrackMediaCombo(PadState state, Btn pressed, double time)
    {
        bool started = false;
        if (state.Has(Btn.View) && !state.Has(Btn.Menu) && !_mediaCombo && (pressed & MediaButtons) != 0)
        {
            _mediaCombo = true;
            _volumeDirection = 0;
            started = true;
        }

        if (!_mediaCombo)
        {
            return false;
        }

        if (state.Has(Btn.View))
        {
            _viewUsed = true;
            SendMediaKeys(state, pressed, time);
        }
        else
        {
            _mediaCombo = false;
            _volumeDirection = 0;
        }

        // Keep the combo's buttons away from the normal handlers until each is let go.
        _suppressed |= state.Buttons & MediaButtons;
        return started;
    }

    private void SendMediaKeys(PadState state, Btn pressed, double time)
    {
        int direction = state.Has(Btn.Up) ? 1 : state.Has(Btn.Down) ? -1 : 0;
        ushort volumeKey = direction > 0 ? VirtualKeys.VolumeUp : VirtualKeys.VolumeDown;
        if (direction != _volumeDirection)
        {
            _volumeDirection = direction;
            if (direction != 0)
            {
                _sink.Tap(volumeKey);
                _nextVolumeStep = time + VolumeRepeatDelay;
            }
        }
        else if (direction != 0 && time >= _nextVolumeStep)
        {
            _sink.Tap(volumeKey);
            _nextVolumeStep = time + VolumeRepeatInterval;
        }

        if ((pressed & Btn.Left) != 0)
        {
            _sink.Tap(VirtualKeys.MediaPrevious);
        }

        if ((pressed & Btn.Right) != 0)
        {
            _sink.Tap(VirtualKeys.MediaNext);
        }

        if ((pressed & Btn.X) != 0)
        {
            _sink.Tap(VirtualKeys.VolumeMute);
        }

        if ((pressed & Btn.A) != 0)
        {
            _sink.Tap(VirtualKeys.MediaPlayPause);
        }
    }

    private void MaskSuppressed(ref PadState state, ref Btn pressed, ref Btn released)
    {
        if (_suppressed == Btn.None)
        {
            return;
        }

        _suppressed &= state.Buttons; // a suppressed button is freed once it's let go
        state.Buttons &= ~_suppressed;
        pressed &= ~_suppressed;
        released &= ~_suppressed;
    }
}
