using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla
{
    /// <summary>
    /// Todos os jogadores precisam ter o mod, na mesma versão principal e secundária (por exemplo 1.0.x):
    /// a rede troca mensagens próprias (notas, conjuração, banda). Ao mudar o formato de uma mensagem,
    /// suba a versão secundária para o jogo recusar quem ficou para trás.
    /// </summary>
    [BepInPlugin(
        "babayaga.cantigasdevalhalla",
        "Cantigas de Valhalla",
        "1.0.0")]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class CantigasDeValhallaMod : BaseUnityPlugin
    {
        internal static CantigasDeValhallaMod Instance;
        internal static ManualLogSource Log;

        /// <summary>
        /// Pasta onde está a DLL do mod (a dos áudios em Audio\ e a das músicas de fora em Songs\). Vem da própria DLL, então
        /// vale em qualquer instalação: pelo Thunderstore a pasta tem outro nome que na instalação manual.
        /// </summary>
        internal static string ModFolder;

        /// <summary>
        /// Registro detalhado (rede, banda, bônus) só para quem desenvolve: as chamadas existem apenas na compilação de
        /// depuração (Debug) e somem por inteiro na versão que vai para os jogadores (Release). Avisos e erros sempre aparecem.
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        internal static void Verbose(string message)
        {
            Log.LogInfo(message);
        }

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            ModFolder = System.IO.Path.GetDirectoryName(Info.Location);

            InstrumentConfig.Init(Config);
            Instruments.InstrumentRegistry.Init();

            // A habilidade Bardo precisa existir antes de o jogo carregar o personagem
            Bard.BardSkill.Register();

            PrefabManager.OnVanillaPrefabsAvailable +=
                OnVanillaPrefabsAvailable;

            var harmony = new Harmony("babayaga.cantigasdevalhalla");
            harmony.PatchAll();

            Log.LogInfo("Cantigas de Valhalla carregado");
        }

        /// <summary>
        /// O Jotunn avisa de novo cada vez que o jogador sai de um mundo e entra em outro na mesma sessão.
        /// Itens, sons e efeitos só se registram uma vez (o Jotunn guarda e recoloca nos mundos seguintes);
        /// repetir daria erro de "nome já existe".
        /// </summary>
        private static bool _registered;

        private void OnVanillaPrefabsAvailable()
        {
            if (_registered)
                return;

            _registered = true;

            // Itens
            Items.DrumItem.Register();
            Items.FluteItem.Register();
            Items.LuteItem.Register();
            Items.InstrumentUpgrades.RegisterAll(); // níveis 2 a 6 (e liga cada item ao seu instrumento)

            // Conjurador de Canto: os 3 instrumentos num só (a receita gasta flauta, alaúde e tambor)
            Items.ConjurerItem.Register();

            // Áudios
            Audio.InstrumentAudioPrefabs.Register();

            Instruments.InstrumentSoundBanksBootstrap.RegisterAll();

            // Efeitos de status dos bônus do bardo e a espera de cada música
            Bard.BardEffects.Register();

            // Rede de segurança: apaga de tempos em tempos os efeitos do mod que ficaram soltos no mundo sem dono
            StartCoroutine(Bard.CastEffects.OrphanWatch());

            Verbose("Itens, sons e efeitos registrados");
        }
    }
}
