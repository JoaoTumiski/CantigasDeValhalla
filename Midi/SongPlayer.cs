using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Network;
using CantigasDeValhalla.Playback;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Toca um MidiSong com o instrumento equipado pelo jogador local.
    /// Cada nota passa pelo mesmo caminho das teclas (local + rede).
    /// Repete em loop até o jogador parar, trocar de item ou morrer.
    /// </summary>
    public static class SongPlayer
    {
        // Evita travar o jogo / lotar a rede com acordes ou trechos muito densos
        private const int MaxNotesPerFrame = 8;

        // Abaixo disso o loop viraria um laço instantâneo
        private const float MinLoopLength = 0.5f;

        private static Coroutine _routine;

        public static bool IsPlaying => _routine != null;

        /// <summary>
        /// Toca a música. Para entrar na música de outro jogador (modo Ouvir), passe a hora do mundo em que ela
        /// começou (<paramref name="originZnetTime"/>) e quem toca (<paramref name="follow"/>): começa no ponto
        /// em que ela está, e para sozinho se a pessoa ficar longe demais.
        /// </summary>
        public static void Play(
            Player player,
            string instrumentId,
            MidiSong song,
            double originZnetTime = 0,
            Player follow = null)
        {
            Stop();

            _routine = CantigasDeValhallaMod.Instance.StartCoroutine(
                Run(player, instrumentId, song, originZnetTime, follow)
            );
        }

        public static void Stop()
        {
            if (_routine != null)
            {
                CantigasDeValhallaMod.Instance.StopCoroutine(_routine);
                _routine = null;
            }
        }

        /// <summary>Velocidade MIDI (1-127) -> volume (0,3 a 1). Força 100 fica em ~0,8.</summary>
        public static float VelocityToVolume(int velocity)
        {
            return 0.3f + 0.7f * Mathf.Clamp01(velocity / 127f);
        }

        private static IEnumerator Run(
            Player player,
            string instrumentId,
            MidiSong song,
            double originZnetTime,
            Player follow)
        {
            float start = Time.time;
            int index = 0;

            // Hora do mundo em que a música estava no segundo 0; quem se junta usa a de quem já tocava
            double origin = originZnetTime > 0 ? originZnetTime : ZNet.instance.GetTimeSeconds();
            float nextAnnounce = Time.time;
            var notes = song.Notes;
            var playedThisFrame = new HashSet<int>();

            // Instrumentos que soam juntos (a banda de debug tem 3, os demais 1)
            string[] voices = InstrumentRegistry.Voices(instrumentId);

            // Música exclusiva de um instrumento: só essa voz toca (inclusive na banda)
            if (song.Instrument != null)
                voices = voices.Where(v => v == song.Instrument).ToArray();

            if (voices.Length == 0)
            {
                _routine = null;
                yield break;
            }

            // Bateria de MIDI de fora: marca as batidas que o tambor pula (versão de tambor de guerra).
            // As músicas do mod já vêm prontas e não passam por aqui.
            bool[] drumSkip = null;
            if (voices.Contains("Drum")
                && !song.CuratedPercussion)
            {
                drumSkip = DrumSimplifier.BuildSkipMask(
                    song,
                    InstrumentConfig.DrumMinGapSameSound.Value,
                    InstrumentConfig.DrumMaxHitsPerSecond.Value,
                    out int keptHits,
                    out int totalHits);

                CantigasDeValhallaMod.Verbose(
                    $"Tambor simplificado em \"{song.Name}\": {keptHits} de {totalHits} batidas mantidas"
                );
            }

            // Juntando-se a alguém: começa no ponto em que a música está agora (com o loop)
            if (originZnetTime > 0)
            {
                double position = ZNet.instance.GetTimeSeconds() - originZnetTime;
                bool canLoop = InstrumentConfig.LoopSongs.Value && song.Length >= MinLoopLength;

                if (position < 0)
                    position = 0;

                if (position >= song.Length)
                {
                    if (!canLoop)
                    {
                        _routine = null;
                        yield break;
                    }

                    position %= song.Length;
                }

                start = Time.time - (float)position;

                while (index < notes.Count && notes[index].Time < position)
                    index++;
            }

            while (true)
            {
                // Para se trocar de item, morrer ou sair do mundo
                if (player == null
                    || player != Player.m_localPlayer
                    || InstrumentRegistry.GetHeldInstrumentId(player) != instrumentId)
                    break;

                // Entrou na música de alguém e se afastou demais: para (se a pessoa sumiu do mundo, segue sozinho)
                if (follow != null
                    && Vector3.Distance(player.transform.position, follow.transform.position)
                        > InstrumentConfig.ListenLeaveDistance.Value)
                {
                    player.Message(MessageHud.MessageType.TopLeft, "Você se afastou da música");
                    break;
                }

                // Avisa os outros o que estou tocando e desde quando (quem tem o mesmo arquivo pode se juntar)
                if (Time.time >= nextAnnounce)
                {
                    nextAnnounce = Time.time + ListenTogether.HeartbeatSeconds;
                    ListenTogether.Announce(player, song.Name, origin, song.Hash);
                }

                float elapsed = Time.time - start;
                playedThisFrame.Clear();
                int budget = MaxNotesPerFrame * voices.Length;

                while (index < notes.Count && notes[index].Time <= elapsed)
                {
                    int noteIndex = index;
                    MidiNote midiNote = notes[index++];

                    for (int v = 0; v < voices.Length; v++)
                    {
                        string voice = voices[v];

                        if (drumSkip != null && voice == "Drum" && drumSkip[noteIndex])
                            continue;

                        if (!MidiNoteMapper.TryMap(
                                voice, midiNote, song,
                                out int note, out bool octaveUp))
                            continue;

                        // Acordes que caem na mesma tecla viram uma nota só (por voz)
                        int key = v * 1000 + note + (octaveUp ? 100 : 0);
                        if (!playedThisFrame.Add(key) || budget-- <= 0)
                            continue;

                        // A força da nota no MIDI (1-127) vira volume: batidas fracas soam mais baixas
                        float volume = VelocityToVolume(midiNote.Velocity);

                        InstrumentPlayback.OnLocalNote(player, voice, note, octaveUp, volume);
                        InstrumentNoteNetwork.Send(player, voice, note, octaveUp, volume);
                    }
                }

                // Fim da música
                if (index >= notes.Count && elapsed >= song.Length)
                {
                    if (!InstrumentConfig.LoopSongs.Value || song.Length < MinLoopLength)
                        break;

                    start += song.Length; // soma (e não Time.time) para não acumular atraso
                    index = 0;
                }

                yield return null;
            }

            _routine = null;
        }
    }
}
