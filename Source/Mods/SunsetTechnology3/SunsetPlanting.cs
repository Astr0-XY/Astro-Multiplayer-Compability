using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Multiplayer.API;
using SUNSET3;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetPlanting
{
    internal static void Install()
    {
        var type = typeof(CompPlantable_cy);
        var clear = AccessTools.GetDeclaredMethods(type).Single(m =>
            m.Name.StartsWith("<CompGetGizmosExtra>b__", StringComparison.Ordinal) &&
            PatchProcessor.GetOriginalInstructions(m).Any(i => Equals(i.operand, typeof(List<IntVec3>).GetMethod("Clear"))));

        var add = typeof(List<IntVec3>).GetMethod("Add");
        var callbacks = AccessTools.InnerTypes(type).Prepend(type)
            .SelectMany(t => AccessTools.GetDeclaredMethods(t))
            .Where(m => m.Name.StartsWith("<BeginTargeting>b__", StringComparison.Ordinal) &&
                PatchProcessor.GetOriginalInstructions(m).Any(i => Equals(i.operand, add))).ToArray();
        if (callbacks.Length != 2) throw new MissingMethodException("Sunset: изменились обработчики посадки");

        MP.RegisterSyncMethod(clear);
        MP.RegisterSyncMethod(typeof(SunsetPlanting), nameof(Plant)).CancelIfAnyArgNull();
        foreach (var callback in callbacks)
            MpInit.Harmony.Patch(callback, transpiler: new HarmonyMethod(typeof(SunsetPlanting), nameof(ReplaceAdd)));
    }

    // Выбор клетки и диалог остаются у игрока. В сеть уходит только подтверждённая клетка.
    private static IEnumerable<CodeInstruction> ReplaceAdd(IEnumerable<CodeInstruction> instructions)
    {
        var cells = AccessTools.Field(typeof(CompPlantable_cy), "plantCells");
        var add = typeof(List<IntVec3>).GetMethod("Add");
        var enqueue = AccessTools.DeclaredMethod(typeof(SunsetPlanting), nameof(Enqueue));
        var code = instructions.ToList();
        var load = code.Single(i => i.opcode == OpCodes.Ldfld && Equals(i.operand, cells));
        var call = code.Single(i => i.opcode == OpCodes.Callvirt && Equals(i.operand, add));
        // Оставляем на стеке сам ThingComp вместо его списка.
        load.opcode = OpCodes.Nop;
        load.operand = null;
        call.opcode = OpCodes.Call;
        call.operand = enqueue;
        return code;
    }

    private static void Enqueue(ThingComp comp, IntVec3 cell)
    {
        if (MP.InInterface) Plant(comp, cell);
        else ((CompPlantable_cy)comp).PlantCells.Add(cell);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Plant(ThingComp comp, IntVec3 cell)
    {
        if (comp is not CompPlantable_cy seed || seed.parent.Destroyed) return;
        var map = seed.parent.MapHeld;
        if (map == null || !cell.InBounds(map) || seed.PlantCells.Count >= seed.parent.stackCount ||
            seed.PlantCells.Contains(cell) || !seed.CanPlantAt(cell, map).Accepted) return;
        seed.PlantCells.Add(cell);
    }
}
