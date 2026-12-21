using System;
using System.Linq;
using System.Net;
using PadNav.Core.Telemetry;
using Xunit;

namespace PadNav.Core.Tests.Telemetry;

public sealed class StatsApiTests
{
    private static StatsSnapshot Sample()
    {
        var s = new StatsSnapshot { CpuName = "Test CPU", CpuLoad = 23.46, GpuName = "Test GPU", GpuLoad = double.NaN, MemoryLoad = 61 };
        s.CpuDetails.Add(new("Temperature", "54 Â°C"));
        s.CpuDetails.Add(new("Clock", "4.10 GHz"));
        s.MemoryDetails.Add(new("In use", "9.8 GB"));
        s.MemoryDetails.Add(new("Total", "16.0 GB"));
        s.Drives.Add(new("C: Samsung SSD", "NVMe Â· 41 Â°C", "R 1 MB/s  W 2 MB/s", 3, "3%", [new("C:", 70, "320 GB free of 465 GB")]));
        s.Fans.Add(new("CPU fan", "900 RPM", 40, "40%"));
        return s;
    }

    [Fact]
    public void Summary_has_headline_numbers()
    {
        var json = StatsApiModel.Summary(Sample(), "PC", TimeSpan.FromHours(5), DateTimeOffset.UnixEpoch);

        Assert.True(json["ok"]!.GetValue<bool>());
        Assert.Equal(23.5, json["cpu"]!["load"]!.GetValue<double>());
        Assert.Equal("54 Â°C", json["cpu"]!["temp"]!.GetValue<string>());
        Assert.Null(json["gpu"]!["load"]); // NaN (no reading) becomes null
        Assert.Equal("16.0 GB", json["mem"]!["total"]!.GetValue<string>());
    }

    [Fact]
    public void Summary_sections_are_label_value_rows_and_skip_empty_ones()
    {
        var json = StatsApiModel.Summary(Sample(), "PC", TimeSpan.Zero, DateTimeOffset.UnixEpoch);
        var titles = json["sections"]!.AsArray().Select(n => n!["title"]!.GetValue<string>()).ToList();

        Assert.Contains("CPU", titles);
        Assert.Contains("Storage", titles);
        Assert.Contains("Fans", titles);
        Assert.DoesNotContain("Temperatures", titles); // no temperature rows in the sample

        var cpuRows = json["sections"]!.AsArray().First(n => n!["title"]!.GetValue<string>() == "CPU")!["rows"]!.AsArray();
        Assert.Equal("Load", cpuRows[0]![0]!.GetValue<string>());
        Assert.Equal("23%", cpuRows[0]![1]!.GetValue<string>());
    }

    [Fact]
    public void Full_snapshot_omits_the_sensor_catalogue_unless_asked()
    {
        var s = Sample();
        s.AllSensors.Add(new("Board", "Motherboard", []));

        Assert.Null(StatsApiModel.Full(s, includeAllSensors: false)["allSensors"]);
        Assert.NotNull(StatsApiModel.Full(s, includeAllSensors: true)["allSensors"]);
    }

    [Theory]
    [InlineData("100.101.102.103", true)]
    [InlineData("100.64.0.1", true)]
    [InlineData("100.127.255.254", true)]
    [InlineData("100.128.0.1", false)]
    [InlineData("192.168.1.10", false)]
    public void Tailscale_addresses_are_the_100_64_slash_10_range(string address, bool expected) =>
        Assert.Equal(expected, StatsApiServer.IsTailscale(IPAddress.Parse(address)));
}
