using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla
{
    /// <summary>
    /// Todos precisam do mod na mesma versão (maior e menor). Ao mudar o formato de uma mensagem de rede,
    /// suba a versão menor.
    /// </summary>
    [BepInPlugin(
        "babayaga.cantigasdevalhalla",
        "Cantigas de Valhalla",
        "1.0.1")]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class CantigasDeValhallaMod : BaseUnityPlugin
    {
        internal static CantigasDeValhallaMod Instance;
        internal static ManualLogSource Log;

        /// <summary>Pasta da DLL, onde ficam Audio\ e Songs\. O nome dela muda conforme a instalação.</summary>
        internal static string ModFolder;

        /// <summary>Registro detalhado, que só existe na compilação Debug.</summary>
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

        /// <summary>O Jotunn dispara este evento a cada entrada num mundo, mas o registro só pode ser feito uma vez.</summary>
        private static bool _registered;

        private void OnVanillaPrefabsAvailable()
        {
            if (_registered)
                return;

            _registered = true;

            Items.DrumItem.Register();
            Items.FluteItem.Register();
            Items.LuteItem.Register();
            Items.InstrumentUpgrades.RegisterAll();

            Items.ConjurerItem.Register();

            Audio.InstrumentAudioPrefabs.Register();

            Instruments.InstrumentSoundBanksBootstrap.RegisterAll();

            Bard.BardEffects.Register();

            StartCoroutine(Bard.CastEffects.OrphanWatch());

            Verbose("Itens, sons e efeitos registrados");
        }
    }
}
