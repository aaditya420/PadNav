using System;
using System.Collections.Generic;

namespace PadNav.Core.Platform;

public enum StartupAction
{
    /// <summary>Normal start (or open the menu in the instance that's already running).</summary>
    Run,
    OpenMenu,
    OpenStats,
    Exit,

    /// <summary>Started by "Restart as admin": wait for the old instance to exit first.</summary>
    Restarted,
    InstallAutostart,
    UninstallAutostart,
    RenderScreenshots,
    ShowHelp,
}

/// <summary>Parsed command line. Usage: PadNav.exe [--menu | --stats | --exit | --install-autostart | --uninstall-autostart | --render-screenshots &lt;dir&gt;]</summary>
public sealed record StartupCommand(StartupAction Action, string? Argument = null)
{
    private static readonly Dictionary<string, StartupAction> Switches = new(StringComparer.OrdinalIgnoreCase)
    {
        ["menu"] = StartupAction.OpenMenu,
        ["stats"] = StartupAction.OpenStats,
        ["exit"] = StartupAction.Exit,
        ["restarted"] = StartupAction.Restarted,
        ["install-autostart"] = StartupAction.InstallAutostart,
        ["uninstall-autostart"] = StartupAction.UninstallAutostart,
        ["render-screenshots"] = StartupAction.RenderScreenshots,
        ["help"] = StartupAction.ShowHelp,
        ["?"] = StartupAction.ShowHelp,
    };

    public const string Usage =
        "PadNav.exe [--menu | --stats | --exit | --install-autostart | --uninstall-autostart | --render-screenshots <folder>]";

    public static StartupCommand Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Count == 0)
        {
            return new StartupCommand(StartupAction.Run);
        }

        string key = args[0].TrimStart('-', '/');
        if (!Switches.TryGetValue(key, out var action))
        {
            return new StartupCommand(StartupAction.ShowHelp);
        }

        string? argument = args.Count > 1 ? args[1] : null;
        return action == StartupAction.RenderScreenshots && argument == null
            ? new StartupCommand(StartupAction.ShowHelp)
            : new StartupCommand(action, argument);
    }
}
