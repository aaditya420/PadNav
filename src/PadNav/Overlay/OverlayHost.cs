using System;
using System.Windows.Interop;
using System.Windows.Threading;
using PadNav.Core;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Input;
using PadNav.Core.Input.Routing;
using PadNav.Core.Launching;
using PadNav.Core.Native;
using PadNav.Core.Platform;
using PadNav.Core.Telemetry;
using PadNav.Views;

namespace PadNav.Overlay;

/// <summary>
/// Owns the overlay windows (menu, stats, toast). Its <see cref="IOverlay"/> members are called from the
/// controller thread and marshal to the UI thread; everything else must be called on the UI thread.
/// </summary>
internal sealed class OverlayHost : IOverlay, IMenuHost, IStatsHost
{
    private readonly AppConfig _config;
    private readonly StatsService _stats;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private InputRouter? _router;
    private ControllerService? _controller;
    private MenuWindow? _menu;
    private StatsWindow? _statsWindow;
    private ToastWindow? _toast;
    private volatile bool _isOpen;

    public OverlayHost(AppConfig config, StatsService stats)
    {
        _config = config;
        _stats = stats;
    }

    public IntPtr PreviousWindow { get; private set; }

    public string PreviousWindowTitle { get; private set; } = "";

    public string ModeText => _router?.ModeDescription ?? "";

    public bool IsGameMode => _router?.IsGameMode == true;

    public string ControllerStatus => _controller?.BatteryText() ?? "No controller";

    // ---- IOverlay (controller thread) ----
    bool IOverlay.IsOpen => _isOpen;

    void IOverlay.ToggleMenu() => OnUi(ToggleMenu);

    void IOverlay.Navigate(NavKey key) => OnUi(() => Navigate(key));

    void IOverlay.Scroll(double delta) => OnUi(() => Scroll(delta));

    void IOverlay.ToggleKeyboard() => OnUi(TouchKeyboard.Toggle);

    public void Notify(string message, string glyph) => OnUi(() => ShowToast(message, glyph));

    // ---- UI thread ----
    public void Attach(InputRouter router, ControllerService controller)
    {
        _router = router;
        _controller = controller;
    }

    public void ToggleMenu()
    {
        if (MenuVisible || StatsVisible)
        {
            CloseAll(restoreFocus: true);
        }
        else
        {
            OpenMenu();
        }
    }

    public void OpenMenu()
    {
        RememberForeground();
        _menu ??= new MenuWindow(this, _config);
        _menu.ShowMenu();
        WindowInfo.ForceForeground(new WindowInteropHelper(_menu).Handle);
        _controller?.Pulse(1, 0.25f, 40);
        UpdateOpenState();
    }

    public void OpenStats()
    {
        RememberForeground();
        _statsWindow ??= new StatsWindow(this, _stats);
        _statsWindow.ShowStats();
        WindowInfo.ForceForeground(new WindowInteropHelper(_statsWindow).Handle);
        UpdateOpenState();
    }

    public void CloseStats()
    {
        _statsWindow?.CloseStats();
        UpdateOpenState();
        WindowInfo.ForceForeground(MenuVisible ? new WindowInteropHelper(_menu!).Handle : PreviousWindow);
    }

    public void CloseAll(bool restoreFocus)
    {
        _statsWindow?.CloseStats();
        _menu?.HideMenu();
        UpdateOpenState();
        if (restoreFocus)
        {
            WindowInfo.ForceForeground(PreviousWindow);
        }
    }

    public void Launch(TileConfig tile)
    {
        if (tile.Type == TileType.Internal)
        {
            RunInternal(tile.Target);
            return;
        }

        CloseAll(restoreFocus: false);
        try
        {
            AppLauncher.Launch(tile);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or System.IO.FileNotFoundException)
        {
            Log.Error($"Could not launch {tile.Id}", ex);
            ShowToast($"Couldn't open {tile.Title}", Glyphs.Warning);
        }
    }

    private bool MenuVisible => _menu?.IsVisible == true;

    private bool StatsVisible => _statsWindow?.IsVisible == true;

    private void RunInternal(string action)
    {
        var sink = new Win32InputSink();
        switch (action.ToLowerInvariant())
        {
            case InternalActions.Stats:
                OpenStats();
                break;
            case InternalActions.TaskView:
                CloseAll(restoreFocus: false);
                sink.Chord(VirtualKeys.LWin, VirtualKeys.Tab);
                break;
            case InternalActions.Desktop:
                CloseAll(restoreFocus: false);
                sink.Chord(VirtualKeys.LWin, VirtualKeys.D);
                break;
            case InternalActions.Keyboard:
                CloseAll(restoreFocus: true);
                TouchKeyboard.Toggle();
                break;
            default:
                Log.Error($"Unknown internal action '{action}'");
                break;
        }
    }

    private void Navigate(NavKey key)
    {
        if (StatsVisible)
        {
            _statsWindow!.HandleNav(key);
        }
        else if (MenuVisible)
        {
            _menu!.HandleNav(key);
        }
    }

    private void Scroll(double delta)
    {
        if (StatsVisible)
        {
            _statsWindow!.HandleScroll(delta);
        }
        else if (MenuVisible)
        {
            _menu!.HandleScroll(delta);
        }
    }

    private void RememberForeground()
    {
        if (MenuVisible || StatsVisible)
        {
            return;
        }

        IntPtr window = WindowInfo.Foreground;
        PreviousWindow = window;
        bool ours = WindowInfo.ProcessId(window) == Environment.ProcessId;
        PreviousWindowTitle = ours || WindowInfo.IsShellWindow(window) ? "" : WindowInfo.Title(window);
    }

    private void UpdateOpenState() => _isOpen = MenuVisible || StatsVisible;

    private void ShowToast(string message, string glyph)
    {
        _toast ??= new ToastWindow();
        _toast.ShowToast(message, glyph);
    }

    private void OnUi(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.BeginInvoke(action);
        }
    }
}
