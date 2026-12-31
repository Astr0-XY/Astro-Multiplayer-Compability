using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Multiplayer.API;
using UnityEngine;
using Verse;

namespace AstroMultiplayerCompability;

[MpCompatFor("sunsetmoderteam.sunsettechnology3")]
internal sealed class SunsetPatch
{
    public SunsetPatch(ModContentPack mod)
    {
        var assembly = mod.assemblies.loadedAssemblies.Single(a => a.GetName().Name == "SUNSET3");
        var errors = new System.Collections.Generic.List<Exception>();
        void Install(string feature, Action apply)
        {
            try { apply(); }
            catch (Exception ex) { errors.Add(new InvalidOperationException(feature, ex)); }
        }

        Install("Турели и эффекты", () => InstallTurrets(assembly));
        Install("Назначение цели турелей", () => InstallTargeting(assembly));
        Install("Снаряды", SunsetProjectiles.Install);
        Install("ПВО", SunsetAirDefense.Install);
        Install("Модули", SunsetModules.Install);
        Install("Посадка", SunsetPlanting.Install);
        Install("Команды разработчика", () => SunsetDebug.Install(mod, assembly));
        if (errors.Count > 0) throw new AggregateException("Sunset Technology 3", errors);
    }

    private static void InstallTargeting(Assembly assembly)
    {
        // Targeter вызывает виртуальный OrderAttack. Патч MP для ванильной
        // Building_TurretGun не охватывает собственные реализации Sunset.
        foreach (var name in new[] { "SUNSET3.Building_TurretGun_cy", "SUNSET3.Building_TurretGunHasSpeed_cy" })
        {
            var type = assembly.GetType(name, true);
            var order = type.GetMethod("OrderAttack",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                null, new[] { typeof(LocalTargetInfo) }, null)
                ?? throw new MissingMethodException(name, "OrderAttack(LocalTargetInfo)");
            MP.RegisterSyncMethod(order);
        }
    }

    private static void InstallTurrets(Assembly assembly)
    {
        var turret = assembly.GetType("SUNSET3.Building_TurretGun_cy", true);
        var speedTurret = assembly.GetType("SUNSET3.Building_TurretGunHasSpeed_cy", true);
        var effects = assembly.GetType("SUNSET3.FleckMaker_cy", true);

        // Проверяем цели до регистрации. automation уже синхронизирует MP Compatibility.
        var holdFire = AstroMpCompatUtils.GizmoAction(turret, "holdFire",
            i => i.opcode == OpCodes.Stfld && i.operand is FieldInfo { Name: "holdFire" } f
                && f.DeclaringType == turret);
        var unload = AstroMpCompatUtils.GizmoAction(turret, "ExtractShell",
            i => i.operand is MethodInfo { Name: "ExtractShell" } m && m.DeclaringType == turret);
        var cancel = AstroMpCompatUtils.GizmoAction(speedTurret, "ResetForcedTarget",
            i => i.operand is MethodInfo { Name: "ResetForcedTarget" } m && m.DeclaringType == speedTurret);

        var stationary = Effect(effects, "Static", typeof(Vector3), typeof(Map), typeof(FleckDef),
            typeof(float), typeof(Color?));
        var rotating = Effect(effects, "ThrowRotationFleck", typeof(Vector3), typeof(Map),
            typeof(FleckDef), typeof(float), typeof(Color?), typeof(Quaternion?));

        MP.RegisterSyncMethod(holdFire);
        MP.RegisterSyncMethod(unload);
        MP.RegisterSyncMethod(cancel);

        // В этих перегрузках расход Rand зависит от видимости эффекта у игрока.
        AstroMpCompatUtils.IsolateVisualRandom(stationary);
        AstroMpCompatUtils.IsolateVisualRandom(rotating);
    }

    private static MethodInfo Effect(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.DeclaredOnly, null, parameters, null)
        ?? throw new MissingMethodException(type.FullName, name);
}
