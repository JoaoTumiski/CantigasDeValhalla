using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Abaixa a música do jogo enquanto há instrumentos tocando por perto.</summary>
    public static class GameMusicDucker
    {
        private const float LingerSeconds = 4f;

        private const float FadeOutSeconds = 1.5f;
        private const float FadeInSeconds = 3f;

        private static float _duckUntil = float.NegativeInfinity;
        private static float _factor = 1f;
        private static int _lastFrame = -1;
        private static bool _loggedDucked;

        public static void Duck()
        {
            _duckUntil = Time.time + LingerSeconds;

            if (!_loggedDucked)
            {
                _loggedDucked = true;
                CantigasDeValhallaMod.Verbose("Música do jogo silenciada (há música de instrumentos por perto)");
            }
        }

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

    /// <summary>O jogo recalcula o volume a cada quadro, então basta multiplicar depois.</summary>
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
