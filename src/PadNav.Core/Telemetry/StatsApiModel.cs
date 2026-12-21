using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace PadNav.Core.Telemetry;

/// <summary>Builds the JSON the remote stats API serves from a <see cref="StatsSnapshot"/>.</summary>
public static class StatsApiModel
{
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals, // NaN when a sensor is missing
        WriteIndented = false,
    };

    /// <summary>
    /// Compact summary for small clients (a watch): headline numbers plus display-ready sections of
    /// label/value rows, in the order the dashboard shows them.
    /// </summary>
    public static JsonObject Summary(StatsSnapshot s, string host, TimeSpan uptime, DateTimeOffset now)
    {
        var sections = new JsonArray
        {
            Section("CPU", [("Load", StatsSnapshot.Percent(s.CpuLoad)), .. s.CpuDetails.Select(r => (r.Key, r.Value))], s.CpuName),
            Section("GPU", [("Load", StatsSnapshot.Percent(s.GpuLoad)), ("VRAM", s.VramText), .. s.GpuDetails.Select(r => (r.Key, r.Value))], s.GpuName),
            Section("Memory", [("Load", StatsSnapshot.Percent(s.MemoryLoad)), .. s.MemoryDetails.Select(r => (r.Key, r.Value)), ("Committed", s.CommitText)]),
            Section("Storage", s.Drives.SelectMany(DriveRows)),
            Section("Network", [.. s.Networks.Select(n => (n.Name, $"↓ {n.Down}  ↑ {n.Up}")), .. (string.IsNullOrEmpty(s.WifiText) ? [] : new[] { ("Wi-Fi", s.WifiText) })]),
            Section("Fans", s.Fans.Select(f => (f.Name, string.IsNullOrEmpty(f.PercentText) ? f.Rpm : $"{f.Rpm}  ·  {f.PercentText}"))),
            Section("Temperatures", s.Temperatures.Select(t => (t.Name, t.Text))),
            Section("Top processes", s.Processes.Take(5).Select(p => (p.Name, $"{p.CpuText}  ·  {p.Memory}"))),
        };

        return new JsonObject
        {
            ["ok"] = true,
            ["host"] = host,
            ["uptime"] = UnitFormat.Uptime(uptime),
            ["time"] = now.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            ["cpu"] = new JsonObject
            {
                ["name"] = s.CpuName,
                ["load"] = Round(s.CpuLoad),
                ["temp"] = Detail(s.CpuDetails, "Temperature"),
            },
            ["gpu"] = new JsonObject
            {
                ["name"] = s.GpuName,
                ["load"] = Round(s.GpuLoad),
                ["temp"] = Detail(s.GpuDetails, "Temperature"),
                ["vram"] = s.VramText,
            },
            ["mem"] = new JsonObject
            {
                ["load"] = Round(s.MemoryLoad),
                ["used"] = Detail(s.MemoryDetails, "In use"),
                ["total"] = Detail(s.MemoryDetails, "Total"),
            },
            ["hint"] = s.Hint,
            ["sections"] = new JsonArray([.. sections.Where(n => n!["rows"]!.AsArray().Count > 0).Select(n => n!.DeepClone())]),
        };
    }

    /// <summary>The whole snapshot; the per-sensor catalogue only when <paramref name="includeAllSensors"/>.</summary>
    public static JsonNode Full(StatsSnapshot s, bool includeAllSensors)
    {
        var node = JsonSerializer.SerializeToNode(s, JsonOptions)!;
        if (!includeAllSensors)
        {
            node.AsObject().Remove("allSensors");
        }

        return node;
    }

    private static IEnumerable<(string, string)> DriveRows(DriveRow d)
    {
        yield return (d.Name, d.Info);
        foreach (var v in d.Volumes)
        {
            yield return ($"  {v.Label}", v.Text);
        }

        if (!string.IsNullOrEmpty(d.Io))
        {
            yield return ("  I/O", d.Io);
        }
    }

    private static JsonObject Section(string title, IEnumerable<(string Key, string Value)> rows, string? subtitle = null)
    {
        var array = new JsonArray();
        foreach (var (key, value) in rows)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                array.Add(new JsonArray(key, value ?? ""));
            }
        }

        var section = new JsonObject { ["title"] = title, ["rows"] = array };
        if (!string.IsNullOrEmpty(subtitle))
        {
            section["subtitle"] = subtitle;
        }

        return section;
    }

    private static string? Detail(IEnumerable<KeyValueRow> rows, string key) =>
        rows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase))?.Value;

    private static double? Round(double value) => double.IsNaN(value) ? null : Math.Round(value, 1);
}
