using System.Collections.Generic;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Transforma a bateria de um MIDI (que costuma ser densa, com chimbal e pratos)
    /// em algo que funcione num tambor de guerra de 14 sons.
    /// </summary>
    public static class DrumSimplifier
    {
        /// <summary>
        /// Percussão General MIDI que vale num tambor: bumbo, caixa, palma e tons.
        /// Ficam de fora chimbal, pratos, ride, cowbell, pandeiro, maracas etc.
        /// </summary>
        private static readonly HashSet<int> KeptPitches = new()
        {
            35, 36,             // bumbo
            37, 38, 39, 40,     // aro, caixa, palma, caixa elétrica
            41, 43, 45, 47, 48, 50 // tons
        };

        /// <summary>Batidas abaixo disso são "notas fantasma" e não entram</summary>
        private const int MinVelocity = 40;

        /// <summary>
        /// Marca (true) as notas de percussão que o tambor NÃO deve tocar.
        /// O índice acompanha MidiSong.Notes.
        /// </summary>
        /// <param name="minGapSameSound">segundos mínimos entre duas batidas do mesmo som</param>
        /// <param name="maxHitsPerSecond">limite de batidas em qualquer janela de 1 segundo</param>
        public static bool[] BuildSkipMask(
            MidiSong song,
            float minGapSameSound,
            int maxHitsPerSecond,
            out int kept,
            out int total)
        {
            var notes = song.Notes;
            var skip = new bool[notes.Count];

            var lastTimeBySound = new Dictionary<int, float>();
            var lastSecond = new Queue<float>();

            total = 0;
            kept = 0;

            for (int i = 0; i < notes.Count; i++)
            {
                MidiNote n = notes[i];
                if (n.Channel != 9)
                    continue;

                total++;

                bool keep = KeptPitches.Contains(n.Pitch) && n.Velocity >= MinVelocity;
                int sound = MidiNoteMapper.DrumSoundIndex(n.Pitch);

                // Mesmo som tocado de novo logo em seguida (bumbo duplo, repiques)
                if (keep
                    && lastTimeBySound.TryGetValue(sound, out float last)
                    && n.Time - last < minGapSameSound)
                    keep = false;

                // Limite de batidas por segundo (janela de 1 s)
                if (keep)
                {
                    while (lastSecond.Count > 0 && n.Time - lastSecond.Peek() >= 1f)
                        lastSecond.Dequeue();

                    if (lastSecond.Count >= maxHitsPerSecond)
                        keep = false;
                }

                if (keep)
                {
                    lastTimeBySound[sound] = n.Time;
                    lastSecond.Enqueue(n.Time);
                    kept++;
                }
                else
                {
                    skip[i] = true;
                }
            }

            return skip;
        }
    }
}
