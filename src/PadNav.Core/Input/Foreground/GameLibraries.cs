using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Input.Foreground;

/// <summary>Finds the folders that installed games live in (Steam libraries, Epic, EA, Ubisoft, Rockstar, GOG, Xbox).</summary>
public static partial class GameLibraries
{
    private static readonly string[] WellKnownFolders =
    [
        @"%ProgramFiles%\EA Games",
        @"%ProgramFiles(x86)%\Origin Games",
        @"%ProgramFiles%\Epic Games",
        @"%ProgramFiles(x86)%\Ubisoft\Ubisoft Game Launcher\games",
        @"%ProgramFiles%\Rockstar Games",
        @"%ProgramFiles(x86)%\GOG Galaxy\Games",
        @"C:\XboxGames",
        @"%ProgramFiles%\ModifiableWindowsApps",
    ];

    public static IReadOnlyList<string> Discover(IEnumerable<string> extraFolders)
    {
        var folders = new List<string>();
        folders.AddRange(SteamLibraries());
        folders.AddRange(EpicInstallLocations());
        folders.AddRange(WellKnownFolders);
        folders.AddRange(extraFolders);

        return folders
            .Select(Expand)
            .Where(p => p != null && Directory.Exists(p))
            .Select(p => p!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Parses the "path" entries of Steam's libraryfolders.vdf.</summary>
    public static IEnumerable<string> ParseSteamLibraryFolders(string vdf) =>
        SteamPathPattern().Matches(vdf).Select(m => m.Groups[1].Value.Replace(@"\\", @"\", StringComparison.Ordinal));

    private static IEnumerable<string> SteamLibraries()
    {
        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is not string steam)
        {
            yield break;
        }

        steam = steam.Replace('/', '\\');
        yield return Path.Combine(steam, "steamapps", "common");

        foreach (var vdf in new[] { Path.Combine(steam, "steamapps", "libraryfolders.vdf"), Path.Combine(steam, "config", "libraryfolders.vdf") })
        {
            string text;
            try
            {
                if (!File.Exists(vdf))
                {
                    continue;
                }

                text = File.ReadAllText(vdf);
            }
            catch (IOException ex)
            {
                Log.Error("Could not read Steam library list", ex);
                continue;
            }

            foreach (var library in ParseSteamLibraryFolders(text))
            {
                yield return Path.Combine(library, "steamapps", "common");
            }
        }
    }

    private static IEnumerable<string> EpicInstallLocations()
    {
        var manifests = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
        if (!Directory.Exists(manifests))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(manifests, "*.item"))
        {
            string? location = null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                if (doc.RootElement.TryGetProperty("InstallLocation", out var value))
                {
                    location = value.GetString();
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                Log.Error($"Skipping unreadable Epic manifest {file}", ex);
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                yield return location;
            }
        }
    }

    private static string? Expand(string path)
    {
        try
        {
            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"")]
    private static partial Regex SteamPathPattern();
}
