using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Items
{
    /// <summary>
    /// Níveis 2 a 6 de cada instrumento. Cada nível é um item próprio: a receita gasta o instrumento do nível
    /// anterior mais o metal do bioma (Bronze, Ferro, Prata, Ferro Negro e Flametal) e um pouco do material do
    /// instrumento. O nível 1 é o que já existia (FluteItem, LuteItem, DrumItem).
    /// </summary>
    public static class InstrumentUpgrades
    {
        private class Tier
        {
            public int Level;
            public string Metal;
            public string MetalName;
            public int Amount;
            public string Station;
            public int StationLevel;
        }

        // Níveis 2 a 5 na forja (com o nível mínimo subindo); o 6 na forja negra de Ashlands
        private static readonly Tier[] Tiers =
        {
            new Tier { Level = 2, Metal = "Bronze", MetalName = "Bronze", Amount = 4, Station = CraftingStations.Forge, StationLevel = 1 },
            new Tier { Level = 3, Metal = "Iron", MetalName = "Ferro", Amount = 6, Station = CraftingStations.Forge, StationLevel = 2 },
            new Tier { Level = 4, Metal = "Silver", MetalName = "Prata", Amount = 8, Station = CraftingStations.Forge, StationLevel = 3 },
            new Tier { Level = 5, Metal = "BlackMetal", MetalName = "Ferro Negro", Amount = 10, Station = CraftingStations.Forge, StationLevel = 4 },
            new Tier { Level = 6, Metal = "FlametalNew", MetalName = "Flametal", Amount = 10, Station = CraftingStations.BlackForge, StationLevel = 1 }
        };

        private class Family
        {
            public string Id;
            public string Name;
            public string Article; // "do" / "da" nas descrições
            public string Material;
            public int MaterialAmount;
            public string Model; // modelo 3D (null enquanto não houver)
        }

        private static readonly Family[] Families =
        {
            new Family { Id = FluteItem.InstrumentId, Name = FluteItem.DisplayName, Article = "da", Material = "FineWood", MaterialAmount = 2, Model = "Cantigas_Modelo_Flute" },
            new Family { Id = LuteItem.InstrumentId, Name = LuteItem.DisplayName, Article = "do", Material = "FineWood", MaterialAmount = 2, Model = "Cantigas_Modelo_Lute" },
            new Family { Id = DrumItem.InstrumentId, Name = DrumItem.DisplayName, Article = "do", Material = "LeatherScraps", MaterialAmount = 2, Model = "Cantigas_Modelo_Drum" }
        };

        /// <summary>Nível (1 a 6) de um item de instrumento pelo nome do item no jogo</summary>
        public static int LevelOfItem(string itemPrefabName)
        {
            foreach (Family family in Families)
            {
                for (int level = 1; level <= 6; level++)
                {
                    if (InstrumentRegistry.ItemName(family.Id, level) == itemPrefabName)
                        return level;
                }
            }

            return 1;
        }

        public static void RegisterAll()
        {
            foreach (Family family in Families)
            {
                // O nível 1 já foi registrado pelo próprio item; aqui só se liga o nome ao instrumento
                InstrumentRegistry.RegisterItem(InstrumentRegistry.ItemName(family.Id, 1), family.Id, 1);

                foreach (Tier tier in Tiers)
                    Register(family, tier);
            }
        }

        private static void Register(Family family, Tier tier)
        {
            string itemName = InstrumentRegistry.ItemName(family.Id, tier.Level);
            string previous = InstrumentRegistry.ItemName(family.Id, tier.Level - 1);

            var itemConfig = new ItemConfig
            {
                Name = $"{family.Name} de {tier.MetalName}",
                Description = $"Nível {tier.Level} {family.Article} {family.Name.ToLowerInvariant()}: bônus mais fortes e mais longos.",
                CraftingStation = tier.Station,
                MinStationLevel = tier.StationLevel,
                Requirements = new[]
                {
                    new RequirementConfig(previous, 1),
                    new RequirementConfig(tier.Metal, tier.Amount, 1),
                    new RequirementConfig(family.Material, family.MaterialAmount, 0)
                }
            };

            var customItem = new CustomItem(itemName, "SwordWood", itemConfig);

            var shared = customItem.ItemPrefab
                .GetComponent<ItemDrop>()
                .m_itemData
                .m_shared;

            ItemRules.Apply(shared, upgradeable: true);

            ItemModels.Apply(customItem.ItemPrefab, family.Id, family.Model);

            ItemManager.Instance.AddItem(customItem);

            InstrumentRegistry.RegisterItem(itemName, family.Id, tier.Level);
        }
    }
}
