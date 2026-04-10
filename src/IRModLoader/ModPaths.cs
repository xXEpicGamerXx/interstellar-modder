using System;
using System.IO;

namespace IRModLoader;

public static class ModPaths
{
    public static string GetLogDirectory(string modId)
    {
        if (!IsValidModId(modId))
        {
            throw new ArgumentException("Mod id must use the format author/mod.", nameof(modId));
        }

        var buildDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var gameDirectory = Path.GetFullPath(Path.Combine(buildDirectory, ".."));
        var logsDirectory = Path.Combine(gameDirectory, "mods", "logs", modId.Replace('/', '-'));
        Directory.CreateDirectory(logsDirectory);
        return logsDirectory;
    }

    private static bool IsValidModId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var slashIndex = value.IndexOf('/');
        if (slashIndex <= 0 || slashIndex != value.LastIndexOf('/'))
        {
            return false;
        }

        return IsValidSegment(value.Substring(0, slashIndex)) && IsValidSegment(value.Substring(slashIndex + 1));
    }

    private static bool IsValidSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (var c in value)
        {
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
