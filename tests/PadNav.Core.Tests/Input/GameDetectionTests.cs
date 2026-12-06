using System.Linq;
using PadNav.Core.Configuration;
using PadNav.Core.Input.Foreground;
using Xunit;

namespace PadNav.Core.Tests.Input;

public sealed class GameDetectorTests
{
    private static GameDetector Detector(AppConfig? config = null) =>
        new(config ?? new AppConfig(), [@"D:\SteamLibrary\steamapps\common", @"C:\Program Files\Epic Games\"]);

    [Fact]
    public void Executables_in_a_game_library_are_games()
    {
        Assert.True(Detector().IsGame(@"D:\SteamLibrary\steamapps\common\Hades\Hades.exe", "hades", fullscreen: false));
    }

    [Fact]
    public void Launchers_inside_game_folders_are_not_games()
    {
        Assert.False(Detector().IsGame(@"C:\Program Files\Epic Games\Launcher\launcher.exe", "launcher", fullscreen: false));
    }

    [Fact]
    public void Browsers_and_video_players_are_never_games_even_full_screen()
    {
        Assert.False(Detector().IsGame(@"C:\Chrome\chrome.exe", "chrome", fullscreen: true));
        Assert.False(Detector().IsGame(@"C:\VLC\vlc.exe", "vlc", fullscreen: true));
    }

    [Fact]
    public void Unknown_full_screen_apps_are_treated_as_games()
    {
        Assert.True(Detector().IsGame(@"C:\Emulators\retroarch.exe", "retroarch", fullscreen: true));
        Assert.False(Detector().IsGame(@"C:\Emulators\retroarch.exe", "retroarch", fullscreen: false));
    }

    [Fact]
    public void User_lists_override_detection()
    {
        var config = new AppConfig { GameProcesses = ["retroarch"] };
        config.NonGameProcesses.Add("hades");

        Assert.True(Detector(config).IsGame(@"C:\Emulators\retroarch.exe", "retroarch", fullscreen: false));
        Assert.False(Detector(config).IsGame(@"D:\SteamLibrary\steamapps\common\Hades\Hades.exe", "hades", fullscreen: true));
    }

    [Fact]
    public void A_similarly_named_folder_is_not_a_match()
    {
        Assert.False(Detector().IsGame(@"D:\SteamLibrary\steamapps\commonstuff\tool.exe", "tool", fullscreen: false));
    }

    [Fact]
    public void Steam_library_folders_are_parsed_from_libraryfolders_vdf()
    {
        const string vdf = """
            "libraryfolders"
            {
                "0" { "path"		"C:\\Program Files (x86)\\Steam" }
                "1" { "path"		"E:\\SteamLibrary" }
            }
            """;

        var folders = GameLibraries.ParseSteamLibraryFolders(vdf).ToList();

        Assert.Equal([@"C:\Program Files (x86)\Steam", @"E:\SteamLibrary"], folders);
    }
}
