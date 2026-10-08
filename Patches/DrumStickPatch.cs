using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Items;

namespace CantigasDeValhalla.Patches
{
    /// <summary>
    /// O tambor e a baqueta. Para o jogo é um item só (o tambor, de mão direita); o mod passa o visual do tambor para a
    /// mão esquerda e pendura o modelo da baqueta na direita enquanto o tambor estiver equipado, e tira quando guardar.
    ///
    /// Roda em todo VisEquipment, o desenho do equipamento de cada personagem, então quem está por perto também vê
    /// a baqueta no tambor dos outros jogadores. O Conjurador de Canto usa o mesmo truque (modelo na mão esquerda).
    /// </summary>
    [HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
    public static class DrumStickPatch
    {
        private const string ModelName = "Cantigas_Modelo_Baqueta";

        private static readonly ConditionalWeakTable<VisEquipment, GameObject> Sticks = new();

        private static void Postfix(VisEquipment __instance, int hash, bool __result)
        {
            // O jogo devolve false quando nada mudou na mão direita
            if (!__result)
                return;

            Remove(__instance);

            if (hash == 0 || ObjectDB.instance == null)
                return;

            GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
            if (itemPrefab == null)
                return;

            string id = InstrumentRegistry.InstrumentIdOfItem(itemPrefab.name);

            // Conjurador de Canto: item de mão direita para o jogo (só se equipa sozinho), mas o modelo aparece na esquerda,
            // com a postura de magia; sem baqueta
            if (id == InstrumentRegistry.ConjurerId)
            {
                if (__instance.m_leftHand != null)
                    MoveDrumToHand(__instance, __instance.m_leftHand);

                return;
            }

            if (id != "Drum")
                return;

            // Para o jogo o tambor é um item de mão direita; o visual vai para a mão configurada (padrão: esquerda)
            // e a baqueta fica na outra
            bool drumOnRight = string.Equals(InstrumentConfig.DrumHand?.Value, "Right", StringComparison.OrdinalIgnoreCase);
            Transform drumHand = drumOnRight ? __instance.m_rightHand : __instance.m_leftHand;
            Transform stickHand = drumOnRight ? __instance.m_leftHand : __instance.m_rightHand;

            if (!drumOnRight && drumHand != null)
                MoveDrumToHand(__instance, drumHand);

            if (stickHand == null)
                return;

            GameObject stick = ItemModels.CreateExtra(ModelName, "Stick", stickHand);
            if (stick != null)
                Sticks.Add(__instance, stick);
        }

        private static readonly System.Reflection.FieldInfo RightItemInstance =
            AccessTools.Field(typeof(VisEquipment), "m_rightItemInstance");

        /// <summary>Passa o visual do tambor, que o jogo criou na mão direita, para outro ponto de mão</summary>
        private static void MoveDrumToHand(VisEquipment visual, Transform hand)
        {
            var drum = RightItemInstance.GetValue(visual) as GameObject;
            if (drum == null)
                return;

            drum.transform.SetParent(hand, false);
            drum.transform.localPosition = Vector3.zero;
            drum.transform.localRotation = Quaternion.identity;
        }

        private static void Remove(VisEquipment visual)
        {
            if (Sticks.TryGetValue(visual, out GameObject old))
            {
                if (old != null)
                    UnityEngine.Object.Destroy(old);

                Sticks.Remove(visual);
            }
        }
    }
}
