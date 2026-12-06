using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PadNav.Core.Configuration;
using PadNav.Core.Diagnostics;
using PadNav.Core.Telemetry;
using PadNav.Overlay;
using PadNav.Views;

namespace PadNav.Tools;

/// <summary>
/// <c>PadNav.exe --render-screenshots &lt;folder&gt;</c>: renders the menu and stats screens off-screen to PNGs
/// for the README, using sample data so no details of the machine are published.
/// </summary>
internal static class ScreenshotRenderer
{
    private const int Width = 1920;
    private const int Height = 1080;
    private static readonly Color Backdrop = Color.FromRgb(0x06, 0x08, 0x0B);

    public static int Render(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var config = new AppConfig { HideIdentifiers = true };

            var menu = new MenuWindow(new PreviewHost(), config);
            Save(menu.PrepareForScreenshot(), Path.Combine(folder, "menu.png"));

            using var stats = new StatsService(config);
            var snapshot = DemoSnapshot.Create();
            var window = new StatsWindow(new PreviewHost(), stats);
            Save(window.Render(snapshot, page: 0), Path.Combine(folder, "stats.png"));
            Save(window.Render(snapshot, page: 1), Path.Combine(folder, "stats-sensors.png"));
            return 0;
        }
        catch (Exception ex)
        {
            Log.Error("Screenshot rendering failed", ex);
            return 1;
        }
    }

    private static void Save(FrameworkElement root, string path)
    {
        root.Measure(new Size(Width, Height));
        root.Arrange(new Rect(0, 0, Width, Height));
        root.UpdateLayout();

        var content = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        content.Render(root);

        // Flatten onto an opaque backdrop (the menu is slightly see-through on screen).
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Backdrop), null, new Rect(0, 0, Width, Height));
            dc.DrawImage(content, new Rect(0, 0, Width, Height));
        }

        var flattened = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        flattened.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(flattened));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>Static values for the header; actions do nothing.</summary>
    private sealed class PreviewHost : IMenuHost, IStatsHost
    {
        public string ModeText => "Mouse mode";

        public bool IsGameMode => false;

        public string ControllerStatus => "Battery 80%";

        public IntPtr PreviousWindow => IntPtr.Zero;

        public string PreviousWindowTitle => "";

        public void Launch(TileConfig tile)
        {
        }

        public void OpenStats()
        {
        }

        public void CloseAll(bool restoreFocus)
        {
        }

        public void Notify(string message, string glyph)
        {
        }

        public void CloseStats()
        {
        }
    }
}
