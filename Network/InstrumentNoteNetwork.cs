using UnityEngine;
using CantigasDeValhalla.Playback;


namespace CantigasDeValhalla.Network
{
    public static class InstrumentNoteNetwork
    {
        // v2: o RPC leva também a força da nota (0..1)
        private const string RPC_Note = "Cantigas_Note2";

        public static void Register(ZNetView znv)
        {
            if (znv == null || !znv.IsValid())
                return;

            // Cada Player registra o próprio listener, então o handler
            // sabe QUEM tocou (e o som sai da posição certa)
            var owner = znv.GetComponent<Player>();

            znv.Register<string, int, bool, float>(
                RPC_Note,
                (sender, instrumentId, note, octaveUp, volume) =>
                    OnNote(owner, sender, instrumentId, note, octaveUp, volume)
            );

            // Aviso de que este jogador conjurou uma música: quem está por perto entra no bônus
            znv.Register<string, string, float, int, int>(
                RPC_Cast,
                (sender, songName, instrumentId, strength, level, skill) =>
                    OnCast(owner, sender, songName, instrumentId, strength, level, skill)
            );

            // Banda: abrir, entrar, sair, iniciar e cancelar
            Bard.Lobby.Register(znv, owner);

            // Aviso de "estou tocando esta música" (para outros se juntarem no modo Ouvir)
            Midi.ListenTogether.Register(znv, owner);
        }

        // Registro para validar o multiplayer: uma linha a cada 10 s por jogador, com quantas notas chegaram
        private static readonly System.Collections.Generic.Dictionary<int, (float time, int count)> _remoteNoteLog = new();

        private static void LogRemoteNote(Player owner, string instrumentId)
        {
            int id = owner.GetInstanceID();
            _remoteNoteLog.TryGetValue(id, out var state);

            state.count++;

            if (Time.time - state.time >= 10f)
            {
                Player local = Player.m_localPlayer;
                float distance = local != null ? Vector3.Distance(local.transform.position, owner.transform.position) : -1f;

                CantigasDeValhallaMod.Verbose(
                    $"Notas recebidas de {owner.GetPlayerName()} ({instrumentId}): {state.count} desde o último registro | {distance:0} m");

                state = (Time.time, 0);
            }

            _remoteNoteLog[id] = state;
        }

        // Conjuração: música, instrumento, força (0..1) e nível do instrumento
        private const string RPC_Cast = "Cantigas_Cast";

        public static void SendCast(
            Player player, string songName, string instrumentId, float strength, int level, int skill)
        {
            var znv = player.GetComponent<ZNetView>();
            if (znv == null || !znv.IsValid())
                return;

            znv.InvokeRPC(ZNetView.Everybody, RPC_Cast, songName, instrumentId, strength, level, skill);
        }

        private static void OnCast(
            Player owner,
            long sender,
            string songName,
            string instrumentId,
            float strength,
            int level,
            int skill)
        {
            // A minha própria conjuração já foi aplicada localmente
            if (sender == ZNet.GetUID())
                return;

            Bard.BardGroup.OnRemoteCast(owner, songName, instrumentId, strength, level, skill);
        }

        public static void Send(
            Player player,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume = 1f)
        {
            var znv = player.GetComponent<ZNetView>();
            if (znv == null || !znv.IsValid())
                return;

            znv.InvokeRPC(
                ZNetView.Everybody,
                RPC_Note,
                instrumentId,
                note,
                octaveUp,
                volume
            );
        }

        private static void OnNote(
            Player owner,
            long sender,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume)
        {
            // Nota do próprio jogador local já tocou localmente
            if (sender == ZNet.GetUID())
                return;

            if (owner == null || owner == Player.m_localPlayer)
                return;

            LogRemoteNote(owner, instrumentId);

            InstrumentPlayback.OnRemoteNote(
                owner,
                instrumentId,
                note,
                octaveUp,
                Mathf.Clamp01(volume)
            );
        }
    }
}
