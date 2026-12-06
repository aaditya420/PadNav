using System.Collections.Generic;

namespace PadNav.Core.Configuration;

/// <summary>Out-of-the-box tiles and process lists. Users can change all of it in config.json.</summary>
public static class Defaults
{
    /// <summary>A smart-TV user agent: makes youtube.com/tv serve its remote-friendly TV interface.</summary>
    public const string TvUserAgent =
        "Mozilla/5.0 (SMART-TV; LINUX; Tizen 6.5) AppleWebKit/537.36 (KHTML, like Gecko) 85.0.4183.93/6.5 TV Safari/537.36";

    public static IReadOnlyList<string> NonGameProcesses { get; } =
    [
        "explorer", "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "vlc", "mpc-hc", "mpc-hc64",
        "mpc-be64", "potplayermini64", "mpv", "wmplayer", "video.ui", "microsoft.media.player", "applicationframehost",
        "wwahost", "netflix", "primevideo", "spotify", "lockapp", "textinputhost", "searchhost", "searchapp",
        "startmenuexperiencehost", "shellexperiencehost", "padnav", "obs64", "discord", "code", "devenv",
        "windowsterminal", "powershell", "pwsh", "cmd", "notepad", "taskmgr", "systemsettings", "photos",
        "microsoft.photos",
    ];

    public static IReadOnlyList<string> GameFolderExcludedProcesses { get; } =
    [
        "launcher", "launcherpatcher", "socialclubhelper", "rockstarservice", "rockstarerrorhandler",
        "epicgameslauncher", "eadesktop", "eabackgroundservice", "upc", "ubisoftconnect", "uplay", "steam",
        "steamwebhelper", "unitycrashhandler64", "unitycrashhandler32", "crashreportclient", "crashpad_handler",
    ];

    public static List<TileConfig> Tiles() =>
    [
        new()
        {
            Id = "youtube", Section = "Watch", Title = "YouTube", Subtitle = "TV mode", Color = "#E00B2A", Glyph = "E768",
            Type = TileType.ChromeApp, Target = "https://www.youtube.com/tv", ChromeProfile = "TV",
            UserAgent = TvUserAgent, Fullscreen = true, RemoteControl = true,
        },
        new()
        {
            Id = "netflix", Section = "Watch", Title = "Netflix", Color = "#C40812", Glyph = "E714",
            Type = TileType.AppsFolder, Target = "4DF9E0F8.Netflix_mcm4njqhnhss8!Netflix.App",
        },
        new()
        {
            Id = "prime", Section = "Watch", Title = "Prime Video", Color = "#1679D6", Glyph = "E714",
            Type = TileType.AppsFolder, Target = "AmazonVideo.PrimeVideo_pwbj9vvecjh7j!PWA",
        },
        new()
        {
            Id = "hotstar", Section = "Watch", Title = "JioHotstar", Color = "#232C7A", Glyph = "E7F4",
            Type = TileType.ChromeApp, Target = "https://www.hotstar.com/in",
        },
        new()
        {
            Id = "steam", Section = "Play", Title = "Steam", Subtitle = "Big Picture", Color = "#1E3A5A", Glyph = "E7FC",
            Type = TileType.Uri, Target = "steam://open/bigpicture",
        },
        new()
        {
            Id = "epic", Section = "Play", Title = "Epic Games", Color = "#2B2D31", Glyph = "E7FC",
            Type = TileType.Exe, Target = @"%ProgramFiles(x86)%\Epic Games\Launcher\Portal\Binaries\Win32\EpicGamesLauncher.exe",
        },
        new()
        {
            Id = "xbox", Section = "Play", Title = "Xbox", Color = "#107C10", Glyph = "E7FC",
            Type = TileType.AppsFolder, Target = "Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App",
        },
        new() { Id = "stats", Section = "System", Title = "System Stats", Color = "#0E7490", Glyph = "E9D9", Type = TileType.Internal, Target = InternalActions.Stats },
        new() { Id = "taskview", Section = "System", Title = "Open Windows", Color = "#334155", Glyph = "E7C4", Type = TileType.Internal, Target = InternalActions.TaskView },
        new() { Id = "desktop", Section = "System", Title = "Desktop", Color = "#334155", Glyph = "E80F", Type = TileType.Internal, Target = InternalActions.Desktop },
        new() { Id = "files", Section = "System", Title = "Files", Color = "#334155", Glyph = "E8B7", Type = TileType.Exe, Target = "explorer.exe" },
        new() { Id = "settings", Section = "System", Title = "Settings", Color = "#334155", Glyph = "E713", Type = TileType.Uri, Target = "ms-settings:" },
        new() { Id = "keyboard", Section = "System", Title = "Keyboard", Color = "#334155", Glyph = "E765", Type = TileType.Internal, Target = InternalActions.Keyboard },
    ];
}
