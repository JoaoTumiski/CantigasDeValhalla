using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Leitor mínimo de Standard MIDI File (formato 0/1/2, tempo em PPQ).
    /// Só extrai notas (note on) e mudanças de tempo; o resto é ignorado.
    /// </summary>
    public static class MidiParser
    {
        private const int DefaultMicrosPerQuarter = 500000; // 120 BPM

        public static MidiSong Load(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            return Parse(data, Path.GetFileNameWithoutExtension(path));
        }

        public static MidiSong Parse(byte[] data, string name)
        {
            int pos = 0;

            if (ReadChunkId(data, ref pos) != "MThd")
                throw new InvalidDataException("Arquivo não é um MIDI (MThd ausente)");

            int headerLength = ReadInt32(data, ref pos);
            ReadUInt16(data, ref pos); // formato (0/1/2, tratado igual)
            int trackCount = ReadUInt16(data, ref pos);
            int division = ReadUInt16(data, ref pos);
            pos += headerLength - 6;

            if ((division & 0x8000) != 0)
                throw new InvalidDataException("MIDI com tempo SMPTE não é suportado");

            var rawNotes = new List<(long tick, int channel, int pitch, int velocity)>();
            var tempos = new List<(long tick, int microsPerQuarter)>();
            long endTick = 0;
            var timeSignature = new int[2]; // numerador, denominador (0 = não informado)

            for (int t = 0; t < trackCount && pos < data.Length; t++)
            {
                string id = ReadChunkId(data, ref pos);
                int length = ReadInt32(data, ref pos);
                int end = Math.Min(pos + length, data.Length);

                if (id == "MTrk")
                    ParseTrack(data, pos, end, rawNotes, tempos, ref endTick, timeSignature);

                pos = end;
            }

            return Build(name, division, rawNotes, tempos, endTick);
        }

        private static void ParseTrack(
            byte[] data,
            int pos,
            int end,
            List<(long tick, int channel, int pitch, int velocity)> notes,
            List<(long tick, int microsPerQuarter)> tempos,
            ref long endTick,
            int[] timeSignature)
        {
            long tick = 0;
            int runningStatus = 0;

            while (pos < end)
            {
                tick += ReadVarLen(data, ref pos);

                int status = data[pos];
                if ((status & 0x80) != 0)
                {
                    pos++;
                    if (status < 0xF0)
                        runningStatus = status;
                }
                else
                {
                    status = runningStatus; // running status: byte já é dado
                    if (status == 0)
                        throw new InvalidDataException("MIDI corrompido (running status inválido)");
                }

                if (status == 0xFF)
                {
                    int type = data[pos++];
                    int length = ReadVarLen(data, ref pos);

                    if (type == 0x51 && length == 3)
                    {
                        int micros = (data[pos] << 16) | (data[pos + 1] << 8) | data[pos + 2];
                        tempos.Add((tick, micros));
                    }
                    else if (type == 0x58 && length >= 2 && timeSignature[0] == 0)
                    {
                        // só a primeira fórmula de compasso: numerador e 2^denominador
                        timeSignature[0] = data[pos];
                        timeSignature[1] = 1 << data[pos + 1];
                    }

                    pos += length;
                    if (type == 0x2F)
                    {
                        endTick = Math.Max(endTick, tick);
                        break;
                    }
                }
                else if (status == 0xF0 || status == 0xF7)
                {
                    int length = ReadVarLen(data, ref pos);
                    pos += length;
                    runningStatus = 0;
                }
                else
                {
                    int kind = status & 0xF0;
                    int channel = status & 0x0F;
                    int data1 = data[pos++];
                    int data2 = (kind == 0xC0 || kind == 0xD0) ? 0 : data[pos++];

                    if (kind == 0x90 && data2 > 0)
                        notes.Add((tick, channel, data1, data2));
                }
            }
        }

        private static MidiSong Build(
            string name,
            int ppq,
            List<(long tick, int channel, int pitch, int velocity)> rawNotes,
            List<(long tick, int microsPerQuarter)> tempos,
            long endTick)
        {
            var song = new MidiSong { Name = name };

            tempos = tempos.OrderBy(x => x.tick).ToList();
            var ordered = rawNotes.OrderBy(x => x.tick).ToList();

            foreach (var n in ordered)
            {
                song.Notes.Add(new MidiNote
                {
                    Time = TickToSeconds(n.tick, ppq, tempos),
                    Channel = n.channel,
                    Pitch = n.pitch,
                    Velocity = n.velocity
                });

                if (n.channel == 9)
                    song.HasPercussion = true;
            }

            // Canal da melodia = melódico mais agudo na média
            var melodic = song.Notes
                .Where(n => n.Channel != 9)
                .GroupBy(n => n.Channel)
                .Select(g => (channel: g.Key, mean: g.Average(n => n.Pitch)))
                .ToList();

            song.Transpose = BestTranspose(song);
            song.MelodicChannelCount = melodic.Count;
            if (melodic.Count > 0)
                song.LeadChannel = melodic.OrderByDescending(x => x.mean).First().channel;

            song.Duration = song.Notes.Count > 0
                ? song.Notes[song.Notes.Count - 1].Time
                : 0f;

            // Fim da faixa (inclui o silêncio final); nunca antes da última nota
            song.Length = Math.Max(TickToSeconds(endTick, ppq, tempos), song.Duration);

            // Uma voz só com várias notas ao mesmo tempo (piano num canal): divide por altura
            if (melodic.Count == 1 && IsPolyphonic(song))
                song.SplitPitch = Median(song.Notes.Where(n => n.Channel != 9).Select(n => n.Pitch));

            return song;
        }

        /// <summary>true se pelo menos 20% das notas começam junto com outra</summary>
        private static bool IsPolyphonic(MidiSong song)
        {
            var melodicNotes = song.Notes.Where(n => n.Channel != 9).ToList();
            if (melodicNotes.Count == 0)
                return false;

            int shared = melodicNotes
                .GroupBy(n => (int)Math.Round(n.Time * 50)) // janela de 20 ms
                .Where(g => g.Count() > 1)
                .Sum(g => g.Count());

            return shared >= melodicNotes.Count * 0.2;
        }

        private static int Median(IEnumerable<int> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            return sorted[sorted.Count / 2];
        }

        private static readonly bool[] WhiteKey =
            { true, false, true, false, true, true, false, true, false, true, false, true };

        /// <summary>
        /// Transposição (-6..+5 semitons) que deixa mais notas melódicas nas teclas brancas.
        /// Cada semitom de deslocamento custa um pouco, então empates ficam com a menor mudança.
        /// </summary>
        private static int BestTranspose(MidiSong song)
        {
            var pitches = song.Notes.Where(n => n.Channel != 9).Select(n => n.Pitch).ToList();
            if (pitches.Count == 0)
                return 0;

            double penalty = 0.005 * pitches.Count;
            int best = 0;
            double bestScore = double.MinValue;

            for (int t = -6; t <= 5; t++)
            {
                int whites = pitches.Count(p => WhiteKey[((p + t) % 12 + 12) % 12]);
                double score = whites - penalty * Math.Abs(t);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }

            return best;
        }

        /// <summary>Converte tick em segundos seguindo o mapa de tempos (tempos já ordenados)</summary>
        private static float TickToSeconds(
            long tick,
            int ppq,
            List<(long tick, int microsPerQuarter)> tempos)
        {
            double seconds = 0;
            long segmentStart = 0;
            int micros = DefaultMicrosPerQuarter;

            foreach (var tempo in tempos)
            {
                if (tempo.tick >= tick)
                    break;

                seconds += (tempo.tick - segmentStart) * (micros / 1_000_000.0) / ppq;
                segmentStart = tempo.tick;
                micros = tempo.microsPerQuarter;
            }

            seconds += (tick - segmentStart) * (micros / 1_000_000.0) / ppq;
            return (float)seconds;
        }

        // ---- leitura binária (MIDI é big-endian) ----

        private static string ReadChunkId(byte[] data, ref int pos)
        {
            string id = System.Text.Encoding.ASCII.GetString(data, pos, 4);
            pos += 4;
            return id;
        }

        private static int ReadInt32(byte[] data, ref int pos)
        {
            int value =
                (data[pos] << 24) | (data[pos + 1] << 16) |
                (data[pos + 2] << 8) | data[pos + 3];
            pos += 4;
            return value;
        }

        private static int ReadUInt16(byte[] data, ref int pos)
        {
            int value = (data[pos] << 8) | data[pos + 1];
            pos += 2;
            return value;
        }

        private static int ReadVarLen(byte[] data, ref int pos)
        {
            int value = 0;
            for (int i = 0; i < 4; i++)
            {
                byte b = data[pos++];
                value = (value << 7) | (b & 0x7F);
                if ((b & 0x80) == 0)
                    break;
            }
            return value;
        }
    }
}
