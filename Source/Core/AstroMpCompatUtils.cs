using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using Verse;

namespace AstroMultiplayerCompability;

internal static class AstroMpCompatUtils
{
    // Номера лямбд меняются при перекомпиляции. Ищем действие по его коду.
    internal static MethodInfo GizmoAction(Type type, string action, Func<CodeInstruction, bool> matches)
    {
        var candidates = AccessTools.GetDeclaredMethods(type)
            .Where(m => m.Name.StartsWith("<GetGizmos>b__", StringComparison.Ordinal)
                && !m.IsStatic && m.ReturnType == typeof(void) && m.GetParameters().Length == 0)
            .Where(m => PatchProcessor.GetOriginalInstructions(m).Any(matches))
            .ToArray();

        if (candidates.Length != 1)
            throw new MissingMethodException($"{type.FullName}.GetGizmos: {action}, найдено действий: {candidates.Length}");

        return candidates[0];
    }

    internal static void IsolateVisualRandom(MethodInfo method)
    {
        MpInit.Harmony.Patch(method,
            prefix: new HarmonyMethod(typeof(AstroMpCompatUtils), nameof(BeforeEffect)),
            finalizer: new HarmonyMethod(typeof(AstroMpCompatUtils), nameof(AfterEffect)));
    }

    private static void BeforeEffect(out bool __state)
    {
        __state = false;
        if (!UnityData.IsInMainThread || !MP.IsInMultiplayer) return;

        Rand.PushState();
        __state = true;
    }

    private static void AfterEffect(bool __state)
    {
        if (__state) Rand.PopState();
    }
}
