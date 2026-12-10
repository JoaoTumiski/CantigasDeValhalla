using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.UI;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Status de um bônus. O jogo chama SetLevel com o nível do instrumento e a força.</summary>
    public class SE_BardBonusEffect : SE_Stats
    {
        public string BonusKey;

        public float m_flatSlash;

        public float m_boatForce;

        public override void SetLevel(int itemLevel, float skillLevel)
        {
            base.SetLevel(itemLevel, skillLevel);

            if (!BardBonuses.TryGetEffect(BonusKey, out BardEffectDef def))
                return;

            int level = BardBalance.DecodeItemLevel(itemLevel, out int extraSeconds);

            // Passa de 1 quando há bônus de banda
            float strength = Mathf.Clamp(skillLevel, 0f, 3f);

            def.Apply(this, level, strength);
            RoundValues();
            m_ttl = def.Duration(level) + extraSeconds;

            CantigasDeValhallaMod.Verbose(
                $"Efeito aplicado em mim: {def.DisplayName} | nível {level} | força {Mathf.RoundToInt(strength * 100f)}% | "
                + $"{def.Describe(level, strength)} | dura {BardBalance.FormatTime(m_ttl)}");

            m_tooltip =
                $"{def.DisplayName}: {def.Describe(level, strength)} por {BardBalance.FormatTime(m_ttl)} "
                + $"(força do bônus: {Mathf.RoundToInt(strength * 100f)}%).";
        }

        /// <summary>O jogo mostra o valor cru na descrição do efeito, então os números são arredondados.</summary>
        private void RoundValues()
        {
            m_addArmor = Round(m_addArmor, 1);
            m_healthPerTick = Round(m_healthPerTick, 1);
            m_flatSlash = Round(m_flatSlash, 1);
            m_boatForce = Round(m_boatForce, 2);
            m_staminaRegenMultiplier = Round(m_staminaRegenMultiplier, 2);
            m_eitrRegenMultiplier = Round(m_eitrRegenMultiplier, 2);
            m_damageModifier = Round(m_damageModifier, 2);
        }

        private static float Round(float value, int decimals) =>
            (float)System.Math.Round(value, decimals, System.MidpointRounding.AwayFromZero);

        public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData)
        {
            base.ModifyAttack(skill, ref hitData);

            if (m_flatSlash > 0f)
                hitData.m_damage.m_slash += m_flatSlash;
        }
    }

    /// <summary>Espera de uma música, invisível na barra de status. O jogo salva o tempo restante com o personagem.</summary>
    public class SE_BardCooldown : SE_Stats
    {
        public override void SetLevel(int itemLevel, float skillLevel)
        {
            base.SetLevel(itemLevel, skillLevel);
            m_ttl = BardBalance.CooldownSeconds(itemLevel);
        }
    }

    public static class BardEffects
    {
        private static readonly int RestedHash = "Rested".GetStableHashCode();

        public static readonly int BoatEffectHash = "Cantigas_Bard_Remo".GetStableHashCode();

        public static string CooldownName(string id) => "Cantigas_Cooldown_" + id;

        public static int CooldownHash(string id) => CooldownName(id).GetStableHashCode();

        public static void Register()
        {
            foreach (BardEffectDef def in BardBonuses.Effects)
            {
                var effect = ScriptableObject.CreateInstance<SE_BardBonusEffect>();
                effect.name = def.StatusName;
                effect.m_name = def.DisplayName;
                effect.BonusKey = def.Key;
                effect.m_icon = IconLibrary.Get("Cantigas_Buff_" + def.Key);
                effect.m_ttl = def.Duration(BardBalance.MinLevel);
                Add(effect);
            }

            foreach (BardBonus bonus in BardBonuses.All)
            {
                var cooldown = ScriptableObject.CreateInstance<SE_BardCooldown>();
                cooldown.name = CooldownName(bonus.Id);
                cooldown.m_name = bonus.Label + " (espera)";
                cooldown.m_hidden = true;
                cooldown.m_ttl = BardBalance.CooldownSeconds(BardBalance.MinLevel);
                Add(cooldown);
            }

            LogVanillaRested();
        }

        private static void Add(StatusEffect effect)
        {
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, fixReference: false));
        }

        private static void LogVanillaRested()
        {
            try
            {
                StatusEffect rested = ObjectDB.instance != null ? ObjectDB.instance.GetStatusEffect(RestedHash) : null;

                if (rested is SE_Stats stats)
                {
                    CantigasDeValhallaMod.Verbose(
                        "Rested do jogo: "
                        + $"regen de stamina x{stats.m_staminaRegenMultiplier:0.##}, "
                        + $"regen de vida x{stats.m_healthRegenMultiplier:0.##}, "
                        + $"regen de eitr x{stats.m_eitrRegenMultiplier:0.##}, "
                        + $"habilidades +{stats.m_raiseSkillModifier:0.##}");
                }
                else
                {
                    CantigasDeValhallaMod.Verbose("Rested do jogo: não encontrado no ObjectDB neste momento");
                }
            }
            catch (System.Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Não consegui ler o Rested do jogo: {e.Message}");
            }
        }
    }
}