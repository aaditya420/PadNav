using System;
using PadNav.Core.Configuration;

namespace PadNav.Overlay;

/// <summary>What the menu window needs from its host (lets the menu be rendered for screenshots without the runtime).</summary>
public interface IMenuHost
{
    string ModeText { get; }

    bool IsGameMode { get; }

    string ControllerStatus { get; }

    /// <summary>The window that was in front before the overlay opened.</summary>
    IntPtr PreviousWindow { get; }

    string PreviousWindowTitle { get; }

    void Launch(TileConfig tile);

    void OpenStats();

    void CloseAll(bool restoreFocus);

    void Notify(string message, string glyph);
}

/// <summary>What the stats window needs from its host.</summary>
public interface IStatsHost
{
    void CloseStats();
}
