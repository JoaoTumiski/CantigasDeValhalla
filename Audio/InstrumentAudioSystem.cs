using UnityEngine;
using Jotunn.Managers;
using System.Collections.Generic;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Audio
{
    public static class InstrumentAudioSystem
    {
        private static readonly Dictionary<string, GameObject> _prefabCache =
            new();

        public static void Play(
            Player player,
            InstrumentAudioProfile profile,
            bool octaveUp,
            float volume = 1f)
        {
            if (profile == null || player == null)
                return;

            string sfxName =
                octaveUp ? profile.HighSfx : profile.BaseSfx;

            if (string.IsNullOrEmpty(sfxName))
                return;

            if (!_prefabCache.TryGetValue(sfxName, out var prefab))
            {
                prefab = PrefabManager.Instance.GetPrefab(sfxName);
                _prefabCache[sfxName] = prefab;
            }

            if (prefab == null)
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"SFX não encontrado: {sfxName}"
                );
                return;
            }

            var go = UnityEngine.Object.Instantiate(
                prefab,
                player.transform.position,
                Quaternion.identity
            );

            // Volume por instrumento
            var source = go.GetComponent<AudioSource>();
            if (source != null)
            {
                source.volume *= profile.Volume * volume * InstrumentConfig.LiveMasterVolume;
            }
        }

        public static void PlayRaw(
            Player player,
            string sfxName,
            float volume)
        {
            if (player == null || string.IsNullOrEmpty(sfxName))
                return;

            if (!_prefabCache.TryGetValue(sfxName, out var prefab) || prefab == null)
            {
                prefab = PrefabManager.Instance.GetPrefab(sfxName);

                if (prefab != null)
                    _prefabCache[sfxName] = prefab;
            }

            if (prefab == null)
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"[AUDIO] SFX ainda não disponível: {sfxName}"
                );
                return;
            }

            var go = Object.Instantiate(
                prefab,
                player.transform.position,
                Quaternion.identity
            );

            var source = go.GetComponent<AudioSource>();
            if (source != null)
            {

                source.volume *= volume * InstrumentConfig.LiveMasterVolume;

                source.Play();
            }

            // Batida repetida corta a anterior do mesmo som (senão os golpes se empilham e embolam)
            if (sfxName.StartsWith(DrumSoundPrefix))
            {
                string key = player.GetInstanceID() + sfxName;

                if (_lastDrumHit.TryGetValue(key, out GameObject previous) && previous != null)
                    Object.Destroy(previous);

                _lastDrumHit[key] = go;
            }

            Object.Destroy(go, 3f);
        }

        private const string DrumSoundPrefix = "cantigas_drum_";

        private static readonly Dictionary<string, GameObject> _lastDrumHit = new();


    }
}
