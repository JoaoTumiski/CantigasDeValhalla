using System.Collections.Generic;

namespace CantigasDeValhalla.Instruments
{
    public class InstrumentSoundBank
    {
        public string InstrumentId;

        public Dictionary<int, string> BaseSounds = new();
        public Dictionary<int, string> HighSounds = new();
    }
}
