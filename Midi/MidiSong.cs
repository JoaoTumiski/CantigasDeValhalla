using System.Collections.Generic;

namespace CantigasDeValhalla.Midi
{
    public struct MidiNote
    {
        /// <summary>Segundos desde o início da música</summary>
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

        /// <summary>true se existir qualquer nota no canal de percussão</summary>
        public bool HasPercussion;

        /// <summary>
        /// Semitons somados às notas melódicas para encaixar a música nas teclas brancas
        /// (os bancos de som só têm D4..C6, sem sustenidos/bemóis)
        /// </summary>
        public int Transpose;

        /// <summary>
        /// Só para música de uma voz com várias notas simultâneas (ex.: piano num canal só):
        /// notas abaixo disto vão para o alaúde, as demais para a flauta. -1 = sem divisão.
        /// </summary>
        public int SplitPitch = -1;

        /// <summary>Código do arquivo (e da pasta de instrumento): igual em qualquer computador que tenha a mesma música</summary>
        public string Hash;

        /// <summary>true nas músicas que vêm no mod: a bateria já foi escrita para o tambor, não se simplifica</summary>
        public bool CuratedPercussion;

        /// <summary>Quantos canais melódicos (fora a percussão) têm notas</summary>
        public int MelodicChannelCount;

        /// <summary>
        /// Canal da melodia principal: o melódico com a altura média mais alta.
        /// Com mais de um canal melódico, a flauta toca este e o alaúde toca os outros.
        /// </summary>
        public int LeadChannel = -1;
    }
}
