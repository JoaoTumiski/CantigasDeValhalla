using System;
using System.Collections.Generic;
using UnityEngine;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Um efeito de bônus. Várias músicas podem dar o mesmo.</summary>
    public class BardEffectDef
    {
        public string Key;

        public string DisplayName;

        public Func<int, float> Duration;

        public Func<int, float, string> Describe;

        /// <summary>Preenche os números do efeito de status para o nível e a força (0 a 1) dados</summary>
        public Action<SE_BardBonusEffect, int, float> Apply;

        public string StatusName => "Cantigas_Bard_" + Key;
        public int StatusHash => StatusName.GetStableHashCode();
    }

    public class BardBonus
    {
        /// <summary>Identificador curto, também usado no nome do controle de espera</summary>
        public string Id;

        public string SongName;
        public BardEffectDef Effect;

        public string Label => SongName;
        public int BuffHash => Effect.StatusHash;
        public int CooldownHash => BardEffects.CooldownHash(Id);
    }

    public enum GrantResult
    {
        Granted,
        NoStrength,
        NoBonusForSong,
        OnCooldown
    }

    /// <summary>Liga cada música ao seu bônus e o concede quando ela é conjurada.</summary>
    public static class BardBonuses
    {
        private const float TickSeconds = 5f;

        private static readonly Dictionary<string, BardEffectDef> _effects = new();
        private static readonly List<BardBonus> _list = new();
        private static readonly Dictionary<string, BardBonus> _bySong = new();

        static BardBonuses()
        {
            AddEffect(new BardEffectDef
            {
                Key = "Odin",
                DisplayName = "Canto de Odin",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) =>
                    $"+{Pct(BardBalance.OdinStaminaRegen(level) * strength)}% de regeneração de stamina",
                Apply = (se, level, strength) =>
                {
                    // SE_Stats soma (multiplicador - 1) à regeneração de stamina
                    se.m_staminaRegenMultiplier = 1f + BardBalance.OdinStaminaRegen(level) * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Rest",
                DisplayName = "Descanso musical",
                Duration = _ => InstrumentConfig.RestDurationSeconds.Value,
                Describe = (level, strength) =>
                    $"+{Pct(InstrumentConfig.RestStaminaRegen.Value * strength)}% de regeneração de stamina "
                    + $"e +{InstrumentConfig.RestHealPerTick.Value * strength:0.#} de vida a cada 5 s",
                Apply = (se, level, strength) =>
                {
                    se.m_staminaRegenMultiplier = 1f + InstrumentConfig.RestStaminaRegen.Value * strength;
                    se.m_tickInterval = TickSeconds;
                    se.m_healthPerTick = InstrumentConfig.RestHealPerTick.Value * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Marcha",
                DisplayName = "Marcha de Valhalla",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) => $"+{BardBalance.Value("MarchaArmor", level) * strength:0.#} de armadura",
                Apply = (se, level, strength) =>
                {
                    se.m_addArmor = BardBalance.Value("MarchaArmor", level) * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Fogueira",
                DisplayName = "Fogueira do Salão",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) =>
                    $"+{BardBalance.Value("FogueiraHeal", level) * strength:0.#} de vida a cada 5 s",
                Apply = (se, level, strength) =>
                {
                    se.m_tickInterval = TickSeconds;
                    se.m_healthPerTick = BardBalance.Value("FogueiraHeal", level) * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Berserker",
                DisplayName = "Fúria de Berserker",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) =>
                    $"+{BardBalance.Value("BerserkerSlash", level) * strength:0} de dano cortante por ataque, "
                    + $"-{BardBalance.Value("BerserkerPenalty", level) * strength:0.#} de armadura",
                Apply = (se, level, strength) =>
                {
                    se.m_flatSlash = BardBalance.Value("BerserkerSlash", level) * strength;

                    // A penalidade é uma armadura negativa
                    se.m_addArmor = -BardBalance.Value("BerserkerPenalty", level) * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Tambores",
                DisplayName = "Tambores de Guerra",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) =>
                    $"+{Pct(BardBalance.Value("TamboresDamage", level) * strength)}% de dano em todos os tipos",
                Apply = (se, level, strength) =>
                {
                    se.m_modifyAttackSkill = Skills.SkillType.All;
                    se.m_damageModifier = 1f + BardBalance.Value("TamboresDamage", level) * strength;
                }
            });

            AddEffect(new BardEffectDef
            {
                Key = "Manha",
                DisplayName = "Manhã",
                Duration = BardBalance.DurationSeconds,
                Describe = (level, strength) =>
                    $"+{Pct(BardBalance.Value("ManhaEitr", level) * strength)}% de regeneração de eitr "
                    + $"e +{BardBalance.Value("ManhaHeal", level) * strength:0.#} de vida a cada 5 s",
                Apply = (se, level, strength) =>
                {
                    se.m_eitrRegenMultiplier = 1f + BardBalance.Value("ManhaEitr", level) * strength;
                    se.m_tickInterval = TickSeconds;
                    se.m_healthPerTick = BardBalance.Value("ManhaHeal", level) * strength;
                }
            });

            // O efeito só guarda o número; quem aplica é o ShipBoost
            AddEffect(new BardEffectDef
            {
                Key = "Remo",
                DisplayName = "Remando para o Norte",
                Duration = level =>
                    InstrumentConfig.BoatDurationSeconds.Value
                    + InstrumentConfig.BoatDurationPerLevel.Value * (BardBalance.ClampLevel(level) - 1),
                Describe = (level, strength) =>
                    $"+{Pct(BardBalance.Value("BoatForce", level) * strength)}% de força de remo e de vela no barco",
                Apply = (se, level, strength) =>
                {
                    se.m_boatForce = BardBalance.Value("BoatForce", level) * strength;
                }
            });

            // ---- músicas (os nomes são os mesmos que aparecem na roda) ----
            AddSong("Odin", "Canto de Odin", "Odin");
            AddSong("Marcha", "Marcha de Valhalla", "Marcha");
            AddSong("Fogueira", "Fogueira do Salão", "Fogueira");
            AddSong("Berserker", "Fúria de Berserker", "Berserker");
            AddSong("Tambores", "Tambores de Guerra", "Tambores");
            AddSong("Manha", "Manhã", "Manha");
            AddSong("Remando", "Remando para o Norte", "Remo");

            AddSong("Montanha", "Na Sala do Rei da Montanha", "Rest");
            AddSong("Greensleeves", "Greensleeves", "Rest");
            AddSong("Ode", "Ode à Alegria", "Rest");
        }

        private static int Pct(float fraction) => Mathf.RoundToInt(fraction * 100f);

        private static void AddEffect(BardEffectDef effect) => _effects[effect.Key] = effect;

        private static void AddSong(string id, string songName, string effectKey)
        {
            var bonus = new BardBonus { Id = id, SongName = songName, Effect = _effects[effectKey] };
            _list.Add(bonus);
            _bySong[songName] = bonus;
        }

        public static IReadOnlyCollection<BardEffectDef> Effects => _effects.Values;

        public static IReadOnlyList<BardBonus> All => _list;

        public static bool TryGetEffect(string key, out BardEffectDef effect) => _effects.TryGetValue(key, out effect);

        public static bool TryGet(string songName, out BardBonus bonus) => _bySong.TryGetValue(songName, out bonus);

        public static float CooldownRemaining(Player player, string songName)
        {
            if (player == null || !TryGet(songName, out BardBonus bonus))
                return 0f;

            StatusEffect cooldown = player.GetSEMan().GetStatusEffect(bonus.CooldownHash);
            return cooldown != null ? Mathf.Max(0f, cooldown.GetRemaningTime()) : 0f;
        }

        public static GrantResult Grant(
            Player player, string instrumentId, string songName, float strength, int bandMembers = 1)
        {
            if (player == null || strength <= 0f)
                return GrantResult.NoStrength;

            if (!TryGet(songName, out BardBonus bonus))
                return GrantResult.NoBonusForSong;

            if (CooldownRemaining(player, songName) > 0f)
                return GrantResult.OnCooldown;

            ApplyBonus(player, instrumentId, bonus, strength, BardBalance.InstrumentLevel(player), bandMembers);
            return GrantResult.Granted;
        }

        private static void ApplyBonus(
            Player player,
            string instrumentId,
            BardBonus bonus,
            float strength,
            int level,
            int bandMembers = 1)
        {
            player.GetSEMan().AddStatusEffect(bonus.CooldownHash, resetTime: true, itemLevel: level, skillLevel: 0f);

            CastEffects.Play(player, instrumentId, strength);

            // A habilidade vale já nesta conjuração; o nível ganho só conta na próxima
            int skill = BardSkill.Level(player);

            BardGroup.OnLocalCast(player, bonus, instrumentId, strength, level, skill);

            BardSkill.OnCast(player, strength, bandMembers);
            SpendDurability(player);
        }

        private static void SpendDurability(Player player)
        {
            var item = player.GetCurrentWeapon();
            if (item == null || !item.m_shared.m_useDurability)
                return;

            float cost = InstrumentConfig.DurabilityPerCast.Value;
            if (cost <= 0f)
                return;

            item.m_durability = Mathf.Max(0f, item.m_durability - cost);

            CantigasDeValhallaMod.Verbose(
                $"Durabilidade de {item.m_dropPrefab?.name}: -{cost:0} (agora {item.m_durability:0} de {item.GetMaxDurability():0})");
        }
    }
}
