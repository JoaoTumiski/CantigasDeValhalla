using CantigasDeValhalla.Audio;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Playback
{
    public static class InstrumentPlayback
    {
        /// <summary>
        /// Chamado quando o jogador local toca uma nota
        /// </summary>
        /// <param name="volume">força da nota, de 0 a 1 (as teclas tocam sempre com 1)</param>
        public static void OnLocalNote(
            Player player,
            string instrumentId,
            int note,
            bool octaveUp,
            float volume = 1f)
        {
            Play(player, instrumentId, note, octaveUp, volume);

            // Gesto de batucar do tambor, em qualquer modo em que o jogador local toca
            DrumStrike.OnNote(player, instrumentId);
        }

        /// <summary>
        /// Chamado quando uma nota vem da rede (outro jogador)
        /// </summary>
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

            // Perfil do instrumento (volume, fallback)
            InstrumentAudioProfile profile =
                InstrumentRegistry.GetProfile(instrumentId);

            if (profile == null)
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"Instrumento sem perfil registrado: {instrumentId}"
                );
                return;
            }

            // Várias notas seguidas = música: silencia a música do jogo e liga o efeito de insetos em quem toca
            Bard.MusicActivity.OnNoteHeard(player);

            // BUSCAR BANCO DE SONS GLOBAL (se existir)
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
                // Fallback (instrumentos vanilla / simples)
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
