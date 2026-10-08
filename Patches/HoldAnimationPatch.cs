using System;
using System.Reflection;
using HarmonyLib;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Patches
{
    /// <summary>
    /// Postura do corpo com o instrumento na mão. O jogo escolhe a postura quando o equipamento muda
    /// (Humanoid.SetupAnimationState); aqui, logo depois, trocamos pela postura definida para o instrumento
    /// (InstrumentConfig, Hold*), em vez de depender dos dados compartilhados do item.
    /// </summary>
    [HarmonyPatch(typeof(Humanoid), "SetupAnimationState")]
    public static class HoldAnimationPatch
    {
        private static readonly MethodInfo SetAnimationState =
            AccessTools.Method(typeof(Humanoid), "SetAnimationState", new[] { typeof(ItemDrop.ItemData.AnimationState) });

        private static readonly FieldInfo RightItem = AccessTools.Field(typeof(Humanoid), "m_rightItem");
        private static readonly FieldInfo LeftItem = AccessTools.Field(typeof(Humanoid), "m_leftItem");

        private static void Postfix(Humanoid __instance)
        {
            // Com item na mão esquerda o jogo usa a postura dele; só tratamos o instrumento na direita
            if (LeftItem.GetValue(__instance) != null)
                return;

            var item = RightItem.GetValue(__instance) as ItemDrop.ItemData;
            if (item == null || item.m_dropPrefab == null)
                return;

            string instrumentId = InstrumentRegistry.InstrumentIdOfItem(item.m_dropPrefab.name);
            if (instrumentId == null)
                return;

            string text = InstrumentConfig.ModelHold(instrumentId)?.Value;
            if (!Enum.TryParse(text, true, out ItemDrop.ItemData.AnimationState state))
                return;

            SetAnimationState.Invoke(__instance, new object[] { state });

            CantigasDeValhallaMod.Verbose(
                $"Postura aplicada: {item.m_dropPrefab.name} -> {state} (a do item no jogo era {item.m_shared.m_animationState})");
        }
    }
}
