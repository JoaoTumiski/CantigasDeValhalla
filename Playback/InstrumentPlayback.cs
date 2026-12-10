using CantigasDeValhalla.Audio;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Playback
{
    public static class InstrumentPlayback
    {
        /// <summary>Nota do jogador local; volume de 0 a 1.</summary>
        public static void OnLocalNote(
            Player player,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume = 1f)
        {
            Play(player, instrumentId, note, octaveUp, volume);

            DrumStrike.OnNote(player, instrumentId);
        }

        public static void OnRemoteNote(
            Player player,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume = 1f)
        {
            Play(player, instrumentId, note, octaveUp, volume);
        }

        private static void Play(
            Player player,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume)
        {
            if (player == null)
                return;

            InstrumentAudioProfile profile =
                InstrumentRegistry.GetProfile(instrumentId);

            if (profile == null)
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"Instrumento sem perfil registrado: {instrumentId}"
                );
                return;
            }

            Bard.MusicActivity.OnNoteHeard(player);

            InstrumentSoundBank bank =
                InstrumentSoundRegistry.Get(instrumentId);

            if (bank != null)
            {
                string sfxName = octaveUp
                    ? bank.HighSounds[note]
                    : bank.BaseSounds[note];

                InstrumentAudioSystem.PlayRaw(
                    player,
                    sfxName,
                    profile.Volume * volume
                );
            }
            else
            {
                InstrumentAudioSystem.Play(
                    player,
                    profile,
                    octaveUp,
                    volume
                );
            }
        }
    }
}
