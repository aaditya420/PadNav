using System;
using System.ComponentModel;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using PadNav.Core.Diagnostics;
using PadNav.Core.Native;

namespace PadNav.Core.Platform;

/// <summary>Commands another PadNav process can send to the running one.</summary>
public enum RemoteCommand
{
    OpenMenu,
    OpenStats,
    Exit,
}

/// <summary>
/// Named kernel events that let "PadNav.exe --menu/--stats/--exit" drive the running instance,
/// even when that instance is elevated (a low-integrity label lets non-admin callers signal).
/// </summary>
public sealed class CommandChannel : IDisposable
{
    private const string Prefix = @"Local\PadNav_";

    // Everyone: full access; mandatory label: low integrity, no-write-up.
    private const string Sddl = "D:(A;;GA;;;WD)S:(ML;;NW;;;LW)";

    private static readonly RemoteCommand[] Commands = Enum.GetValues<RemoteCommand>();

    private readonly WaitHandle[] _handles;
    private readonly ManualResetEvent _stop = new(false);
    private readonly Thread _thread;
    private volatile bool _running = true;

    public CommandChannel()
    {
        _handles = new WaitHandle[Commands.Length + 1];
        for (int i = 0; i < Commands.Length; i++)
        {
            _handles[i] = CreateEvent(Commands[i]);
        }

        _handles[^1] = _stop;
        _thread = new Thread(Listen) { IsBackground = true, Name = "PadNav commands" };
        _thread.Start();
    }

    public event Action<RemoteCommand>? CommandReceived;

    /// <summary>Signals the running instance. Returns false if none is listening.</summary>
    public static bool Send(RemoteCommand command)
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(Prefix + command);
            return handle.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        _running = false;
        _stop.Set();
        _thread.Join(500);
        foreach (var handle in _handles)
        {
            handle.Dispose();
        }
    }

    private static WaitHandle CreateEvent(RemoteCommand command)
    {
        if (!Kernel32.ConvertStringSecurityDescriptorToSecurityDescriptorW(Sddl, 1, out var descriptor, out _))
        {
            throw new Win32Exception();
        }

        try
        {
            var attributes = new Kernel32.SECURITY_ATTRIBUTES
            {
                nLength = System.Runtime.InteropServices.Marshal.SizeOf<Kernel32.SECURITY_ATTRIBUTES>(),
                lpSecurityDescriptor = descriptor,
            };
            IntPtr handle = Kernel32.CreateEventW(ref attributes, false, false, Prefix + command);
            if (handle == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            return new NativeEvent(handle);
        }
        finally
        {
            Kernel32.LocalFree(descriptor);
        }
    }

    private void Listen()
    {
        while (_running)
        {
            int index = WaitHandle.WaitAny(_handles);
            if (!_running || index == _handles.Length - 1)
            {
                return;
            }

            try
            {
                CommandReceived?.Invoke(Commands[index]);
            }
            catch (Exception ex)
            {
                Log.Error("Command handler failed", ex);
            }
        }
    }

    private sealed class NativeEvent : WaitHandle
    {
        public NativeEvent(IntPtr handle) => SafeWaitHandle = new SafeWaitHandle(handle, ownsHandle: true);
    }
}
