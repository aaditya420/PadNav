using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Configuration;

/// <summary>Reads and writes <see cref="AppConfig"/> as JSON.</summary>
public static class ConfigStore
{
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Loads the config at <paramref name="path"/>. A missing file is created with defaults.
    /// A broken file is left untouched (so the user's edits aren't lost) and defaults are used.
    /// </summary>
    public static AppConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            var fresh = new AppConfig();
            TrySave(fresh, path);
            return fresh;
        }

        try
        {
            return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), JsonOptions) ?? new AppConfig();
        }
        catch (JsonException ex)
        {
            Log.Error($"Config file {path} is not valid JSON; using defaults until it is fixed", ex);
            return new AppConfig();
        }
    }

    public static void Save(AppConfig config, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(config, JsonOptions));
    }

    private static void TrySave(AppConfig config, string path)
    {
        try
        {
            Save(config, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("Could not write default config", ex);
        }
    }
}
