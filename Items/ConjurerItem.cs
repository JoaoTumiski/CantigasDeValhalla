using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Items
{
    /// <summary>
    /// Conjurador de Canto: flauta, alaúde e tambor num só item, que toca qualquer música por completo, sozinho. Só serve
    /// para ouvir (sem modo Conjurar, sem bônus e sem espera). Quem está por perto escuta sem precisar do arquivo da
    /// música; quem tem o mesmo arquivo vê "Juntar-se" na roda. A receita gasta os três instrumentos.
    ///
    /// Para o jogo é um item de mão direita (por isso só se equipa sozinho e vale tudo que vale para a mão direita), mas o
    /// modelo aparece na mão esquerda, com a postura de magia (ver DrumStickPatch, que faz o mesmo com o tambor).
    /// </summary>
    public static class ConjurerItem
    {
        public const string DisplayName = "Conjurador de Canto";

        /// <summary>Nome do item no jogo, com o prefixo do mod</summary>
        public const string InternalName = "Cantigas_Conjurer";

        /// <summary>Modelo próprio e, enquanto ele não existir, o da flauta para dar o que ver nos testes de pose</summary>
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
