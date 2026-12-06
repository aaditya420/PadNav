using System;
using System.Windows;
using PadNav.Core.Diagnostics;
using PadNav.Core.Platform;
using PadNav.Tools;

namespace PadNav;

/// <summary>Entry point: handles command-line actions, enforces a single instance and starts the runtime.</summary>
public partial class App : Application
{
    private static readonly TimeSpan RelaunchWait = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan ExitWait = TimeSpan.FromSeconds(5);

    private SingleInstance? _instance;
    private PadNavRuntime? _runtime;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Unhandled UI exception", args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Error("Fatal exception", args.ExceptionObject as Exception);

        var command = StartupCommand.Parse(e.Args);
        if (RunOneShotCommand(command))
        {
            return;
        }

        _instance = SingleInstance.Acquire(command.Action == StartupAction.Restarted ? RelaunchWait : TimeSpan.Zero);
        if (!_instance.IsFirstInstance)
        {
            ForwardToRunningInstance(command.Action);
            Shutdown();
            return;
        }

        if (command.Action == StartupAction.Exit)
        {
            Shutdown();
            return;
        }

        _runtime = new PadNavRuntime(this, RestartElevated);
        _runtime.Start(command.Action);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _runtime?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Commands that do one thing and exit without starting the UI.</summary>
    private bool RunOneShotCommand(StartupCommand command)
    {
        switch (command.Action)
        {
            case StartupAction.ShowHelp:
                MessageBox.Show(StartupCommand.Usage, "PadNav", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown(1);
                return true;
            case StartupAction.InstallAutostart:
                Shutdown(Autostart.Install(Environment.ProcessPath!));
                return true;
            case StartupAction.UninstallAutostart:
                Shutdown(Autostart.Uninstall());
                return true;
            case StartupAction.RenderScreenshots:
                Shutdown(ScreenshotRenderer.Render(command.Argument!));
                return true;
            default:
                return false;
        }
    }

    private static void ForwardToRunningInstance(StartupAction action)
    {
        switch (action)
        {
            case StartupAction.Exit:
                if (CommandChannel.Send(RemoteCommand.Exit))
                {
                    SingleInstance.WaitForExit(ExitWait);
                }

                break;
            case StartupAction.OpenStats:
                CommandChannel.Send(RemoteCommand.OpenStats);
                break;
            default:
                CommandChannel.Send(RemoteCommand.OpenMenu);
                break;
        }
    }

    /// <summary>"Restart as admin" from the tray: free the single-instance lock, then relaunch elevated.</summary>
    private void RestartElevated()
    {
        _runtime?.Dispose();
        _runtime = null;
        _instance?.Release();

        bool relaunched = Autostart.IsInstalled()
            ? Autostart.RunNow()
            : ProcessLauncher.TryStartElevated(Environment.ProcessPath!, "--restarted");
        if (!relaunched)
        {
            Log.Info("Elevation was cancelled; restarting normally");
            ProcessLauncher.TryStart(Environment.ProcessPath!, "--restarted");
        }

        Shutdown();
    }
}
