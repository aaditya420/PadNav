using System;
using System.Globalization;
using System.IO;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Input.Routing;

/// <summary>
/// Optional troubleshooting aid: while a flag file exists, every change in controller state is logged
/// together with the foreground process. Create %LOCALAPPDATA%\PadNav\debug-input to turn it on.
/// </summary>
public sealed class InputDebugLog
{
    private const double FlagCheckInterval = 2;
    private readonly string? _flagFile;
    private bool _enabled;
    private double _nextCheck;
    private string _last = "";

    public InputDebugLog(string? flagFile) => _flagFile = flagFile;

    public static InputDebugLog Disabled { get; } = new(null);

    public void Record(PadState state, double time, string foregroundProcess, bool overlayOpen)
    {
        if (_flagFile == null)
        {
            return;
        }

        if (time >= _nextCheck)
        {
            _enabled = File.Exists(_flagFile);
            _nextCheck = time + FlagCheckInterval;
        }

        if (!_enabled)
        {
            return;
        }

        string summary = state.Connected
            ? string.Format(CultureInfo.InvariantCulture, "btn=0x{0:X5} L=({1:0.00},{2:0.00}) R=({3:0.00},{4:0.00}) T=({5:0.00},{6:0.00})",
                (uint)state.Buttons, state.LX, state.LY, state.RX, state.RY, state.LT, state.RT)
            : "disconnected";
        if (string.Equals(summary, _last, StringComparison.Ordinal))
        {
            return;
        }

        _last = summary;
        Log.Info($"PAD {summary} fg={foregroundProcess} overlay={overlayOpen}");
    }
}
