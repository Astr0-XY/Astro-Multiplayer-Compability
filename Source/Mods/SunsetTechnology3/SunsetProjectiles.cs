using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Multiplayer.API;
using SUNSET3;
using UnityEngine;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetProjectiles
{
    internal static void Install()
    {
        MpInit.Harmony.Patch(AccessTools.DeclaredPropertyGetter(typeof(TailBullet_cy), "UpdateRateTicks"),
            prefix: new HarmonyMethod(typeof(SunsetProjectiles), nameof(FixedInterval)));

        foreach (var name in new[] { "TryCastShot", "TryCastShot_NoTurret" })
            MpInit.Harmony.Patch(AccessTools.DeclaredMethod(typeof(ExpansionModule_Turret_cy), name, Type.EmptyTypes),
                transpiler: new HarmonyMethod(typeof(SunsetProjectiles), nameof(ReplaceOrigin)));
    }

    // Sunset выбирает 1 или 4 по локальной камере. Это влияет на Thing.DoTick.
    private static bool FixedInterval(ref int __result)
    {
        if (!MP.IsInMultiplayer) return true;
        __result = 1;
        return false;
    }

    private static IEnumerable<CodeInstruction> ReplaceOrigin(IEnumerable<CodeInstruction> instructions)
    {
        var field = AccessTools.Field(typeof(ExpansionModule_cy), "trueModulePos");
        var replacement = AccessTools.DeclaredMethod(typeof(SunsetProjectiles), nameof(ShotOrigin));
        int count = 0;
        foreach (var i in instructions)
        {
            if (i.opcode == OpCodes.Ldfld && Equals(i.operand, field))
            {
                i.opcode = OpCodes.Call;
                i.operand = replacement;
                count++;
            }
            yield return i;
        }
        if (count != 1) throw new InvalidOperationException($"Sunset: найдено точек выстрела: {count}");
    }

    // Как в DrawModule и Module_DrawAt, но без зависимости от последнего кадра.
    private static Vector3 ShotOrigin(Thing thing)
    {
        var module = (ExpansionModule_cy)thing;
        if (!MP.IsInMultiplayer) return module.trueModulePos;

        var comp = SunsetModules.FindOwner(module) as CompExpansionModule_cy;
        var building = comp?.parent ?? module.parent;
        var origin = building.DrawPos + Altitudes.AltIncVect;
        if (comp == null) return origin;

        int slot = module.moduleCase;
        int index = 0;
        foreach (var item in comp.innerContainer)
        {
            if (item == module) break;
            if (item is ExpansionModule_cy other && other.moduleCase == slot) index++;
        }

        var offsets = comp.Props.ExpansionModuleSlots.Find(x => x.slot == slot)?.moduleOffsets;
        var offset = offsets != null && index < offsets.Count ? offsets[index] : Vector3.zero;
        offset += module.moduleGraphic?.drawOffset ?? Vector3.zero;
        offset.y = 0;
        if (building is Building_TurretGunHasSpeed_cy turret)
            return origin + (turret.ext?.offset ?? Vector3.zero) + (turret.ext?.moduleRot == true ? offset.RotatedBy(turret.curAngle) : offset);
        return origin + offset.RotatedBy(building.Rotation);
    }
}
