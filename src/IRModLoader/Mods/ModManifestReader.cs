using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace IRModLoader.Mods;

internal static class ModManifestReader
{
    public static IReadOnlyList<DiscoveredMod> ReadAll(string modsDirectory)
    {
        if (!Directory.Exists(modsDirectory))
        {
            return Array.Empty<DiscoveredMod>();
        }

        var mods = new List<DiscoveredMod>();
        foreach (var directoryPath in Directory.GetDirectories(modsDirectory))
        {
            var directoryName = Path.GetFileName(directoryPath);
            if (directoryName.StartsWith(".", StringComparison.Ordinal))
            {
                continue;
            }

            if (TryRead(directoryPath, out var mod))
            {
                mods.Add(mod);
            }
        }

        return mods;
    }

    public static bool TryRead(string directoryPath, out DiscoveredMod mod)
    {
        var manifestPath = Path.Combine(directoryPath, "mod.json");
        if (!File.Exists(manifestPath))
        {
            mod = null!;
            return false;
        }

        try
        {
            var manifest = ReadManifest(manifestPath);
            if (manifest is null)
            {
                LoaderLog.Write($"Could not read mod manifest: {manifestPath}");
                mod = null!;
                return false;
            }

            if (!ModManifestFactory.TryCreate(directoryPath, manifestPath, manifest, out mod))
            {
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            LoaderLog.Write($"Could not read mod manifest: {manifestPath}");
            LoaderLog.Write(ex.ToString());
            mod = null!;
            return false;
        }
    }

    private static ModManifest? ReadManifest(string manifestPath)
    {
        using var stream = File.OpenRead(manifestPath);
        var serializer = new DataContractJsonSerializer(typeof(ModManifest));
        return serializer.ReadObject(stream) as ModManifest;
    }
}
