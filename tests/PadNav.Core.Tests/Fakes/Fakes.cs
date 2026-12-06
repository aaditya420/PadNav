using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PadNav.Core.Diagnostics;
using PadNav.Core.Input;

namespace PadNav.Core.Tests.Fakes;

internal static class TestSetup
{
    /// <summary>Keep tests from writing to the real log file.</summary>
    [ModuleInitializer]
    internal static void DisableLogging() => Log.Configure(null);
}

/// <summary>Records every synthesized input as a readable string, e.g. "tap:VolumeUp" or "mouse:Left:down".</summary>
internal sealed class RecordingSink : IInputSink
{
    private static readonly Dictionary<ushort, string> KeyNames = new()
    {
        [VirtualKeys.Back] = "Back",
        [VirtualKeys.Tab] = "Tab",
        [VirtualKeys.Return] = "Enter",
        [VirtualKeys.Shift] = "Shift",
        [VirtualKeys.Alt] = "Alt",
        [VirtualKeys.Escape] = "Esc",
        [VirtualKeys.Left] = "Left",
        [VirtualKeys.Up] = "Up",
        [VirtualKeys.Right] = "Right",
        [VirtualKeys.Down] = "Down",
        [VirtualKeys.LWin] = "Win",
        [VirtualKeys.D] = "D",
        [VirtualKeys.BrowserBack] = "BrowserBack",
        [VirtualKeys.VolumeMute] = "Mute",
        [VirtualKeys.VolumeDown] = "VolumeDown",
        [VirtualKeys.VolumeUp] = "VolumeUp",
        [VirtualKeys.MediaNext] = "Next",
        [VirtualKeys.MediaPrevious] = "Previous",
        [VirtualKeys.MediaPlayPause] = "PlayPause",
    };

    public List<string> Events { get; } = [];

    public (int X, int Y) Cursor { get; set; } = (960, 540);

    public ScreenBounds VirtualScreen { get; set; } = new(0, 0, 1920, 1080);

    public (int X, int Y) GetCursorPosition() => Cursor;

    public void MoveCursorTo(int x, int y)
    {
        Cursor = (x, y);
        Events.Add($"move:{x},{y}");
    }

    public void SetMouseButton(MouseButton button, bool down) => Events.Add($"mouse:{button}:{(down ? "down" : "up")}");

    public void Wheel(int delta, bool horizontal) => Events.Add($"wheel:{(horizontal ? "h" : "v")}:{delta}");

    public void KeyDown(ushort virtualKey) => Events.Add($"down:{Name(virtualKey)}");

    public void KeyUp(ushort virtualKey) => Events.Add($"up:{Name(virtualKey)}");

    public void Tap(ushort virtualKey) => Events.Add($"tap:{Name(virtualKey)}");

    public void Chord(params ushort[] virtualKeys) => Events.Add("chord:" + string.Join("+", Array.ConvertAll(virtualKeys, Name)));

    private static string Name(ushort vk) => KeyNames.TryGetValue(vk, out var name) ? name : $"0x{vk:X2}";
}

internal sealed class FakeOverlay : IOverlay
{
    public bool IsOpen { get; set; }

    public int ToggleCount { get; private set; }

    public List<NavKey> Navigated { get; } = [];

    public List<string> Notifications { get; } = [];

    public int KeyboardToggles { get; private set; }

    public double Scrolled { get; private set; }

    public void ToggleMenu()
    {
        ToggleCount++;
        IsOpen = !IsOpen;
    }

    public void Navigate(NavKey key) => Navigated.Add(key);

    public void Scroll(double delta) => Scrolled += delta;

    public void ToggleKeyboard() => KeyboardToggles++;

    public void Notify(string message, string glyph) => Notifications.Add(message);
}

internal sealed class FakeForeground : IForegroundSource
{
    public ForegroundInfo Current { get; private set; } = new(1, 100, "explorer", @"C:\Windows\explorer.exe", false, false, false);

    public event Action? ProcessChanged;

    public void Switch(ForegroundInfo info)
    {
        Current = info;
        ProcessChanged?.Invoke();
    }

    public static ForegroundInfo Game { get; } = new(2, 200, "somegame", @"D:\Games\somegame.exe", true, true, false);

    public static ForegroundInfo RemoteApp { get; } = new(3, 300, "chrome", @"C:\Chrome\chrome.exe", true, false, true);

    public static ForegroundInfo Browser { get; } = new(4, 400, "chrome", @"C:\Chrome\chrome.exe", false, false, false);
}

/// <summary>Drives an <see cref="PadNav.Core.Input.Routing.InputRouter"/> tick by tick with readable helpers.</summary>
internal sealed class PadDriver
{
    public const double Tick = 0.008;
    private readonly Action<PadState, double> _tick;
    private PadState _state = new() { Connected = true };

    public PadDriver(Action<PadState, double> tick) => _tick = tick;

    public PadDriver Press(Btn buttons)
    {
        _state.Buttons |= buttons;
        _tick(_state, Tick);
        return this;
    }

    public PadDriver Release(Btn buttons)
    {
        _state.Buttons &= ~buttons;
        _tick(_state, Tick);
        return this;
    }

    public PadDriver Tap(Btn buttons) => Press(buttons).Release(buttons);

    public PadDriver Stick(float lx, float ly)
    {
        _state.LX = lx;
        _state.LY = ly;
        _tick(_state, Tick);
        return this;
    }

    /// <summary>Keep the current state for <paramref name="seconds"/>.</summary>
    public PadDriver Hold(double seconds)
    {
        for (double t = 0; t < seconds; t += Tick)
        {
            _tick(_state, Tick);
        }

        return this;
    }
}
