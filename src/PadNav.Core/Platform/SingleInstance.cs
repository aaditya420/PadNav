using System;
using System.Threading;

namespace PadNav.Core.Platform;

/// <summary>Makes sure only one PadNav runs per Windows session.</summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\PadNav_Instance";
    private readonly Mutex? _mutex;
    private bool _owned;

    private SingleInstance(Mutex? mutex, bool owned)
    {
        _mutex = mutex;
        _owned = owned;
    }

    public bool IsFirstInstance => _owned;

    /// <param name="waitForPrevious">How long to wait for a previous instance to exit (used when relaunching).</param>
    public static SingleInstance Acquire(TimeSpan waitForPrevious)
    {
        try
        {
            var mutex = new Mutex(initiallyOwned: true, MutexName, out bool created);
            if (!created && waitForPrevious > TimeSpan.Zero)
            {
                try
                {
                    created = mutex.WaitOne(waitForPrevious);
                }
                catch (AbandonedMutexException)
                {
                    created = true; // previous instance died without releasing it
                }
            }

            return new SingleInstance(mutex, created);
        }
        catch (UnauthorizedAccessException)
        {
            return new SingleInstance(null, false); // an elevated instance owns it
        }
    }

    /// <summary>Waits until no instance holds the mutex (e.g. after asking it to exit).</summary>
    public static bool WaitForExit(TimeSpan timeout)
    {
        try
        {
            using var mutex = Mutex.OpenExisting(MutexName);
            try
            {
                if (mutex.WaitOne(timeout))
                {
                    mutex.ReleaseMutex();
                    return true;
                }

                return false;
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            return true; // nobody running
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Lets go of the mutex early so a relaunched instance can take over.</summary>
    public void Release()
    {
        if (!_owned || _mutex == null)
        {
            return;
        }

        _mutex.ReleaseMutex();
        _owned = false;
    }

    public void Dispose()
    {
        Release();
        _mutex?.Dispose();
    }
}
