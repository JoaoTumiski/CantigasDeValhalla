using System.Collections.Generic;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Network;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Bônus de grupo sem servidor: quem conjura avisa os outros, e cada computador por perto soma as conjurações
    /// recentes da mesma música e aplica o resultado no próprio jogador.
    /// </summary>
    public static class BardGroup
    {
        private class Contribution
        {
            public long CasterId;
            public string Instrument;
            public int Level;

            /// <summary>Força pelos acertos (0 a 1), sem a habilidade Bardo</summary>
            public float Strength;

            public int Skill;

            public float Time;
        }

        private static readonly Dictionary<string, List<Contribution>> _recent = new();

        public static void OnLocalCast(
            Player local, BardBonus bonus, string instrumentId, float strength, int level, int skill)
        {
            GroupResult result = Add(bonus, local.GetPlayerID(), instrumentId, level, strength, skill);
            ApplyToLocal(local, bonus, result, casterName: null);

            InstrumentNoteNetwork.SendCast(local, bonus.SongName, instrumentId, strength, level, skill);

            CantigasDeValhallaMod.Verbose(
                $"Conjurei {bonus.Label} | nível {level} | Bardo {skill} | força {Mathf.RoundToInt(strength * 100f)}% | "
                + $"valor x{BardSkill.ValueMultiplier(skill):0.00}, +{BardSkill.DurationBonusSeconds(skill)} s | "
                + $"grupo: {result.Members} músico(s), banda x{result.BandMultiplier:0.00}");
        }

        public static void OnRemoteCast(
            Player caster, string songName, string instrumentId, float strength, int level, int skill)
        {
            Player local = Player.m_localPlayer;
            if (local == null || caster == null || caster == local)
                return;

            if (!BardBonuses.TryGet(songName, out BardBonus bonus))
                return;

            // Dados vindos da rede
            strength = Mathf.Clamp01(strength);
            level = BardBalance.ClampLevel(level);
            skill = Mathf.Clamp(skill, 0, 100);

            float distance = Vector3.Distance(local.transform.position, caster.transform.position);
            if (distance > InstrumentConfig.BardGroupRadius.Value)
            {
                CantigasDeValhallaMod.Verbose(
                    $"{caster.GetPlayerName()} conjurou {songName}, mas está longe demais ({distance:0} m): ignorado");
                return;
            }

            GroupResult result = Add(bonus, caster.GetPlayerID(), instrumentId, level, strength, skill);
            ApplyToLocal(local, bonus, result, caster.GetPlayerName());

            CastEffects.SpawnEffects(
                InstrumentConfig.BardCastEffects.Value,
                caster,
                Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01(strength)));

            CantigasDeValhallaMod.Verbose(
                $"{caster.GetPlayerName()} conjurou {bonus.Label} perto de mim ({distance:0} m) | "
                + $"grupo: {result.Members} músico(s), banda x{result.BandMultiplier:0.00}");
        }

        private static GroupResult Add(
            BardBonus bonus, long casterId, string instrumentId, int level, float strength, int skill)
        {
            string key = bonus.Effect.Key;
            float now = Time.time;
            float window = InstrumentConfig.BardGroupWindowSeconds.Value;

            if (!_recent.TryGetValue(key, out List<Contribution> list))
            {
                list = new List<Contribution>();
                _recent[key] = list;
            }

            list.RemoveAll(c => now - c.Time > window || c.CasterId == casterId);

            list.Add(new Contribution
            {
                CasterId = casterId,
                Instrument = instrumentId,
                Level = level,
                Strength = strength,
                Skill = skill,
                Time = now
            });

            // A habilidade de cada músico aumenta o valor e a duração; no grupo vale a maior duração
            var members = new List<GroupMember>(list.Count);
            foreach (Contribution c in list)
            {
                members.Add(new GroupMember
                {
                    Instrument = c.Instrument,
                    Level = c.Level,
                    Strength = c.Strength * BardSkill.ValueMultiplier(c.Skill),
                    DurationBonus = BardSkill.DurationBonusSeconds(c.Skill)
                });
            }

            return GroupMath.Combine(
                members,
                InstrumentConfig.BardGroupExtraDifferent.Value,
                InstrumentConfig.BardGroupExtraSame.Value,
                InstrumentConfig.BardGroupMaxBonus.Value);
        }

        private static void ApplyToLocal(Player local, BardBonus bonus, GroupResult result, string casterName)
        {
            local.GetSEMan().AddStatusEffect(
                bonus.BuffHash,
                resetTime: true,
                itemLevel: BardBalance.EncodeItemLevel(result.Level, Mathf.RoundToInt(result.DurationBonus)),
                skillLevel: result.Strength);

            string what = bonus.Effect.Describe(result.Level, result.Strength);
            string time = BardBalance.FormatTime(bonus.Effect.Duration(result.Level) + result.DurationBonus);
            string band = result.BandMultiplier > 1.001f
                ? $" | banda +{Mathf.RoundToInt((result.BandMultiplier - 1f) * 100f)}%"
                : "";

            if (casterName == null)
            {
                local.Message(MessageHud.MessageType.Center, $"Conjurado!\n{bonus.Label}: {what} ({time}){band}");
                return;
            }

            CastEffects.SpawnEffects(
                InstrumentConfig.BardCastEffects.Value,
                local,
                Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01(result.Strength)));

            local.Message(
                MessageHud.MessageType.Center,
                $"{casterName} conjurou {bonus.Label}: {what} ({time}){band}");
        }
    }
}
