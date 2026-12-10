using System.Collections.Generic;

namespace CantigasDeValhalla.Midi
{
    public struct MidiNote
    {
        public float Time;

        /// <summary>Canal MIDI 0-15 (canal 9 = percussão General MIDI)</summary>
        public int Channel;

        public int Pitch;
        public int Velocity;
    }

    public class MidiSong
    {
        public string Name;

        /// <summary>Se definido ("Flute", "Lute" ou "Drum"), só esse instrumento toca a música</summary>
        public string Instrument;

        public readonly List<MidiNote> Notes = new();
        /// <summary>Segundos até a última nota começar</summary>
        public float Duration;

        /// <summary>Segundos até o fim da faixa (usado para repetir em loop)</summary>
        public float Length;

        public bool HasPercussion;

        /// <summary>Semitons somados às notas melódicas para caber nas teclas brancas.</summary>
        public int Transpose;

        /// <summary>Em música de voz única com acordes, abaixo disto vai para o alaúde. -1 = sem divisão.</summary>
        public int SplitPitch = -1;

        public string Hash;

        /// <summary>true nas músicas que vêm no mod: a bateria já foi escrita para o tambor, não se simplifica</summary>
        public bool CuratedPercussion;

        public int MelodicChannelCount;

        /// <summary>Canal melódico mais agudo, que fica com a flauta.</summary>
        public int LeadChannel = -1;
    }
}
