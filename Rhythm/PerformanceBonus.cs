using System;

namespace CantigasDeValhalla.Rhythm
{
    /// <summary>Força do bônus (0 a 1) pelos acertos: uma reta entre MinAccuracy e FullAccuracy.</summary>
    public static class PerformanceBonus
    {
        public const int MinJudgedNotes = 5;

        public static bool HasEnoughNotes(int judged) => judged >= MinJudgedNotes;

        public static float Strength(int hits, int judged, float minAccuracy, float fullAccuracy)
        {
            if (!HasEnoughNotes(judged) || fullAccuracy <= minAccuracy)
                return 0f;

            float accuracy = (float)hits / judged;
            float strength = (accuracy - minAccuracy) / (fullAccuracy - minAccuracy);

            return Math.Min(1f, Math.Max(0f, strength));
        }
    }
}
