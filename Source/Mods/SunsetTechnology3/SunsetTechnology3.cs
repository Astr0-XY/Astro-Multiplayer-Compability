using System.Linq;
using Verse;

namespace AstroMultiplayerCompability;

[MpCompatFor("sunsetmoderteam.sunsettechnology3")]
internal sealed class SunsetTechnology3 : IModCompat
{
    public void Register(ModContentPack mod, PatchRegistry patches)
    {
        var assembly = mod.assemblies.loadedAssemblies.Single(a => a.GetName().Name == "SUNSET3");
        patches.Install("Команды турелей", () => SunsetTurrets.InstallTurrets(assembly));
        patches.Install("Визуальные эффекты", () => SunsetEffects.Install(assembly));
        patches.Install("Назначение цели", () => SunsetTurrets.InstallTargeting(assembly));
        patches.Install("Снаряды", SunsetProjectiles.Install);
        patches.Install("ПВО", SunsetAirDefense.Install);
        patches.Install("Вращение турелей", SunsetRotation.Install);
        patches.Install("Модули", SunsetModules.Install);
        patches.Install("Посадка", SunsetPlanting.Install);
        patches.Install("Команды разработчика", () => SunsetDebug.Install(mod, assembly));
    }
}
