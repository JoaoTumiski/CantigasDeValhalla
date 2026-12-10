using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Network;
using CantigasDeValhalla.Playback;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Efeitos do mod: o do bônus conquistado e os que aparecem em quem está tocando.</summary>
    public static class CastEffects
    {
        public static void Play(Player player, string instrumentId, float strength)
        {
            PlayChord(player, instrumentId, strength);
            SpawnEffects(InstrumentConfig.BardCastEffects.Value, player, Mathf.Lerp(0.7f, 1.3f, strength));
        }

        private static void PlayChord(Player player, string instrumentId, float strength)
        {
            float volume = Mathf.Lerp(0.45f, 1f, strength);

            foreach (int note in new[] { 1, 3, 5 })
            {
                InstrumentPlayback.OnLocalNote(player, instrumentId, note, true, volume);
                InstrumentNoteNetwork.Send(player, instrumentId, note, true, volume);
            }
        }

        /// <summary>Cria efeitos do jogo presos ao jogador (nomes separados por vírgula). Devolve quantos criou.</summary>
        public static int SpawnEffects(string names, Player player, float scale)
        {
            var data = new List<EffectList.EffectData>();

            foreach (string raw in names.Split(','))
            {
                string name = raw.Trim();
                if (name.Length == 0)
                    continue;

                GameObject prefab = PrefabManager.Instance.GetPrefab(name);
                if (prefab == null)
                {
                    CantigasDeValhallaMod.Log.LogWarning($"Efeito não encontrado no jogo: {name}");
                    continue;
                }

                data.Add(new EffectList.EffectData
                {
                    m_prefab = prefab,
                    m_enabled = true,
                    m_variant = -1,
                    m_attach = true
                });
            }

            if (data.Count == 0)
                return 0;

            var list = new EffectList { m_effectPrefabs = data.ToArray() };
            GameObject[] created = list.Create(player.GetCenterPoint(), Quaternion.identity, player.transform);

            _spawned.RemoveAll(g => g == null);

            foreach (GameObject go in created)
            {
                go.transform.localScale *= scale;
                MakeTemporary(go);
                _spawned.Add(go);
            }

            return created.Length;
        }

        private static readonly List<GameObject> _spawned = new();

        public static void Remove(GameObject go)
        {
            if (go == null)
                return;

            var view = go.GetComponent<ZNetView>();

            // Saindo do jogo a rede pode já não existir; o registro é temporário e não vai para o mundo salvo
            if (view != null && view.IsValid() && ZNetScene.instance != null)
            {
                view.ClaimOwnership();
                view.Destroy();
            }
            else
            {
                Object.Destroy(go);
            }
        }

        // Efeitos são objetos de rede: se ficarem persistentes, reaparecem soltos no mundo. Por isso são temporários,
        // etiquetados, apagados antes de o jogador ser destruído e varridos de tempos em tempos.

        private const string MarkerKey = "Cantigas_Efeito";

        private static void MakeTemporary(GameObject go)
        {
            var view = go.GetComponent<ZNetView>();
            if (view == null || !view.IsValid())
                return;

            ZDO zdo = view.GetZDO();
            zdo.Persistent = false;
            zdo.Set(MarkerKey, true);
        }

        public static int RemoveAttachedTo(Player player)
        {
            if (player == null)
                return 0;

            int removed = 0;

            foreach (GameObject go in _spawned.ToArray())
            {
                if (go == null || !go.transform.IsChildOf(player.transform))
                    continue;

                Remove(go);
                removed++;
            }

            _spawned.RemoveAll(g => g == null);
            return removed;
        }

        public static int PurgeOrphans()
        {
            if (ZNetScene.instance == null)
                return 0;

            int removed = 0;

            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                if (view == null || !view.IsValid() || view.HasOwner() || _spawned.Contains(view.gameObject))
                    continue;

                // Preso a um jogador: está em uso
                if (view.GetComponentInParent<Player>() != null)
                    continue;

                if (!view.GetZDO().GetBool(MarkerKey, false))
                    continue;

                view.ClaimOwnership();
                view.Destroy();
                removed++;
            }

            return removed;
        }

        public static System.Collections.IEnumerator OrphanWatch()
        {
            while (true)
            {
                yield return new WaitForSeconds(20f);

                if (Player.m_localPlayer == null || ZNetScene.instance == null)
                    continue;

                int removed = PurgeOrphans();
                if (removed > 0)
                    CantigasDeValhallaMod.Verbose($"Efeitos órfãos apagados: {removed}");
            }
        }

        /// <summary>Efeito em volta do corpo, só neste computador. Apagar com Remove.</summary>
        public static GameObject[] SpawnOnBody(string name, Player player, float scale)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(name);
            if (prefab == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Efeito não encontrado no jogo: {name}");
                return new GameObject[0];
            }

            var list = new EffectList
            {
                m_effectPrefabs = new[]
                {
                    new EffectList.EffectData { m_prefab = prefab, m_enabled = true, m_variant = -1, m_attach = true }
                }
            };

            GameObject[] created = list.Create(player.GetCenterPoint(), Quaternion.identity, player.transform);

            _spawned.RemoveAll(g => g == null);

            foreach (GameObject go in created)
            {
                go.transform.localScale *= scale;
                MakeTemporary(go);
                _spawned.Add(go);
            }

            return created;
        }

        /// <summary>Efeito visual preso a um ponto (a orbe do Conjurador), sem objeto de rede. Apagar com Remove.</summary>
        public static GameObject[] SpawnLocalVisual(string name, Transform anchor, float scale)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(name);
            if (prefab == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Efeito não encontrado no jogo: {name}");
                return new GameObject[0];
            }

            GameObject effect;

            ZNetView.m_forceDisableInit = true;
            try
            {
                effect = Object.Instantiate(prefab, anchor.position, anchor.rotation, anchor);
            }
            finally
            {
                ZNetView.m_forceDisableInit = false;
            }

            foreach (MonoBehaviour behaviour in effect.GetComponentsInChildren<MonoBehaviour>(true))
                Object.Destroy(behaviour);

            effect.transform.localScale = Vector3.one * scale;

            foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
                system.Play();

            _spawned.RemoveAll(g => g == null);
            _spawned.Add(effect);

            return new[] { effect };
        }

        /// <summary>Efeito no chão, só neste computador. fitRadius maior que 0 ajusta o efeito a esse raio, em metros.</summary>
        public static GameObject[] SpawnOnGround(string name, Transform anchor, float scale, float fitRadius = 0f)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(name);
            if (prefab == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Efeito não encontrado no jogo: {name}");
                return new GameObject[0];
            }

            var list = new EffectList
            {
                m_effectPrefabs = new[]
                {
                    new EffectList.EffectData { m_prefab = prefab, m_enabled = true, m_variant = -1, m_attach = true }
                }
            };

            GameObject[] created = list.Create(anchor.position, Quaternion.identity, anchor);

            _spawned.RemoveAll(g => g == null);

            foreach (GameObject go in created)
            {
                float factor = scale;

                if (fitRadius > 0f)
                {
                    float natural = VisibleRadius(go);

                    CantigasDeValhallaMod.Verbose(
                        $"{name}: raio visível original {natural:0.0#} m, ajustando para {fitRadius:0.0#} m");

                    if (natural > 0.05f)
                        factor *= fitRadius / natural;
                }

                go.transform.localScale *= factor;
                MakeTemporary(go);
                _spawned.Add(go);
            }

            return created;
        }

        /// <summary>Raio visível do efeito (malhas têm prioridade sobre partículas), ou 0.</summary>
        private static float VisibleRadius(GameObject go)
        {
            var meshBounds = new Bounds();
            var particleBounds = new Bounds();
            bool hasMesh = false, hasParticles = false;

            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                {
                    if (hasParticles) particleBounds.Encapsulate(renderer.bounds);
                    else { particleBounds = renderer.bounds; hasParticles = true; }
                }
                else
                {
                    if (hasMesh) meshBounds.Encapsulate(renderer.bounds);
                    else { meshBounds = renderer.bounds; hasMesh = true; }
                }
            }

            Bounds chosen = hasMesh ? meshBounds : particleBounds;
            return hasMesh || hasParticles ? Mathf.Max(chosen.extents.x, chosen.extents.z) : 0f;
        }
    }
}
