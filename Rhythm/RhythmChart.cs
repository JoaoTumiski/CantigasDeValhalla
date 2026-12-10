using System;
using System.Collections.Generic;
using CantigasDeValhalla.Midi;

namespace CantigasDeValhalla.Rhythm
{
    public class ChartNote
    {
        public float Time;

        /// <summary>Pista 0..(LaneCount-1), da mais grave para a mais aguda</summary>
        public int Lane;

        /// <summary>Nota 1..7 do banco de sons e a oitava dela (o jogador não precisa apertar Shift)</summary>
        public int Note;
        public bool OctaveUp;

        public float Volume;

        public bool Hit;
        public bool Missed;
    }

    public static class RhythmChartBuilder
    {
        /// <summary>Notas que vêm juntas (acordes) viram uma só</summary>
        private const float SimultaneousWindow = 0.03f;

        /// <summary>Notas que o instrumento tem de tocar nesta música: a parte inteira dele.</summary>
        public static List<ChartNote> Build(MidiSong song, string instrumentId, int laneCount)
        {
            float minGap = SimultaneousWindow;
            var chart = new List<ChartNote>();
            float lastTime = float.NegativeInfinity;

            foreach (MidiNote midiNote in song.Notes)
            {
                if (!MidiNoteMapper.TryMap(instrumentId, midiNote, song, out int note, out bool octaveUp))
                    continue;

                if (midiNote.Time - lastTime < minGap - 0.001f)
                    continue;

                chart.Add(new ChartNote
                {
                    Time = midiNote.Time,
                    Note = note,
                    OctaveUp = octaveUp,
                    Volume = SongPlayer.VelocityToVolume(midiNote.Velocity)
                });

                lastTime = midiNote.Time;
            }

            AssignLanes(chart, laneCount);

            if (instrumentId == "Drum")
                SpreadDrumLanes(chart, laneCount);

            return chart;
        }

        /// <summary>Deslocamento de pista a cada batida repetida do mesmo som: esquerda, meio, esquerda, direita</summary>
        private static readonly int[] DrumCycle = { 0, 1, 0, 2 };

        /// <summary>Com um ou dois sons no tambor, tudo cairia numa pista: o mais frequente reveza entre vizinhas.</summary>
        private static void SpreadDrumLanes(List<ChartNote> chart, int laneCount)
        {
            var sounds = new HashSet<int>();
            foreach (ChartNote note in chart)
                sounds.Add(PitchIndex(note));

            if (sounds.Count > 2 || laneCount < 3)
                return;

            var cycleOf = new Dictionary<int, int>();
            var counts = new Dictionary<int, int>();
            foreach (ChartNote note in chart)
            {
                int pitch = PitchIndex(note);
                counts[pitch] = counts.TryGetValue(pitch, out int c) ? c + 1 : 1;
            }

            foreach (ChartNote note in chart)
            {
                int pitch = PitchIndex(note);

                if (counts[pitch] < chart.Count * 0.25f)
                    continue;

                int index = cycleOf.TryGetValue(pitch, out int i) ? i : 0;
                cycleOf[pitch] = index + 1;

                int direction = note.Lane + 2 <= laneCount - 1 ? 1 : -1;
                note.Lane = Math.Max(0, Math.Min(laneCount - 1, note.Lane + direction * DrumCycle[index % DrumCycle.Length]));
            }
        }

        private static int PitchIndex(ChartNote note) => (note.Note - 1) + (note.OctaveUp ? 7 : 0);

        /// <summary>Reparte as notas em pistas por altura; a mesma nota cai sempre na mesma pista.</summary>
        private static void AssignLanes(List<ChartNote> chart, int laneCount)
        {
            if (chart.Count == 0)
                return;

            var counts = new SortedDictionary<int, int>();
            foreach (ChartNote note in chart)
            {
                int pitch = PitchIndex(note);
                counts[pitch] = counts.TryGetValue(pitch, out int c) ? c + 1 : 1;
            }

            var laneOf = new Dictionary<int, int>();
            int distinct = counts.Count;
            int rank = 0;
            int before = 0;

            foreach (var pair in counts)
            {
                int lane;

                if (distinct <= laneCount)
                {
                    lane = distinct == 1 ? 0 : (int)Math.Round(rank * (laneCount - 1.0) / (distinct - 1));
                }
                else
                {
                    // muitas alturas: divide para cada pista receber quantidade parecida de notas
                    double middle = (before + pair.Value / 2.0) / chart.Count;
                    lane = Math.Min(laneCount - 1, (int)(middle * laneCount));
                }

                laneOf[pair.Key] = lane;
                before += pair.Value;
                rank++;
            }

            foreach (ChartNote note in chart)
                note.Lane = laneOf[PitchIndex(note)];
        }
    }
}
