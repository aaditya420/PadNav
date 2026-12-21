using System;
using System.Reflection;
using System.Windows;
using PadNav.Core;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Input;
using PadNav.Core.Input.Foreground;
using PadNav.Core.Input.Routing;
using PadNav.Core.Platform;
using PadNav.Core.Telemetry;
using PadNav.Overlay;
using PadNav.Tray;

namespace PadNav;

/// <summary>Composition root: creates and wires every long-lived service, and tears them down in reverse.</summary>
internal sealed class PadNavRuntime : IDisposable
{
    private readonly Application _app;
    private readonly Action _restartElevated;
    private StatsService? _stats;
    private StatsApiServer? _statsApi;
    private ForegroundMonitor? _foreground;
    private ControllerService? _controller;
    private OverlayHost? _overlay;
    private TrayIcon? _tray;
    private CommandChannel? _commands;

    public PadNavRuntime(Application app, Action restartElevated)
    {
        _app = app;
        _restartElevated = restartElevated;
    }

    public void Start(StartupAction action)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        Log.Info($"PadNav {version} starting (admin={Autostart.IsElevated}, exe={Environment.ProcessPath})");

        var config = ConfigStore.Load(AppPaths.ConfigFile);
        _stats = new StatsService(config);
        if (config.RemoteStatsEnabled)
        {
            _statsApi = new StatsApiServer(_stats, config);
            _statsApi.Start();
        }

        _foreground = new ForegroundMonitor(config);
        _overlay = new OverlayHost(config, _stats);

        var router = new InputRouter(config, _foreground, _overlay, new Win32InputSink(),
            debugLog: new InputDebugLog(AppPaths.DebugInputFlag));
        _controller = new ControllerService(router.Tick) { RumbleEnabled = config.Rumble };
        router.AttachHaptics(_controller);
        _overlay.Attach(router, _controller);

        _controller.ConnectionChanged += connected => _overlay.Notify(
            connected ? "Controller connected — press the Xbox button for the menu" : "Controller disconnected", Glyphs.Controller);

        _foreground.Start();
        _controller.Start();

        _tray = new TrayIcon(_overlay, Exit, _restartElevated);
        _commands = new CommandChannel();
        _commands.CommandReceived += command => _app.Dispatcher.BeginInvoke(() => Handle(command));

        switch (action)
        {
            case StartupAction.OpenMenu:
                _overlay.OpenMenu();
                break;
            case StartupAction.OpenStats:
                _overlay.OpenStats();
                break;
            default:
                _overlay.Notify("PadNav is running — press the Xbox button for the menu", Glyphs.Controller);
                break;
        }
    }

    public void Dispose()
    {
        _commands?.Dispose();
        _controller?.Dispose();
        _foreground?.Dispose();
        _statsApi?.Dispose();
        _stats?.Dispose();
        _tray?.Dispose();
        _commands = null;
        _controller = null;
        _foreground = null;
        _statsApi = null;
        _stats = null;
        _tray = null;
        Log.Info("PadNav stopped");
    }

    private void Handle(RemoteCommand command)
    {
        switch (command)
        {
            case RemoteCommand.OpenMenu:
                _overlay?.OpenMenu();
                break;
            case RemoteCommand.OpenStats:
                _overlay?.OpenStats();
                break;
            case RemoteCommand.Exit:
                Exit();
                break;
        }
    }

    private void Exit()
    {
        Dispose();
        _app.Shutdown();
    }
}
