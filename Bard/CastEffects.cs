using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Network;
using CantigasDeValhalla.Playback;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Efeito de "amuleto" quando o bônus é concedido: um acorde do instrumento (que os jogadores
    /// por perto também ouvem, pelo mesmo caminho das notas) e um efeito visual do jogo no personagem.
    /// A intensidade acompanha a força do bônus.
    /// </summary>
    public static class CastEffects
    {
        public static void Play(Player player, string instrumentId, float strength)
        {
            PlayChord(player, instrumentId, strength);
            SpawnEffects(InstrumentConfig.BardCastEffects.Value, player, Mathf.Lerp(0.7f, 1.3f, strength));
        }

        /// <summary>Três notas juntas (1, 3 e 5 na oitava alta), mais fortes quanto maior o bônus</summary>
        private static void PlayChord(Player player, string instrumentId, float strength)
        {
            float volume = Mathf.Lerp(0.45f, 1f, strength);

            foreach (int note in new[] { 1, 3, 5 })
            {
                InstrumentPlayback.OnLocalNote(player, instrumentId, note, true, volume);
                InstrumentNoteNetwork.Send(player, instrumentId, note, true, volume);
            }
        }

        /// <summary>
        /// Cria efeitos do jogo (visuais e sons) presos ao jogador. Aceita vários nomes separados por vírgula.
        /// Devolve quantos foram criados.
        /// </summary>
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

            // A escala acompanha a força do bônus (mantém o tamanho original do efeito como base)
            _spawned.RemoveAll(g => g == null);

            foreach (GameObject go in created)
            {
                go.transform.localScale *= scale;
                MakeTemporary(go);
                _spawned.Add(go);
            }

            return created.Length;
        }

        /// <summary>Tudo que foi criado por aqui e ainda existe (para apagar junto com o jogador a que está preso)</summary>
        private static readonly List<GameObject> _spawned = new();

        /// <summary>Apaga um efeito criado por aqui (se tiver objeto de rede, o jogo apaga para todos)</summary>
        public static void Remove(GameObject go)
        {
            if (go == null)
                return;

            var view = go.GetComponent<ZNetView>();

            // Saindo do jogo o mundo de rede já pode não existir: aí basta destruir o objeto (o registro de rede, que é
            // temporário, não vai para o arquivo do mundo)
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

        // ---- efeitos que não podem ficar para trás ----
        //
        // Os efeitos do jogo (vaga-lumes, campo de força...) são objetos de rede (ZNetView). Se o jogador sai do jogo, ou o
        // personagem some, o objeto é destruído junto com ele, mas o REGISTRO de rede (ZDO) continua e, se for persistente,
        // vai para o arquivo do mundo: na próxima vez o efeito reaparece solto, sem dono, e nada o remove. Por isso:
        //  1) todo efeito criado aqui é marcado como temporário (não persistente) e etiquetado;
        //  2) os efeitos presos a um jogador são apagados ANTES de ele ser destruído (RemoveAttachedTo);
        //  3) de tempos em tempos os etiquetados sem dono são varridos (PurgeOrphans).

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

        /// <summary>Apaga os efeitos presos a este jogador (chamado antes de o jogo destruir o personagem)</summary>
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

        /// <summary>
        /// Apaga efeitos soltos no mundo, sem dono e sem estar presos a um jogador, que foram etiquetados por este mod.
        /// Devolve quantos apagou.
        /// </summary>
        public static int PurgeOrphans()
        {
            if (ZNetScene.instance == null)
                return 0;

            int removed = 0;

            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                if (view == null || !view.IsValid() || view.HasOwner() || _spawned.Contains(view.gameObject))
                    continue;

                // Preso a um jogador: é de alguém tocando agora, não um órfão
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

        /// <summary>Varre os órfãos etiquetados de tempos em tempos enquanto se joga (rede de segurança)</summary>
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

        /// <summary>
        /// Cria um efeito do jogo em volta do corpo do jogador, seguindo ele. Só neste
        /// computador: cada um cria o seu para quem toca por perto. O chamador guarda o resultado e usa Remove.
        /// </summary>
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

        /// <summary>
        /// Cria um efeito do jogo preso a um ponto (a orbe do Conjurador), só visual e só neste computador: sem objeto de
        /// rede (como o jogo faz nas prévias), então não pode ficar solto no mundo. As peças que dependem de rede ou
        /// apagam o efeito sozinhas são tiradas; quem chama decide quando apagar (com Remove). O efeito já começa
        /// de uma vez, com o tamanho original vezes <paramref name="scale"/>.
        /// </summary>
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

        /// <summary>
        /// Cria um efeito do jogo no chão, na posição do objeto dado, seguindo ele. Só neste computador:
        /// cada jogador cria o seu quando fica sabendo da banda. O chamador guarda o resultado e usa Remove.
        /// </summary>
        /// <param name="fitRadius">
        /// Se maior que 0, o efeito é redimensionado para ter este raio em metros (medido pelo tamanho visível
        /// dele); a escala então é um ajuste fino em cima disso. 0 = só a escala, sobre o tamanho original.
        /// </param>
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

        /// <summary>
        /// Raio (no chão, em metros) que o efeito ocupa: o maior lado da caixa em volta das partes visíveis.
        /// Malhas valem mais que partículas (a caixa das partículas é imprecisa); 0 se não houver nada medível.
        /// </summary>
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
