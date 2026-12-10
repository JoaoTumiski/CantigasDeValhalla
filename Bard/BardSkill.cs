using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.UI;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Habilidade Bardo: sobe a cada conjuração e aumenta o valor e a duração dos bônus.</summary>
    public static class BardSkill
    {
        public const string Identifier = "babayaga.cantigasdevalhalla.bardo";

        /// <summary>Marcos: níveis em que a duração (25, 75) e o valor (50, 100) ganham um degrau</summary>
        public static readonly int[] DurationMilestones = { 25, 75 };
        public static readonly int[] ValueMilestones = { 50, 100 };

        private const float BandGainPerMember = 0.25f;
        private const float BandGainCap = 0.5f;

        public static Skills.SkillType Type { get; private set; } = Skills.SkillType.None;

        public static void Register()
        {
            Type = SkillManager.Instance.AddSkill(new SkillConfig
            {
                Identifier = Identifier,
                Name = "Bardo",
                Description = "Quanto mais você conjura música, mais fortes e longos ficam os bônus que ela dá.",
                Icon = IconLibrary.Get("Cantigas_Skill_Bardo"),
                IncreaseStep = InstrumentConfig.BardSkillStep.Value
            });

            CantigasDeValhallaMod.Verbose($"Habilidade Bardo registrada ({Type})");
        }

        public static int Level(Player player)
        {
            if (player == null || Type == Skills.SkillType.None)
                return 0;

            return Mathf.Clamp(Mathf.FloorToInt(player.GetSkillLevel(Type)), 0, 100);
        }

        public static float ValueMultiplier(int level)
        {
            level = Mathf.Clamp(level, 0, 100);

            float bonus = InstrumentConfig.BardSkillValuePerLevel.Value * level;
            foreach (int milestone in ValueMilestones)
            {
                if (level >= milestone)
                    bonus += InstrumentConfig.BardSkillMilestoneValue.Value;
            }

            return 1f + bonus;
        }

        /// <summary>Segundos somados à duração dos bônus (inteiro, para viajar junto com o nível do instrumento)</summary>
        public static int DurationBonusSeconds(int level)
        {
            int seconds = 0;

            foreach (int milestone in DurationMilestones)
            {
                if (level >= milestone)
                    seconds += Mathf.RoundToInt(InstrumentConfig.BardSkillMilestoneSeconds.Value);
            }

            return seconds;
        }

        public static string NextMilestone(int level)
        {
            int best = int.MaxValue;
            string text = null;

            foreach (int m in DurationMilestones)
            {
                if (m > level && m < best)
                {
                    best = m;
                    text = $"nível {m}: +{Mathf.RoundToInt(InstrumentConfig.BardSkillMilestoneSeconds.Value)} s de duração";
                }
            }

            foreach (int m in ValueMilestones)
            {
                if (m > level && m < best)
                {
                    best = m;
                    text = $"nível {m}: +{Mathf.RoundToInt(InstrumentConfig.BardSkillMilestoneValue.Value * 100f)}% de valor";
                }
            }

            return text;
        }

        public static void OnCast(Player player, float strength, int bandMembers)
        {
            if (player == null || Type == Skills.SkillType.None || strength <= 0f)
                return;

            float bandGain = Mathf.Min(BandGainCap, BandGainPerMember * Mathf.Max(0, bandMembers - 1));
            float gain = Mathf.Clamp01(strength) * (1f + bandGain);

            int before = Level(player);
            player.RaiseSkill(Type, gain);

            CantigasDeValhallaMod.Verbose(
                $"Habilidade Bardo: +{gain:0.00} ponto(s) de conjuração (banda de {Mathf.Max(1, bandMembers)}) | nível {before} → {Level(player)}");
        }
    }
}
