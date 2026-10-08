namespace CantigasDeValhalla.Instruments
{
    public static class InstrumentSoundBanksBootstrap
    {
        public static void RegisterAll()
        {
            // FLUTE
            var flute = new InstrumentSoundBank
            {
                InstrumentId = "Flute"
            };

            flute.BaseSounds[1] = "cantigas_flute_base_1";
            flute.BaseSounds[2] = "cantigas_flute_base_2";
            flute.BaseSounds[3] = "cantigas_flute_base_3";
            flute.BaseSounds[4] = "cantigas_flute_base_4";
            flute.BaseSounds[5] = "cantigas_flute_base_5";
            flute.BaseSounds[6] = "cantigas_flute_base_6";
            flute.BaseSounds[7] = "cantigas_flute_base_7";

            flute.HighSounds[1] = "cantigas_flute_high_1";
            flute.HighSounds[2] = "cantigas_flute_high_2";
            flute.HighSounds[3] = "cantigas_flute_high_3";
            flute.HighSounds[4] = "cantigas_flute_high_4";
            flute.HighSounds[5] = "cantigas_flute_high_5";
            flute.HighSounds[6] = "cantigas_flute_high_6";
            flute.HighSounds[7] = "cantigas_flute_high_7";

            InstrumentSoundRegistry.Register(flute);

            // LUTE
            var lute = new InstrumentSoundBank
            {
                InstrumentId = "Lute"
            };

            lute.BaseSounds[1] = "cantigas_lute_base_1";
            lute.BaseSounds[2] = "cantigas_lute_base_2";
            lute.BaseSounds[3] = "cantigas_lute_base_3";
            lute.BaseSounds[4] = "cantigas_lute_base_4";
            lute.BaseSounds[5] = "cantigas_lute_base_5";
            lute.BaseSounds[6] = "cantigas_lute_base_6";
            lute.BaseSounds[7] = "cantigas_lute_base_7";

            lute.HighSounds[1] = "cantigas_lute_high_1";
            lute.HighSounds[2] = "cantigas_lute_high_2";
            lute.HighSounds[3] = "cantigas_lute_high_3";
            lute.HighSounds[4] = "cantigas_lute_high_4";
            lute.HighSounds[5] = "cantigas_lute_high_5";
            lute.HighSounds[6] = "cantigas_lute_high_6";
            lute.HighSounds[7] = "cantigas_lute_high_7";

            InstrumentSoundRegistry.Register(lute);

            // DRUM
            var drum = new InstrumentSoundBank
            {
                InstrumentId = "Drum"
            };

            drum.BaseSounds[1] = "cantigas_drum_base_1";
            drum.BaseSounds[2] = "cantigas_drum_base_2";
            drum.BaseSounds[3] = "cantigas_drum_base_3";
            drum.BaseSounds[4] = "cantigas_drum_base_4";
            drum.BaseSounds[5] = "cantigas_drum_base_5";
            drum.BaseSounds[6] = "cantigas_drum_base_6";
            drum.BaseSounds[7] = "cantigas_drum_base_7";

            drum.HighSounds[1] = "cantigas_drum_high_1";
            drum.HighSounds[2] = "cantigas_drum_high_2";
            drum.HighSounds[3] = "cantigas_drum_high_3";
            drum.HighSounds[4] = "cantigas_drum_high_4";
            drum.HighSounds[5] = "cantigas_drum_high_5";
            drum.HighSounds[6] = "cantigas_drum_high_6";
            drum.HighSounds[7] = "cantigas_drum_high_7";

            InstrumentSoundRegistry.Register(drum);

        }
    }
}
