using System.Collections.Generic;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Input.Routing.Modes;

namespace PadNav.Core.Input.Routing;

/// <summary>
/// Turns controller ticks into actions. Picks the active <see cref="ControlMode"/> from the overlay state,
/// the foreground window and the user's lock, handles the global combos, and delegates to a mode handler.
/// Runs on the controller polling thread.
/// </summary>
public sealed class InputRouter
{
    private readonly AppConfig _config;
    private readonly IForegroundSource _foreground;
    private readonly IOverlay _overlay;
    private readonly ComboTracker _combos;
    private readonly InputDebugLog _debugLog;
    private readonly Dictionary<ControlMode, IControlModeHandler> _handlers;

    private IHaptics? _haptics;
    private PadState _previous;
    private double _time;
    private ControlMode _mode = ControlMode.Desktop;
    private volatile ControlMode _appMode = ControlMode.Desktop;
    private volatile ModeLock _lock = ModeLock.None;

    public InputRouter(AppConfig config, IForegroundSource foreground, IOverlay overlay, IInputSink sink, InputDebugLog? debugLog = null)
    {
        _config = config;
        _foreground = foreground;
        _overlay = overlay;
        _combos = new ComboTracker(sink);
        _debugLog = debugLog ?? InputDebugLog.Disabled;

        var mouse = new MouseEmulator(config, sink);
        var buttons = new PointerButtons(sink);
        var switcher = new WindowSwitcher(sink);
        _handlers = new Dictionary<ControlMode, IControlModeHandler>
        {
            [ControlMode.Desktop] = new DesktopModeHandler(sink, overlay, foreground, mouse, buttons, switcher),
            [ControlMode.Remote] = new RemoteModeHandler(sink, overlay, mouse, buttons, switcher),
            [ControlMode.Overlay] = new OverlayModeHandler(overlay),
        };

        // A manual lock only applies to the app it was set in.
        _foreground.ProcessChanged += () => _lock = ModeLock.None;
    }

    private enum ModeLock
    {
        None,
        Game,
        Desktop,
    }

    /// <summary>The mode the controller is in for the current app (ignores the overlay).</summary>
    public ControlMode AppMode => _appMode;

    public bool IsGameMode => _appMode == ControlMode.Game;

    public string ModeDescription => _appMode switch
    {
        ControlMode.Game => _lock == ModeLock.Game ? "Game mode (locked)" : "Game mode",
        ControlMode.Remote => "TV mode",
        _ => _lock == ModeLock.Desktop ? "Mouse mode (locked)" : "Mouse mode",
    };

    /// <summary>Rumble feedback for mode changes (the controller is created after the router).</summary>
    public void AttachHaptics(IHaptics haptics) => _haptics = haptics;

    public void Tick(PadState state, double deltaTime)
    {
        _time += deltaTime;
        _debugLog.Record(state, _time, _foreground.Current.ProcessName, _overlay.IsOpen);

        if (!state.Connected)
        {
            if (_previous.Connected)
            {
                ResetActiveHandler();
            }

            _previous = state;
            return;
        }

        Btn pressed = state.Buttons & ~_previous.Buttons;
        Btn released = _previous.Buttons & ~state.Buttons;
        _previous = state;

        // Xbox button: open/close the overlay from anywhere. (Over Bluetooth it only arrives as a short
        // pulse, so it is only ever used as a tap.)
        if ((pressed & Btn.Guide) != 0)
        {
            ResetActiveHandler();
            _overlay.ToggleMenu();
        }

        var outcome = _combos.Process(state, pressed, released, _time, deltaTime);
        if (outcome.MediaComboStarted)
        {
            ResetActiveHandler();
        }

        if (outcome.ToggleModeLock)
        {
            ToggleLock();
        }

        if (outcome.ToggleOverlay)
        {
            ResetActiveHandler();
            _overlay.ToggleMenu();
        }

        var mode = ResolveMode(includeOverlay: true);
        if (mode != _mode)
        {
            ResetActiveHandler();
            _mode = mode;
        }

        if (mode != ControlMode.Overlay)
        {
            _appMode = mode;
        }

        if (_handlers.TryGetValue(mode, out var handler))
        {
            handler.Handle(outcome.Frame);
        }
    }

    private ControlMode ResolveMode(bool includeOverlay)
    {
        if (includeOverlay && _overlay.IsOpen)
        {
            return ControlMode.Overlay;
        }

        if (_lock == ModeLock.Game)
        {
            return ControlMode.Game;
        }

        var fg = _foreground.Current;
        if (_lock != ModeLock.Desktop && _config.AutoGameMode && fg.IsGame)
        {
            return ControlMode.Game;
        }

        return fg.IsRemoteApp ? ControlMode.Remote : ControlMode.Desktop;
    }

    private void ToggleLock()
    {
        bool toGame = ResolveMode(includeOverlay: false) != ControlMode.Game;
        _lock = toGame ? ModeLock.Game : ModeLock.Desktop;
        Log.Info(toGame ? "Locked game mode" : "Locked mouse mode");

        if (toGame)
        {
            _haptics?.Pulse(1, 0.7f, 280);
            _overlay.Notify("Game mode — the controller goes to the game", Glyphs.Controller);
        }
        else
        {
            _haptics?.Pulse(2, 0.5f, 90);
            _overlay.Notify("Mouse mode — the controller drives the PC", Glyphs.Mouse);
        }
    }

    private void ResetActiveHandler()
    {
        if (_handlers.TryGetValue(_mode, out var handler))
        {
            handler.Reset();
        }
    }
}
