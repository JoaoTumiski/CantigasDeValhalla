using System;
using System.Collections.Generic;
using System.Linq;

namespace CantigasDeValhalla.Bard
{
    public struct GroupMember
    {
        public string Instrument;
        public int Level;

        public float Strength;

        public float DurationBonus;
    }

    public struct GroupResult
    {
        public int Level;

        /// <summary>Média das forças vezes o bônus de banda (pode passar de 1, até 1 + teto)</summary>
        public float Strength;

        /// <summary>Quanto a banda aumentou o bônus: 1 = ninguém ajudou, 1,4 = teto</summary>
        public float BandMultiplier;

        public float DurationBonus;

        public int Members;
    }

    /// <summary>
    /// Força média dos músicos e nível do melhor deles, somado a uma fração dos outros (maior para instrumentos
    /// diferentes), com teto. Não depende do Unity.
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
                // Pula uma vez o próprio melhor músico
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
