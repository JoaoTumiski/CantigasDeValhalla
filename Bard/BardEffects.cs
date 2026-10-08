using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using CantigasDeValhalla.UI;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// O efeito de status de um bônus do bardo. Um só tipo serve para todos: o BonusKey diz qual é
    /// (Odin, Rest, Marcha...), e o cálculo de cada um fica em BardBonuses.
    /// O jogo chama SetLevel ao aplicar o efeito (também a distância, em outro jogador), com o nível do
    /// instrumento e a força do bônus (0 a 1) nos dois números que o jogo carrega.
    /// </summary>
    public class SE_BardBonusEffect : SE_Stats
    {
        /// <summary>Qual bônus é este (chave em BardBonuses). Copiado junto com o efeito.</summary>
        public string BonusKey;

        /// <summary>Dano cortante somado a cada ataque (Fúria de Berserker)</summary>
        public float m_flatSlash;

        /// <summary>Aumento da força de remo e de vela do barco (0,2 = +20%). Lido pelo patch do barco.</summary>
        public float m_boatForce;

        public override void SetLevel(int itemLevel, float skillLevel)
        {
            base.SetLevel(itemLevel, skillLevel);

            if (!BardBonuses.TryGetEffect(BonusKey, out BardEffectDef def))
                return;

            // O nível do instrumento e os segundos extras de duração da habilidade Bardo vêm juntos no número
            int level = BardBalance.DecodeItemLevel(itemLevel, out int extraSeconds);

            // Pode passar de 1: o bônus de banda soma até o teto (ver GroupMath)
            float strength = Mathf.Clamp(skillLevel, 0f, 3f);

            def.Apply(this, level, strength);
            RoundValues();
            m_ttl = def.Duration(level) + extraSeconds;

            // Registro para validar o multiplayer: aparece também quando o efeito é aplicado por outro jogador
            CantigasDeValhallaMod.Verbose(
                $"Efeito aplicado em mim: {def.DisplayName} | nível {level} | força {Mathf.RoundToInt(strength * 100f)}% | "
                + $"{def.Describe(level, strength)} | dura {BardBalance.FormatTime(m_ttl)}");

            m_tooltip =
                $"{def.DisplayName}: {def.Describe(level, strength)} por {BardBalance.FormatTime(m_ttl)} "
                + $"(força do bônus: {Mathf.RoundToInt(strength * 100f)}%).";
        }

        /// <summary>
        /// Arredonda os números do efeito: o jogo mostra o valor cru na descrição do efeito e na armadura
        /// (5,1875 virava um número comprido). Valores "de soma" ficam com 1 casa; multiplicadores, com 2 (1%).
        /// </summary>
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

        /// <summary>O jogo já multiplica o dano pelo m_damageModifier; aqui entra o dano cortante somado</summary>
        public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData)
        {
            base.ModifyAttack(skill, ref hitData);

            if (m_flatSlash > 0f)
                hitData.m_damage.m_slash += m_flatSlash;
        }
    }

    /// <summary>
    /// Marca que uma música está em espera. Não dá bônus e fica **invisível** na barra de status
    /// (a espera só aparece na roda de músicas, para quem toca): serve só para o mod saber quanto tempo falta
    /// para a música poder dar bônus de novo. O jogo guarda o tempo restante junto com o personagem.
    /// </summary>
    public class SE_BardCooldown : SE_Stats
    {
        public override void SetLevel(int itemLevel, float skillLevel)
        {
            base.SetLevel(itemLevel, skillLevel);
            m_ttl = BardBalance.CooldownSeconds(itemLevel);
        }
    }

    /// <summary>Registro dos efeitos de status do bardo no jogo</summary>
    public static class BardEffects
    {
        private static readonly int RestedHash = "Rested".GetStableHashCode();

        /// <summary>Efeito do bônus de barco (Remando para o Norte), lido pelo patch do barco</summary>
        public static readonly int BoatEffectHash = "Cantigas_Bard_Remo".GetStableHashCode();

        /// <summary>Nome do efeito de espera de uma música (um por música)</summary>
        public static string CooldownName(string id) => "Cantigas_Cooldown_" + id;

        public static int CooldownHash(string id) => CooldownName(id).GetStableHashCode();

        public static void Register()
        {
            // Um efeito por bônus, com o ícone Cantigas_Buff_<chave>
            foreach (BardEffectDef def in BardBonuses.Effects)
            {
                var effect = ScriptableObject.CreateInstance<SE_BardBonusEffect>();
                effect.name = def.StatusName;
                effect.m_name = def.DisplayName;
                effect.BonusKey = def.Key;
                effect.m_icon = IconLibrary.Get("Cantigas_Buff_" + def.Key);
                effect.m_ttl = def.Duration(BardBalance.MinLevel); // ajustado de verdade em SetLevel
                Add(effect);
            }

            // Uma espera invisível por música
            foreach (BardBonus bonus in BardBonuses.All)
            {
                var cooldown = ScriptableObject.CreateInstance<SE_BardCooldown>();
                cooldown.name = CooldownName(bonus.Id);
                cooldown.m_name = bonus.Label + " (espera)";
                cooldown.m_hidden = true; // não aparece na barra de status, só na roda
                cooldown.m_ttl = BardBalance.CooldownSeconds(BardBalance.MinLevel);
                Add(cooldown);
            }

            LogVanillaRested();
        }

        private static void Add(StatusEffect effect)
        {
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, fixReference: false));
        }

        /// <summary>Anota no log (modo detalhado) os números do "Rested" do jogo, para comparar na calibragem</summary>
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