using PadNav.Core.Input;
using PadNav.Core.Navigation;
using Xunit;

namespace PadNav.Core.Tests.Navigation;

public sealed class SpatialNavigatorTests
{
    // Two rows: three wide tiles on top, four small tiles below (like the Home tab).
    private static readonly NavRect[] Grid =
    [
        new(0, 0, 400, 200), new(430, 0, 400, 200), new(860, 0, 400, 200),
        new(0, 230, 260, 130), new(290, 230, 260, 130), new(580, 230, 260, 130), new(870, 230, 260, 130),
    ];

    [Theory]
    [InlineData(0, NavKey.Right, 1)]
    [InlineData(1, NavKey.Left, 0)]
    [InlineData(2, NavKey.Right, -1)]
    [InlineData(0, NavKey.Up, -1)]
    [InlineData(1, NavKey.Down, 5)]
    [InlineData(6, NavKey.Up, 2)]
    [InlineData(4, NavKey.Up, 1)]
    public void Moves_to_the_nearest_item_in_that_direction(int from, NavKey direction, int expected)
    {
        Assert.Equal(expected, SpatialNavigator.FindNext(from, Grid, direction));
    }

    [Fact]
    public void Without_a_selection_the_first_item_is_chosen()
    {
        Assert.Equal(0, SpatialNavigator.FindNext(-1, Grid, NavKey.Down));
    }

    [Fact]
    public void Empty_lists_have_nothing_to_select()
    {
        Assert.Equal(-1, SpatialNavigator.FindNext(0, [], NavKey.Down));
    }
}
