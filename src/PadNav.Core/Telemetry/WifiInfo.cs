using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace PadNav.Core.Telemetry;

/// <summary>Wi-Fi link details from <c>netsh wlan show interfaces</c>: network, signal, link rate, band, channel.</summary>
public static partial class WifiInfo
{
    public static string Read(bool hideNetworkName)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("netsh.exe", "wlan show interfaces")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            });
            if (process == null)
            {
                return "";
            }

            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(3000);
            return Summarize(output, hideNetworkName);
        }
        catch (Win32Exception)
        {
            return "";
        }
    }

    /// <summary>Turns netsh output into one line (exposed for tests).</summary>
    public static string Summarize(string netshOutput, bool hideNetworkName)
    {
        string Field(string key)
        {
            var match = Regex.Match(netshOutput, $@"^\s*{Regex.Escape(key)}\s*:\s*(.+)$", RegexOptions.Multiline);
            return match.Success ? match.Groups[1].Value.Trim() : "";
        }

        string state = Field("State");
        if (state.Length > 0 && !state.Equals("connected", StringComparison.OrdinalIgnoreCase))
        {
            return $"Wi-Fi {state}";
        }

        var parts = new List<string>();
        string ssid = Field("SSID");
        if (ssid.Length > 0)
        {
            parts.Add(hideNetworkName ? "connected" : ssid);
        }

        string signal = Field("Signal");
        if (signal.Length > 0)
        {
            parts.Add($"signal {signal}");
        }

        string receive = Field("Receive rate (Mbps)"), transmit = Field("Transmit rate (Mbps)");
        if (receive.Length > 0)
        {
            parts.Add($"{receive}/{transmit} Mbps link");
        }

        string band = Field("Band"), channel = Field("Channel");
        if (band.Length > 0 || channel.Length > 0)
        {
            parts.Add(Whitespace().Replace($"{band} ch {channel}", " ").Trim());
        }

        string radio = Field("Radio type");
        if (radio.Length > 0)
        {
            parts.Add(radio);
        }

        return parts.Count > 0 ? "Wi-Fi  " + string.Join("  ·  ", parts) : "";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
