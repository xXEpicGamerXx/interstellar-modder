using System;
using System.IO;
using IRModLoader.ContentOverlays;
using IRModLoader.Mods;

namespace IRModLoader;

internal static class LoaderBootstrap
{
    private static bool _isInitialized;

    public static void Initialize()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        try
        {
            var paths = LoaderPaths.Create();
            Directory.CreateDirectory(paths.ModsDirectory);
            LoaderLog.Initialize(paths.LogPath);
            ModZipInstaller.InstallAll(paths.ModsDirectory);
            LoaderAssemblyResolver.Install(paths.BuildDirectory);
            ContentOverlayFeature.Initialize(paths);
            ModLoader.Configure(paths);
            ModLoader.InitializeEarlyMods();
            ContentOverlayFeature.Apply();
            GamePatcher.Apply();
            LoaderLog.Write("Loader initialized.");
            LoaderLog.Write($"Build directory: {paths.BuildDirectory}");
            LoaderLog.Write($"Mods directory: {paths.ModsDirectory}");
        }
        catch (Exception ex)
        {
            LoaderLog.TryWriteFallback(ex);
        }
    }
}
