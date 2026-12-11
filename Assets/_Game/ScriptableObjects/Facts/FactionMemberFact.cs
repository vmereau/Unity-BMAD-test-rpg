using Game.Factions;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Computed fact: the player is a member of <see cref="FactionFact.Faction"/> now, at any rank.</summary>
    [CreateAssetMenu(menuName = "Game/Facts/Faction Member Fact", fileName = "FactionMemberFact_")]
    public class FactionMemberFact : FactionFact
    {
        /// <summary>Runtime/test initialiser.</summary>
        public FactionMemberFact Init(FactionSO faction)
        {
            _faction = faction;
            return this;
        }

        public override bool Evaluate(PlayerFactionState state) => state != null && _faction != null && state.IsMember(_faction);

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() => $"{FactionKey}.Member";
    }
}
