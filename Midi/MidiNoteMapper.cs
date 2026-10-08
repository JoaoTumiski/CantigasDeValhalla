namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Converte uma nota MIDI (qualquer altura) para o que os bancos de som têm:
    /// 7 notas (1-7) em duas oitavas (base / alta), de D4 a C6, só teclas brancas.
    /// </summary>
    public static class MidiNoteMapper
    {
        // D4 E4 F4 G4 A4 B4 C5 | D5 E5 F5 G5 A5 B5 C6
        private static readonly int[] Scale =
        {
            62, 64, 65, 67, 69, 71, 72,
            74, 76, 77, 79, 81, 83, 84
        };

        private const int PercussionMin = 35; // GM: Bass Drum 2
        private const int PercussionMax = 81; // GM: Open Triangle

        public static bool TryMap(
            string instrumentId,
            MidiNote midiNote,
            MidiSong song,
            out int note,
            out bool octaveUp)
        {
            note = 0;
            octaveUp = false;

            bool isPercussionChannel = midiNote.Channel == 9;
            int index;

            if (instrumentId == "Drum")
            {
                // Tambor: só toca a percussão da música (sem percussão, fica em silêncio)
                if (!isPercussionChannel)
                    return false;

                index = PercussionIndex(midiNote.Pitch);
            }
            else
            {
                // Instrumentos melódicos ignoram a percussão
                if (isPercussionChannel)
                    return false;

                // Com mais de uma voz melódica, cada instrumento fica com uma parte:
                // flauta = melodia principal, alaúde = acompanhamento
                if (song.MelodicChannelCount > 1)
                {
                    bool isLead = midiNote.Channel == song.LeadChannel;

                    if (instrumentId == "Flute" && !isLead)
                        return false;

                    if (instrumentId == "Lute" && isLead)
                        return false;
                }
                else if (song.Instrument == null && song.SplitPitch >= 0)
                {
                    // Uma voz só com acordes: graves para o alaúde, agudos para a flauta
                    if (instrumentId == "Flute" && midiNote.Pitch < song.SplitPitch)
                        return false;

                    if (instrumentId == "Lute" && midiNote.Pitch >= song.SplitPitch)
                        return false;
                }

                index = ScaleIndex(midiNote.Pitch + song.Transpose);
            }

            note = (index % 7) + 1;
            octaveUp = index >= 7;
            return true;
        }

        /// <summary>
        /// Dobra a nota por oitavas para caber em D4-C6 e depois
        /// aproxima para a tecla branca mais próxima (empate = a mais grave).
        /// </summary>
        private static int ScaleIndex(int pitch)
        {
            while (pitch < Scale[0]) pitch += 12;
            while (pitch > Scale[Scale.Length - 1]) pitch -= 12;

            int best = 0;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < Scale.Length; i++)
            {
                int distance = System.Math.Abs(Scale[i] - pitch);
                if (distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Qual dos 14 sons do tambor (0..13) toca uma nota de percussão GM</summary>
        public static int DrumSoundIndex(int pitch) => PercussionIndex(pitch);

        /// <summary>
        /// Percussão GM -> 14 batidas, em ordem de altura (graves nos primeiros índices).
        /// </summary>
        private static int PercussionIndex(int pitch)
        {
            if (pitch < PercussionMin) pitch = PercussionMin;
            if (pitch > PercussionMax) pitch = PercussionMax;

            return (pitch - PercussionMin) * (Scale.Length - 1)
                   / (PercussionMax - PercussionMin);
        }
    }
}
