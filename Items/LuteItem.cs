using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;

namespace CantigasDeValhalla.Items
{
    public static class LuteItem
    {
        /// <summary>Identificador do instrumento (notas, bancos de som, músicas)</summary>
        public const string InstrumentId = "Lute";

        /// <summary>Nome do item no jogo, com o prefixo do mod para não colidir com outros mods</summary>
        public const string InternalName = "Cantigas_Lute";
        public const string DisplayName = "Alaúde";

        public static void Register()
        {
            var itemConfig = new ItemConfig
            {
                Name = DisplayName,
                Description = "Um alaúde de cordas para melodias suaves.",
                CraftingStation = "Workbench",
                Requirements = new[]
                {
                    new RequirementConfig("Wood", 6),
                    new RequirementConfig("FineWood", 4, 1),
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

            ItemModels.Apply(customItem.ItemPrefab, InstrumentId, "Cantigas_Modelo_Lute");

            ItemManager.Instance.AddItem(customItem);
        }
    }
}
