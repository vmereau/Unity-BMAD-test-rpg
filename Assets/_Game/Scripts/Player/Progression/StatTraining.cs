using UnityEngine;

namespace Game.Progression
{
    /// <summary>
    /// What a teach choice gives and costs right now. The same quote feeds the row label, the affordability check and the
    /// payment, so the price shown is the price paid.
    /// </summary>
    public readonly struct TeachQuote
    {
        /// <summary>False = can't be priced (missing curve): the choice must not be sold.</summary>
        public readonly bool IsValid;
        /// <summary>The stat is at the trainer's cap: nothing to sell, nothing to pay.</summary>
        public readonly bool IsAtCap;
        /// <summary>Stat points sold. 0 for a skill.</summary>
        public readonly int Points;
        /// <summary>The cap leaves fewer points than the choice offers.</summary>
        public readonly bool IsReduced;
        public readonly int Lp;
        public readonly int Gold;

        private TeachQuote(bool isValid, bool isAtCap, int points, bool isReduced, int lp, int gold)
        {
            IsValid = isValid;
            IsAtCap = isAtCap;
            Points = points;
            IsReduced = isReduced;
            Lp = lp;
            Gold = gold;
        }

        public static readonly TeachQuote Invalid = default;
        public static readonly TeachQuote AtCap = new(true, true, 0, false, 0, 0);

        public static TeachQuote Skill(int lp, int gold) => new(true, false, 0, false, lp, gold);

        public static TeachQuote Stat(int points, bool isReduced, int lp, int gold) =>
            new(true, false, points, isReduced, lp, gold);
    }

    /// <summary>Pure pricing of base stat training (spec-tiered-stat-training-costs). EditMode-tested.</summary>
    public static class StatTraining
    {
        /// <summary>
        /// Prices <paramref name="points"/> points from <paramref name="baseStat"/>, each in its own band, so +5 costs the
        /// same as five +1. Only the points left under <paramref name="limitStat"/> (0 = no cap) are sold.
        /// </summary>
        public static TeachQuote Quote(StatTrainingCurveSO curve, int baseStat, int points, int limitStat)
        {
            int offered = Mathf.Max(1, points);
            int sold = limitStat > 0 ? Mathf.Min(offered, limitStat - baseStat) : offered;
            if (sold <= 0) return TeachQuote.AtCap;
            if (curve == null || !curve.HasBands) return TeachQuote.Invalid;

            int lp = 0;
            int gold = 0;
            for (int i = 0; i < sold; i++)
            {
                StatTrainingBand band = curve.BandFor(baseStat + i);
                lp += Mathf.Max(1, band.lpPerPoint);
                gold += Mathf.Max(0, band.goldPerPoint);
            }
            return TeachQuote.Stat(sold, sold < offered, lp, gold);
        }
    }
}
