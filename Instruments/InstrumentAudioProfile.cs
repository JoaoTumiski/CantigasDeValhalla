namespace CantigasDeValhalla.Instruments
{
    public class InstrumentAudioProfile
    {
        public string BaseSfx;
        public string HighSfx;
        public float Volume;

        public InstrumentAudioProfile(
            string baseSfx,
            string highSfx,
            float volume = 1f)
        {
            BaseSfx = baseSfx;
            HighSfx = highSfx;
            Volume = volume;
        }
    }
}
