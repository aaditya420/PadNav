using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PadNav.Core.Configuration;
using PadNav.Core.Input;
using PadNav.Navigation;
using PadNav.Overlay;
using PadNav.Views.Menu;

namespace PadNav.Views;

/// <summary>The full-screen console-style menu: Home (launcher tiles) and Power tabs.</summary>
public partial class MenuWindow : Window
{
    private static readonly TimeSpan ConfirmWindow = TimeSpan.FromSeconds(4);

    private readonly IMenuHost _host;
    private readonly List<MenuTab> _tabs = [];
    private readonly Dictionary<Button, TextBlock> _powerSubtitles = [];
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _tab;
    private Button? _pendingConfirm;
    private DateTime _pendingUntil;
    private (int X, int Y) _cursorAtOpen;
    private bool _mouseMoved;

    public MenuWindow(IMenuHost host, AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        InitializeComponent();
        _host = host;

        BuildHomeTab(config.Tiles);
        BuildPowerTab();
        BuildTabBar();
        BuildHints();
        SwitchTab(0);

        _clock.Tick += (_, _) => RefreshHeader();
        PreviewKeyDown += OnKeyDown;
    }

    private Style TileStyle => (Style)FindResource("TileButton");

    private Brush Brush(string key) => (Brush)FindResource(key);

    // ------------------------------------------------------------------ show / hide
    public void ShowMenu()
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        RefreshHeader();
        RefreshCloseAppSubtitle();
        _clock.Start();
        var cursor = new Win32InputSink().GetCursorPosition();
        _cursorAtOpen = cursor;
        _mouseMoved = false;

        if (!IsVisible)
        {
            Opacity = 0;
            Show();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        }

        Activate();
        SelectFirstIfNone();
    }

    public void HideMenu()
    {
        _clock.Stop();
        ClearPendingConfirm();
        BeginAnimation(OpacityProperty, null);
        Hide();
    }

    /// <summary>Prepares the window's content for off-screen rendering (README screenshots).</summary>
    internal FrameworkElement PrepareForScreenshot()
    {
        RefreshHeader();
        SelectFirstIfNone();
        return Root;
    }

    // ------------------------------------------------------------------ input
    public void HandleNav(NavKey key)
    {
        switch (key)
        {
            case NavKey.Up or NavKey.Down or NavKey.Left or NavKey.Right:
                Move(key);
                break;
            case NavKey.A:
                if (_tabs[_tab].Selected is { } selected)
                {
                    Activate(selected);
                }

                break;
            case NavKey.B or NavKey.Menu:
                if (_pendingConfirm != null)
                {
                    ClearPendingConfirm();
                }
                else
                {
                    _host.CloseAll(restoreFocus: true);
                }

                break;
            case NavKey.LB:
                SwitchTab(_tab - 1);
                break;
            case NavKey.RB:
                SwitchTab(_tab + 1);
                break;
            case NavKey.View:
                _host.OpenStats();
                break;
        }
    }

    public void HandleScroll(double delta)
    {
        var scroll = _tabs[_tab].Scroll;
        scroll.ScrollToVerticalOffset(scroll.VerticalOffset + delta);
    }

    // Keyboard fallback (handy for testing without a controller).
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        NavKey? key = e.Key switch
        {
            Key.Up => NavKey.Up,
            Key.Down => NavKey.Down,
            Key.Left => NavKey.Left,
            Key.Right => NavKey.Right,
            Key.Enter or Key.Space => NavKey.A,
            Key.Escape or Key.Back => NavKey.B,
            Key.Tab when (Keyboard.Modifiers & ModifierKeys.Shift) != 0 => NavKey.LB,
            Key.Tab or Key.PageDown => NavKey.RB,
            Key.PageUp => NavKey.LB,
            Key.S => NavKey.View,
            _ => null,
        };
        if (key.HasValue)
        {
            e.Handled = true;
            HandleNav(key.Value);
        }
    }

    // ------------------------------------------------------------------ building
    private MenuTab AddTab(string name, Panel content)
    {
        content.Margin = new Thickness(24, 20, 24, 30); // room for the scaled selection ring
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Content = content,
            Visibility = Visibility.Collapsed,
        };
        ContentHost.Children.Add(scroll);
        var tab = new MenuTab(name, scroll);
        _tabs.Add(tab);
        return tab;
    }

    private void BuildHomeTab(IEnumerable<TileConfig> tiles)
    {
        var panel = new StackPanel();
        var tab = AddTab("Home", panel);
        foreach (var section in tiles.GroupBy(t => t.Section))
        {
            panel.Children.Add(new TextBlock
            {
                Text = section.Key,
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush("MutedBrush"),
                Margin = new Thickness(4, 0, 0, 10),
            });
            var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            foreach (var tile in section)
            {
                var button = TileFactory.Launcher(tile, TileStyle);
                Wire(button);
                row.Children.Add(button);
                tab.Items.Add(button);
            }

            panel.Children.Add(row);
        }
    }

    private void BuildPowerTab()
    {
        var panel = new WrapPanel();
        var tab = AddTab("Power", panel);
        foreach (var item in PowerItem.Create(_host, Brush("TextBrush"), Brush("AmberBrush"), Brush("RedBrush")))
        {
            var button = TileFactory.Power(item, TileStyle, Brush("PowerTileBrush"), Brush("MutedBrush"), out var subtitle);
            _powerSubtitles[button] = subtitle;
            Wire(button);
            panel.Children.Add(button);
            tab.Items.Add(button);
        }
    }

    private void Wire(Button button)
    {
        button.Click += (_, _) => Activate(button);
        button.MouseMove += (_, _) =>
        {
            if (MouseHasMoved())
            {
                Select(button);
            }
        };
    }

    private void BuildTabBar()
    {
        TabBar.Children.Add(MenuChrome.Badge("LB", "#3A4352", 46));
        for (int i = 0; i < _tabs.Count; i++)
        {
            int index = i;
            var tab = _tabs[i];
            tab.Label = new TextBlock { Text = tab.Name, FontSize = 30, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand };
            tab.Underline = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = Brush("AccentBrush"), Margin = new Thickness(0, 8, 0, 0) };
            var header = new StackPanel { Margin = new Thickness(i == 0 ? 26 : 44, 0, 0, 0) };
            header.Children.Add(tab.Label);
            header.Children.Add(tab.Underline);
            header.MouseLeftButtonUp += (_, _) => SwitchTab(index);
            TabBar.Children.Add(header);
        }

        var rb = MenuChrome.Badge("RB", "#3A4352", 46);
        rb.Margin = new Thickness(44, 0, 0, 0);
        TabBar.Children.Add(rb);
    }

    private void BuildHints()
    {
        Hints.Children.Add(MenuChrome.Hint("A", "#16A34A", "Select"));
        Hints.Children.Add(MenuChrome.Hint("B", "#DC2626", "Back"));
        Hints.Children.Add(MenuChrome.Hint("LB RB", "#3A4352", "Switch tab", 78));
        Hints.Children.Add(MenuChrome.Hint("View", "#3A4352", "System stats", 66));
        Hints.Children.Add(MenuChrome.Hint("Xbox", "#3A4352", "Close menu", 64));
        Hints.Children.Add(new TextBlock
        {
            Text = "Hold View + D-pad: volume / tracks",
            FontSize = 20,
            Foreground = Brush("MutedBrush"),
            VerticalAlignment = VerticalAlignment.Center,
        });
    }

    // ------------------------------------------------------------------ state
    private void RefreshHeader()
    {
        ClockText.Text = DateTime.Now.ToString("h:mm tt", CultureInfo.CurrentCulture);
        ModeText.Text = _host.ModeText;
        ModeDot.Fill = Brush(_host.IsGameMode ? "AmberBrush" : "AccentBrush");
        ControllerText.Text = _host.ControllerStatus;
        if (_pendingConfirm != null && DateTime.Now > _pendingUntil)
        {
            ClearPendingConfirm();
        }
    }

    private void RefreshCloseAppSubtitle()
    {
        var closeApp = _powerSubtitles.FirstOrDefault(p => p.Key.Tag is PowerItem { Title: "Close app" });
        if (closeApp.Value != null)
        {
            string title = _host.PreviousWindowTitle;
            closeApp.Value.Text = string.IsNullOrWhiteSpace(title) ? "Nothing to close" : Shorten(title, 26);
        }
    }

    private void SwitchTab(int index)
    {
        _tab = (index % _tabs.Count + _tabs.Count) % _tabs.Count;
        ClearPendingConfirm();
        for (int i = 0; i < _tabs.Count; i++)
        {
            bool active = i == _tab;
            _tabs[i].Scroll.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            _tabs[i].Label!.Foreground = active ? Brushes.White : Brush("MutedBrush");
            _tabs[i].Underline!.Opacity = active ? 1 : 0;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, SelectFirstIfNone);
    }

    private void SelectFirstIfNone()
    {
        var tab = _tabs[_tab];
        if (tab.Selected == null && tab.Items.Count > 0)
        {
            Select(tab.Items[0]);
        }
    }

    private void Move(NavKey direction)
    {
        var tab = _tabs[_tab];
        var next = Selection.FindNext(tab.Selected, tab.Items, direction, Root);
        if (next != null)
        {
            Select(next);
        }
    }

    private void Select(Button button)
    {
        var tab = _tabs[_tab];
        if (!tab.Items.Contains(button))
        {
            return;
        }

        if (tab.Selected != null && !ReferenceEquals(tab.Selected, button))
        {
            Selection.SetIsSelected(tab.Selected, false);
            Panel.SetZIndex(tab.Selected, 0);
            if (ReferenceEquals(tab.Selected, _pendingConfirm))
            {
                ClearPendingConfirm();
            }
        }

        tab.Selected = button;
        Selection.SetIsSelected(button, true);
        Panel.SetZIndex(button, 1);
        button.BringIntoView(new Rect(-20, -60, button.ActualWidth + 40, button.ActualHeight + 100));
    }

    private void Activate(Button button)
    {
        Select(button);
        switch (button.Tag)
        {
            case TileConfig tile:
                _host.Launch(tile);
                break;
            case PowerItem { NeedsConfirmation: true } when !ReferenceEquals(_pendingConfirm, button):
                ClearPendingConfirm();
                _pendingConfirm = button;
                _pendingUntil = DateTime.Now + ConfirmWindow;
                SetPowerSubtitle(button, PowerItem.ConfirmPrompt, warn: true);
                break;
            case PowerItem item:
                ClearPendingConfirm();
                item.Run();
                break;
        }
    }

    private void ClearPendingConfirm()
    {
        if (_pendingConfirm?.Tag is PowerItem item)
        {
            SetPowerSubtitle(_pendingConfirm, item.Hint, warn: false);
        }

        _pendingConfirm = null;
        RefreshCloseAppSubtitle();
    }

    private void SetPowerSubtitle(Button button, string text, bool warn)
    {
        if (_powerSubtitles.TryGetValue(button, out var subtitle))
        {
            subtitle.Text = text;
            subtitle.Foreground = Brush(warn ? "AmberBrush" : "MutedBrush");
        }
    }

    /// <summary>Hover only selects after the real mouse moves, so a parked pointer can't steal the selection.</summary>
    private bool MouseHasMoved()
    {
        if (!_mouseMoved)
        {
            var (x, y) = new Win32InputSink().GetCursorPosition();
            _mouseMoved = Math.Abs(x - _cursorAtOpen.X) > 3 || Math.Abs(y - _cursorAtOpen.Y) > 3;
        }

        return _mouseMoved;
    }

    private static string Shorten(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
