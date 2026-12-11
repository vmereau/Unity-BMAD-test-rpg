using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>
    /// The factions the player can stand with (saved by <see cref="FactionSO.FactionId"/>) and the relations between
    /// pairs of them. Every relation switch is read live through a fact reader, so story facts change it at runtime.
    /// One asset: <c>Data/Factions/FactionCatalog</c>, wired on Core's <c>WorldStateManager</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Faction Catalog", fileName = "FactionCatalog")]
    public class FactionCatalogSO : ScriptableObject
    {
        private const string TAG = "[Faction]";

        [Tooltip("Factions the player can hold a standing with, in display order.")]
        [SerializeField] private List<FactionSO> _factions = new();
        [Tooltip("Pair relations. A pair not listed has every switch off.")]
        [SerializeField] private List<FactionPairRelation> _relations = new();

        public IReadOnlyList<FactionSO> Factions => _factions;
        public IReadOnlyList<FactionPairRelation> Relations => _relations;

        /// <summary>The listed faction with <paramref name="factionId"/>, or null.</summary>
        public FactionSO FindById(string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return null;
            foreach (var faction in _factions)
                if (faction != null && faction.FactionId == factionId) return faction;
            return null;
        }

        public FactionPairRelation FindRelation(FactionSO a, FactionSO b)
        {
            foreach (var relation in _relations)
                if (relation != null && relation.Involves(a, b)) return relation;
            return null;
        }

        /// <summary>True when membership of <paramref name="a"/> and <paramref name="b"/> is exclusive now.</summary>
        public bool IsExclusive(FactionSO a, FactionSO b, Func<Fact, bool> readFact)
        {
            if (a == null || b == null || a == b) return false;
            var relation = FindRelation(a, b);
            return relation != null && relation.exclusive.Evaluate(readFact);
        }

        /// <summary>True when <paramref name="shunner"/> shuns members of <paramref name="memberOf"/> now.</summary>
        public bool Shuns(FactionSO shunner, FactionSO memberOf, Func<Fact, bool> readFact)
        {
            if (shunner == null || memberOf == null || shunner == memberOf) return false;
            var relation = FindRelation(shunner, memberOf);
            if (relation == null) return false;
            var direction = relation.factionA == shunner ? relation.aShunsBMembers : relation.bShunsAMembers;
            return direction.Evaluate(readFact);
        }

        /// <summary>Fact-driven faction-vs-faction hostility now. Data only: no NPC combat reads it yet.</summary>
        public bool AreHostile(FactionSO a, FactionSO b, Func<Fact, bool> readFact)
        {
            if (a == null || b == null || a == b) return false;
            var relation = FindRelation(a, b);
            return relation != null && relation.hostile.Evaluate(readFact);
        }

        /// <summary>Test / tooling setup.</summary>
        public FactionCatalogSO Init(List<FactionSO> factions, List<FactionPairRelation> relations = null)
        {
            _factions = factions ?? new List<FactionSO>();
            _relations = relations ?? new List<FactionPairRelation>();
            return this;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var ids = new HashSet<string>();
            foreach (var faction in _factions)
            {
                if (faction == null) { GameLog.Warn(TAG, $"'{name}': a listed faction is missing."); continue; }
                if (string.IsNullOrEmpty(faction.FactionId)) GameLog.Warn(TAG, $"'{name}': '{faction.name}' has no factionId — it can't be saved.");
                else if (!ids.Add(faction.FactionId)) GameLog.Warn(TAG, $"'{name}': duplicate factionId '{faction.FactionId}'.");
                if (faction.ParentFaction != null && !_factions.Contains(faction.ParentFaction))
                    GameLog.Warn(TAG, $"'{name}': '{faction.name}' is listed but its parent '{faction.ParentFaction.name}' isn't — the sub-faction can never be joined.");
            }
            for (int i = 0; i < _relations.Count; i++)
            {
                var relation = _relations[i];
                if (relation == null) continue;
                if (relation.factionA == null || relation.factionB == null || relation.factionA == relation.factionB)
                {
                    GameLog.Warn(TAG, $"'{name}': relation {i} needs two different factions.");
                    continue;
                }
                WarnNoEffect(relation.exclusive, i, "exclusive");
                WarnNoEffect(relation.aShunsBMembers, i, "aShunsBMembers");
                WarnNoEffect(relation.bShunsAMembers, i, "bShunsAMembers");
                WarnNoEffect(relation.hostile, i, "hostile");
                for (int j = 0; j < i; j++)
                    if (_relations[j] != null && _relations[j].Involves(relation.factionA, relation.factionB))
                        GameLog.Warn(TAG, $"'{name}': relation {i} duplicates relation {j} ({relation.factionA.name} / {relation.factionB.name}) — only the first is read.");
            }
        }

        private void WarnNoEffect(FactSwitch factSwitch, int index, string label)
        {
            if (factSwitch != null && factSwitch.FactHasNoEffect)
                GameLog.Warn(TAG, $"'{name}': relation {index} '{label}' has a fact that can't change it (same value as the base) — tick or untick 'Fact Turns Off'.");
            // A faction fact reads the standing, which reads these switches: a standing fact here recurses without end.
            if (factSwitch != null && factSwitch.Fact is FactionFact)
                GameLog.Warn(TAG, $"'{name}': relation {index} '{label}' is driven by faction fact '{factSwitch.Fact.name}' — " +
                                  "relation switches must use story facts (World / Dialogue / Quest); a faction fact can loop forever.");
        }
#endif
    }
}
