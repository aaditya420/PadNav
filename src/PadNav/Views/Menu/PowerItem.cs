using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Threading;
using PadNav.Core;
using PadNav.Core.Platform;
using PadNav.Overlay;

namespace PadNav.Views.Menu;

/// <summary>One action on the Power tab. Risky actions need A pressed twice.</summary>
internal sealed record PowerItem(string Title, string Glyph, Action Run, bool NeedsConfirmation, Brush IconBrush)
{
    public const string ConfirmHint = "Press A twice";
    public const string ConfirmPrompt = "Press A again to confirm";

    public string Hint => NeedsConfirmation ? ConfirmHint : "";

    /// <summary>The Power tab's actions, bound to <paramref name="host"/>.</summary>
    public static IReadOnlyList<PowerItem> Create(IMenuHost host, Brush normal, Brush warning, Brush danger) =>
    [
        new("Close app", Glyphs.Close, () =>
        {
            var window = host.PreviousWindow;
            host.CloseAll(restoreFocus: false);
            PowerActions.CloseWindow(window);
        }, true, warning),
        new("Sleep", Glyphs.Sleep, () =>
        {
            host.CloseAll(restoreFocus: false);
            After(TimeSpan.FromMilliseconds(400), PowerActions.Sleep);
        }, false, normal),
        new("Screen off", Glyphs.ScreenOff, () =>
        {
            host.CloseAll(restoreFocus: true);
            After(TimeSpan.FromMilliseconds(700), PowerActions.ScreenOff); // let the button release settle first
        }, false, normal),
        new("Lock", Glyphs.Lock, () =>
        {
            host.CloseAll(restoreFocus: false);
            PowerActions.Lock();
        }, false, normal),
        new("Restart", Glyphs.Restart, PowerActions.Restart, true, danger),
        new("Shut down", Glyphs.Power, PowerActions.ShutDown, true, danger),
        new("Sign out", Glyphs.SignOut, PowerActions.SignOut, true, danger),
    ];

    private static void After(TimeSpan delay, Action action)
    {
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
    }
}
