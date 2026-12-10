using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Jotunn.Managers;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Audio
{
    /// <summary>Carrega os WAV de Audio\&lt;Instrumento&gt; e registra um som por nota.</summary>
    public static class InstrumentAudioPrefabs
    {
        private class Voice
        {
            public string Folder;      // Audio\<Folder> e parte do nome do prefab
            public string[] Base;
            public string[] High;
            public float SpatialBlend;
            public bool PlayOnAwake;
            public float MaxDistance;
            public bool GainFromConfig; // o tambor recebe ganho direto nas amostras
        }

        private static readonly Voice[] Voices =
        {
            new Voice
            {
                Folder = "Flute",
                Base = new[] { "Flute_Base_01_D4.wav", "Flute_Base_02_E4.wav", "Flute_Base_03_F4.wav", "Flute_Base_04_G4.wav", "Flute_Base_05_A4.wav", "Flute_Base_06_B4.wav", "Flute_Base_07_C5.wav" },
                High = new[] { "Flute_High_01_D5.wav", "Flute_High_02_E5.wav", "Flute_High_03_F5.wav", "Flute_High_04_G5.wav", "Flute_High_05_A5.wav", "Flute_High_06_B5.wav", "Flute_High_07_C6.wav" },
                SpatialBlend = 1f, PlayOnAwake = true, MaxDistance = 20f
            },
            new Voice
            {
                Folder = "Lute",
                Base = new[] { "Lute_Base_01_D4.wav", "Lute_Base_02_E4.wav", "Lute_Base_03_F4.wav", "Lute_Base_04_G4.wav", "Lute_Base_05_A4.wav", "Lute_Base_06_B4.wav", "Lute_Base_07_C5.wav" },
                High = new[] { "Lute_High_01_D5.wav", "Lute_High_02_E5.wav", "Lute_High_03_F5.wav", "Lute_High_04_G5.wav", "Lute_High_05_A5.wav", "Lute_High_06_B5.wav", "Lute_High_07_C6.wav" },
                SpatialBlend = 1f, PlayOnAwake = true, MaxDistance = 20f
            },
            new Voice
            {
                // O tambor não é totalmente 3D, para ter mais corpo e alcance
                Folder = "Drum",
                Base = new[] { "Drum_Base_01.wav", "Drum_Base_02.wav", "Drum_Base_03.wav", "Drum_Base_04.wav", "Drum_Base_05.wav", "Drum_Base_06.wav", "Drum_Base_07.wav" },
                High = new[] { "Drum_High_01.wav", "Drum_High_02.wav", "Drum_High_03.wav", "Drum_High_04.wav", "Drum_High_05.wav", "Drum_High_06.wav", "Drum_High_07.wav" },
                SpatialBlend = 0.85f, PlayOnAwake = false, MaxDistance = 35f, GainFromConfig = true
            }
        };

        public static void Register()
        {
            foreach (Voice voice in Voices)
            {
                for (int i = 0; i < voice.Base.Length; i++)
                    RegisterOne(voice, $"cantigas_{voice.Folder.ToLowerInvariant()}_base_{i + 1}", voice.Base[i]);

                for (int i = 0; i < voice.High.Length; i++)
                    RegisterOne(voice, $"cantigas_{voice.Folder.ToLowerInvariant()}_high_{i + 1}", voice.High[i]);
            }
        }

        private static void RegisterOne(Voice voice, string prefabName, string fileName)
        {
            if (PrefabManager.Instance.GetPrefab(prefabName) != null)
                return;

            string audioPath = Path.Combine(CantigasDeValhallaMod.ModFolder, "Audio", voice.Folder, fileName);

            if (!File.Exists(audioPath))
            {
                CantigasDeValhallaMod.Log.LogWarning($"Áudio não encontrado: {audioPath}");
                return;
            }

            CantigasDeValhallaMod.Instance.StartCoroutine(LoadAndRegister(voice, prefabName, audioPath));
        }

        /// <summary>Ganho nas amostras, porque o AudioSource não passa de volume 1; o tanh evita estourar.</summary>
        private static void ApplyGain(AudioClip clip, float gain)
        {
            if (gain <= 1f)
                return;

            var data = new float[clip.samples * clip.channels];

            if (!clip.GetData(data, 0))
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"Não foi possível ler os dados de {clip.name}; ganho do tambor ignorado");
                return;
            }

            for (int i = 0; i < data.Length; i++)
                data[i] = (float)System.Math.Tanh(data[i] * gain);

            clip.SetData(data, 0);
        }

        private static IEnumerator LoadAndRegister(Voice voice, string prefabName, string audioPath)
        {
            using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip("file://" + audioPath, AudioType.WAV);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Falha ao carregar áudio: {audioPath} | {request.error}");
                yield break;
            }

            var clip = DownloadHandlerAudioClip.GetContent(request);
            if (clip == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"AudioClip nulo: {audioPath}");
                yield break;
            }

            if (voice.GainFromConfig)
                ApplyGain(clip, InstrumentConfig.DrumGain.Value);

            var go = new GameObject(prefabName);

            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = voice.SpatialBlend;
            source.playOnAwake = voice.PlayOnAwake;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = voice.MaxDistance;
            source.volume = 1f; // o volume final é decidido por quem toca

            PrefabManager.Instance.AddPrefab(go);

            CantigasDeValhallaMod.Verbose($"Áudio registrado: {prefabName}");
        }
    }
}
