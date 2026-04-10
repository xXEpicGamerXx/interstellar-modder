using System;
using System.IO;
using System.IO.Compression;

namespace IRModLoader.Mods;

internal static class ModZipInstaller
{
    public static void InstallAll(string modsDirectory)
    {
        if (!Directory.Exists(modsDirectory))
        {
            return;
        }

        foreach (var zipPath in Directory.GetFiles(modsDirectory, "*.zip"))
        {
            Install(zipPath, modsDirectory);
        }
    }

    private static void Install(string zipPath, string modsDirectory)
    {
        var tempDirectory = Path.Combine(modsDirectory, $".tmp-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDirectory);
            ZipFile.ExtractToDirectory(zipPath, tempDirectory);

            var extractedDirectory = GetExtractedModDirectory(tempDirectory);
            if (extractedDirectory is null)
            {
                LoaderLog.Write($"Mod zip must contain a mod.json at the root or in one top-level folder: {zipPath}");
                return;
            }

            if (!ModManifestReader.TryRead(extractedDirectory, out var mod))
            {
                LoaderLog.Write($"Mod zip did not contain a valid mod: {zipPath}");
                return;
            }

            var targetDirectory = Path.Combine(modsDirectory, GetDirectoryName(mod));
            if (Directory.Exists(targetDirectory))
            {
                LoaderLog.Write($"Mod install directory already exists: {targetDirectory}");
                return;
            }

            Directory.Move(extractedDirectory, targetDirectory);
            File.Delete(zipPath);
            LoaderLog.Write($"Installed mod zip: {zipPath}");
        }
        catch (Exception ex)
        {
            LoaderLog.Write($"Failed to install mod zip: {zipPath}");
            LoaderLog.Write(ex.ToString());
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

    private static string? GetExtractedModDirectory(string tempDirectory)
    {
        var rootManifestPath = Path.Combine(tempDirectory, "mod.json");
        if (File.Exists(rootManifestPath))
        {
            if (Directory.GetDirectories(tempDirectory).Length != 0)
            {
                return null;
            }

            return tempDirectory;
        }

        var directories = Directory.GetDirectories(tempDirectory);
        if (directories.Length != 1)
        {
            return null;
        }

        if (Directory.GetFiles(tempDirectory).Length != 0)
        {
            return null;
        }

        return File.Exists(Path.Combine(directories[0], "mod.json")) ? directories[0] : null;
    }

    private static string GetDirectoryName(DiscoveredMod mod)
    {
        return $"{mod.ModId.Replace('/', '-')}-{mod.Version}";
    }
}
