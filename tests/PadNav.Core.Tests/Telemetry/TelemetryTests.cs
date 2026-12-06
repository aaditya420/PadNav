using System.Linq;
using PadNav.Core.Presentation;
using PadNav.Core.Telemetry;
using Xunit;

namespace PadNav.Core.Tests.Telemetry;

public sealed class UnitFormatTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(734003200, "700 MB")]
    [InlineData(1099511627776, "1.0 TB")]
    public void Sizes_use_binary_units(double bytes, string expected) => Assert.Equal(expected, UnitFormat.Size(bytes));

    [Theory]
    [InlineData(125, "1 Kbps")]
    [InlineData(1_250_000, "10.0 Mbps")]
    [InlineData(250_000_000, "2.00 Gbps")]
    public void Network_rates_are_shown_in_bits(double bytesPerSecond, string expected) =>
        Assert.Equal(expected, UnitFormat.Bits(bytesPerSecond));

    [Theory]
    [InlineData("Temperature", 54.26f, "54.3 °C")]
    [InlineData("Fan", 1203.4f, "1203 RPM")]
    [InlineData("Load", 7.04f, "7.0 %")]
    [InlineData("SmallData", 2048f, "2048 MB")]
    public void Sensor_values_get_units(string type, float value, string expected) =>
        Assert.Equal(expected, UnitFormat.Sensor(type, value));

    [Fact]
    public void Missing_sensor_values_show_a_dash() => Assert.Equal("—", UnitFormat.Sensor("Load", null));

    [Fact]
    public void Pcie_generations_include_the_transfer_rate()
    {
        Assert.Equal("Gen 3  (8 GT/s)", UnitFormat.PcieGeneration(3));
        Assert.Equal("—", UnitFormat.PcieGeneration(0));
    }
}

public sealed class HistoryTests
{
    [Fact]
    public void Keeps_the_most_recent_values_oldest_first()
    {
        var history = new History(3);
        foreach (var v in new double[] { 1, 2, 3, 4, 5 })
        {
            history.Add(v);
        }

        Assert.Equal([3, 4, 5], history.ToArray());
    }
}

public sealed class PcieLinkTests
{
    [Fact]
    public void Summary_shows_current_and_maximum()
    {
        var link = new PcieLink(2, 16, 1, 3, 4, "test");

        Assert.Equal("x2 Gen1 / x16 Gen3", link.Summary);
        Assert.True(link.IsReduced);
        Assert.False((link with { CurrentWidth = 16, CurrentGeneration = 3 }).IsReduced);
    }
}

public sealed class WifiInfoTests
{
    private const string Netsh = """
        There is 1 interface on the system:

            Name                   : Wi-Fi
            State                  : connected
            SSID                   : HomeNetwork
            Radio type             : 802.11ax
            Band                   : 5 GHz
            Channel                : 36
            Receive rate (Mbps)    : 1201
            Transmit rate (Mbps)   : 960
            Signal                 : 88%
        """;

    [Fact]
    public void Summarises_the_connection()
    {
        Assert.Equal("Wi-Fi  HomeNetwork  ·  signal 88%  ·  1201/960 Mbps link  ·  5 GHz ch 36  ·  802.11ax",
            WifiInfo.Summarize(Netsh, hideNetworkName: false));
    }

    [Fact]
    public void Can_hide_the_network_name()
    {
        string summary = WifiInfo.Summarize(Netsh, hideNetworkName: true);

        Assert.DoesNotContain("HomeNetwork", summary, System.StringComparison.Ordinal);
        Assert.StartsWith("Wi-Fi  connected", summary, System.StringComparison.Ordinal);
    }

    [Fact]
    public void Reports_a_disconnected_adapter()
    {
        Assert.Equal("Wi-Fi disconnected", WifiInfo.Summarize("    State : disconnected", hideNetworkName: false));
    }
}

public sealed class ColumnBalancerTests
{
    [Fact]
    public void Each_item_goes_to_the_shortest_column()
    {
        var columns = ColumnBalancer.Distribute(new[] { 10, 1, 1, 1, 5 }, 2, h => h);

        Assert.Equal([10], columns[0]);
        Assert.Equal([1, 1, 1, 5], columns[1]);
    }

    [Fact]
    public void All_items_are_kept()
    {
        var items = Enumerable.Range(1, 17).ToList();

        var columns = ColumnBalancer.Distribute(items, 3, i => i);

        Assert.Equal(items, columns.SelectMany(c => c).Order());
    }
}
