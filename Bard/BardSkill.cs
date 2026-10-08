using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.UI;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// A habilidade Bardo (0 a 100): sobe a cada conjuração com bônus e melhora todos os bônus.
    ///
    /// - Valor: +0,15% por nível (até +15%), mais +5% nos marcos dos níveis 50 e 100 (+25% no total).
    /// - Duração: +5 s nos marcos dos níveis 25 e 75 (+10 s no total).
    /// Não bloqueia instrumento nem música. Os números ficam em [BardSkill] na configuração.
    /// </summary>
    public static class BardSkill
    {
        public const string Identifier = "babayaga.cantigasdevalhalla.bardo";

        /// <summary>Marcos: níveis em que a duração (25, 75) e o valor (50, 100) ganham um degrau</summary>
        public static readonly int[] DurationMilestones = { 25, 75 };
        public static readonly int[] ValueMilestones = { 50, 100 };

        /// <summary>Cada outro músico na banda dá este tanto a mais de ganho de habilidade (até BandGainCap)</summary>
        private const float BandGainPerMember = 0.25f;
        private const float BandGainCap = 0.5f;

        public static Skills.SkillType Type { get; private set; } = Skills.SkillType.None;

        /// <summary>Registra a habilidade no jogo (chamado no Awake, antes do mundo carregar)</summary>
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

        /// <summary>Nível atual (0 a 100) do jogador</summary>
        public static int Level(Player player)
        {
            if (player == null || Type == Skills.SkillType.None)
                return 0;

            return Mathf.Clamp(Mathf.FloorToInt(player.GetSkillLevel(Type)), 0, 100);
        }

        /// <summary>Quanto os valores dos bônus são multiplicados (1 = sem habilidade, 1,25 = nível 100)</summary>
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

        /// <summary>O próximo marco acima do nível dado, ou null se já passou de todos</summary>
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

        /// <summary>
        /// Chamado quando eu conjuro com bônus: sobe a habilidade em proporção à força, com um ganho a mais
        /// quando outros músicos estão na banda (+25% por músico, até +50%).
        /// </summary>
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
