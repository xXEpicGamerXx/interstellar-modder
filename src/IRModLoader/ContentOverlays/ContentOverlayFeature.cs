using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Aluna;
using HarmonyLib;
using Game;
using IRModLoader.Mods;

namespace IRModLoader.ContentOverlays;

internal static class ContentOverlayFeature
{
    private static LoaderPaths? _paths;
    private static bool _isPatched;
    private static bool _mounted;
    private static readonly FieldInfo? ProgramFileSystemsField = AccessTools.Field(typeof(Program), "fileSystems");
    private static readonly List<CFileSystem> MountedFileSystems = [];

    public static void Initialize(LoaderPaths paths)
    {
        _paths = paths;
    }

    public static void Apply()
    {
        if (_isPatched)
        {
            return;
        }

        var targetMethod = AccessTools.Method(typeof(Program), nameof(Program.InitGameDirectory));
        var postfixMethod = AccessTools.Method(typeof(ContentOverlayFeature), nameof(AfterInitGameDirectory));
        if (targetMethod is null || postfixMethod is null)
        {
            LoaderLog.Write("Could not find content overlay patch targets.");
            return;
        }

        var harmony = new Harmony("interstellarrift.modloader.contentoverlays");
        harmony.Patch(targetMethod, postfix: new HarmonyMethod(postfixMethod));
        _isPatched = true;
        LoaderLog.Write("Patched Game.Program.InitGameDirectory for content overlays.");
    }

    public static void AfterInitGameDirectory()
    {
        if (_mounted || _paths is null)
        {
            return;
        }

        _mounted = true;

        var mountedAny = false;
        var bridgeFileSystem = AlunaNETBridge.GetFileSystem();
        var baseFileSystems = GetProgramFileSystems();

        try
        {
            RemoveFileSystems(bridgeFileSystem, baseFileSystems);

            foreach (var mod in ModManifestReader.ReadAll(_paths.ModsDirectory))
            {
                mountedAny |= MountDirectoryIfPresent(mod, Path.Combine(mod.DirectoryPath, "Content"), "Content");
                mountedAny |= MountDirectoryIfPresent(mod, Path.Combine(mod.DirectoryPath, "framework", "content"), "framework/content");
            }
        }
        finally
        {
            AddFileSystems(bridgeFileSystem, baseFileSystems);
        }

        if (!mountedAny)
        {
            LoaderLog.Write("No mod content overlays were mounted.");
        }
    }

    private static bool MountDirectoryIfPresent(DiscoveredMod mod, string directoryPath, string mountKind)
    {
        if (!Directory.Exists(directoryPath))
        {
            return false;
        }

        try
        {
            var fileSystem = new CFileSystem_DirectoryFopen(directoryPath);
            AlunaNETBridge.GetFileSystem().AddFileSystem(fileSystem);
            MountedFileSystems.Add(fileSystem);
            LoaderLog.Write($"Mounted {mountKind} overlay for {mod.ModId}: {directoryPath}");
            return true;
        }
        catch (Exception ex)
        {
            LoaderLog.Write($"Failed to mount {mountKind} overlay for {mod.ModId}: {directoryPath}");
            LoaderLog.Write(ex.ToString());
            return false;
        }
    }

    private static List<CFileSystem> GetProgramFileSystems()
    {
        if (ProgramFileSystemsField?.GetValue(null) is List<CFileSystem> fileSystems)
        {
            return new List<CFileSystem>(fileSystems);
        }

        LoaderLog.Write("Could not access Game.Program file system list for overlay reordering.");
        return [];
    }

    private static void RemoveFileSystems(CFileSystem_List bridgeFileSystem, List<CFileSystem> fileSystems)
    {
        foreach (var fileSystem in fileSystems)
        {
            bridgeFileSystem.RemoveFileSystem(fileSystem);
        }
    }

    private static void AddFileSystems(CFileSystem_List bridgeFileSystem, List<CFileSystem> fileSystems)
    {
        foreach (var fileSystem in fileSystems)
        {
            bridgeFileSystem.AddFileSystem(fileSystem);
        }
    }
}
