using System;
using System.IO;

namespace IRModLoader;

internal static class LoaderLog
{
    private static readonly object Sync = new object();
    private static string? _logPath;

    public static void Initialize(string path)
    {
        _logPath = path;
        var directoryPath = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        Write("Log started.");
    }

    public static void Write(string message)
    {
        if (_logPath is null)
        {
            return;
        }

        lock (Sync)
        {
            File.AppendAllText(_logPath, $"[{DateTime.Now:O}] {message}{Environment.NewLine}");
        }
    }

    public static void TryWriteFallback(Exception exception)
    {
        try
        {
            var path = _logPath ?? Path.Combine(
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..")),
                "mods",
                "logs",
                "ir-mod-loader",
                $"{DateTime.Now:yyyy-MM-ddTHH-mm-ss}.log");
            var directoryPath = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            File.AppendAllText(path, $"[{DateTime.Now:O}] {exception}{Environment.NewLine}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
