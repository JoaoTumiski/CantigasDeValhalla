using System;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Números dos bônus por nível do instrumento (1 a 6).</summary>
    public static class BardBalance
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 6;

        public static int ClampLevel(int level) => Math.Min(MaxLevel, Math.Max(MinLevel, level));

        public static int HeldQuality(Player player)
        {
            var item = player != null ? player.GetCurrentWeapon() : null;
            return item != null ? Math.Max(1, item.m_quality) : 1;
        }

        public static int LaneCount(Player player) => LaneCountFor(InstrumentLevel(player), HeldQuality(player));

        /// <summary>Teclas por nível e qualidade: a configuração tem uma linha por nível, com as 4 qualidades.</summary>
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

        public static float OdinStaminaRegen(int level) =>
            InstrumentConfig.BardOdinStaminaRegen.Value
            + InstrumentConfig.BardOdinStaminaPerLevel.Value * (ClampLevel(level) - 1);

        /// <summary>Valor do bônus cheio no nível dado: base mais o acréscimo por nível.</summary>
        public static float Value(string key, int level)
        {
            var entry = InstrumentConfig.BardValues[key];
            return entry.Base.Value + entry.PerLevel.Value * (ClampLevel(level) - 1);
        }

        /// <summary>O jogo guarda um só inteiro por efeito: nível do instrumento na unidade, segundos extras nas dezenas.</summary>
        public static int EncodeItemLevel(int level, int extraSeconds) => ClampLevel(level) + 10 * Math.Max(0, extraSeconds);

        public static int DecodeItemLevel(int itemLevel, out int extraSeconds)
        {
            extraSeconds = Math.Max(0, itemLevel / 10);
            return ClampLevel(itemLevel % 10);
        }

        public static string FormatTime(float seconds)
        {
            int total = (int)Math.Ceiling(Math.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
