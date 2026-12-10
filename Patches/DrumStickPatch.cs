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
    /// Passa o tambor para a mão esquerda e põe a baqueta na direita. Roda em todo VisEquipment, então os outros
    /// jogadores também veem. O Conjurador de Canto usa o mesmo truque.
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

            if (id == InstrumentRegistry.ConjurerId)
            {
                if (__instance.m_leftHand != null)
                    MoveDrumToHand(__instance, __instance.m_leftHand);

                return;
            }

            if (id != "Drum")
                return;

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
