using HarmonyLib;
using IRModLoader.Mods;
using Game;

namespace IRModLoader;

internal static class GamePatcher
{
    private static bool _isPatched;

    public static void Apply()
    {
        if (_isPatched)
        {
            return;
        }

        var initMethod = AccessTools.Method(typeof(Program), nameof(Program.Init));
        var initPostfix = AccessTools.Method(typeof(GamePatcher), nameof(AfterGameInit));
        if (initMethod is null || initPostfix is null)
        {
            LoaderLog.Write("Could not find patch targets.");
            return;
        }

        var harmony = new Harmony("interstellarrift.modloader");
        harmony.Patch(initMethod, postfix: new HarmonyMethod(initPostfix));
        _isPatched = true;
        LoaderLog.Write("Patched Game.Program.Init.");
    }

    public static void AfterGameInit()
    {
        ModLoader.InitializeLateMods();
    }
}
