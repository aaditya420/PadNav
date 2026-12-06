using System;
using System.Runtime.InteropServices;
using PadNav.Core.Native;

namespace PadNav.Core.Input;

/// <summary>Synthesizes real input with SendInput. Pointer moves are absolute, so Windows' pointer acceleration doesn't apply.</summary>
public sealed class Win32InputSink : IInputSink
{
    private static readonly int InputSize = Marshal.SizeOf<User32.INPUT>();

    /// <summary>Tag on every injected event ("PADV") so it can be told apart from real input.</summary>
    private static readonly IntPtr Marker = 0x50414456;

    public ScreenBounds VirtualScreen => new(
        User32.GetSystemMetrics(User32.SM_XVIRTUALSCREEN),
        User32.GetSystemMetrics(User32.SM_YVIRTUALSCREEN),
        Math.Max(2, User32.GetSystemMetrics(User32.SM_CXVIRTUALSCREEN)),
        Math.Max(2, User32.GetSystemMetrics(User32.SM_CYVIRTUALSCREEN)));

    public (int X, int Y) GetCursorPosition()
    {
        User32.GetCursorPos(out var p);
        return (p.X, p.Y);
    }

    public void MoveCursorTo(int x, int y)
    {
        var screen = VirtualScreen;
        int nx = (int)Math.Round((x - screen.Left) * 65535.0 / (screen.Width - 1));
        int ny = (int)Math.Round((y - screen.Top) * 65535.0 / (screen.Height - 1));
        Send(Mouse(User32.MOUSEEVENTF_MOVE | User32.MOUSEEVENTF_ABSOLUTE | User32.MOUSEEVENTF_VIRTUALDESK, nx, ny));
    }

    public void SetMouseButton(MouseButton button, bool down)
    {
        uint flags = button switch
        {
            MouseButton.Left => down ? User32.MOUSEEVENTF_LEFTDOWN : User32.MOUSEEVENTF_LEFTUP,
            MouseButton.Right => down ? User32.MOUSEEVENTF_RIGHTDOWN : User32.MOUSEEVENTF_RIGHTUP,
            _ => down ? User32.MOUSEEVENTF_MIDDLEDOWN : User32.MOUSEEVENTF_MIDDLEUP,
        };
        Send(Mouse(flags));
    }

    public void Wheel(int delta, bool horizontal) =>
        Send(Mouse(horizontal ? User32.MOUSEEVENTF_HWHEEL : User32.MOUSEEVENTF_WHEEL, data: delta));

    public void KeyDown(ushort virtualKey) => Send(Key(virtualKey, up: false));

    public void KeyUp(ushort virtualKey) => Send(Key(virtualKey, up: true));

    public void Tap(ushort virtualKey) => Send(Key(virtualKey, up: false), Key(virtualKey, up: true));

    public void Chord(params ushort[] virtualKeys)
    {
        var inputs = new User32.INPUT[virtualKeys.Length * 2];
        for (int i = 0; i < virtualKeys.Length; i++)
        {
            inputs[i] = Key(virtualKeys[i], up: false);
            inputs[^(i + 1)] = Key(virtualKeys[i], up: true);
        }

        Send(inputs);
    }

    private static void Send(params User32.INPUT[] inputs) => User32.SendInput((uint)inputs.Length, inputs, InputSize);

    private static User32.INPUT Mouse(uint flags, int dx = 0, int dy = 0, int data = 0) => new()
    {
        type = User32.INPUT_MOUSE,
        U = new User32.InputUnion
        {
            mi = new User32.MOUSEINPUT { dx = dx, dy = dy, mouseData = data, dwFlags = flags, dwExtraInfo = Marker },
        },
    };

    private static User32.INPUT Key(ushort vk, bool up)
    {
        uint flags = up ? User32.KEYEVENTF_KEYUP : 0;
        if (VirtualKeys.IsExtended(vk))
        {
            flags |= User32.KEYEVENTF_EXTENDEDKEY;
        }

        return new User32.INPUT
        {
            type = User32.INPUT_KEYBOARD,
            U = new User32.InputUnion
            {
                ki = new User32.KEYBDINPUT { wVk = vk, wScan = (ushort)User32.MapVirtualKey(vk, 0), dwFlags = flags, dwExtraInfo = Marker },
            },
        };
    }
}
