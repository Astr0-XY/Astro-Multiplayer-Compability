using System;
using System.Collections;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Multiplayer.API;
using SUNSET3;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetAirDefense
{
    private static ISyncField power, range;

    internal static void Install()
    {
        var turret = typeof(Building_TurretGunAirDefense_cy);
        MP.RegisterSyncMethod(AstroMpCompatUtils.GizmoAction(turret, "airDefense",
            i => i.opcode == OpCodes.Stfld && Equals(i.operand, turret.GetField("airDefense"))));
        power = WatchSlider(typeof(Command_SetMaxInterceptPower), "currentMinInterceptPower");
        range = WatchSlider(typeof(Command_SetMaxInterceptRange), "currentMinInterceptRange");
    }

    private static ISyncField WatchSlider(Type command, string name)
    {
        var field = typeof(Building_TurretGunAirDefense_cy).GetField(name)
            ?? throw new MissingFieldException(name);
        var setter = AccessTools.GetDeclaredMethods(command).Single(m =>
            m.Name.StartsWith("<ProcessInput>b__", StringComparison.Ordinal) &&
            PatchProcessor.GetOriginalInstructions(m).Any(i =>
                i.opcode == OpCodes.Stfld && Equals(i.operand, field)));
        var sync = MP.RegisterSyncField(field);
        MpInit.Harmony.Patch(setter,
            prefix: new HarmonyMethod(typeof(SunsetAirDefense), nameof(BeforeSlider)),
            finalizer: new HarmonyMethod(typeof(SunsetAirDefense), nameof(AfterSlider)));
        return sync;
    }

    // Сохраняем округление Sunset и обработку группового выделения.
    private static void BeforeSlider(IList ___interceptPowerGizmos, out bool __state)
    {
        __state = false;
        if (!MP.InInterface) return;
        MP.WatchBegin();
        __state = true;
        foreach (var command in ___interceptPowerGizmos)
        {
            if (command is Command_SetMaxInterceptPower p && p.parent?.Spawned == true)
                power.Watch(p.parent);
            if (command is Command_SetMaxInterceptRange r && r.parent?.Spawned == true)
                range.Watch(r.parent);
        }
    }

    private static void AfterSlider(bool __state)
    {
        if (__state) MP.WatchEnd();
    }
}
