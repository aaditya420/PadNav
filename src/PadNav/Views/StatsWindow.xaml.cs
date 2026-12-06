using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PadNav.Core.Input;
using PadNav.Core.Presentation;
using PadNav.Core.Telemetry;
using PadNav.Overlay;

namespace PadNav.Views;

/// <summary>Full-screen system telemetry: an overview dashboard and an "All sensors" page.</summary>
public partial class StatsWindow : Window
{
    private const int MaxFans = 5;
    private const int MaxTemperatures = 10;
    private const int MaxProcesses = 5;
    private const double LineScroll = 140;

    private readonly IStatsHost _host;
    private readonly StatsService _stats;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _page;
    private int _sensorCount = -1;

    public StatsWindow(IStatsHost host, StatsService stats)
    {
        ArgumentNullException.ThrowIfNull(stats);
        InitializeComponent();
        _host = host;
        _stats = stats;
        _stats.Updated += snapshot => Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible)
            {
                Apply(snapshot);
            }
        });
        _clock.Tick += (_, _) => UpdateClock();
        PreviewKeyDown += OnKeyDown;
        SetPage(0);
    }

    public void ShowStats()
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        UpdateClock();
        _clock.Start();
        _stats.SetActive(true);
        Show();
        Activate();
    }

    public void CloseStats()
    {
        _stats.SetActive(false);
        _clock.Stop();
        Hide();
    }

    public void HandleNav(NavKey key)
    {
        switch (key)
        {
            case NavKey.B or NavKey.Menu or NavKey.View:
                _host.CloseStats();
                break;
            case NavKey.LB or NavKey.RB or NavKey.Left or NavKey.Right:
                SetPage(_page == 0 ? 1 : 0);
                break;
            case NavKey.Up:
                HandleScroll(-LineScroll);
                break;
            case NavKey.Down:
                HandleScroll(LineScroll);
                break;
        }
    }

    public void HandleScroll(double delta)
    {
        if (_page == 1)
        {
            AllPage.ScrollToVerticalOffset(AllPage.VerticalOffset + delta);
        }
    }

    /// <summary>Shows a snapshot. Public so screenshots can be rendered without the timer.</summary>
    internal FrameworkElement Render(StatsSnapshot snapshot, int page)
    {
        SetPage(page);
        UpdateClock();
        Apply(snapshot);
        return (FrameworkElement)((System.Windows.Controls.Viewbox)Content).Child;
    }

    private void Apply(StatsSnapshot s)
    {
        Loading.Visibility = Visibility.Collapsed;
        SubTitle.Text = s.Subtitle;

        CpuName.Text = s.CpuName;
        CpuPct.Text = StatsSnapshot.Percent(s.CpuLoad);
        CpuRing.Value = s.CpuLoad;
        CpuDetails.ItemsSource = s.CpuDetails;
        CpuSpark.Values = s.CpuHistory;
        CpuCores.ItemsSource = s.Cores;

        GpuName.Text = s.GpuName;
        GpuPct.Text = StatsSnapshot.Percent(s.GpuLoad);
        GpuRing.Value = s.GpuLoad;
        GpuDetails.ItemsSource = s.GpuDetails;
        GpuSpark.Values = s.GpuHistory;
        VramText.Text = s.VramText;
        VramBar.Value = s.VramPercent;

        MemPct.Text = StatsSnapshot.Percent(s.MemoryLoad);
        MemRing.Value = s.MemoryLoad;
        MemDetails.ItemsSource = s.MemoryDetails;
        MemSpark.Values = s.MemoryHistory;
        CommitText.Text = s.CommitText;
        CommitBar.Value = s.CommitPercent;

        Drives.ItemsSource = s.Drives;
        Nets.ItemsSource = s.Networks;
        WifiText.Text = s.WifiText;
        NetSpark.Values = s.NetworkHistory;
        NetPeak.Text = s.NetworkPeak;

        Fans.ItemsSource = s.Fans.Take(MaxFans).ToList();
        FansEmpty.Visibility = s.Fans.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        FansEmpty.Text = "No fan sensors yet. Motherboard fans need admin rights and the PawnIO driver.";
        Temps.ItemsSource = s.Temperatures.Take(MaxTemperatures).ToList();
        Procs.ItemsSource = s.Processes.Take(MaxProcesses).ToList();

        HintText.Text = s.Hint ?? "";
        HintBar.Visibility = s.Hint != null && _page == 0 ? Visibility.Visible : Visibility.Collapsed;

        ApplyAllSensors(s);
    }

    /// <summary>Rebinding resets the scroll position, so only rebuild the long list when needed and keep the offset.</summary>
    private void ApplyAllSensors(StatsSnapshot s)
    {
        int count = s.AllSensors.Sum(b => b.Groups.Sum(g => g.Rows.Count));
        if (_page != 1 && _sensorCount >= 0)
        {
            return;
        }

        double offset = AllPage.VerticalOffset;
        var columns = ColumnBalancer.Distribute(s.AllSensors, 3, b => 90 + b.Groups.Count * 30 + b.Groups.Sum(g => g.Rows.Count) * 26);
        AllCol0.ItemsSource = columns[0];
        AllCol1.ItemsSource = columns[1];
        AllCol2.ItemsSource = columns[2];
        if (count == _sensorCount)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => AllPage.ScrollToVerticalOffset(offset));
        }

        _sensorCount = count;
    }

    private void SetPage(int page)
    {
        _page = page;
        Overview.Visibility = page == 0 ? Visibility.Visible : Visibility.Collapsed;
        AllPage.Visibility = page == 1 ? Visibility.Visible : Visibility.Collapsed;
        if (page == 1)
        {
            HintBar.Visibility = Visibility.Collapsed;
        }

        var muted = (Brush)FindResource("MutedBrush");
        PageOverview.Foreground = page == 0 ? Brushes.White : muted;
        PageAll.Foreground = page == 1 ? Brushes.White : muted;
        PageOverview.TextDecorations = page == 0 ? TextDecorations.Underline : null;
        PageAll.TextDecorations = page == 1 ? TextDecorations.Underline : null;
    }

    private void UpdateClock() => Clock.Text = DateTime.Now.ToString("h:mm tt", CultureInfo.CurrentCulture);

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        NavKey? key = e.Key switch
        {
            Key.Escape or Key.Back or Key.S => NavKey.B,
            Key.Left => NavKey.Left,
            Key.Right => NavKey.Right,
            Key.Tab => NavKey.RB,
            Key.Up or Key.PageUp => NavKey.Up,
            Key.Down or Key.PageDown => NavKey.Down,
            _ => null,
        };
        if (key.HasValue)
        {
            e.Handled = true;
            HandleNav(key.Value);
        }
    }
}
