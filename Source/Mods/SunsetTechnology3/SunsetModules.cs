using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Multiplayer.API;
using SUNSET3;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetModules
{
    private static MethodInfo toggle;
    private static MethodInfo removeAction;
    private static FieldInfo installed;

    internal static void Install()
    {
        toggle = AccessTools.GetDeclaredMethods(typeof(ExpansionModule_Turret_cy)).Single(m =>
            m.Name.StartsWith("<ModuleGizmos>b__", StringComparison.Ordinal) &&
            PatchProcessor.GetOriginalInstructions(m).Any(i => i.opcode == OpCodes.Stfld &&
                i.operand is FieldInfo { Name: "holdFire" }));
        // MP Compatibility обрабатывает Spawn/TryAdd. Здесь только снятие через TryDrop.
        removeAction = AccessTools.InnerTypes(typeof(CompExpansionModule_cy))
            .SelectMany(t => AccessTools.GetDeclaredMethods(t)).Single(m =>
                m.Name.StartsWith("<GetModuleManagerEntries>b__", StringComparison.Ordinal) &&
                PatchProcessor.GetOriginalInstructions(m).Any(i =>
                    i.operand is MethodInfo { Name: "TryDrop", DeclaringType: var t } && t == typeof(ThingOwner)));

        installed = AccessTools.DeclaredField(removeAction.DeclaringType, "installedModule")
            ?? throw new MissingFieldException("Sunset: installedModule");

        MP.RegisterSyncMethod(typeof(SunsetModules), nameof(Apply)).CancelIfAnyArgNull();
        MpInit.Harmony.Patch(toggle, prefix: new HarmonyMethod(typeof(SunsetModules), nameof(BeforeToggle)));
        MpInit.Harmony.Patch(removeAction, prefix: new HarmonyMethod(typeof(SunsetModules), nameof(BeforeRemove)));
    }

    private static bool BeforeToggle(Thing __instance) => Send(__instance, false);
    private static bool BeforeRemove(Thing ___installedModule) => Send(___installedModule, true);

    internal static ThingComp FindOwner(Thing module)
    {
        if (module is not ExpansionModule_cy item) return null;
        var comp = item.holdingOwner?.Owner as CompExpansionModule_cy
            ?? item.parent?.TryGetComp<CompExpansionModule_cy>() ?? item.compExpansionModule;
        return comp?.innerContainer?.Contains(item) == true ? comp : null;
    }

    private static bool Send(Thing module, bool remove)
    {
        if (!MP.InInterface) return true;
        if (FindOwner(module) is { } comp && comp.parent.Spawned)
            Apply(comp, module.thingIDNumber, remove);
        return false;
    }

    // Модуль внутри ThingOwner не заспавнен. Передаём компонент здания и ID,
    // чтобы при задержке команды не затронуть новый модуль в том же слоте.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Apply(ThingComp owner, int id, bool remove)
    {
        if (owner is not CompExpansionModule_cy comp || !comp.parent.Spawned) return;
        var module = comp.innerContainer?.FirstOrDefault(t => t.thingIDNumber == id);
        if (module is not ExpansionModule_cy) return;
        if (!remove)
        {
            if (module is ExpansionModule_Turret_cy) toggle.Invoke(module, null);
            return;
        }

        // Повторяем исходное действие для этого экземпляра, включая звук и Notify_Droped.
        foreach (var entry in comp.GetModuleManagerEntries())
        {
            if (entry.gizmo is not Command_Action { action: { } action } || action.Target == null) continue;
            if (action.Method != removeAction || !ReferenceEquals(installed.GetValue(action.Target), module)) continue;
            action();
            return;
        }
    }
}
