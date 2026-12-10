using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Items
{
    /// <summary>
    /// Toca qualquer música por completo, só para ouvir. Para o jogo é um item de mão direita (assim se equipa
    /// sozinho), mas o modelo aparece na esquerda (ver DrumStickPatch).
    /// </summary>
    public static class ConjurerItem
    {
        public const string DisplayName = "Conjurador de Canto";

        public const string InternalName = "Cantigas_Conjurer";

        // O da flauta é a reserva, caso o modelo próprio não esteja no pacote
        private const string ModelName = "Cantigas_Modelo_Conjurer";
        private const string PlaceholderModelName = "Cantigas_Modelo_Flute";

        public static void Register()
        {
            var itemConfig = new ItemConfig
            {
                Name = DisplayName,
                Description = "Flauta, alaúde e tambor num só item. Toca qualquer música por completo, sozinho, "
                              + "mas não dá bônus: serve para ouvir.",
                CraftingStation = "Workbench",
                Requirements = new[]
                {
                    new RequirementConfig(FluteItem.InternalName, 1),
                    new RequirementConfig(LuteItem.InternalName, 1),
                    new RequirementConfig(DrumItem.InternalName, 1)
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

            ItemRules.Apply(shared, upgradeable: false);

            string model = ItemModels.Prefab(ModelName) != null ? ModelName : PlaceholderModelName;
            ItemModels.Apply(customItem.ItemPrefab, InstrumentRegistry.ConjurerId, model);

            ItemManager.Instance.AddItem(customItem);

            InstrumentRegistry.RegisterItem(InternalName, InstrumentRegistry.ConjurerId, 1);
        }
    }
}
