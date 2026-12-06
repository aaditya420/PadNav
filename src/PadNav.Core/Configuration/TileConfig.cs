namespace PadNav.Core.Configuration;

/// <summary>How a tile starts its target.</summary>
public enum TileType
{
    /// <summary>Open a URI or URL with its default handler (e.g. <c>steam://open/bigpicture</c>).</summary>
    Uri,

    /// <summary>Start a Store app by its AppUserModelID (<c>PackageFamilyName!AppId</c>).</summary>
    AppsFolder,

    /// <summary>Run an executable; environment variables in the path are expanded.</summary>
    Exe,

    /// <summary>Open a URL as a Chrome app window, optionally with its own profile and user agent.</summary>
    ChromeApp,

    /// <summary>A built-in PadNav action (see <see cref="InternalActions"/>).</summary>
    Internal,
}

/// <summary>Names accepted in <see cref="TileConfig.Target"/> for <see cref="TileType.Internal"/> tiles.</summary>
public static class InternalActions
{
    public const string Stats = "stats";
    public const string TaskView = "taskview";
    public const string Desktop = "desktop";
    public const string Keyboard = "keyboard";
}

/// <summary>One launcher tile on the Home tab.</summary>
public sealed class TileConfig
{
    public string Id { get; set; } = "";

    /// <summary>Row heading the tile is grouped under (e.g. "Watch", "Play", "System").</summary>
    public string Section { get; set; } = "Watch";

    public string Title { get; set; } = "";

    public string? Subtitle { get; set; }

    /// <summary>Tile colour as a hex string, e.g. <c>#E50914</c>.</summary>
    public string Color { get; set; } = "#2A3240";

    /// <summary>Segoe Fluent Icons code point in hex, e.g. <c>E768</c>.</summary>
    public string Glyph { get; set; } = "E768";

    public TileType Type { get; set; } = TileType.Uri;

    public string Target { get; set; } = "";

    public string? Args { get; set; }

    /// <summary>ChromeApp only: a separate Chrome profile folder name (required for a custom user agent).</summary>
    public string? ChromeProfile { get; set; }

    /// <summary>ChromeApp only: user agent override, e.g. a TV user agent for youtube.com/tv.</summary>
    public string? UserAgent { get; set; }

    /// <summary>ChromeApp only: start in full screen.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>
    /// ChromeApp only: while this tile's window is in front the controller acts like a TV remote
    /// (D-pad/stick = arrow keys, A = Enter, B = Back) instead of a mouse. Requires <see cref="ChromeProfile"/>.
    /// </summary>
    public bool RemoteControl { get; set; }
}
