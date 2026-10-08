using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Decide se há "música" por perto: uma nota solta não conta, são precisas várias notas
    /// seguidas (padrão: 5 em 8 segundos). Quando há, o jogador ganha o descanso musical e
    /// a música de fundo do Valheim é silenciada, tanto para quem toca quanto para quem ouve.
    /// </summary>
    public static class MusicActivity
    {
        /// <summary>Instantes das últimas notas de cada jogador que está tocando</summary>
        private static readonly Dictionary<int, Queue<float>> _recentNotes = new();

        /// <summary>
        /// Chamado a cada nota tocada (por mim ou por outro jogador).
        /// </summary>
        public static void OnNoteHeard(Player source)
        {
            Player local = Player.m_localPlayer;
            if (local == null || source == null)
                return;

            // O Conjurador de Canto mostra o efeito já na primeira nota (a música começa de uma vez); com os outros
            // instrumentos são precisas várias notas seguidas. A contagem corre em todo caso.
            bool counts = CountsAsMusic(source);
            if (!counts && Items.ItemModels.FindLiveModel(Instruments.InstrumentRegistry.ConjurerId, source) == null)
                return;

            // Só quem está por perto de quem toca (o próprio músico sempre conta)
            if (source != local
                && Vector3.Distance(local.transform.position, source.transform.position) > InstrumentConfig.MusicRadius.Value)
                return;

            if (counts)
                GameMusicDucker.Duck();

            ShowEffect(source);
        }

        // ---- efeito em volta de quem toca ----

        /// <summary>Quanto tempo o efeito fica depois da última nota (o mesmo do silêncio da música do jogo)</summary>
        private const float EffectLingerSeconds = 4f;

        private class PlayerEffect
        {
            public Player Player;
            public GameObject[] Objects;
            public float LastNote;
        }

        private static readonly Dictionary<int, PlayerEffect> _effects = new();
        private static Coroutine _effectRoutine;

        private static void ShowEffect(Player source)
        {
            int id = source.GetInstanceID();

            if (_effects.TryGetValue(id, out PlayerEffect existing))
            {
                existing.LastNote = Time.time;
                return;
            }

            GameObject[] objects = new GameObject[0];

            // Com o Conjurador de Canto na mão, o efeito (o do hidromel de Berserkir) sai da orbe, não do personagem
            string orbEffect = InstrumentConfig.MusicEffectConjurer.Value;
            Transform orb = string.IsNullOrWhiteSpace(orbEffect)
                ? null
                : Items.ItemModels.FindLiveModel(Instruments.InstrumentRegistry.ConjurerId, source);

            if (orb != null)
            {
                objects = CastEffects.SpawnLocalVisual(orbEffect.Trim(), orb, InstrumentConfig.MusicEffectConjurerScale.Value);
            }
            else
            {
                string name = InstrumentConfig.MusicEffect.Value;
                if (string.IsNullOrWhiteSpace(name))
                    return;

                objects = CastEffects.SpawnOnBody(name.Trim(), source, InstrumentConfig.MusicEffectScale.Value);
            }

            if (objects.Length == 0)
                return;

            _effects[id] = new PlayerEffect { Player = source, Objects = objects, LastNote = Time.time };

            if (_effectRoutine == null)
                _effectRoutine = CantigasDeValhallaMod.Instance.StartCoroutine(EffectLoop());
        }

        /// <summary>Esquece este jogador (saiu do jogo ou do alcance): o efeito dele já foi apagado por CastEffects.RemoveAttachedTo</summary>
        public static void Forget(Player player)
        {
            if (player == null)
                return;

            int id = player.GetInstanceID();
            _effects.Remove(id);
            _recentNotes.Remove(id);
        }

        /// <summary>Tira o efeito de quem parou de tocar, sumiu do mundo ou foi para longe</summary>
        private static IEnumerator EffectLoop()
        {
            var finished = new List<int>();

            while (_effects.Count > 0)
            {
                yield return new WaitForSeconds(0.5f);

                Player local = Player.m_localPlayer;
                finished.Clear();

                foreach (KeyValuePair<int, PlayerEffect> pair in _effects)
                {
                    PlayerEffect effect = pair.Value;

                    // O efeito preso à orbe some junto com ela (guardou o Conjurador): não há mais o que apagar
                    bool destroyed = true;
                    foreach (GameObject go in effect.Objects)
                    {
                        if (go != null)
                            destroyed = false;
                    }

                    bool gone = effect.Player == null
                                || destroyed
                                || local == null
                                || Time.time - effect.LastNote > EffectLingerSeconds
                                || (effect.Player != local
                                    && Vector3.Distance(local.transform.position, effect.Player.transform.position)
                                        > InstrumentConfig.MusicRadius.Value);

                    if (gone)
                        finished.Add(pair.Key);
                }

                foreach (int id in finished)
                {
                    foreach (GameObject go in _effects[id].Objects)
                        CastEffects.Remove(go);

                    _effects.Remove(id);
                }
            }

            _effectRoutine = null;
        }

        /// <summary>Registra a nota e diz se este jogador já tocou o mínimo na janela de tempo</summary>
        private static bool CountsAsMusic(Player source)
        {
            float now = Time.time;
            float window = InstrumentConfig.MusicWindowSeconds.Value;
            int id = source.GetInstanceID();

            if (!_recentNotes.TryGetValue(id, out Queue<float> notes))
            {
                notes = new Queue<float>();
                _recentNotes[id] = notes;
            }

            notes.Enqueue(now);

            while (notes.Count > 0 && now - notes.Peek() > window)
                notes.Dequeue();

            return notes.Count >= InstrumentConfig.MusicMinNotes.Value;
        }
    }
}
