using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using SUNSET3;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetRotation
{
    internal static void Install()
    {
        var gizmos = AccessTools.DeclaredMethod(typeof(Building_TurretGunAirDefense_cy), "GetGizmos");
        var iterator = gizmos.GetCustomAttribute<IteratorStateMachineAttribute>()?.StateMachineType
            ?? throw new MissingMethodException("Sunset: итератор GetGizmos ПВО");
        MpInit.Harmony.Patch(AccessTools.DeclaredMethod(iterator, "MoveNext"),
            transpiler: new HarmonyMethod(typeof(SunsetRotation), nameof(ReplaceMenuWrites)));
        MpInit.Harmony.Patch(AccessTools.DeclaredMethod(typeof(Building_TurretGunHasSpeed_cy), "Tick"),
            prefix: new HarmonyMethod(typeof(SunsetRotation), nameof(BeforeTick)),
            postfix: new HarmonyMethod(typeof(SunsetRotation), nameof(AfterTick)));
    }

    // GetGizmos меняет скорость при каждом выделении. Подменяем только два
    // вызова в итераторе, сохраняя остальные записи (например, режим ожидания).
    private static IEnumerable<CodeInstruction> ReplaceMenuWrites(IEnumerable<CodeInstruction> instructions)
    {
        var setter = AccessTools.PropertySetter(typeof(Building_TurretGunHasSpeed_cy), "rotateSpeed");
        var replacement = AccessTools.DeclaredMethod(typeof(SunsetRotation), nameof(MenuSpeed));
        int count = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(setter))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
                count++;
            }
            yield return instruction;
        }
        if (count != 2) throw new InvalidOperationException($"Sunset: записей скорости в меню ПВО: {count}");
    }

    private static void MenuSpeed(Thing turret, float value)
    {
        if (!MP.IsInMultiplayer) ((Building_TurretGunHasSpeed_cy)turret).rotateSpeed = value;
    }

    private static void BeforeTick(Thing __instance)
    {
        if (MP.IsInMultiplayer && __instance is Building_TurretGunAirDefense_cy turret
            && turret.Faction == Faction.OfPlayer)
            turret.rotateSpeed = turret.airDefense ? turret.ext.speed * 4f : 0f;
    }

    // Sunset сбрасывает сохраняемый угол только в DrawAttachments.
    private static void AfterTick(Thing __instance)
    {
        if (MP.IsInMultiplayer && __instance is Building_TurretGunHasSpeed_cy turret
            && turret.attachmentCurAngle >= 360f)
            turret.attachmentCurAngle = 0f;
    }
}
