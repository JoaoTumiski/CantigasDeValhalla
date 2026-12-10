using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Juntar-se no modo Ouvir: quem toca avisa a música e a hora do mundo em que começou, e quem chega entra no
    /// mesmo ponto. Exige o mesmo arquivo, reconhecido pelo hash.
    /// </summary>
    /// </summary>
    public static class ListenTogether
    {
        private const string RPC_Playing = "Cantigas_Playing";

        public const float HeartbeatSeconds = 2f;

        private const float ExpireSeconds = 6.5f;

        public class Info
        {
            public long PlayerId;
            public Player Player;
            public string Song;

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

        /// <summary>A música dessa pessoa, se eu a tiver e o meu instrumento tiver parte nela.</summary>
        public static MidiSong SongFor(Info info, string myInstrumentId)
        {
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
