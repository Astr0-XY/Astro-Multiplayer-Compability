using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Multiplayer.API;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetDebug
{
    internal static void Install(ModContentPack mod, Assembly sunset)
    {
        RegisterGrowth(sunset.GetType("SUNSET3.Plant_Crystal_cy", true));
        var goose = mod.assemblies.loadedAssemblies.SingleOrDefault(a => a.GetName().Name == "SUNSET3_LuckyGoose");
        if (goose != null) RegisterGrowth(goose.GetType("SUNSET3.Plant_StageGraphicBase", true));

        var launcher = sunset.GetType("SUNSET3.CompSimpleLaunchable", true);
        var reset = AccessTools.GetDeclaredMethods(launcher).Single(m =>
            m.Name.StartsWith("<CompGetGizmosExtra>b__", StringComparison.Ordinal) &&
            PatchProcessor.GetOriginalInstructions(m).Any(i =>
                i.opcode == OpCodes.Stfld && i.operand is FieldInfo { Name: "lastLaunchTick" }));
        MP.RegisterSyncMethod(reset).SetDebugOnly();
    }

    private static void RegisterGrowth(Type plant)
    {
        foreach (var m in AccessTools.GetDeclaredMethods(plant).OrderBy(m => m.Name, StringComparer.Ordinal))
            if (m.Name.StartsWith("<GetGizmos>b__", StringComparison.Ordinal) &&
                PatchProcessor.GetOriginalInstructions(m).Any(i => i.operand is MethodInfo { Name: "set_Growth" }))
                MP.RegisterSyncMethod(m).SetDebugOnly();
    }
}
