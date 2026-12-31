using System;
using Verse;

namespace AstroMultiplayerCompability;

internal interface IModCompat
{
    void Register(ModContentPack mod, PatchRegistry patches);
}

internal sealed class PatchRegistry(string packageId)
{
    public void Install(string feature, Action install)
    {
        try
        {
            install();
            Log.Message($"[Astro MpCompat] {packageId} / {feature} — OK");
        }
        catch (Exception ex)
        {
            // Остальные группы должны попытаться зарегистрироваться независимо.
            Log.Error($"[Astro MpCompat] {packageId} / {feature} — ошибка регистрации: {ex}");
        }
    }
}
