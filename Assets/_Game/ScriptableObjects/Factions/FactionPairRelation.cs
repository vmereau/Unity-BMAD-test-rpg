using System;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>
    /// How two factions relate (faction-rules.md → Faction-pair relations). Every switch is independent and can be
    /// changed at runtime by a story fact. A pair not listed in the catalog has every switch off.
    /// </summary>
    [Serializable]
    public class FactionPairRelation
    {
        public FactionSO factionA;
        public FactionSO factionB;

        [Tooltip("No dual membership: joining one is refused while a member of the other.")]
        public FactSwitch exclusive = new();
        [Tooltip("A shuns B's members: a member of B is derived-Shunned by A (computed, lifted on leaving B).")]
        public FactSwitch aShunsBMembers = new();
        [Tooltip("B shuns A's members: a member of A is derived-Shunned by B (computed, lifted on leaving A).")]
        public FactSwitch bShunsAMembers = new();
        [Tooltip("Faction-vs-faction hostility. Data only for now: no NPC combat reads it yet.")]
        public FactSwitch hostile = new();

        public bool Involves(FactionSO a, FactionSO b) =>
            a != null && b != null && ((factionA == a && factionB == b) || (factionA == b && factionB == a));
    }
}
