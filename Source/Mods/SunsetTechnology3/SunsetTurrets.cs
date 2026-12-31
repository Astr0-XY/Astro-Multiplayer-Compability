using System;
using System.Reflection;
using System.Reflection.Emit;
using Multiplayer.API;
using Verse;

namespace AstroMultiplayerCompability;

internal static class SunsetTurrets
{
    internal static void InstallTargeting(Assembly assembly)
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

    internal static void InstallTurrets(Assembly assembly)
    {
        var turret = assembly.GetType("SUNSET3.Building_TurretGun_cy", true);
        var speedTurret = assembly.GetType("SUNSET3.Building_TurretGunHasSpeed_cy", true);

        // Проверяем цели до регистрации. automation уже синхронизирует MP Compatibility.
        var holdFire = AstroMpCompatUtils.GizmoAction(turret, "holdFire",
            i => i.opcode == OpCodes.Stfld && i.operand is FieldInfo { Name: "holdFire" } f
                && f.DeclaringType == turret);
        var unload = AstroMpCompatUtils.GizmoAction(turret, "ExtractShell",
            i => i.operand is MethodInfo { Name: "ExtractShell" } m && m.DeclaringType == turret);
        var cancel = AstroMpCompatUtils.GizmoAction(speedTurret, "ResetForcedTarget",
            i => i.operand is MethodInfo { Name: "ResetForcedTarget" } m && m.DeclaringType == speedTurret);

        MP.RegisterSyncMethod(holdFire);
        MP.RegisterSyncMethod(unload);
        MP.RegisterSyncMethod(cancel);
    }
}
