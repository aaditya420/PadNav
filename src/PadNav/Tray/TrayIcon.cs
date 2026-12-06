using System;
using System.Drawing;
using PadNav.Core;
using PadNav.Core.Diagnostics;
using PadNav.Core.Platform;
using PadNav.Overlay;
using Forms = System.Windows.Forms;

namespace PadNav.Tray;

/// <summary>Notification-area icon with the app menu (open, autostart, settings, log, exit).</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _autostart;

    public TrayIcon(OverlayHost overlay, Action exit, Action restartElevated)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open menu", null, (_, _) => overlay.OpenMenu());
        menu.Items.Add("System stats", null, (_, _) => overlay.OpenStats());
        menu.Items.Add(new Forms.ToolStripSeparator());

        _autostart = new Forms.ToolStripMenuItem("Start with Windows (as admin)", null, (_, _) => ToggleAutostart());
        menu.Items.Add(_autostart);
        if (!Autostart.IsElevated)
        {
            menu.Items.Add("Restart as admin", null, (_, _) => restartElevated());
        }

        menu.Items.Add("Edit tiles && settings (config.json)", null, (_, _) => OpenInNotepad(AppPaths.ConfigFile));
        menu.Items.Add("Open log", null, (_, _) => OpenInNotepad(AppPaths.LogFile));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit PadNav", null, (_, _) => exit());
        menu.Opening += (_, _) => _autostart.Checked = Autostart.IsInstalled();

        _icon = new Forms.NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = Autostart.IsElevated ? "PadNav (admin)" : "PadNav",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _icon.DoubleClick += (_, _) => overlay.OpenMenu();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private static void ToggleAutostart()
    {
        int result = Autostart.IsInstalled() ? Autostart.Uninstall() : Autostart.Install(Environment.ProcessPath!);
        if (result != 0)
        {
            Log.Info($"Autostart change did not complete (schtasks exit code {result})");
        }
    }

    private static void OpenInNotepad(string file) => ProcessLauncher.TryStart("notepad.exe", $"\"{file}\"");
}
