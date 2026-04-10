using System;
using System.IO;

namespace IRModLoader.Mods;

internal static class ModManifestFactory
{
    public static bool TryCreate(
        string directoryPath,
        string manifestPath,
        ModManifest manifest,
        out DiscoveredMod mod)
    {
        if (!IsValidModId(manifest.Id))
        {
            LoaderLog.Write($"Mod manifest has invalid id: {manifestPath}");
            mod = null!;
            return false;
        }

        if (!IsValidVersion(manifest.Version))
        {
            LoaderLog.Write($"Mod manifest has invalid version: {manifestPath}");
            mod = null!;
            return false;
        }

        var managedEntryPointState = GetManagedEntryPointState(manifest);
        if (managedEntryPointState == ManagedEntryPointState.None)
        {
            mod = new DiscoveredMod(manifest.Id, manifest.Version, directoryPath, manifestPath, null, null, null);
            return true;
        }

        if (managedEntryPointState == ManagedEntryPointState.Partial)
        {
            LoaderLog.Write($"Mod manifest has incomplete managed entry point fields: {manifestPath}");
            mod = null!;
            return false;
        }

        if (!TryParseInitializationPhase(manifest.Initialization!, out var initializationPhase))
        {
            LoaderLog.Write($"Mod manifest has invalid initialization value: {manifestPath}");
            mod = null!;
            return false;
        }

        if (!TryResolvePath(directoryPath, manifest.EntryAssembly!, out var assemblyPath))
        {
            LoaderLog.Write($"Mod manifest has invalid entryAssembly path: {manifestPath}");
            mod = null!;
            return false;
        }

        if (!File.Exists(assemblyPath))
        {
            LoaderLog.Write($"Mod assembly was not found: {assemblyPath}");
            mod = null!;
            return false;
        }

        mod = new DiscoveredMod(
            manifest.Id,
            manifest.Version,
            directoryPath,
            manifestPath,
            assemblyPath,
            manifest.EntryType,
            initializationPhase);
        return true;
    }

    private static bool TryParseInitializationPhase(string value, out ModInitializationPhase phase)
    {
        if (string.Equals(value, "early", StringComparison.OrdinalIgnoreCase))
        {
            phase = ModInitializationPhase.Early;
            return true;
        }

        if (string.Equals(value, "late", StringComparison.OrdinalIgnoreCase))
        {
            phase = ModInitializationPhase.Late;
            return true;
        }

        phase = default;
        return false;
    }

    private static ManagedEntryPointState GetManagedEntryPointState(ModManifest manifest)
    {
        var hasEntryAssembly = !string.IsNullOrWhiteSpace(manifest.EntryAssembly);
        var hasEntryType = !string.IsNullOrWhiteSpace(manifest.EntryType);
        var hasInitialization = !string.IsNullOrWhiteSpace(manifest.Initialization);

        if (!hasEntryAssembly && !hasEntryType && !hasInitialization)
        {
            return ManagedEntryPointState.None;
        }

        if (hasEntryAssembly && hasEntryType && hasInitialization)
        {
            return ManagedEntryPointState.Complete;
        }

        return ManagedEntryPointState.Partial;
    }

    private enum ManagedEntryPointState
    {
        None,
        Partial,
        Complete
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

        var author = value.Substring(0, slashIndex);
        var mod = value.Substring(slashIndex + 1);
        return IsValidModIdSegment(author) && IsValidModIdSegment(mod);
    }

    private static bool IsValidModIdSegment(string value)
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

    private static bool IsValidVersion(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length == 0)
            {
                return false;
            }

            foreach (var c in part)
            {
                if (c < '0' || c > '9')
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool TryResolvePath(string directoryPath, string relativePath, out string fullPath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            fullPath = string.Empty;
            return false;
        }

        var basePath = Path.GetFullPath(directoryPath);
        fullPath = Path.GetFullPath(Path.Combine(basePath, relativePath));
        return fullPath.StartsWith(basePath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
               || string.Equals(fullPath, basePath, StringComparison.OrdinalIgnoreCase);
    }
}
