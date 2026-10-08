using System;
using HarmonyLib;

namespace CantigasDeValhalla.Patches
{
    /// <summary>
    /// Quando um personagem vai ser destruído (o jogador saiu do mundo, morreu e sumiu, ou ficou longe demais), apaga antes
    /// os efeitos do mod presos a ele. Sem isso o objeto de rede do efeito (vaga-lumes de "estou tocando", sinal de banda...)
    /// ficava órfão no mundo, solto, depois de sair do jogo tocando. Ver CastEffects.
    /// </summary>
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
                // Nunca atrapalha a saída do jogo
                CantigasDeValhallaMod.Log.LogWarning("Não consegui limpar os efeitos do jogador que saiu: " + e.Message);
            }
        }
    }
}
