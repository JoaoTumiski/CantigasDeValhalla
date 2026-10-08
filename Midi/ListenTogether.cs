using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Juntar-se a quem toca (modo Ouvir): quem toca uma música do mod avisa qual é e a hora do mundo em que ela
    /// começou. Quem chega perto com um instrumento vê "Juntar-se" na roda e entra na música no ponto em que ela está,
    /// tocando a parte do próprio instrumento. Sem banda, sem espera e sem bônus: é só diversão.
    ///
    /// A sincronia vem do relógio do mundo (ZNet): a posição na música é (hora de agora − hora de início) com o loop,
    /// igual em todos os computadores, sem estimar atraso de rede.
    /// Vale para qualquer música, do mod ou de um .mid da pasta Songs, desde que quem entra tenha o mesmo arquivo: a música é
    /// reconhecida pelo código (hash) do arquivo, não pelo nome. Quem não tem o arquivo só escuta.
    /// </summary>
    public static class ListenTogether
    {
        private const string RPC_Playing = "Cantigas_Playing";

        /// <summary>De quanto em quanto tempo quem toca repete o aviso (quem chega depois também fica sabendo)</summary>
        public const float HeartbeatSeconds = 2f;

        /// <summary>Sem aviso por este tempo, a pessoa é dada como parada</summary>
        private const float ExpireSeconds = 6.5f;

        public class Info
        {
            public long PlayerId;
            public Player Player;
            public string Song;

            /// <summary>Código do arquivo da música (ver SongLibrary.HashOf)</summary>
            public string Hash;

            /// <summary>Hora do mundo (ZNet) em que a música estava no segundo 0 da primeira volta</summary>
            public double Origin;

            public float LastSeen;
        }

        private static readonly Dictionary<long, Info> _playing = new();

        public static void Register(ZNetView znv, Player owner)
        {
            znv.Register<string, double, string>(RPC_Playing,
                (sender, song, origin, hash) => OnPlaying(owner, song, origin, hash));
        }

        /// <summary>Avisa que eu estou tocando esta música (repetido enquanto toca)</summary>
        public static void Announce(Player player, string songName, double origin, string hash)
        {
            var znv = player != null ? player.GetComponent<ZNetView>() : null;
            if (znv != null && znv.IsValid())
                znv.InvokeRPC(ZNetView.Everybody, RPC_Playing, songName, origin, hash ?? "");
        }

        private static void OnPlaying(Player owner, string song, double origin, string hash)
        {
            if (owner == null || owner == Player.m_localPlayer)
                return;

            long id = owner.GetPlayerID();

            if (!_playing.TryGetValue(id, out Info info))
            {
                info = new Info { PlayerId = id };
                _playing[id] = info;
            }

            info.Player = owner;
            info.Song = song;
            info.Hash = hash;
            info.Origin = origin;
            info.LastSeen = Time.time;
        }

        /// <summary>Quem está tocando perto de mim (para a roda; só aparece se eu tiver a mesma música)</summary>
        public static List<Info> Nearby()
        {
            var result = new List<Info>();
            Player local = Player.m_localPlayer;
            if (local == null)
                return result;

            var gone = new List<long>();

            foreach (KeyValuePair<long, Info> pair in _playing)
            {
                Info info = pair.Value;

                if (info.Player == null || Time.time - info.LastSeen > ExpireSeconds)
                {
                    gone.Add(pair.Key);
                    continue;
                }

                float distance = Vector3.Distance(local.transform.position, info.Player.transform.position);
                if (distance <= InstrumentConfig.LobbyJoinRadius.Value)
                    result.Add(info);
            }

            foreach (long id in gone)
                _playing.Remove(id);

            return result;
        }

        /// <summary>
        /// Eu tenho a música que esta pessoa toca, e o meu instrumento tem parte nela? (exclusiva de outro instrumento, ou
        /// tambor sem percussão, não serve)
        /// </summary>
        public static MidiSong SongFor(Info info, string myInstrumentId)
        {
            // Procura pelo código do arquivo: só entra quem tem a mesma música (o nome pode ser diferente)
            MidiSong song = SongLibrary.FindByHash(info.Hash);
            if (song == null || song.Notes.Count == 0)
                return null;

            string[] voices = InstrumentRegistry.Voices(myInstrumentId);

            if (song.Instrument != null && !voices.Contains(song.Instrument))
                return null;

            if (song.Instrument == null && voices.Length == 1 && voices[0] == "Drum" && !song.HasPercussion)
                return null;

            return song;
        }

        /// <summary>Entra na música dessa pessoa, no ponto em que ela está</summary>
        public static bool Join(Player player, string instrumentId, Info info)
        {
            if (player == null || info == null || info.Player == null)
                return false;

            MidiSong song = SongFor(info, instrumentId);
            if (song == null)
            {
                player.Message(MessageHud.MessageType.TopLeft, "Você não tem parte nessa música");
                return false;
            }

            Rhythm.RhythmGame.Stop();
            Bard.Lobby.Leave();

            CantigasDeValhallaMod.Verbose(
                $"Entrei na música \"{song.Name}\" de {info.Player.GetPlayerName()} "
                + $"(já tocando há {ZNet.instance.GetTimeSeconds() - info.Origin:0.0} s)");

            SongPlayer.Play(player, instrumentId, song, info.Origin, info.Player);
            return true;
        }
    }
}
