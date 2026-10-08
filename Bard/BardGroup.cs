using System.Collections.Generic;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Network;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Entrega o bônus a quem está por perto e soma as conjurações de vários músicos (bônus de grupo).
    ///
    /// Como funciona: quem conjura aplica o bônus em si e avisa os outros jogadores por um RPC.
    /// Cada computador que recebe o aviso confere se está perto do músico e, se estiver, guarda a conjuração,
    /// soma com as outras recentes da mesma música e aplica o resultado no próprio jogador.
    /// Assim todos chegam à mesma conta sem um servidor decidindo.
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

            /// <summary>Nível da habilidade Bardo de quem conjurou (0 a 100)</summary>
            public int Skill;

            public float Time;
        }

        /// <summary>Conjurações recentes por efeito (várias músicas podem dar o mesmo efeito)</summary>
        private static readonly Dictionary<string, List<Contribution>> _recent = new();

        /// <summary>Eu conjurei: aplica em mim e avisa os outros</summary>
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

        /// <summary>Outro jogador conjurou: se eu estou perto, entro no bônus</summary>
        public static void OnRemoteCast(
            Player caster, string songName, string instrumentId, float strength, int level, int skill)
        {
            Player local = Player.m_localPlayer;
            if (local == null || caster == null || caster == local)
                return;

            if (!BardBonuses.TryGet(songName, out BardBonus bonus))
                return;

            // Os dados vêm da rede: não confia em valores fora do esperado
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

            // O brilho no músico, para quem está por perto ver de onde veio
            CastEffects.SpawnEffects(
                InstrumentConfig.BardCastEffects.Value,
                caster,
                Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01(strength)));

            CantigasDeValhallaMod.Verbose(
                $"{caster.GetPlayerName()} conjurou {bonus.Label} perto de mim ({distance:0} m) | "
                + $"grupo: {result.Members} músico(s), banda x{result.BandMultiplier:0.00}");
        }

        /// <summary>Guarda a conjuração, descarta as antigas e calcula o resultado do grupo</summary>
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

            // fora da janela de tempo ou do mesmo músico (a conjuração nova substitui a antiga)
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

            // A habilidade Bardo de cada músico entra aqui: aumenta o valor (a força passa de 1 no topo)
            // e soma segundos à duração; no grupo vale a maior duração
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

        /// <summary>Aplica o resultado do grupo no jogador local e avisa (sem poluir: uma mensagem só)</summary>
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
                // O que o jogador vê ao conjurar: só isto, no meio da tela
                local.Message(MessageHud.MessageType.Center, $"Conjurado!\n{bonus.Label}: {what} ({time}){band}");
                return;
            }

            // Quem recebe vê o efeito de amuleto também (o acorde já chega pelas notas)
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
