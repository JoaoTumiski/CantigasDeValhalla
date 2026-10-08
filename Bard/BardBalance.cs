using System;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Números do bônus do bardo por nível do instrumento (1 a 6). Tudo vem da configuração.
    /// </summary>
    public static class BardBalance
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 6;

        public static int ClampLevel(int level) => Math.Min(MaxLevel, Math.Max(MinLevel, level));

        /// <summary>Qualidade (1 a 4, as melhorias da bancada) do instrumento na mão; 1 se não houver</summary>
        public static int HeldQuality(Player player)
        {
            var item = player != null ? player.GetCurrentWeapon() : null;
            return item != null ? Math.Max(1, item.m_quality) : 1;
        }

        /// <summary>Quantas teclas o modo Conjurar usa com o instrumento na mão (pelo nível e pela qualidade dele)</summary>
        public static int LaneCount(Player player) => LaneCountFor(InstrumentLevel(player), HeldQuality(player));

        /// <summary>
        /// Teclas para um nível do instrumento (1 a 6, por minério) e uma qualidade (1 a 4, melhorias da bancada).
        /// A configuração tem uma linha por nível, separadas por ponto e vírgula, com as 4 qualidades em cada uma.
        /// </summary>
        public static int LaneCountFor(int level, int quality)
        {
            string[] rows = (InstrumentConfig.RhythmLanesByQuality.Value ?? "")
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            if (rows.Length == 0)
                return 4;

            string row = rows[Math.Min(ClampLevel(level), rows.Length) - 1];
            string[] parts = row.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            int index = Math.Min(Math.Max(quality, 1), 4) - 1;

            if (index < parts.Length && int.TryParse(parts[index], out int lanes))
                return Math.Min(5, Math.Max(3, lanes));

            return 4;
        }

        /// <summary>
        /// Nível do instrumento que o jogador tem na mão (1 a 6), pelo item: Alaúde, Alaúde de Bronze...
        /// </summary>
        public static int InstrumentLevel(Player player) =>
            ClampLevel(Instruments.InstrumentRegistry.GetHeldInstrumentLevel(player));

        public static float DurationSeconds(int level) =>
            InstrumentConfig.BardDurationSeconds.Value
            + InstrumentConfig.BardDurationPerLevel.Value * (ClampLevel(level) - 1);

        public static float CooldownSeconds(int level) =>
            Math.Max(
                10f,
                InstrumentConfig.BardCooldownSeconds.Value
                - InstrumentConfig.BardCooldownPerLevel.Value * (ClampLevel(level) - 1));

        /// <summary>Canto de Odin: aumento da regeneração de stamina no bônus cheio (0,20 = +20%)</summary>
        public static float OdinStaminaRegen(int level) =>
            InstrumentConfig.BardOdinStaminaRegen.Value
            + InstrumentConfig.BardOdinStaminaPerLevel.Value * (ClampLevel(level) - 1);

        /// <summary>
        /// Valor de um bônus no nível dado (no bônus cheio): base + soma por nível.
        /// As chaves estão em InstrumentConfig.BardValues.
        /// </summary>
        public static float Value(string key, int level)
        {
            var entry = InstrumentConfig.BardValues[key];
            return entry.Base.Value + entry.PerLevel.Value * (ClampLevel(level) - 1);
        }

        /// <summary>
        /// O jogo carrega só um número inteiro de nível por efeito; aqui vão juntos o nível do instrumento (unidade)
        /// e os segundos extras de duração que a habilidade Bardo dá (dezenas em diante).
        /// </summary>
        public static int EncodeItemLevel(int level, int extraSeconds) => ClampLevel(level) + 10 * Math.Max(0, extraSeconds);

        public static int DecodeItemLevel(int itemLevel, out int extraSeconds)
        {
            extraSeconds = Math.Max(0, itemLevel / 10);
            return ClampLevel(itemLevel % 10);
        }

        /// <summary>"2:10" para 130 segundos</summary>
        public static string FormatTime(float seconds)
        {
            int total = (int)Math.Ceiling(Math.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
