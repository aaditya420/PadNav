using System;
using PadNav.Core.Configuration;

namespace PadNav.Core.Input.Routing;

/// <summary>Turns stick deflection into pointer movement and wheel scrolling.</summary>
public sealed class MouseEmulator
{
    private const double ScrollDeadzone = 0.2;
    private const int WheelChunk = 30; // send partial notches for smooth scrolling (120 = one notch)

    private readonly AppConfig _config;
    private readonly IInputSink _sink;
    private double _x, _y, _wheelV, _wheelH;
    private int _lastX, _lastY;
    private bool _tracking;

    public MouseEmulator(AppConfig config, IInputSink sink)
    {
        _config = config;
        _sink = sink;
    }

    /// <summary>Pixels per second for a given stick magnitude (0–1), after deadzone and response curve.</summary>
    public double SpeedFor(double magnitude, bool precise)
    {
        double deadzone = _config.StickDeadzone;
        if (magnitude <= deadzone)
        {
            return 0;
        }

        double n = Math.Min(1, (magnitude - deadzone) / (1 - deadzone));
        return _config.CursorSpeed * Math.Pow(n, _config.CursorCurve) * (precise ? _config.PrecisionFactor : 1);
    }

    public void Move(float stickX, float stickY, bool precise, double deltaTime)
    {
        double magnitude = Math.Sqrt(stickX * stickX + stickY * stickY);
        double speed = SpeedFor(magnitude, precise);
        if (speed <= 0)
        {
            _tracking = false;
            return;
        }

        var (cx, cy) = _sink.GetCursorPosition();
        // Resync when the real mouse moved the pointer since our last move.
        if (!_tracking || Math.Abs(cx - _lastX) > 1 || Math.Abs(cy - _lastY) > 1)
        {
            _x = _lastX = cx;
            _y = _lastY = cy;
            _tracking = true;
        }

        var screen = _sink.VirtualScreen;
        _x = Math.Clamp(_x + stickX / magnitude * speed * deltaTime, screen.Left, screen.Right);
        _y = Math.Clamp(_y - stickY / magnitude * speed * deltaTime, screen.Top, screen.Bottom);

        int ix = (int)Math.Round(_x), iy = (int)Math.Round(_y);
        if (ix != _lastX || iy != _lastY)
        {
            _sink.MoveCursorTo(ix, iy);
            _lastX = ix;
            _lastY = iy;
        }
    }

    public void Scroll(float stickX, float stickY, double deltaTime)
    {
        double vertical = WheelRate(stickY) * (_config.InvertScroll ? -1 : 1);
        double horizontal = WheelRate(stickX);
        _wheelV = vertical == 0 ? 0 : _wheelV + vertical * deltaTime * 120;
        _wheelH = horizontal == 0 ? 0 : _wheelH + horizontal * deltaTime * 120;
        Flush(ref _wheelV, horizontal: false);
        Flush(ref _wheelH, horizontal: true);
    }

    public void Reset()
    {
        _tracking = false;
        _wheelV = _wheelH = 0;
    }

    /// <summary>Applies a deadzone and rescales the rest of the range to 0–1 (sign preserved).</summary>
    public static double ApplyDeadzone(float value, double deadzone)
    {
        double a = Math.Abs(value);
        return a < deadzone ? 0 : Math.Sign(value) * (a - deadzone) / (1 - deadzone);
    }

    private double WheelRate(float value)
    {
        double n = ApplyDeadzone(value, ScrollDeadzone);
        return n == 0 ? 0 : Math.Sign(n) * _config.ScrollSpeed * (0.12 + 0.88 * n * n);
    }

    private void Flush(ref double accumulated, bool horizontal)
    {
        if (Math.Abs(accumulated) < WheelChunk)
        {
            return;
        }

        int delta = (int)accumulated;
        _sink.Wheel(delta, horizontal);
        accumulated -= delta;
    }
}
