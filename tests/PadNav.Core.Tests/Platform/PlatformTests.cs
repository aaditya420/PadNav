using System.Linq;
using System.Xml.Linq;
using PadNav.Core.Configuration;
using PadNav.Core.Launching;
using PadNav.Core.Platform;
using Xunit;

namespace PadNav.Core.Tests.Platform;

public sealed class StartupCommandTests
{
    [Theory]
    [InlineData(new string[0], StartupAction.Run)]
    [InlineData(new[] { "--menu" }, StartupAction.OpenMenu)]
    [InlineData(new[] { "/stats" }, StartupAction.OpenStats)]
    [InlineData(new[] { "--EXIT" }, StartupAction.Exit)]
    [InlineData(new[] { "--install-autostart" }, StartupAction.InstallAutostart)]
    [InlineData(new[] { "--uninstall-autostart" }, StartupAction.UninstallAutostart)]
    [InlineData(new[] { "--bogus" }, StartupAction.ShowHelp)]
    public void Switches_are_recognised(string[] args, StartupAction expected)
    {
        Assert.Equal(expected, StartupCommand.Parse(args).Action);
    }

    [Fact]
    public void Rendering_screenshots_needs_a_folder()
    {
        Assert.Equal(StartupAction.ShowHelp, StartupCommand.Parse(["--render-screenshots"]).Action);
        Assert.Equal(new StartupCommand(StartupAction.RenderScreenshots, "docs"), StartupCommand.Parse(["--render-screenshots", "docs"]));
    }
}

public sealed class AutostartTests
{
    [Fact]
    public void Task_definition_runs_the_exe_at_logon_with_highest_privileges()
    {
        var xml = XDocument.Parse(Autostart.TaskXml(@"C:\Program Files\PadNav\PadNav.exe", @"PC\alex"));
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

        // Launched through ShellExecute so uiAccess builds start (CreateProcess would fail with 740).
        Assert.EndsWith("rundll32.exe\"", xml.Descendants(ns + "Command").Single().Value);
        Assert.Equal("shell32.dll,ShellExec_RunDLL \"C:\\Program Files\\PadNav\\PadNav.exe\"", xml.Descendants(ns + "Arguments").Single().Value);
        Assert.Equal(@"PC\alex", xml.Descendants(ns + "LogonTrigger").Single().Element(ns + "UserId")!.Value);
        Assert.Equal("HighestAvailable", xml.Descendants(ns + "RunLevel").Single().Value);
        Assert.Equal("PT0S", xml.Descendants(ns + "ExecutionTimeLimit").Single().Value);
    }

    [Fact]
    public void Special_characters_are_escaped()
    {
        var xml = XDocument.Parse(Autostart.TaskXml(@"C:\Tools & Apps\PadNav.exe", "PC\\a<b"));
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

        Assert.Equal("shell32.dll,ShellExec_RunDLL \"C:\\Tools & Apps\\PadNav.exe\"", xml.Descendants(ns + "Arguments").Single().Value);
        Assert.Equal("PC\\a<b", xml.Descendants(ns + "UserId").First().Value);
    }
}

public sealed class AppLauncherTests
{
    [Fact]
    public void Chrome_app_tiles_get_their_own_profile_user_agent_and_full_screen()
    {
        var tile = new TileConfig
        {
            Type = TileType.ChromeApp,
            Target = "https://www.youtube.com/tv",
            ChromeProfile = "TV",
            UserAgent = "TestAgent/1.0",
            Fullscreen = true,
        };

        string args = AppLauncher.ChromeArguments(tile, @"C:\Data\ChromeProfiles");

        Assert.Contains(@"--user-data-dir=""C:\Data\ChromeProfiles\TV""", args, System.StringComparison.Ordinal);
        Assert.Contains(@"--user-agent=""TestAgent/1.0""", args, System.StringComparison.Ordinal);
        Assert.Contains("--start-fullscreen", args, System.StringComparison.Ordinal);
        Assert.EndsWith("--app=https://www.youtube.com/tv", args, System.StringComparison.Ordinal);
    }

    [Fact]
    public void Plain_chrome_app_tiles_use_the_normal_profile()
    {
        string args = AppLauncher.ChromeArguments(new TileConfig { Type = TileType.ChromeApp, Target = "https://example.com" }, @"C:\x");

        Assert.Equal("--app=https://example.com", args);
    }
}
