using System;
using System.Globalization;
using System.IO;

namespace PadNav.Core.Diagnostics;

/// <summary>Tiny thread-safe file logger with size-based rotation. Never throws.</summary>
public static class Log
{
    private const long MaxBytes = 1_000_000;
    private static readonly object Gate = new();
    private static string? _filePath = AppPaths.LogFile;

    /// <summary>Redirect (or disable with <c>null</c>) logging, e.g. from tests.</summary>
    public static void Configure(string? filePath)
    {
        lock (Gate)
        {
            _filePath = filePath;
        }
    }

    public static string? FilePath => _filePath;

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception == null ? message : $"{message}: {exception}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                if (_filePath == null)
                {
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                var info = new FileInfo(_filePath);
                if (info.Exists && info.Length > MaxBytes)
                {
                    File.Copy(_filePath, _filePath + ".old", overwrite: true);
                    File.Delete(_filePath);
                }

                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                File.AppendAllText(_filePath, $"{stamp} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch (IOException)
        {
            // Logging must never take the app down.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
