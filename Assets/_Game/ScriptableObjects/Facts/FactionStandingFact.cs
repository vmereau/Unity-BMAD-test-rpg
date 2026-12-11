using System.Collections.Generic;
using System.Linq;
using Game.Factions;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact: the player's <b>effective</b> standing with <see cref="FactionFact.Faction"/> (the worse of earned
    /// and derived shunning, <see cref="PlayerFactionState.GetEffective"/>) is one of <see cref="Standings"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Faction Standing Fact", fileName = "FactionStandingFact_")]
    public class FactionStandingFact : FactionFact
    {
        [Tooltip("True while the effective standing is any of these (e.g. Shunned, or Friendly + Member).")]
        [SerializeField] private List<FactionStanding> _standings = new();

        public IReadOnlyList<FactionStanding> Standings => _standings;

        /// <summary>Runtime/test initialiser.</summary>
        public FactionStandingFact Init(FactionSO faction, params FactionStanding[] standings)
        {
            _faction = faction;
            _standings = new List<FactionStanding>(standings ?? System.Array.Empty<FactionStanding>());
            return this;
        }

        public override bool Evaluate(PlayerFactionState state) =>
            state != null && _faction != null && _standings != null && _standings.Contains(state.GetEffective(_faction));

        public override string Problem()
        {
            string problem = base.Problem();
            if (problem != null) return problem;
            if (_standings == null || _standings.Count == 0) return "lists no standing — always false";
            return null;
        }

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() =>
            $"{FactionKey}.Standing.{string.Join("|", (_standings ?? new List<FactionStanding>()).Distinct())}";
    }
}
