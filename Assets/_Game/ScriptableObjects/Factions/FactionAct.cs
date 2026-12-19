using System;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>What a <see cref="FactionAct"/> does to the player's faction state.</summary>
    public enum FactionActKind
    {
        Join,
        Leave,
        SetRank,
        SetStanding,
        /// <summary>Clears the cast-out flag and takes the faction off its fine records (spec-faction-5, spec-fine-records:
        /// the other owners still ask theirs). In a dialogue choice the faction's fine is added to the choice's gold cost;
        /// in a reward it is a pardon (no gold).</summary>
        PayFine
    }

    /// <summary>
    /// Standing a SetStanding act can set. Neutral first, so an act added in the Inspector (zero-filled) is never
    /// silently Hostile.
    /// </summary>
    public enum FactionActStanding
    {
        Neutral,
        Friendly,
        Hostile
    }

    /// <summary>
    /// One authored change of the player's faction state (spec-faction-3-authoring-surface), carried by a dialogue choice
    /// (<c>ChoiceOption.factionActs</c>) or a reward (<c>PlayerRewardSO</c>). A list of acts applies in order, all or
    /// nothing (<see cref="PlayerFactionState.TryApply"/>).
    /// </summary>
    [Serializable]
    public class FactionAct
    {
        [Tooltip("Join (optional rank), Leave (→ Former member, with its sub-factions), SetRank (a member only), " +
                 "SetStanding (Hostile / Neutral / Friendly, not while a member), PayFine (clears an earned Shunned; " +
                 "a choice charges the faction's fine, a reward pardons for free).")]
        public FactionActKind kind;
        [Tooltip("Faction of the faction catalog the act changes.")]
        public FactionSO faction;
        [Tooltip("Join: the rank to join at (empty = the faction's first rank). SetRank: the rank granted.")]
        public string rankId;
        [Tooltip("SetStanding only: Neutral, Friendly or Hostile.")]
        public FactionActStanding standing;

        /// <summary>The <see cref="FactionStanding"/> a SetStanding act sets.</summary>
        public FactionStanding Standing => standing switch
        {
            FactionActStanding.Friendly => FactionStanding.Friendly,
            FactionActStanding.Hostile => FactionStanding.Hostile,
            _ => FactionStanding.Neutral
        };

        public FactionAct() { }

        public FactionAct(FactionActKind kind, FactionSO faction, string rankId = null,
            FactionActStanding standing = FactionActStanding.Neutral)
        {
            this.kind = kind;
            this.faction = faction;
            this.rankId = rankId;
            this.standing = standing;
        }

        /// <summary>
        /// Why <paramref name="act"/> can never apply, from its data alone, or null when it is fine (shared with Quest
        /// Explorer V28). <paramref name="catalog"/> null = the catalog check is skipped.
        /// </summary>
        public static string Problem(FactionAct act, FactionCatalogSO catalog)
        {
            if (act == null) return "is empty";
            if (act.faction == null) return "names no faction";
            if (string.IsNullOrEmpty(act.faction.FactionId)) return $"faction '{act.faction.name}' has no factionId";
            if (catalog != null && catalog.FindById(act.faction.FactionId) != act.faction)
                return $"faction '{act.faction.name}' is not in the faction catalog";
            switch (act.kind)
            {
                case FactionActKind.Join:
                    if (!string.IsNullOrEmpty(act.rankId) && act.faction.RankTier(act.rankId) == 0)
                        return $"joins '{act.faction.name}' at unknown rank '{act.rankId}'";
                    if (string.IsNullOrEmpty(act.rankId) && act.faction.FirstRootRank == null)
                        return $"joins '{act.faction.name}', which has no first rank";
                    break;
                case FactionActKind.SetRank:
                    if (act.faction.RankTier(act.rankId) == 0)
                        return $"grants unknown rank '{act.rankId}' of '{act.faction.name}'";
                    break;
                case FactionActKind.SetStanding:
                    if (!System.Enum.IsDefined(typeof(FactionActStanding), act.standing))
                        return $"sets an unknown standing ({(int)act.standing})";
                    break;
            }
            return null;
        }

        public override string ToString()
        {
            string target = faction != null ? faction.name : "null";
            return kind switch
            {
                FactionActKind.Join => string.IsNullOrEmpty(rankId) ? $"Join {target}" : $"Join {target} at {rankId}",
                FactionActKind.SetRank => $"Rank {rankId} in {target}",
                FactionActKind.SetStanding => $"Standing {Standing} with {target}",
                FactionActKind.PayFine => $"Pay fine to {target}",
                _ => $"Leave {target}"
            };
        }
    }
}
