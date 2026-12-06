using System;

namespace PadNav.Core.Input;

/// <summary>Navigation commands sent to the overlay (menu / stats screen).</summary>
public enum NavKey
{
    Up,
    Down,
    Left,
    Right,
    A,
    B,
    X,
    Y,
    LB,
    RB,
    LT,
    RT,
    View,
    Menu,
    LS,
    RS,
}

public enum MouseButton
{
    Left,
    Right,
    Middle,
}

/// <summary>Physical-pixel rectangle of the whole virtual desktop.</summary>
public readonly record struct ScreenBounds(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width - 1;

    public int Bottom => Top + Height - 1;
}

/// <summary>Where synthesized mouse and keyboard input goes (Win32 SendInput in the app, a recorder in tests).</summary>
public interface IInputSink
{
    ScreenBounds VirtualScreen { get; }

    (int X, int Y) GetCursorPosition();

    void MoveCursorTo(int x, int y);

    void SetMouseButton(MouseButton button, bool down);

    void Wheel(int delta, bool horizontal);

    void KeyDown(ushort virtualKey);

    void KeyUp(ushort virtualKey);

    void Tap(ushort virtualKey);

    /// <summary>Press keys in order, release them in reverse (e.g. Win+Tab).</summary>
    void Chord(params ushort[] virtualKeys);
}

/// <summary>The on-screen overlay as seen from the input thread. Implementations must be thread-safe.</summary>
public interface IOverlay
{
    /// <summary>True while the menu or stats screen is showing.</summary>
    bool IsOpen { get; }

    void ToggleMenu();

    void Navigate(NavKey key);

    void Scroll(double delta);

    void ToggleKeyboard();

    void Notify(string message, string glyph);
}

/// <summary>Information about the window in front.</summary>
public sealed record ForegroundInfo(IntPtr Window, uint ProcessId, string ProcessName, string ProcessPath, bool Fullscreen, bool IsGame, bool IsRemoteApp)
{
    public static ForegroundInfo None { get; } = new(IntPtr.Zero, 0, "", "", false, false, false);
}

public interface IForegroundSource
{
    ForegroundInfo Current { get; }

    /// <summary>Raised when a different process comes to the front.</summary>
    event Action? ProcessChanged;
}

public interface IHaptics
{
    void Pulse(int count, float strength, int milliseconds);
}
