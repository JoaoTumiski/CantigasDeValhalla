using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Midi;
using CantigasDeValhalla.Rhythm;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Banda: sessão em grupo no modo Conjurar. Quem abre (o anfitrião) escolhe a música; os outros por perto
    /// entram pela roda; só o anfitrião inicia, e todos começam a contagem juntos pela hora do mundo.
    /// Não existe servidor: tudo vai por RPC entre os jogadores, cada um guarda o que precisa.
    ///
    /// A conjuração em si não muda: cada um calcula os próprios acertos e conjura aos 20 s, como antes.
    /// Como o relógio é o mesmo, as conjurações caem juntas e o bônus de grupo (média + banda) as soma.
    /// </summary>
    public static class Lobby
    {
        private const string RPC_State = "Cantigas_LobbyState";
        private const string RPC_Join = "Cantigas_LobbyJoin";
        private const string RPC_Leave = "Cantigas_LobbyLeave";
        private const string RPC_Start = "Cantigas_LobbyStart";
        private const string RPC_Close = "Cantigas_LobbyClose";
        private const string RPC_Abort = "Cantigas_LobbyAbort";

        /// <summary>De quanto em quanto tempo o anfitrião repete o estado (quem chega depois também fica sabendo)</summary>
        private const float HeartbeatSeconds = 2f;

        /// <summary>Sem notícia do anfitrião por este tempo, a banda é dada como encerrada</summary>
        private const float ExpireSeconds = 6.5f;

        /// <summary>Folga entre apertar iniciar e a música começar: cobre a rede e a contagem 3-2-1</summary>
        private const double StartDelaySeconds = 3.5;

        /// <summary>Uma banda que este computador conhece (a minha, se eu abri, ou a de outro)</summary>
        public class Info
        {
            public long HostId;
            public string HostName;
            public Player Host;
            public string Song;
            public string Instrument;
            public int MemberCount;
            public string MemberText;
            public float LastSeen;
            public GameObject[] Sign = new GameObject[0];
        }

        private class Member
        {
            public long Id;
            public string Name;
            public string Instrument;
        }

        private static readonly Dictionary<long, Info> _known = new();

        // ---- eu como anfitrião ----
        private static Info _hosting;
        private static readonly List<Member> _members = new();
        private static MidiSong _hostSong;
        private static Coroutine _hostRoutine;

        // ---- eu como convidado ----
        private static Info _joined;
        private static string _joinedInstrument;
        private static Coroutine _joinRoutine;

        private static LobbyHud _hud;
        private static Coroutine _janitor;

        /// <summary>Distância em que quem se afastou sai da banda: o raio de entrada com uma folga, para não sair na borda</summary>
        private static float LeaveDistance =>
            Mathf.Max(InstrumentConfig.LobbyLeaveDistance.Value, InstrumentConfig.LobbyJoinRadius.Value * 1.25f);

        public static bool IsHosting => _hosting != null;
        public static bool IsJoined => _joined != null;
        public static bool IsActive => IsHosting || IsJoined;

        // ============ RPCs ============

        public static void Register(ZNetView znv, Player owner)
        {
            znv.Register<string, string, int, string>(RPC_State,
                (sender, song, instrument, count, text) => OnState(owner, sender, song, instrument, count, text));

            znv.Register<long, string>(RPC_Join,
                (sender, hostId, instrument) => OnJoin(owner, hostId, instrument));

            znv.Register<long>(RPC_Leave, (sender, hostId) => OnLeave(owner, hostId));

            znv.Register<double, string>(RPC_Start,
                (sender, startTime, song) => OnStart(owner, sender, startTime, song));

            znv.Register(RPC_Close, (long sender) => OnClose(owner, sender));

            znv.Register(RPC_Abort, (long sender) => OnAbort(owner, sender));
        }

        private static void Send(Player from, string rpc, params object[] args)
        {
            var znv = from != null ? from.GetComponent<ZNetView>() : null;
            if (znv != null && znv.IsValid())
                znv.InvokeRPC(ZNetView.Everybody, rpc, args);
        }

        /// <summary>O anfitrião saiu antes do bônus: quem estava tocando a sessão dele para</summary>
        public static void SendAbort(Player host) => Send(host, RPC_Abort);

        // ============ anfitrião ============

        /// <summary>Abre uma banda na posição do jogador</summary>
        public static bool Open(Player player, string instrumentId, MidiSong song)
        {
            if (IsActive || player == null)
                return false;

            if (BardBonuses.CooldownRemaining(player, song.Name) > 0f)
                return false;

            RhythmGame.Stop();
            SongPlayer_Stop();

            _hostSong = song;
            _members.Clear();
            _members.Add(new Member { Id = player.GetPlayerID(), Name = player.GetPlayerName(), Instrument = instrumentId });

            _hosting = new Info
            {
                HostId = player.GetPlayerID(),
                HostName = player.GetPlayerName(),
                Host = player,
                Song = song.Name,
                Instrument = instrumentId,
                LastSeen = Time.time
            };

            RefreshHostInfo();
            ShowSign(_hosting);

            _hud = new LobbyHud(InstrumentConfig.RhythmCorner.Value);
            UpdateHostHud();

            _hostRoutine = CantigasDeValhallaMod.Instance.StartCoroutine(HostLoop(player, instrumentId));
            Broadcast(player);

            CantigasDeValhallaMod.Verbose($"Banda aberta: \"{song.Name}\" ({instrumentId})");
            return true;
        }

        private static void SongPlayer_Stop() => Midi.SongPlayer.Stop();

        private static IEnumerator HostLoop(Player player, string instrumentId)
        {
            float nextBeat = Time.time + HeartbeatSeconds;

            while (_hosting != null)
            {
                if (player == null
                    || player != Player.m_localPlayer
                    || InstrumentRegistry.GetHeldInstrumentId(player) != instrumentId
                    || UnityEngine.Input.GetKeyDown(KeyCode.Backspace))
                {
                    Cancel("Banda cancelada");
                    yield break;
                }

                if (UnityEngine.Input.GetKeyDown(InstrumentConfig.LobbyStartKey.Value))
                {
                    StartSession(player, instrumentId);
                    yield break;
                }

                if (Time.time >= nextBeat)
                {
                    nextBeat = Time.time + HeartbeatSeconds;
                    DropFarMembers(player);
                    Broadcast(player);
                }

                yield return null;
            }
        }

        /// <summary>Quem foi para longe (ou saiu do jogo) deixa de contar na banda</summary>
        private static void DropFarMembers(Player host)
        {
            bool changed = false;

            for (int i = _members.Count - 1; i >= 1; i--)
            {
                Player member = FindPlayer(_members[i].Id);

                if (member == null
                    || Vector3.Distance(member.transform.position, host.transform.position)
                        > LeaveDistance)
                {
                    _members.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                RefreshHostInfo();
                UpdateHostHud();
            }
        }

        private static void StartSession(Player player, string instrumentId)
        {
            MidiSong song = _hostSong;
            int members = _members.Count;
            double startTime = ZNet.instance.GetTimeSeconds() + StartDelaySeconds;

            CantigasDeValhallaMod.Verbose(
                $"Banda iniciada: \"{song.Name}\" com {_members.Count} músico(s)");

            Send(player, RPC_Start, startTime, song.Name);

            ClearHosting();

            RhythmGame.Start(player, instrumentId, song, startTime, player.GetPlayerID(), isSessionHost: true, sessionMembers: members);
        }

        /// <summary>Anfitrião desiste antes de iniciar: avisa todos e limpa</summary>
        private static void Cancel(string message)
        {
            Player local = Player.m_localPlayer;
            if (local != null)
            {
                Send(local, RPC_Close);
                local.Message(MessageHud.MessageType.TopLeft, message);
            }

            CantigasDeValhallaMod.Verbose("Banda cancelada pelo anfitrião");
            ClearHosting();
        }

        private static void ClearHosting()
        {
            if (_hosting != null)
            {
                HideSign(_hosting);
                _known.Remove(_hosting.HostId);
            }

            _hosting = null;
            _hostSong = null;
            _members.Clear();

            if (_hostRoutine != null)
            {
                CantigasDeValhallaMod.Instance.StopCoroutine(_hostRoutine);
                _hostRoutine = null;
            }

            DestroyHud();
        }

        private static void RefreshHostInfo()
        {
            if (_hosting == null)
                return;

            _hosting.MemberCount = _members.Count;
            _hosting.MemberText = DescribeMembers();
            _hosting.LastSeen = Time.time;
            _known[_hosting.HostId] = _hosting;
        }

        private static string DescribeMembers()
        {
            var text = new StringBuilder();

            foreach (Member member in _members)
            {
                if (text.Length > 0)
                    text.Append(", ");

                text.Append(member.Name).Append(" (").Append(InstrumentName(member.Instrument)).Append(')');
            }

            return text.ToString();
        }

        private static void Broadcast(Player host)
        {
            Send(host, RPC_State, _hosting.Song, _hosting.Instrument, _members.Count, DescribeMembers());
        }

        private static void UpdateHostHud()
        {
            if (_hud == null || _hosting == null)
                return;

            _hud.SetText(
                $"Banda: {_hosting.Song}\n"
                + $"Na banda: {DescribeMembers()}\n"
                + $"{InstrumentConfig.LobbyStartKey.Value}: iniciar  |  Backspace: cancelar");
        }

        // ---- um convidado quer entrar / sair ----

        private static void OnJoin(Player owner, long hostId, string instrument)
        {
            Player local = Player.m_localPlayer;
            if (_hosting == null || local == null || owner == null || hostId != _hosting.HostId || owner == local)
                return;

            float distance = Vector3.Distance(owner.transform.position, local.transform.position);
            if (distance > InstrumentConfig.LobbyJoinRadius.Value)
                return;

            long id = owner.GetPlayerID();
            _members.RemoveAll(m => m.Id == id);
            _members.Add(new Member { Id = id, Name = owner.GetPlayerName(), Instrument = instrument });

            RefreshHostInfo();
            UpdateHostHud();
            Broadcast(local);

            CantigasDeValhallaMod.Verbose($"{owner.GetPlayerName()} entrou na banda ({instrument})");
        }

        private static void OnLeave(Player owner, long hostId)
        {
            if (_hosting == null || owner == null || hostId != _hosting.HostId)
                return;

            long id = owner.GetPlayerID();
            if (_members.RemoveAll(m => m.Id == id) == 0)
                return;

            RefreshHostInfo();
            UpdateHostHud();
            Broadcast(Player.m_localPlayer);

            CantigasDeValhallaMod.Verbose($"{owner.GetPlayerName()} saiu da banda");
        }

        // ============ quem recebe notícias de uma banda ============

        private static void OnState(Player owner, long sender, string song, string instrument, int count, string text)
        {
            Player local = Player.m_localPlayer;
            if (owner == null || local == null || owner == local)
                return;

            long hostId = owner.GetPlayerID();
            bool isNew = !_known.TryGetValue(hostId, out Info info);

            if (isNew)
            {
                info = new Info { HostId = hostId };
                _known[hostId] = info;
            }

            info.Host = owner;
            info.HostName = owner.GetPlayerName();
            info.Song = song;
            info.Instrument = instrument;
            info.MemberCount = count;
            info.MemberText = text;
            info.LastSeen = Time.time;

            if (isNew)
            {
                ShowSign(info);
                EnsureJanitor();

                CantigasDeValhallaMod.Verbose(
                    $"{info.HostName} abriu uma banda: \"{song}\" ({Mathf.RoundToInt(Vector3.Distance(local.transform.position, owner.transform.position))} m)");
            }

            if (_joined != null && _joined.HostId == hostId)
                UpdateJoinedHud(info);
        }

        private static void OnStart(Player owner, long sender, double startTime, string song)
        {
            if (owner == null || owner == Player.m_localPlayer)
                return;

            long hostId = owner.GetPlayerID();

            int memberCount = 1;
            if (_known.TryGetValue(hostId, out Info known))
            {
                memberCount = known.MemberCount;
                HideSign(known);
                _known.Remove(hostId);
            }

            if (_joined == null || _joined.HostId != hostId)
                return;

            Player local = Player.m_localPlayer;
            string instrument = _joinedInstrument;
            ClearJoined();

            if (local == null || InstrumentRegistry.GetHeldInstrumentId(local) != instrument)
                return;

            MidiSong loaded = FindSong(song);
            if (loaded == null)
            {
                local.Message(MessageHud.MessageType.TopLeft, "Você não tem essa música");
                return;
            }

            CantigasDeValhallaMod.Verbose($"Banda de {owner.GetPlayerName()} iniciou: \"{song}\"");
            RhythmGame.Start(local, instrument, loaded, startTime, hostId, isSessionHost: false, sessionMembers: memberCount);
        }

        private static void OnClose(Player owner, long sender)
        {
            if (owner == null)
                return;

            long hostId = owner.GetPlayerID();

            if (_known.TryGetValue(hostId, out Info known))
            {
                HideSign(known);
                _known.Remove(hostId);
            }

            if (_joined != null && _joined.HostId == hostId)
            {
                ClearJoined();
                Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, "O anfitrião cancelou a banda");
            }
        }

        private static void OnAbort(Player owner, long sender)
        {
            if (owner == null || owner == Player.m_localPlayer)
                return;

            if (RhythmGame.IsActive && RhythmGame.SessionHostId == owner.GetPlayerID() && !RhythmGame.CastDone)
            {
                RhythmGame.Stop();
                Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, "O anfitrião saiu: sem bônus nesta sessão");
                CantigasDeValhallaMod.Verbose($"{owner.GetPlayerName()} saiu antes do bônus: sessão encerrada");
            }
        }

        // ============ convidado ============

        /// <summary>Saguões abertos por outros, perto de mim (para a roda)</summary>
        public static List<Info> Nearby()
        {
            var result = new List<Info>();
            Player local = Player.m_localPlayer;
            if (local == null)
                return result;

            foreach (Info info in _known.Values)
            {
                if (info.Host == null || info.HostId == local.GetPlayerID() || Time.time - info.LastSeen > ExpireSeconds)
                    continue;

                float distance = Vector3.Distance(local.transform.position, info.Host.transform.position);
                if (distance <= InstrumentConfig.LobbyJoinRadius.Value)
                    result.Add(info);
            }

            return result;
        }

        public static bool Join(Player player, string instrumentId, Info lobby)
        {
            if (IsActive || player == null || lobby == null || lobby.Host == null)
                return false;

            if (BardBonuses.CooldownRemaining(player, lobby.Song) > 0f)
                return false;

            RhythmGame.Stop();
            SongPlayer_Stop();

            _joined = lobby;
            _joinedInstrument = instrumentId;

            Send(player, RPC_Join, lobby.HostId, instrumentId);

            _hud = new LobbyHud(InstrumentConfig.RhythmCorner.Value);
            UpdateJoinedHud(lobby);

            _joinRoutine = CantigasDeValhallaMod.Instance.StartCoroutine(JoinLoop(player, instrumentId, lobby));

            CantigasDeValhallaMod.Verbose($"Entrei na banda de {lobby.HostName}: \"{lobby.Song}\"");
            return true;
        }

        private static IEnumerator JoinLoop(Player player, string instrumentId, Info lobby)
        {
            while (_joined == lobby)
            {
                string reason = null;

                if (player == null || player != Player.m_localPlayer
                    || InstrumentRegistry.GetHeldInstrumentId(player) != instrumentId
                    || UnityEngine.Input.GetKeyDown(KeyCode.Backspace))
                    reason = "Você saiu da banda";
                else if (lobby.Host == null || Time.time - lobby.LastSeen > ExpireSeconds)
                    reason = "A banda acabou";
                else if (Vector3.Distance(player.transform.position, lobby.Host.transform.position)
                         > LeaveDistance)
                    reason = "Você se afastou da banda";

                if (reason != null)
                {
                    Leave(reason);
                    yield break;
                }

                yield return null;
            }
        }

        /// <summary>Sai da banda (ou fecha a minha, se eu sou o anfitrião)</summary>
        public static void Leave(string message = null)
        {
            Player local = Player.m_localPlayer;

            if (IsHosting)
            {
                Cancel(message ?? "Banda cancelada");
                return;
            }

            if (_joined == null)
                return;

            if (local != null)
            {
                Send(local, RPC_Leave, _joined.HostId);

                if (message != null)
                    local.Message(MessageHud.MessageType.TopLeft, message);
            }

            ClearJoined();
        }

        private static void ClearJoined()
        {
            _joined = null;
            _joinedInstrument = null;

            if (_joinRoutine != null)
            {
                CantigasDeValhallaMod.Instance.StopCoroutine(_joinRoutine);
                _joinRoutine = null;
            }

            DestroyHud();
        }

        private static void UpdateJoinedHud(Info info)
        {
            if (_hud == null)
                return;

            _hud.SetText(
                $"Banda de {info.HostName}: {info.Song}\n"
                + $"Na banda: {info.MemberText}\n"
                + $"Esperando {info.HostName} iniciar a banda  |  Backspace: sair");
        }

        // ============ sinal no chão ============

        private static void ShowSign(Info info)
        {
            string sign = InstrumentConfig.LobbySign.Value;
            if (string.IsNullOrWhiteSpace(sign) || info.Host == null)
                return;

            info.Sign = CastEffects.SpawnOnGround(
                sign.Trim(), info.Host.transform, InstrumentConfig.LobbySignScale.Value, InstrumentConfig.LobbyJoinRadius.Value);
        }

        private static void HideSign(Info info)
        {
            foreach (GameObject go in info.Sign)
                CastEffects.Remove(go);

            info.Sign = new GameObject[0];
        }

        /// <summary>Apaga o sinal de banda que sumiu (anfitrião saiu ou foi longe demais sem avisar)</summary>
        private static void EnsureJanitor()
        {
            if (_janitor != null)
                return;

            _janitor = CantigasDeValhallaMod.Instance.StartCoroutine(Janitor());
        }

        private static IEnumerator Janitor()
        {
            var expired = new List<long>();

            while (true)
            {
                yield return new WaitForSeconds(1f);

                expired.Clear();

                foreach (KeyValuePair<long, Info> pair in _known)
                {
                    Info info = pair.Value;
                    if (info == _hosting)
                        continue;

                    if (info.Host == null || Time.time - info.LastSeen > ExpireSeconds)
                        expired.Add(pair.Key);
                }

                foreach (long id in expired)
                {
                    HideSign(_known[id]);
                    _known.Remove(id);
                }
            }
        }

        // ============ ajudas ============

        private static void DestroyHud()
        {
            if (_hud != null)
            {
                _hud.Destroy();
                _hud = null;
            }
        }

        private static Player FindPlayer(long id)
        {
            foreach (Player player in Player.GetAllPlayers())
            {
                if (player.GetPlayerID() == id)
                    return player;
            }

            return null;
        }

        private static MidiSong FindSong(string name)
        {
            foreach (SongLibrary.SongEntry entry in SongLibrary.List())
            {
                if (entry.Name == name)
                    return SongLibrary.Load(entry);
            }

            return null;
        }

        private static string InstrumentName(string instrumentId)
        {
            switch (instrumentId)
            {
                case "Flute": return "flauta";
                case "Lute": return "alaúde";
                case "Drum": return "tambor";
                default: return instrumentId;
            }
        }
    }
}
