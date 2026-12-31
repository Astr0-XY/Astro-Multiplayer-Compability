using System;
using System.Reflection;
using UnityEngine;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetEffects
{
    internal static void Install(Assembly assembly)
    {
        var effects = assembly.GetType("SUNSET3.FleckMaker_cy", true);
        var stationary = Effect(effects, "Static", typeof(Vector3), typeof(Map), typeof(FleckDef),
            typeof(float), typeof(Color?));
        var rotating = Effect(effects, "ThrowRotationFleck", typeof(Vector3), typeof(Map),
            typeof(FleckDef), typeof(float), typeof(Color?), typeof(Quaternion?));

        // В этих перегрузках расход Rand зависит от видимости эффекта у игрока.
        AstroMpCompatUtils.IsolateVisualRandom(stationary);
        AstroMpCompatUtils.IsolateVisualRandom(rotating);
    }

    private static MethodInfo Effect(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.DeclaredOnly, null, parameters, null)
        ?? throw new MissingMethodException(type.FullName, name);
}
