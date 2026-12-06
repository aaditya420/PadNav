using System;
using System.IO;
using PadNav.Core.Configuration;
using Xunit;

namespace PadNav.Core.Tests.Configuration;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "padnav-tests-" + Guid.NewGuid().ToString("N"));

    private string ConfigPath => Path.Combine(_dir, "config.json");

    [Fact]
    public void A_missing_file_is_created_with_defaults()
    {
        var config = ConfigStore.Load(ConfigPath);

        Assert.True(File.Exists(ConfigPath));
        Assert.Equal(Defaults.Tiles().Count, config.Tiles.Count);
    }

    [Fact]
    public void Settings_round_trip_with_readable_enum_names()
    {
        var config = new AppConfig { CursorSpeed = 1234, HideIdentifiers = true };
        config.Tiles.Clear();
        config.Tiles.Add(new TileConfig { Id = "x", Type = TileType.ChromeApp, Target = "https://example.com" });

        ConfigStore.Save(config, ConfigPath);
        string json = File.ReadAllText(ConfigPath);
        var loaded = ConfigStore.Load(ConfigPath);

        Assert.Contains("\"chromeApp\"", json, StringComparison.Ordinal);
        Assert.Equal(1234, loaded.CursorSpeed);
        Assert.True(loaded.HideIdentifiers);
        Assert.Equal(TileType.ChromeApp, Assert.Single(loaded.Tiles).Type);
    }

    [Fact]
    public void A_broken_file_falls_back_to_defaults_and_is_left_alone()
    {
        Directory.CreateDirectory(_dir);
        const string broken = "{ \"cursorSpeed\": 99, oops }";
        File.WriteAllText(ConfigPath, broken);

        var config = ConfigStore.Load(ConfigPath);

        Assert.Equal(new AppConfig().CursorSpeed, config.CursorSpeed);
        Assert.Equal(broken, File.ReadAllText(ConfigPath));
    }

    [Fact]
    public void Comments_and_trailing_commas_are_allowed()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(ConfigPath, "{ // my settings\n \"scrollSpeed\": 30, }");

        Assert.Equal(30, ConfigStore.Load(ConfigPath).ScrollSpeed);
    }

    [Fact]
    public void Default_tiles_have_unique_ids_and_remote_tiles_have_a_profile()
    {
        var tiles = Defaults.Tiles();

        Assert.Equal(tiles.Count, new System.Collections.Generic.HashSet<string>(tiles.ConvertAll(t => t.Id)).Count);
        Assert.All(tiles.FindAll(t => t.RemoteControl), t => Assert.False(string.IsNullOrWhiteSpace(t.ChromeProfile)));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }
}
