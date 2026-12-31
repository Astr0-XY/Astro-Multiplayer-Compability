using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using Verse;

namespace AstroMultiplayerCompability;

[StaticConstructorOnStartup]
internal static class MpInit
{
    internal static readonly Harmony Harmony = new("rimworld.astro.multiplayer.compat");

    static MpInit()
    {
        if (!MP.enabled) return;

        foreach (var type in AccessTools.GetTypesFromAssembly(typeof(MpInit).Assembly)
                     .OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            var target = type.GetCustomAttribute<MpCompatForAttribute>();
            if (target == null) continue;

            var mod = LoadedModManager.RunningModsListForReading.Find(m =>
                string.Equals(m.PackageIdPlayerFacing, target.PackageId, StringComparison.OrdinalIgnoreCase));
            if (mod == null) continue;

            try
            {
                var compat = (IModCompat)Activator.CreateInstance(type);
                compat.Register(mod, new PatchRegistry(target.PackageId));
            }
            catch (Exception ex)
            {
                Log.Error($"[Astro MpCompat] Не удалось зарегистрировать все патчи для {target.PackageId}: {ex.GetBaseException()}");
            }
        }
    }
}
