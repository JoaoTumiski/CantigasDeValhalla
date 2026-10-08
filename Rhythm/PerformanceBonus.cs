using System;

namespace CantigasDeValhalla.Rhythm
{
    /// <summary>
    /// Força do bônus no modo Conjurar, de 0 a 1, pela porcentagem de acertos (uma reta, sem degraus):
    /// até MinAccuracy = 0, a partir de FullAccuracy = 1 (bônus cheio).
    /// Com os padrões (40% e 90%): 50% dá 20%, 60% dá 40%, 75% dá 70%, 90% dá 100%.
    /// Sem dependência do Unity, para poder ser testado fora do jogo.
    /// </summary>
    public static class PerformanceBonus
    {
        /// <summary>Notas julgadas mínimas para valer: com menos que isso o desempenho não diz nada</summary>
        public const int MinJudgedNotes = 5;

        /// <summary>true quando já há notas julgadas suficientes para mostrar um valor</summary>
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
