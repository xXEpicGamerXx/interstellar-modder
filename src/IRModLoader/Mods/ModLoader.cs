using System;
using System.Reflection;

namespace IRModLoader.Mods;

internal static class ModLoader
{
    private static LoaderPaths? _paths;
    private static bool _areEarlyModsInitialized;
    private static bool _areLateModsInitialized;

    public static void Configure(LoaderPaths paths)
    {
        _paths = paths;
    }

    public static void InitializeEarlyMods()
    {
        InitializeMods(ModInitializationPhase.Early, ref _areEarlyModsInitialized);
    }

    public static void InitializeLateMods()
    {
        InitializeMods(ModInitializationPhase.Late, ref _areLateModsInitialized);
    }

    private static void InitializeMods(ModInitializationPhase phase, ref bool isInitialized)
    {
        if (isInitialized || _paths is null)
        {
            return;
        }

        isInitialized = true;

        foreach (var mod in ModManifestReader.ReadAll(_paths.ModsDirectory))
        {
            if (mod.InitializationPhase == phase)
            {
                LoadMod(mod);
            }
        }
    }

    private static void LoadMod(DiscoveredMod mod)
    {
        if (!mod.HasManagedEntryPoint)
        {
            return;
        }

        try
        {
            LoaderAssemblyResolver.RegisterDirectory(mod.DirectoryPath);
            var assembly = Assembly.LoadFrom(mod.AssemblyPath!);
            var entryType = assembly.GetType(mod.EntryType!, throwOnError: true);
            var initializeMethod = entryType.GetMethod("Initialize", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (initializeMethod is null)
            {
                LoaderLog.Write($"Mod entry point is missing Initialize(): {mod.ManifestPath}");
                return;
            }

            initializeMethod.Invoke(null, null);
            LoaderLog.Write($"Loaded {mod.InitializationPhase!.Value.ToString().ToLowerInvariant()} mod: {mod.ManifestPath}");
        }
        catch (Exception ex)
        {
            LoaderLog.Write($"Failed to load mod {mod.ManifestPath}");
            LoaderLog.Write(ex.ToString());
        }
    }
}
