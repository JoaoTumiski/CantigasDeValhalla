using System.Collections.Generic;

namespace CantigasDeValhalla.Instruments
{
    public class InstrumentSoundBank
    {
        public string InstrumentId;

        // índice 1–7
        public Dictionary<int, string> BaseSounds = new();
        public Dictionary<int, string> HighSounds = new();
    }
}
