using System;
using System.IO;

namespace IRModLoader;

internal sealed class LoaderPaths(string buildDirectory, string modsDirectory, string logPath)
{
    public string BuildDirectory { get; } = buildDirectory;
    public string ModsDirectory { get; } = modsDirectory;
    public string LogPath { get; } = logPath;

    public static LoaderPaths Create()
    {
        var buildDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var gameDirectory = Path.GetFullPath(Path.Combine(buildDirectory, ".."));
        var modsDirectory = Path.Combine(gameDirectory, "mods");
        var logPath = Path.Combine(
            modsDirectory,
            "logs",
            "ir-mod-loader",
            $"{DateTime.Now:yyyy-MM-ddTHH-mm-ss}.log");
        return new LoaderPaths(buildDirectory, modsDirectory, logPath);
    }
}
