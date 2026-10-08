using System;
using System.Collections.Generic;
using System.Linq;

namespace CantigasDeValhalla.Bard
{
    /// <summary>Uma conjuração de um músico do grupo</summary>
    public struct GroupMember
    {
        public string Instrument;
        public int Level;

        /// <summary>Força do bônus dele, de 0 a 1 (pela porcentagem de acertos)</summary>
        public float Strength;

        /// <summary>Segundos a mais de duração que a habilidade Bardo dele dá</summary>
        public float DurationBonus;
    }

    /// <summary>Resultado do grupo: o nível e a força com que o bônus é aplicado</summary>
    public struct GroupResult
    {
        /// <summary>Nível do melhor músico (define duração e valores base)</summary>
        public int Level;

        /// <summary>Média das forças vezes o bônus de banda (pode passar de 1, até 1 + teto)</summary>
        public float Strength;

        /// <summary>Quanto a banda aumentou o bônus: 1 = ninguém ajudou, 1,4 = teto</summary>
        public float BandMultiplier;

        /// <summary>Segundos a mais de duração (o maior entre os músicos)</summary>
        public float DurationBonus;

        public int Members;
    }

    /// <summary>
    /// Conta do bônus de grupo. Sem dependência do Unity, para poder ser testada fora do jogo.
    ///
    /// - A força é a MÉDIA das forças dos músicos.
    /// - O nível do grupo é o do melhor músico, mais uma fração do nível de cada outro:
    ///   a de quem toca um instrumento DIFERENTE (padrão 25%) ou REPETIDO (padrão 10%).
    /// - O ganho da banda tem teto (padrão +40%) sobre o bônus de um músico só.
    /// </summary>
    public static class GroupMath
    {
        public static GroupResult Combine(
            IReadOnlyList<GroupMember> members,
            float extraDifferentInstrument,
            float extraSameInstrument,
            float maxBandBonus)
        {
            if (members == null || members.Count == 0)
                return new GroupResult { Level = 1, Strength = 0f, BandMultiplier = 1f, Members = 0 };

            // O melhor músico (maior nível; no empate, o mais forte)
            GroupMember best = members
                .OrderByDescending(m => m.Level)
                .ThenByDescending(m => m.Strength)
                .First();

            int bestLevel = Math.Max(1, best.Level);
            float effectiveLevel = bestLevel;
            var seenInstruments = new HashSet<string> { best.Instrument };
            bool skippedBest = false;

            foreach (GroupMember member in members.OrderByDescending(m => m.Level))
            {
                // pula uma vez o melhor músico (é o primeiro com o mesmo nível e instrumento)
                if (!skippedBest && member.Level == best.Level && member.Instrument == best.Instrument
                    && Math.Abs(member.Strength - best.Strength) < 1e-6f)
                {
                    skippedBest = true;
                    continue;
                }

                bool isNewInstrument = seenInstruments.Add(member.Instrument);
                effectiveLevel += (isNewInstrument ? extraDifferentInstrument : extraSameInstrument) * member.Level;
            }

            float multiplier = Math.Min(1f + maxBandBonus, Math.Max(1f, effectiveLevel / bestLevel));
            float average = members.Average(m => m.Strength);

            return new GroupResult
            {
                Level = bestLevel,
                Strength = average * multiplier,
                BandMultiplier = multiplier,
                DurationBonus = members.Max(m => m.DurationBonus),
                Members = members.Count
            };
        }
    }
}
