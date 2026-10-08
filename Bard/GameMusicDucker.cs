using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Silencia a música de fundo do Valheim enquanto há música de instrumentos por perto,
    /// para as duas não tocarem ao mesmo tempo. Some aos poucos e volta aos poucos.
    /// </summary>
    public static class GameMusicDucker
    {
        /// <summary>Quanto tempo o jogo fica em silêncio depois da última nota</summary>
        private const float LingerSeconds = 4f;

        private const float FadeOutSeconds = 1.5f;
        private const float FadeInSeconds = 3f;

        private static float _duckUntil = float.NegativeInfinity;
        private static float _factor = 1f;
        private static int _lastFrame = -1;
        private static bool _loggedDucked;

        /// <summary>Pede o silêncio da música do jogo (renovado a cada nota)</summary>
        public static void Duck()
        {
            _duckUntil = Time.time + LingerSeconds;

            if (!_loggedDucked)
            {
                _loggedDucked = true;
                CantigasDeValhallaMod.Verbose("Música do jogo silenciada (há música de instrumentos por perto)");
            }
        }

        /// <summary>Multiplicador de volume da música do jogo (1 = normal, 0 = silêncio). Atualiza uma vez por quadro.</summary>
        public static float Factor
        {
            get
            {
                if (_lastFrame != Time.frameCount)
                {
                    _lastFrame = Time.frameCount;

                    float target = Time.time < _duckUntil ? 0f : 1f;
                    float seconds = target < _factor ? FadeOutSeconds : FadeInSeconds;
                    _factor = Mathf.MoveTowards(_factor, target, Time.unscaledDeltaTime / seconds);

                    if (_loggedDucked && _factor >= 1f)
                    {
                        _loggedDucked = false;
                        CantigasDeValhallaMod.Verbose("Música do jogo voltou ao normal");
                    }
                }

                return _factor;
            }
        }
    }

    /// <summary>
    /// A música de fundo principal: o jogo recalcula o volume do zero a cada quadro,
    /// então multiplicar depois é seguro e some quando o efeito acaba.
    /// </summary>
    [HarmonyPatch(typeof(MusicMan), "UpdateMusic")]
    public static class MusicManDuckPatch
    {
        private static readonly FieldInfo MusicSource = AccessTools.Field(typeof(MusicMan), "m_musicSource");

        private static void Postfix(MusicMan __instance)
        {
            float factor = GameMusicDucker.Factor;
            if (factor >= 1f)
                return;

            var source = MusicSource.GetValue(__instance) as AudioSource;
            if (source != null)
                source.volume *= factor;
        }
    }

    /// <summary>A música de lugares (acampamentos, chefes, ruínas) também é recalculada a cada quadro</summary>
    [HarmonyPatch(typeof(MusicLocation), "Update")]
    public static class MusicLocationDuckPatch
    {
        private static readonly FieldInfo AudioSourceField = AccessTools.Field(typeof(MusicLocation), "m_audioSource");

        private static void Postfix(MusicLocation __instance)
        {
            float factor = GameMusicDucker.Factor;
            if (factor >= 1f)
                return;

            var source = AudioSourceField.GetValue(__instance) as AudioSource;
            if (source != null)
                source.volume *= factor;
        }
    }
}
