using System.Collections.Generic;

namespace CantigasDeValhalla.Instruments
{
    public static class InstrumentSoundRegistry
    {
        private static readonly Dictionary<string, InstrumentSoundBank> Banks = new();

        public static void Register(InstrumentSoundBank bank)
        {
            Banks[bank.InstrumentId] = bank;
        }

        public static InstrumentSoundBank Get(string instrumentId)
        {
            Banks.TryGetValue(instrumentId, out var bank);
            return bank;
        }
    }
}
