using System;
using System.Collections.Generic;
using System.Linq;
using PadNav.Core.Configuration;

namespace PadNav.Core.Input.Foreground;

/// <summary>
/// Decides whether the process in front is a game, in which case the controller is left alone.
/// Pure logic: the inputs are the process path/name and whether its window is full screen.
/// </summary>
public sealed class GameDetector
{
    private readonly HashSet<string> _alwaysGames;
    private readonly HashSet<string> _neverGames;
    private readonly HashSet<string> _excludedInGameFolders;
    private readonly IReadOnlyList<string> _gameRoots;

    public GameDetector(AppConfig config, IEnumerable<string> gameRoots)
    {
        _alwaysGames = new HashSet<string>(config.GameProcesses, StringComparer.OrdinalIgnoreCase);
        _neverGames = new HashSet<string>(config.NonGameProcesses, StringComparer.OrdinalIgnoreCase) { "padnav" };
        _excludedInGameFolders = new HashSet<string>(config.GameFolderExcludedProcesses, StringComparer.OrdinalIgnoreCase);
        _gameRoots = gameRoots.Select(NormalizeRoot).Where(r => r.Length > 1).ToList();
    }

    public IReadOnlyList<string> GameRoots => _gameRoots;

    /// <param name="processPath">Full path of the executable (may be empty if unreadable).</param>
    /// <param name="processName">Executable name without extension, any case.</param>
    /// <param name="fullscreen">Whether the window covers its whole monitor.</param>
    public bool IsGame(string processPath, string processName, bool fullscreen)
    {
        if (string.IsNullOrEmpty(processName))
        {
            return false;
        }

        if (_alwaysGames.Contains(processName))
        {
            return true;
        }

        if (_neverGames.Contains(processName))
        {
            return false;
        }

        if (!_excludedInGameFolders.Contains(processName) && IsInGameFolder(processPath))
        {
            return true;
        }

        // Anything else that takes over the whole screen (emulators, Big Picture, …) gets the controller too.
        return fullscreen;
    }

    private bool IsInGameFolder(string path) =>
        path.Length > 0 && _gameRoots.Any(root => path.StartsWith(root, StringComparison.OrdinalIgnoreCase));

    private static string NormalizeRoot(string root) => root.TrimEnd('\\', '/') + "\\";
}
