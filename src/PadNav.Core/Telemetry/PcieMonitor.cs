using System;
using System.Management;
using System.Runtime.InteropServices;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Telemetry;

/// <summary>GPU PCIe link state. Most GPUs narrow the link and drop its speed at idle to save power.</summary>
public sealed record PcieLink(int CurrentWidth, int MaxWidth, int CurrentGeneration, int MaxGeneration, int DeviceMaxGeneration, string Source)
{
    public bool IsReduced => CurrentWidth < MaxWidth || CurrentGeneration < MaxGeneration;

    /// <summary>"x16 Gen3 / x16 Gen3" (current / max for this system).</summary>
    public string Summary => $"x{CurrentWidth} Gen{CurrentGeneration} / x{MaxWidth} Gen{MaxGeneration}";
}

/// <summary>
/// Reads the GPU's PCIe link. NVIDIA: live values from NVML (ships with the driver).
/// Others: Windows device properties, refreshed every 30 s (they may only update on re-enumeration).
/// </summary>
public sealed class PcieMonitor : IDisposable
{
    private static readonly TimeSpan WindowsRefresh = TimeSpan.FromSeconds(30);
    private bool _nvmlTried, _nvmlReady;
    private IntPtr _device;
    private PcieLink? _windowsLink;
    private DateTime _windowsReadAt;

    public PcieLink? Read()
    {
        EnsureNvml();
        if (_nvmlReady)
        {
            var link = ReadNvml();
            if (link != null)
            {
                return link;
            }
        }

        if (_windowsLink == null || DateTime.UtcNow - _windowsReadAt > WindowsRefresh)
        {
            _windowsLink = ReadWindows();
            _windowsReadAt = DateTime.UtcNow;
        }

        return _windowsLink;
    }

    public void Dispose()
    {
        if (_nvmlReady)
        {
            _ = Nvml.Shutdown();
            _nvmlReady = false;
        }
    }

    private void EnsureNvml()
    {
        if (_nvmlTried)
        {
            return;
        }

        _nvmlTried = true;
        try
        {
            _nvmlReady = Nvml.Init() == 0 && Nvml.GetHandle(0, out _device) == 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            _nvmlReady = false; // not an NVIDIA system
        }
    }

    private PcieLink? ReadNvml()
    {
        if (Nvml.CurrentWidth(_device, out uint cw) != 0 || Nvml.MaxWidth(_device, out uint mw) != 0 ||
            Nvml.CurrentGeneration(_device, out uint cg) != 0 || Nvml.MaxGeneration(_device, out uint mg) != 0)
        {
            return null;
        }

        uint deviceMax = 0;
        try
        {
            _ = Nvml.DeviceMaxGeneration(_device, out deviceMax);
        }
        catch (EntryPointNotFoundException)
        {
            // Older drivers don't have this call.
        }

        return new PcieLink((int)cw, (int)mw, (int)cg, (int)mg, (int)deviceMax, "NVIDIA driver");
    }

    private static PcieLink? ReadWindows()
    {
        string[] keys =
        [
            "DEVPKEY_PciDevice_CurrentLinkWidth", "DEVPKEY_PciDevice_MaxLinkWidth",
            "DEVPKEY_PciDevice_CurrentLinkSpeed", "DEVPKEY_PciDevice_MaxLinkSpeed",
        ];
        try
        {
            PcieLink? best = null;
            using var query = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass = 'Display'");
            foreach (var item in query.Get())
            {
                using var device = (ManagementObject)item;
                using var input = device.GetMethodParameters("GetDeviceProperties");
                input["devicePropertyKeys"] = keys;
                using var output = device.InvokeMethod("GetDeviceProperties", input, null);
                if (output?["deviceProperties"] is not ManagementBaseObject[] properties)
                {
                    continue;
                }

                int[] values = new int[keys.Length];
                foreach (var property in properties)
                {
                    int index = Array.IndexOf(keys, property["KeyName"] as string);
                    if (index >= 0 && property["Data"] != null)
                    {
                        values[index] = Convert.ToInt32(property["Data"], System.Globalization.CultureInfo.InvariantCulture);
                    }
                }

                // Prefer the widest link: the discrete GPU rather than an integrated one.
                if (values[1] > 0 && (best == null || values[1] > best.MaxWidth))
                {
                    best = new PcieLink(values[0], values[1], values[2], values[3], values[3], "Windows");
                }
            }

            return best;
        }
        catch (ManagementException ex)
        {
            Log.Error("Could not read PCIe link from Windows", ex);
            return null;
        }
    }

    private static class Nvml
    {
        private const string Library = "nvml.dll";

        [DllImport(Library, EntryPoint = "nvmlInit_v2")]
        public static extern int Init();

        [DllImport(Library, EntryPoint = "nvmlShutdown")]
        public static extern int Shutdown();

        [DllImport(Library, EntryPoint = "nvmlDeviceGetHandleByIndex_v2")]
        public static extern int GetHandle(uint index, out IntPtr device);

        [DllImport(Library, EntryPoint = "nvmlDeviceGetCurrPcieLinkGeneration")]
        public static extern int CurrentGeneration(IntPtr device, out uint generation);

        [DllImport(Library, EntryPoint = "nvmlDeviceGetMaxPcieLinkGeneration")]
        public static extern int MaxGeneration(IntPtr device, out uint generation);

        [DllImport(Library, EntryPoint = "nvmlDeviceGetGpuMaxPcieLinkGeneration")]
        public static extern int DeviceMaxGeneration(IntPtr device, out uint generation);

        [DllImport(Library, EntryPoint = "nvmlDeviceGetCurrPcieLinkWidth")]
        public static extern int CurrentWidth(IntPtr device, out uint width);

        [DllImport(Library, EntryPoint = "nvmlDeviceGetMaxPcieLinkWidth")]
        public static extern int MaxWidth(IntPtr device, out uint width);
    }
}
