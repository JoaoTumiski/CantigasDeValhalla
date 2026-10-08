using System.Text;
using HarmonyLib;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Texto do instrumento (o que aparece ao passar o mouse no item). O item é uma cópia de uma espada, então o
    /// texto do jogo falaria de dano, bloqueio e aparo: aqui ele é substituído por um próprio, com descrição, peso,
    /// qualidade, durabilidade, nível do instrumento, teclas e o que o Bardo do jogador dá.
    /// </summary>
    [HarmonyPatch(
        typeof(ItemDrop.ItemData),
        nameof(ItemDrop.ItemData.GetTooltip),
        typeof(ItemDrop.ItemData), typeof(int), typeof(bool), typeof(float), typeof(int), typeof(bool))]
    public static class InstrumentTooltipPatch
    {
        private static bool Prefix(
            ItemDrop.ItemData item, int qualityLevel, bool crafting, ref string __result)
        {
            if (item == null || item.m_dropPrefab == null)
                return true;

            string instrumentId = InstrumentRegistry.InstrumentIdOfItem(item.m_dropPrefab.name);
            if (instrumentId == null)
                return true;

            var text = new StringBuilder();

            text.Append(item.m_shared.m_description).Append('\n');

            if (item.m_crafterID != 0L)
                text.AppendFormat("\n$item_crafter: <color=orange>{0}</color>", item.m_crafterName);

            text.AppendFormat("\n$item_weight: <color=orange>{0}</color>", item.GetWeight().ToString("0.0"));

            // O Conjurador de Canto só toca: sem nível, qualidade, durabilidade nem Bardo
            if (instrumentId == InstrumentRegistry.ConjurerId)
            {
                __result = text.ToString();
                return false;
            }


            if (item.m_shared.m_maxQuality > 1 && !crafting)
                text.AppendFormat("\n$item_quality: <color=orange>{0}</color> (de {1})", qualityLevel, item.m_shared.m_maxQuality);

            if (item.m_shared.m_useDurability)
            {
                if (crafting)
                {
                    text.AppendFormat("\n$item_durability: <color=orange>{0}</color>", item.GetMaxDurability(qualityLevel));
                }
                else
                {
                    text.AppendFormat(
                        "\n$item_durability: <color=orange>{0}%</color> <color=yellow>({1}/{2})</color>",
                        (item.GetDurabilityPercentage() * 100f).ToString("0"),
                        item.m_durability.ToString("0"),
                        item.GetMaxDurability(qualityLevel).ToString("0"));

                    Recipe recipe = ObjectDB.instance != null ? ObjectDB.instance.GetRecipe(item) : null;
                    if (item.m_shared.m_canBeReparied && recipe != null)
                        text.AppendFormat("\n$item_repairlevel: <color=orange>{0}</color>", recipe.m_minStationLevel);
                }
            }

            int level = Items.InstrumentUpgrades.LevelOfItem(item.m_dropPrefab.name);
            int skill = BardSkill.Level(Player.m_localPlayer);

            text.Append($"\n\n<color=orange>Nível do instrumento: {level} de {BardBalance.MaxLevel}</color>");
            text.Append($"\nTeclas ao conjurar: {BardBalance.LaneCountFor(level, qualityLevel)}");
            text.Append($"\nGasta {InstrumentConfig.DurabilityPerCast.Value:0} de durabilidade a cada conjuração");
            text.Append($"\nBardo: nível {skill} (valor +{Mathf.RoundToInt((BardSkill.ValueMultiplier(skill) - 1f) * 100f)}%, "
                        + $"duração +{BardSkill.DurationBonusSeconds(skill)} s)");

            string next = BardSkill.NextMilestone(skill);
            if (next != null)
                text.Append($"\nPróximo marco do Bardo: {next}");

            __result = text.ToString();
            return false;
        }
    }
}
