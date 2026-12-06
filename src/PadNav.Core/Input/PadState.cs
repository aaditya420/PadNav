using System;

namespace PadNav.Core.Input;

/// <summary>Controller buttons. Values match XInput's wButtons; LT/RT are virtual buttons derived from the triggers.</summary>
[Flags]
public enum Btn : uint
{
    None = 0,
    Up = 0x1,
    Down = 0x2,
    Left = 0x4,
    Right = 0x8,
    Menu = 0x10,
    View = 0x20,
    LS = 0x40,
    RS = 0x80,
    LB = 0x100,
    RB = 0x200,
    Guide = 0x400,
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000,
    LT = 0x10000,
    RT = 0x20000,

    DPad = Up | Down | Left | Right,
}

/// <summary>A snapshot of one controller: buttons plus normalised sticks (-1..1) and triggers (0..1).</summary>
public struct PadState
{
    public bool Connected { get; set; }

    public int Slot { get; set; }

    public Btn Buttons { get; set; }

    public float LT { get; set; }

    public float RT { get; set; }

    public float LX { get; set; }

    public float LY { get; set; }

    public float RX { get; set; }

    public float RY { get; set; }

    public readonly bool Has(Btn button) => (Buttons & button) != 0;
}
