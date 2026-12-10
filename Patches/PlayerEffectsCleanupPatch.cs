using System;
using HarmonyLib;

namespace CantigasDeValhalla.Patches
{
    /// <summary>Apaga os efeitos do mod antes de o personagem ser destruído, para não ficarem soltos no mundo.</summary>
    [HarmonyPatch(typeof(Player), "OnDestroy")]
    public static class PlayerEffectsCleanupPatch
    {
        private static void Prefix(Player __instance)
        {
            try
            {
                Bard.CastEffects.RemoveAttachedTo(__instance);
                Bard.MusicActivity.Forget(__instance);
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning("Não consegui limpar os efeitos do jogador que saiu: " + e.Message);
            }
        }
    }
}
