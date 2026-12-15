using System.Linq;
using PadNav.Core.Configuration;
using PadNav.Core.Input;
using PadNav.Core.Input.Routing;
using PadNav.Core.Tests.Fakes;
using Xunit;

namespace PadNav.Core.Tests.Input;

public sealed class InputRouterTests
{
    private readonly RecordingSink _sink = new();
    private readonly FakeOverlay _overlay = new();
    private readonly FakeForeground _foreground = new();
    private readonly InputRouter _router;
    private readonly PadDriver _pad;

    public InputRouterTests()
    {
        _router = new InputRouter(new AppConfig(), _foreground, _overlay, _sink);
        _pad = new PadDriver(_router.Tick);
    }

    [Fact]
    public void Xbox_button_toggles_the_overlay()
    {
        _pad.Tap(Btn.Guide);

        Assert.Equal(1, _overlay.ToggleCount);
        Assert.True(_overlay.IsOpen);
    }

    [Fact]
    public void A_is_the_left_mouse_button_and_can_be_held_to_drag()
    {
        _pad.Press(Btn.A);
        Assert.Equal(["mouse:Left:down"], _sink.Events);

        _pad.Release(Btn.A);
        Assert.Equal(["mouse:Left:down", "mouse:Left:up"], _sink.Events);
    }

    [Fact]
    public void X_is_right_click()
    {
        _pad.Tap(Btn.X);

        Assert.Equal(["mouse:Right:down", "mouse:Right:up"], _sink.Events);
    }

    [Fact]
    public void View_on_its_own_opens_task_view()
    {
        _pad.Tap(Btn.View);

        Assert.Equal(["chord:Win+Tab"], _sink.Events);
    }

    [Fact]
    public void B_goes_back_in_browsers_and_presses_escape_elsewhere()
    {
        _pad.Tap(Btn.B);
        _foreground.Switch(FakeForeground.Browser with { ProcessName = "notepad" });
        _pad.Tap(Btn.B);

        Assert.Equal(["tap:BrowserBack", "tap:Esc"], _sink.Events);
    }

    [Fact]
    public void B_goes_back_in_full_screen_browser_windows_too()
    {
        _foreground.Switch(FakeForeground.Browser with { Fullscreen = true });
        _pad.Tap(Btn.B);

        Assert.Equal(["tap:BrowserBack"], _sink.Events);
    }

    [Fact]
    public void Holding_View_and_pressing_up_changes_volume_without_task_view()
    {
        _pad.Press(Btn.View).Press(Btn.Up).Release(Btn.Up).Release(Btn.View);

        Assert.Equal(["tap:VolumeUp"], _sink.Events);
    }

    [Fact]
    public void Holding_volume_repeats()
    {
        _pad.Press(Btn.View).Press(Btn.Down).Hold(0.6);

        Assert.True(_sink.Events.Count(e => e == "tap:VolumeDown") >= 3);
    }

    [Fact]
    public void View_media_combo_maps_tracks_mute_and_play()
    {
        _pad.Press(Btn.View).Tap(Btn.Left).Tap(Btn.Right).Tap(Btn.X).Tap(Btn.A).Release(Btn.View);

        Assert.Equal(["tap:Previous", "tap:Next", "tap:Mute", "tap:PlayPause"], _sink.Events);
    }

    [Fact]
    public void A_dpad_still_held_after_letting_go_of_View_does_not_leak_as_an_arrow_key()
    {
        _pad.Press(Btn.View).Press(Btn.Down).Release(Btn.View).Hold(0.6).Release(Btn.Down);

        Assert.DoesNotContain("tap:Down", _sink.Events);
    }

    [Fact]
    public void Tapping_View_and_Menu_together_toggles_the_overlay()
    {
        _pad.Press(Btn.View | Btn.Menu).Release(Btn.View | Btn.Menu);

        Assert.Equal(1, _overlay.ToggleCount);
        Assert.Empty(_sink.Events);
    }

    [Fact]
    public void Holding_View_and_Menu_locks_game_mode_and_hands_the_controller_over()
    {
        _pad.Press(Btn.View | Btn.Menu).Hold(1.1).Release(Btn.View | Btn.Menu);
        _pad.Tap(Btn.A);

        Assert.Equal(0, _overlay.ToggleCount);
        Assert.Contains(_overlay.Notifications, n => n.StartsWith("Game mode", System.StringComparison.Ordinal));
        Assert.Empty(_sink.Events);
        Assert.Equal(ControlMode.Game, _router.AppMode);
    }

    [Fact]
    public void The_mode_lock_resets_when_another_app_comes_to_the_front()
    {
        _pad.Press(Btn.View | Btn.Menu).Hold(1.1).Release(Btn.View | Btn.Menu);
        _foreground.Switch(FakeForeground.Browser);
        _pad.Tap(Btn.A);

        Assert.Equal(ControlMode.Desktop, _router.AppMode);
        Assert.Equal(["mouse:Left:down", "mouse:Left:up"], _sink.Events);
    }

    [Fact]
    public void Games_get_the_controller_untouched()
    {
        _foreground.Switch(FakeForeground.Game);
        _pad.Tap(Btn.A).Tap(Btn.B).Stick(1, 0).Hold(0.2);

        Assert.Empty(_sink.Events);
        Assert.True(_router.IsGameMode);
    }

    [Fact]
    public void Remote_apps_get_tv_remote_keys()
    {
        _foreground.Switch(FakeForeground.RemoteApp);
        _pad.Tap(Btn.Down).Tap(Btn.A).Tap(Btn.B);

        Assert.Equal(["tap:Down", "tap:Enter", "tap:Esc"], _sink.Events);
        Assert.Equal("TV mode", _router.ModeDescription);
    }

    [Fact]
    public void While_the_overlay_is_open_buttons_navigate_it()
    {
        _overlay.IsOpen = true;
        _pad.Tap(Btn.Right).Tap(Btn.A).Tap(Btn.RB);

        Assert.Equal([NavKey.Right, NavKey.A, NavKey.RB], _overlay.Navigated);
        Assert.Empty(_sink.Events);
    }

    [Fact]
    public void Left_stick_moves_the_pointer()
    {
        _pad.Stick(1, 0).Hold(0.1);

        Assert.True(_sink.Cursor.X > 960);
        Assert.Equal(540, _sink.Cursor.Y);
    }

    [Fact]
    public void Bumpers_drive_alt_tab_and_A_picks_the_window()
    {
        _pad.Tap(Btn.RB).Tap(Btn.RB).Tap(Btn.A);

        Assert.Equal(["down:Alt", "tap:Tab", "tap:Tab", "up:Alt"], _sink.Events);
    }

    [Fact]
    public void Opening_the_overlay_releases_a_held_mouse_button()
    {
        _pad.Press(Btn.A).Press(Btn.Guide);

        Assert.Equal(["mouse:Left:down", "mouse:Left:up"], _sink.Events);
    }
}
