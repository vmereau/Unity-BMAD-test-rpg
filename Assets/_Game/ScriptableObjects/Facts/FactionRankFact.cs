using Game.Factions;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact: the player holds rank N ≥ <see cref="MinRank"/> in <see cref="FactionFact.Faction"/> now (N = the
    /// rank's depth in the ladder, a first rank = 1; on a branched ladder every branch counts). False when not a member.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Faction Rank Fact", fileName = "FactionRankFact_")]
    public class FactionRankFact : FactionFact
    {
        [Tooltip("Minimum rank N (a first rank = 1).")]
        [SerializeField, Min(1)] private int _minRank = 1;

        public int MinRank => _minRank;

        /// <summary>Runtime/test initialiser.</summary>
        public FactionRankFact Init(FactionSO faction, int minRank)
        {
            _faction = faction;
            _minRank = minRank;
            return this;
        }

        public override bool Evaluate(PlayerFactionState state) =>
            state != null && _faction != null && _minRank >= 1 && state.GetRankTier(_faction) >= _minRank;

        public override string Problem()
        {
            string problem = base.Problem();
            if (problem != null) return problem;
            if (_minRank < 1) return $"has minimum rank {_minRank} — use 1 or more";
            int max = _faction.MaxRankTier;
            if (_minRank > max) return $"needs rank {_minRank}, but '{_faction.name}' ranks go to {max} — always false";
            return null;
        }

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() => $"{FactionKey}.Rank{_minRank}";
    }
}
