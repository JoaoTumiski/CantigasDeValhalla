using System.Collections.Generic;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Instruments
{
    public static class InstrumentRegistry
    {
        private static readonly Dictionary<string, InstrumentAudioProfile>
            _audioProfiles = new();

        /// <summary>Conjurador de Canto: toca flauta + alaúde + tambor juntos (só para ouvir)</summary>
        public const string ConjurerId = "Conjurer";

        private static readonly string[] ConjurerVoices = { "Flute", "Lute", "Drum" };

        /// <summary>Prefixo dos nomes dos itens no jogo (Cantigas_Lute, Cantigas_Lute_L2...), para não colidir com outros mods</summary>
        public const string ItemPrefix = "Cantigas_";

        /// <summary>Nome do item no jogo para um instrumento em um nível: Cantigas_Lute no 1, Cantigas_Lute_L3 no 3</summary>
        public static string ItemName(string instrumentId, int level) =>
            ItemPrefix + instrumentId + (level > 1 ? "_L" + level : "");

        /// <summary>
        /// Registra os perfis. Chamado no Awake, depois de InstrumentConfig.Init,
        /// porque o volume de cada instrumento vem do arquivo de configuração.
        /// </summary>
        public static void Init()
        {
            Register(
                ConjurerId,
                new InstrumentAudioProfile(
                    baseSfx: null,   // não usado: cada voz usa o próprio banco
                    highSfx: null,
                    volume: 1f
                )
            );

            Register(
                "Drum",
                new InstrumentAudioProfile(
                    baseSfx: null,   // não usado
                    highSfx: null,   // não usado
                    volume: InstrumentConfig.VolumeDrum.Value
                )
            );

            Register(
                "Flute",
                new InstrumentAudioProfile(
                    baseSfx: "cantigas_flute_base",
                    highSfx: "cantigas_flute_high",
                    volume: InstrumentConfig.VolumeFlute.Value
                )
            );

            Register(
                "Lute",
                new InstrumentAudioProfile(
                    baseSfx: "sfx_pickaxe_hit",
                    highSfx: "sfx_bow_draw",
                    volume: InstrumentConfig.VolumeLute.Value
                )
            );
        }

        public static void Register(
            string instrumentId,
            InstrumentAudioProfile profile)
        {
            if (string.IsNullOrEmpty(instrumentId) || profile == null)
                return;

            _audioProfiles[instrumentId] = profile;
        }

        /// <summary>Instrumentos que realmente soam para um ID (o Conjurador de Canto vira os 3)</summary>
        public static string[] Voices(string instrumentId)
        {
            return instrumentId == ConjurerId
                ? ConjurerVoices
                : new[] { instrumentId };
        }

        /// <summary>
        /// ID do instrumento na mão do jogador, ou null se não for um instrumento registrado
        /// </summary>
        public static string GetHeldInstrumentId(Player player)
        {
            var item = player != null ? player.GetCurrentWeapon() : null;
            if (item == null || item.m_dropPrefab == null)
                return null;

            return InstrumentIdOfItem(item.m_dropPrefab.name);
        }

        /// <summary>Nível (1 a 6) do instrumento na mão do jogador; 1 se não houver instrumento</summary>
        public static int GetHeldInstrumentLevel(Player player)
        {
            var item = player != null ? player.GetCurrentWeapon() : null;
            if (item == null || item.m_dropPrefab == null)
                return 1;

            return _itemTiers.TryGetValue(item.m_dropPrefab.name, out var tier) ? tier.level : 1;
        }

        // Cada item do jogo (flauta, flauta de bronze...) pertence a um instrumento e tem um nível
        private static readonly Dictionary<string, (string instrumentId, int level)> _itemTiers = new();

        /// <summary>Liga o nome de um item do jogo ao instrumento e ao nível dele (chamado ao registrar os itens)</summary>
        public static void RegisterItem(string itemPrefabName, string instrumentId, int level)
        {
            _itemTiers[itemPrefabName] = (instrumentId, level);
        }

        /// <summary>Instrumento (Flute, Lute, Drum, Conjurer) a que um item pertence, ou null se não for um instrumento</summary>
        public static string InstrumentIdOfItem(string itemPrefabName)
        {
            return _itemTiers.TryGetValue(itemPrefabName, out var tier) ? tier.instrumentId : null;
        }

        public static InstrumentAudioProfile GetProfile(
            string instrumentId)
        {
            if (string.IsNullOrEmpty(instrumentId))
                return null;

            _audioProfiles.TryGetValue(
                instrumentId,
                out var profile
            );

            return profile;
        }
    }
}
