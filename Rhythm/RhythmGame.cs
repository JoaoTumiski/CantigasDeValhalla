using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Midi;
using CantigasDeValhalla.Network;
using CantigasDeValhalla.Playback;

namespace CantigasDeValhalla.Rhythm
{
    /// <summary>
    /// Modo tocar: o jogador aperta as teclas no momento certo para tocar a parte do
    /// instrumento que tem na mão. Acertou = a nota soa (e os outros ouvem). Errou = silêncio.
    /// </summary>
    public static class RhythmGame
    {
        private const float CountdownSeconds = 3f;

        private const float EndPadding = 1.5f;

        private static Coroutine _routine;
        private static RhythmHud _hud;

        public static bool IsActive => _routine != null;

        /// <summary>Anfitrião da sessão de grupo (0 = tocando sozinho).</summary>
        public static long SessionHostId { get; private set; }

        public static bool CastDone { get; private set; }

        /// <summary>Quantos músicos tocam na sessão de grupo (1 = sozinho); dá ganho extra na habilidade Bardo</summary>
        public static int SessionMembers { get; private set; } = 1;

        private static bool _isSessionHost;

        // startZnetTime: hora do mundo em que o grupo começa (0 = sozinho)
        public static void Start(
            Player player,
            string instrumentId,
            MidiSong song,
            double startZnetTime = 0,
            long sessionHostId = 0,
            bool isSessionHost = false,
            int sessionMembers = 1)
        {
            if (Bard.BardBonuses.CooldownRemaining(player, song.Name) > 0f)
                return;

            Stop();
            SongPlayer.Stop();

            int laneCount = Bard.BardBalance.LaneCount(player);
            List<ChartNote> chart = RhythmChartBuilder.Build(song, instrumentId, laneCount);

            if (chart.Count == 0)
            {
                player.Message(MessageHud.MessageType.TopLeft, "Essa música não tem parte para esse instrumento");
                return;
            }

            SessionHostId = sessionHostId;
            SessionMembers = System.Math.Max(1, sessionMembers);
            _isSessionHost = isSessionHost;
            CastDone = false;

            // Em grupo, a contagem termina na hora combinada; sozinho, são 3 s a partir de agora
            float countdown = startZnetTime > 0
                ? Mathf.Max(0.5f, (float)(startZnetTime - ZNet.instance.GetTimeSeconds()))
                : CountdownSeconds;

            _routine = CantigasDeValhallaMod.Instance.StartCoroutine(
                Run(player, instrumentId, song, chart, countdown)
            );
        }

        public static void Stop()
        {
            if (_routine != null)
            {
                CantigasDeValhallaMod.Instance.StopCoroutine(_routine);
                _routine = null;

                // Interrompido por fora: o anfitrião encerra a sessão
                if (_isSessionHost && !CastDone && Player.m_localPlayer != null)
                    Bard.Lobby.SendAbort(Player.m_localPlayer);

                _isSessionHost = false;
                SessionHostId = 0;
            }

            if (_hud != null)
            {
                _hud.Destroy();
                _hud = null;
            }
        }

        private static string BuildStatus(int hits, int judged, float clock, float castTime, bool castDone)
        {
            string accuracy = judged > 0 ? $"Acertos {Mathf.RoundToInt(100f * hits / judged)}%" : "Acertos --";

            if (castDone)
                return accuracy;

            float secondsLeft = Mathf.Max(0f, castTime - Mathf.Max(0f, clock));
            return $"{accuracy}  |  Conjurando {Mathf.CeilToInt(secondsLeft)} s";
        }

        private static IEnumerator Run(
            Player player,
            string instrumentId,
            MidiSong song,
            List<ChartNote> chart,
            float countdownSeconds)
        {
            float window = InstrumentConfig.RhythmHitWindow.Value;

            int laneCount = Bard.BardBalance.LaneCount(player);
            var keys = new KeyCode[laneCount];
            var keyNames = new string[laneCount];
            for (int i = 0; i < laneCount; i++)
            {
                keys[i] = InstrumentConfig.RhythmKeys[i].Value;
                keyNames[i] = keys[i].ToString();
            }

            _hud = new RhythmHud(
                song.Name,
                keyNames,
                InstrumentConfig.RhythmCorner.Value);

            // O relógio da música começa negativo: é a contagem regressiva
            float clockStart = Time.time + countdownSeconds;
            float endTime = chart[chart.Count - 1].Time + EndPadding;

            int unresolved = 0;
            int hits = 0;
            int misses = 0;
            bool finished = false;

            float castTime = Mathf.Min(InstrumentConfig.RhythmCastSeconds.Value, chart[chart.Count - 1].Time);
            bool castDone = false;

            while (true)
            {
                if (player == null
                    || player != Player.m_localPlayer
                    || InstrumentRegistry.GetHeldInstrumentId(player) != instrumentId
                    || UnityEngine.Input.GetKeyDown(KeyCode.Backspace))
                    break;

                float clock = Time.time - clockStart;
                float judged = clock - InstrumentConfig.RhythmOffset.Value;

                for (int lane = 0; lane < keys.Length; lane++)
                {
                    if (!UnityEngine.Input.GetKeyDown(keys[lane]))
                        continue;

                    ChartNote best = null;

                    for (int i = unresolved; i < chart.Count && chart[i].Time <= judged + window; i++)
                    {
                        ChartNote candidate = chart[i];

                        if (candidate.Hit || candidate.Missed || candidate.Lane != lane)
                            continue;

                        if (Mathf.Abs(candidate.Time - judged) > window)
                            continue;

                        if (best == null
                            || Mathf.Abs(candidate.Time - judged) < Mathf.Abs(best.Time - judged))
                            best = candidate;
                    }

                    if (best == null)
                    {
                        _hud.EmptyPress(lane);
                        continue;
                    }

                    best.Hit = true;
                    hits++;
                    _hud.NoteHit(best);

                    InstrumentPlayback.OnLocalNote(player, instrumentId, best.Note, best.OctaveUp, best.Volume);
                    InstrumentNoteNetwork.Send(player, instrumentId, best.Note, best.OctaveUp, best.Volume);
                }

                while (unresolved < chart.Count
                       && (chart[unresolved].Hit || chart[unresolved].Time + window < judged))
                {
                    if (!chart[unresolved].Hit)
                    {
                        chart[unresolved].Missed = true;
                        misses++;
                    }

                    unresolved++;
                }

                int judgedNotes = hits + misses;

                if (!castDone && clock >= castTime)
                {
                    castDone = true;
                    CastDone = true;

                    float strength = PerformanceBonus.Strength(
                        hits,
                        judgedNotes,
                        InstrumentConfig.RhythmMinAccuracy.Value,
                        InstrumentConfig.RhythmFullAccuracy.Value);

                    CantigasDeValhallaMod.Verbose(
                        $"Conjurado: \"{song.Name}\" ({instrumentId}) | {hits} acertos e {misses} erros aos {castTime:F0} s "
                        + $"| força do bônus {Mathf.RoundToInt(strength * 100f)}%"
                    );

                    Bard.GrantResult result = Bard.BardBonuses.Grant(player, instrumentId, song.Name, strength, SessionMembers);

                    switch (result)
                    {
                        case Bard.GrantResult.OnCooldown:
                            player.Message(MessageHud.MessageType.Center, "Em espera");
                            break;
                        case Bard.GrantResult.NoBonusForSong:
                            player.Message(MessageHud.MessageType.Center, "Sem bônus nesta música");
                            break;
                        case Bard.GrantResult.NoStrength:
                            player.Message(MessageHud.MessageType.Center, "Sem bônus");
                            break;
                    }
                }

                _hud.SetStatus(BuildStatus(hits, judgedNotes, clock, castTime, castDone));

                _hud.Update(clock, chart, Time.deltaTime);

                if (clock > endTime)
                {
                    finished = true;
                    break;
                }

                yield return null;
            }

            CantigasDeValhallaMod.Verbose(
                $"Modo tocar: \"{song.Name}\" ({instrumentId}) "
                + $"{(finished ? "terminou" : "interrompido")} | {hits} de {chart.Count} notas acertadas"
            );

            if (finished && player != null)
                player.Message(MessageHud.MessageType.TopLeft, $"{song.Name}: fim da música");

            // Anfitrião que sai antes do bônus acaba com a sessão de todos (ninguém ganha nem entra em espera)
            if (_isSessionHost && !castDone && player != null)
                Bard.Lobby.SendAbort(player);

            _isSessionHost = false;
            SessionHostId = 0;
            SessionMembers = 1;

            if (_hud != null)
            {
                _hud.Destroy();
                _hud = null;
            }

            _routine = null;
        }
    }
}
