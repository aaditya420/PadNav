using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Launching;

/// <summary>Starts whatever a <see cref="TileConfig"/> points at.</summary>
public static class AppLauncher
{
    public static void Launch(TileConfig tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        WindowInfo.AllowAnyForeground(); // let the launched app come to the front

        switch (tile.Type)
        {
            case TileType.AppsFolder:
                Start("explorer.exe", "shell:AppsFolder\\" + tile.Target);
                break;
            case TileType.Exe:
                Start(Environment.ExpandEnvironmentVariables(tile.Target), tile.Args);
                break;
            case TileType.ChromeApp:
                LaunchChromeApp(tile);
                break;
            case TileType.Uri:
                Process.Start(new ProcessStartInfo(tile.Target) { UseShellExecute = true });
                break;
            case TileType.Internal:
                throw new InvalidOperationException("Internal tiles are handled by the UI, not the launcher.");
        }

        Log.Info($"Launched {tile.Id} ({tile.Type}: {tile.Target})");
    }

    /// <summary>Command-line arguments for a Chrome app window (exposed for tests).</summary>
    public static string ChromeArguments(TileConfig tile, string profilesDirectory)
    {
        ArgumentNullException.ThrowIfNull(tile);
        var args = new List<string>();
        if (!string.IsNullOrWhiteSpace(tile.ChromeProfile))
        {
            args.Add($"--user-data-dir=\"{Path.Combine(profilesDirectory, tile.ChromeProfile)}\"");
            args.Add("--no-first-run");
            args.Add("--no-default-browser-check");
        }

        if (!string.IsNullOrWhiteSpace(tile.UserAgent))
        {
            args.Add($"--user-agent=\"{tile.UserAgent}\"");
        }

        if (tile.Fullscreen)
        {
            args.Add("--start-fullscreen");
        }

        if (!string.IsNullOrWhiteSpace(tile.Args))
        {
            args.Add(tile.Args);
        }

        args.Add($"--app={tile.Target}");
        return string.Join(' ', args);
    }

    public static string? FindChrome()
    {
        if (Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe", "", null) is string registered &&
            File.Exists(registered))
        {
            return registered;
        }

        foreach (var root in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData })
        {
            var candidate = Path.Combine(Environment.GetFolderPath(root), @"Google\Chrome\Application\chrome.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static void LaunchChromeApp(TileConfig tile)
    {
        var chrome = FindChrome();
        if (chrome == null)
        {
            // No Chrome: fall back to the default browser (no app window / user agent).
            Process.Start(new ProcessStartInfo(tile.Target) { UseShellExecute = true });
            return;
        }

        if (!string.IsNullOrWhiteSpace(tile.ChromeProfile))
        {
            Directory.CreateDirectory(Path.Combine(AppPaths.ChromeProfilesDirectory, tile.ChromeProfile));
        }

        Start(chrome, ChromeArguments(tile, AppPaths.ChromeProfilesDirectory));
    }

    private static void Start(string file, string? arguments) =>
        Process.Start(new ProcessStartInfo(file, arguments ?? "") { UseShellExecute = true });
}
