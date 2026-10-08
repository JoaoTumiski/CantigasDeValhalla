using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;

namespace CantigasDeValhalla.Items
{
    public static class FluteItem
    {
        /// <summary>Identificador do instrumento (notas, bancos de som, músicas)</summary>
        public const string InstrumentId = "Flute";

        /// <summary>Nome do item no jogo, com o prefixo do mod para não colidir com outros mods</summary>
        public const string InternalName = "Cantigas_Flute";
        public const string DisplayName = "Flauta";

        public static void Register()
        {
            var itemConfig = new ItemConfig
            {
                Name = DisplayName,
                Description = "Uma flauta simples para tocar melodias.",
                CraftingStation = "Workbench",
                Requirements = new[]
                {
                    new RequirementConfig("Wood", 4, 2),
                    new RequirementConfig("Resin", 2)
                }
            };

            var customItem = new CustomItem(
                InternalName,
                "SwordWood",
                itemConfig
            );

            var shared = customItem.ItemPrefab
                .GetComponent<ItemDrop>()
                .m_itemData
                .m_shared;

            ItemRules.Apply(shared, upgradeable: true);

            ItemModels.Apply(customItem.ItemPrefab, InstrumentId, "Cantigas_Modelo_Flute");

            ItemManager.Instance.AddItem(customItem);
        }
    }
}
