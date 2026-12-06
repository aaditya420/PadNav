using System.Collections.Generic;
using PadNav.Core.Configuration;
using PadNav.Core.Input;
using PadNav.Core.Input.Routing;
using PadNav.Core.Tests.Fakes;
using Xunit;

namespace PadNav.Core.Tests.Input;

public sealed class DirectionRepeaterTests
{
    [Fact]
    public void Fires_once_then_repeats_after_the_initial_delay()
    {
        var repeater = new DirectionRepeater { InitialDelay = 0.4, RepeatInterval = 0.1 };
        var fired = new List<double>();

        foreach (double now in new[] { 0, 0.2, 0.39, 0.41, 0.45, 0.52, 0.55 })
        {
            repeater.Update(NavKey.Down, now, _ => fired.Add(now));
        }

        Assert.Equal([0, 0.41, 0.52], fired);
    }

    [Fact]
    public void Releasing_and_pressing_again_fires_immediately()
    {
        var repeater = new DirectionRepeater();
        int count = 0;
        repeater.Update(NavKey.Up, 0, _ => count++);
        repeater.Update(null, 0.05, _ => count++);
        repeater.Update(NavKey.Up, 0.1, _ => count++);

        Assert.Equal(2, count);
    }

    [Theory]
    [InlineData(0.9f, 0f, NavKey.Right)]
    [InlineData(-0.9f, 0.1f, NavKey.Left)]
    [InlineData(0.1f, 0.9f, NavKey.Up)]
    [InlineData(0f, -0.9f, NavKey.Down)]
    public void Left_stick_counts_as_a_direction_when_pushed_far_enough(float x, float y, NavKey expected)
    {
        var state = new PadState { Connected = true, LX = x, LY = y };

        Assert.Equal(expected, DirectionRepeater.FromState(state, includeLeftStick: true));
        Assert.Null(DirectionRepeater.FromState(state, includeLeftStick: false));
    }

    [Fact]
    public void Small_stick_movement_is_not_a_direction()
    {
        var state = new PadState { Connected = true, LX = 0.4f, LY = 0.2f };

        Assert.Null(DirectionRepeater.FromState(state, includeLeftStick: true));
    }
}

public sealed class MouseEmulatorTests
{
    private readonly AppConfig _config = new() { CursorSpeed = 1000, CursorCurve = 2, StickDeadzone = 0.2, PrecisionFactor = 0.25 };
    private readonly RecordingSink _sink = new();

    [Fact]
    public void Inside_the_deadzone_nothing_moves()
    {
        var mouse = new MouseEmulator(_config, _sink);

        mouse.Move(0.1f, 0.1f, precise: false, 0.1);

        Assert.Empty(_sink.Events);
    }

    [Fact]
    public void Full_tilt_moves_at_cursor_speed()
    {
        var mouse = new MouseEmulator(_config, _sink);

        mouse.Move(1f, 0f, precise: false, 0.1);

        Assert.Equal((1060, 540), _sink.Cursor);
    }

    [Fact]
    public void Precision_mode_slows_the_pointer_down()
    {
        var mouse = new MouseEmulator(_config, _sink);

        Assert.Equal(1000, mouse.SpeedFor(1, precise: false), 3);
        Assert.Equal(250, mouse.SpeedFor(1, precise: true), 3);
    }

    [Fact]
    public void The_pointer_stays_on_screen()
    {
        _sink.Cursor = (1915, 540);
        var mouse = new MouseEmulator(_config, _sink);

        mouse.Move(1f, 0f, precise: false, 1);

        Assert.Equal(1919, _sink.Cursor.X);
    }

    [Fact]
    public void Pushing_the_right_stick_up_scrolls_up()
    {
        var mouse = new MouseEmulator(_config, _sink);

        for (int i = 0; i < 20; i++)
        {
            mouse.Scroll(0f, 1f, 0.016);
        }

        Assert.Contains(_sink.Events, e => e.StartsWith("wheel:v:", System.StringComparison.Ordinal) && !e.Contains('-', System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0.1f, 0.2, 0)]
    [InlineData(1f, 0.2, 1)]
    [InlineData(-1f, 0.2, -1)]
    [InlineData(0.6f, 0.2, 0.5)]
    public void Deadzone_is_removed_and_the_rest_rescaled(float value, double deadzone, double expected)
    {
        Assert.Equal(expected, MouseEmulator.ApplyDeadzone(value, deadzone), 3);
    }
}

public sealed class WindowSwitcherTests
{
    private readonly RecordingSink _sink = new();

    [Fact]
    public void Stepping_holds_alt_and_tabs()
    {
        var switcher = new WindowSwitcher(_sink);

        switcher.Step(forward: true, 0);
        switcher.Step(forward: false, 0.1);

        Assert.True(switcher.IsActive);
        Assert.Equal(["down:Alt", "tap:Tab", "down:Shift", "tap:Tab", "up:Shift"], _sink.Events);
    }

    [Fact]
    public void Alt_is_released_after_a_pause()
    {
        var switcher = new WindowSwitcher(_sink) { CommitAfterSeconds = 1 };
        switcher.Step(forward: true, 0);

        switcher.Update(0.5);
        Assert.True(switcher.IsActive);

        switcher.Update(1.2);
        Assert.False(switcher.IsActive);
        Assert.Equal("up:Alt", _sink.Events[^1]);
    }

    [Fact]
    public void Cancel_presses_escape_before_releasing_alt()
    {
        var switcher = new WindowSwitcher(_sink);
        switcher.Step(forward: true, 0);

        switcher.Cancel();

        Assert.Equal(["down:Alt", "tap:Tab", "tap:Esc", "up:Alt"], _sink.Events);
    }
}
