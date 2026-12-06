using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Input;

/// <summary>
/// Polls XInput at ~120 Hz on a background thread, merges all connected controllers into one
/// <see cref="PadState"/> and hands it to a callback together with the elapsed time.
/// </summary>
public sealed class ControllerService : IHaptics, IDisposable
{
    private const int MaxControllers = 4;
    private const double ProbeIntervalSeconds = 1.5; // polling empty slots is slow, so probe them occasionally
    private const float TriggerPress = 0.55f;
    private const float TriggerRelease = 0.35f;

    private readonly Action<PadState, double> _onTick;
    private readonly bool[] _connected = new bool[MaxControllers];
    private readonly double[] _nextProbe = new double[MaxControllers];
    private Thread? _thread;
    private volatile bool _running;
    private volatile int _activeSlot = -1;
    private bool _useGuideEntryPoint = true;
    private bool _ltDown;
    private bool _rtDown;

    public ControllerService(Action<PadState, double> onTick) => _onTick = onTick;

    public event Action<bool>? ConnectionChanged;

    public bool RumbleEnabled { get; set; } = true;

    public bool IsConnected => _activeSlot >= 0;

    public void Start()
    {
        BatteryReader.WarmUp();
        _running = true;
        _thread = new Thread(Loop) { IsBackground = true, Name = "PadNav XInput", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public void Pulse(int count, float strength, int milliseconds)
    {
        int slot = _activeSlot;
        if (!RumbleEnabled || slot < 0)
        {
            return;
        }

        ushort speed = (ushort)(Math.Clamp(strength, 0f, 1f) * ushort.MaxValue);
        _ = Task.Run(async () =>
        {
            for (int i = 0; i < count; i++)
            {
                var on = new XInput.XINPUT_VIBRATION { wLeftMotorSpeed = speed, wRightMotorSpeed = speed };
                _ = XInput.XInputSetState(slot, ref on);
                await Task.Delay(milliseconds).ConfigureAwait(false);
                var off = new XInput.XINPUT_VIBRATION();
                _ = XInput.XInputSetState(slot, ref off);
                if (i < count - 1)
                {
                    await Task.Delay(90).ConfigureAwait(false);
                }
            }
        });
    }

    /// <summary>Human-readable battery state, e.g. "Battery 80%".</summary>
    public string BatteryText() => BatteryReader.Describe(_activeSlot);

    public void Dispose()
    {
        _running = false;
        _thread?.Join(500);
    }

    private void Loop()
    {
        _ = WinMM.timeBeginPeriod(1);
        try
        {
            var clock = Stopwatch.StartNew();
            double last = 0;
            bool wasConnected = false;
            while (_running)
            {
                double now = clock.Elapsed.TotalSeconds;
                double dt = Math.Clamp(now - last, 0, 0.05);
                last = now;

                var state = Read(now);
                if (state.Connected != wasConnected)
                {
                    wasConnected = state.Connected;
                    Log.Info(state.Connected ? $"Controller connected (slot {state.Slot})" : "Controller disconnected");
                    ConnectionChanged?.Invoke(state.Connected);
                }

                try
                {
                    _onTick(state, dt);
                }
                catch (Exception ex)
                {
                    Log.Error("Input tick failed", ex);
                }

                Thread.Sleep(state.Connected ? 8 : 150);
            }
        }
        finally
        {
            _ = WinMM.timeEndPeriod(1);
        }
    }

    private PadState Read(double now)
    {
        var merged = new PadState { Slot = -1 };
        float bestLeft = -1, bestRight = -1;

        for (int slot = 0; slot < MaxControllers; slot++)
        {
            if (!_connected[slot] && now < _nextProbe[slot])
            {
                continue;
            }

            if (GetState(slot, out var raw) != XInput.ERROR_SUCCESS)
            {
                _connected[slot] = false;
                _nextProbe[slot] = now + ProbeIntervalSeconds;
                continue;
            }

            _connected[slot] = true;
            if (!merged.Connected)
            {
                merged.Connected = true;
                merged.Slot = slot;
            }

            var g = raw.Gamepad;
            merged.Buttons |= (Btn)g.wButtons;
            merged.LT = Math.Max(merged.LT, g.bLeftTrigger / 255f);
            merged.RT = Math.Max(merged.RT, g.bRightTrigger / 255f);

            float lx = Normalize(g.sThumbLX), ly = Normalize(g.sThumbLY);
            float rx = Normalize(g.sThumbRX), ry = Normalize(g.sThumbRY);
            if (lx * lx + ly * ly > bestLeft)
            {
                bestLeft = lx * lx + ly * ly;
                merged.LX = lx;
                merged.LY = ly;
            }

            if (rx * rx + ry * ry > bestRight)
            {
                bestRight = rx * rx + ry * ry;
                merged.RX = rx;
                merged.RY = ry;
            }
        }

        // Triggers become buttons, with hysteresis so a half-pull doesn't flicker.
        _ltDown = merged.LT > (_ltDown ? TriggerRelease : TriggerPress);
        _rtDown = merged.RT > (_rtDown ? TriggerRelease : TriggerPress);
        if (_ltDown)
        {
            merged.Buttons |= Btn.LT;
        }

        if (_rtDown)
        {
            merged.Buttons |= Btn.RT;
        }

        _activeSlot = merged.Slot;
        return merged;
    }

    private int GetState(int slot, out XInput.XINPUT_STATE state)
    {
        if (_useGuideEntryPoint)
        {
            try
            {
                return XInput.XInputGetStateEx(slot, out state);
            }
            catch (EntryPointNotFoundException)
            {
                _useGuideEntryPoint = false;
            }
        }

        return XInput.XInputGetState(slot, out state);
    }

    private static float Normalize(short value) => Math.Clamp(value / 32767f, -1f, 1f);
}
