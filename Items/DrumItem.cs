using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;

namespace CantigasDeValhalla.Items
{
    public static class DrumItem
    {
        /// <summary>Identificador do instrumento (notas, bancos de som, músicas)</summary>
        public const string InstrumentId = "Drum";

        /// <summary>Nome do item no jogo, com o prefixo do mod para não colidir com outros mods</summary>
        public const string InternalName = "Cantigas_Drum";
        public const string DisplayName = "Tambor";

        public static void Register()
        {
            var itemConfig = new ItemConfig
            {
                Name = DisplayName,
                Description = "Um tambor rítmico simples.",
                CraftingStation = "Workbench",
                Requirements = new[]
                {
                    new RequirementConfig("Wood", 6),
                    new RequirementConfig("DeerHide", 2, 1),
                    new RequirementConfig("BoneFragments", 4, 1)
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

            ItemModels.Apply(customItem.ItemPrefab, InstrumentId, "Cantigas_Modelo_Drum");

            ItemManager.Instance.AddItem(customItem);
        }
    }
}
