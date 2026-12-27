using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using Game.NPC;
using _Game.ScriptableObjects.Entities;

namespace Game.AI
{
    /// <summary>How an NPC stands towards the player (spec-player-relationship-tiers).</summary>
    public enum RelationshipTier { Hostile, Neutral, Friendly }

    /// <summary>
    /// The single readable source of an NPC's relationship tier with the player, and of faction hostility wherever one
    /// side can be the player (spec-faction-2-relationship-tiers-from-standing). For a faction in the
    /// <see cref="FactionCatalogSO"/>, the player's effective standing is the only source: Hostile → Hostile; Shunned,
    /// Neutral, Former member → Neutral; Friendly, Member → Friendly (every list entry between it and the player's faction
    /// is ignored). Other factions keep the combat lists. Then an active <see cref="NPCEntity"/> override (Neutral /
    /// Friendly, gated by facts) beats a Neutral or Friendly tier, never Hostile. Read live — never cache it.
    /// </summary>
    public static class PlayerRelationship
    {
        /// <summary>Tier of <paramref name="npc"/> towards the registered player. No player / faction → Neutral.</summary>
        public static RelationshipTier Of(FactionMember npc)
        {
            FactionMember player = TargetRegistry.Player;
            if (npc == null || player == null || npc == player || npc.Faction == null || player.Faction == null)
                return RelationshipTier.Neutral;

            PlayerRelationshipOverride ov = PlayerRelationshipOverride.Faction;
            bool conditionMet = false;
            if (npc.Entity is NPCEntity entity)
            {
                ov = entity.PlayerRelationship;
                if (ov != PlayerRelationshipOverride.Faction) conditionMet = AnyFactTrue(entity.RelationshipConditions);
            }
            return TierFor(npc.Faction, player.Faction, CurrentState, ov, conditionMet);
        }

        /// <summary>
        /// True when <paramref name="npc"/> is Friendly to the player through its own active <see cref="NPCEntity"/>
        /// override (Fabien once fed), not through the player's standing with its faction
        /// (spec-faction-7-join-the-company): personal leniency, such as letting a caught pickpocket go, reads this.
        /// </summary>
        public static bool IsFriendlyByOverride(FactionMember npc)
        {
            FactionMember player = TargetRegistry.Player;
            if (npc == null || player == null || npc == player || npc.Faction == null || player.Faction == null)
                return false;
            if (!(npc.Entity is NPCEntity entity) || entity.PlayerRelationship != PlayerRelationshipOverride.Friendly)
                return false;
            bool hostile = AreHostile(npc.Faction, player.Faction, player.Faction, CurrentState);
            return IsFriendlyByOverride(hostile, entity.PlayerRelationship, AnyFactTrue(entity.RelationshipConditions));
        }

        /// <summary>Pure rule (PlayerRelationshipTests): an active Friendly override on a non-hostile NPC.</summary>
        public static bool IsFriendlyByOverride(bool hostile, PlayerRelationshipOverride ov, bool conditionMet) =>
            !hostile && conditionMet && ov == PlayerRelationshipOverride.Friendly;

        /// <summary>
        /// Directional hostility (replaces <c>self.IsHostileTo(other)</c> wherever <paramref name="other"/> or
        /// <paramref name="self"/> can be the player's faction). Reads the registered player and the live faction state.
        /// </summary>
        public static bool IsHostileTo(FactionSO self, FactionSO other) =>
            IsHostileTo(self, other, PlayerFaction, CurrentState);

        /// <summary>Hostility in either direction (replaces <c>FactionSO.AreHostile</c> where the player can be a side).</summary>
        public static bool AreHostile(FactionSO a, FactionSO b) => AreHostile(a, b, PlayerFaction, CurrentState);

        /// <summary>The registered player's faction, or null.</summary>
        public static FactionSO PlayerFaction
        {
            get
            {
                FactionMember player = TargetRegistry.Player;
                return player != null ? player.Faction : null;
            }
        }

        /// <summary>The player's faction state (<c>WorldStateManager.Factions</c>), or null without a WorldStateManager.</summary>
        public static PlayerFactionState CurrentState
        {
            get
            {
                WorldStateManager wsm = WorldStateManager.Instance;
                return wsm != null ? wsm.Factions : null;
            }
        }

        // ── Pure rules (PlayerRelationshipTests) ───────────────────────────────

        /// <summary>The tier a standing gives: Hostile → Hostile; Friendly, Member → Friendly; the rest → Neutral.</summary>
        public static RelationshipTier TierOf(FactionStanding standing) => standing switch
        {
            FactionStanding.Hostile => RelationshipTier.Hostile,
            FactionStanding.Friendly or FactionStanding.Member => RelationshipTier.Friendly,
            _ => RelationshipTier.Neutral
        };

        /// <summary>
        /// Directional hostility: when exactly one side is <paramref name="playerFaction"/> and the other is in
        /// <paramref name="state"/>'s catalog, the other's effective standing is Hostile; otherwise the combat list.
        /// </summary>
        public static bool IsHostileTo(FactionSO self, FactionSO other, FactionSO playerFaction, PlayerFactionState state)
        {
            if (self == null || other == null) return false;
            if (TryGetStandingSide(self, other, playerFaction, state, out FactionSO npcSide))
                return state.GetEffective(npcSide) == FactionStanding.Hostile;
            return self.IsHostileTo(other);
        }

        /// <summary>Hostility in either direction, standing-aware like <see cref="IsHostileTo(FactionSO,FactionSO,FactionSO,PlayerFactionState)"/>.</summary>
        public static bool AreHostile(FactionSO a, FactionSO b, FactionSO playerFaction, PlayerFactionState state)
        {
            if (a == null || b == null) return false;
            // The standing is the same both ways: resolve it once.
            if (TryGetStandingSide(a, b, playerFaction, state, out FactionSO npcSide))
                return state.GetEffective(npcSide) == FactionStanding.Hostile;
            return a.IsHostileTo(b) || b.IsHostileTo(a);
        }

        /// <summary>Tier of an NPC of <paramref name="npcFaction"/> towards the player, override applied.</summary>
        public static RelationshipTier TierFor(FactionSO npcFaction, FactionSO playerFaction, PlayerFactionState state,
            PlayerRelationshipOverride ov, bool conditionMet)
        {
            if (npcFaction == null || playerFaction == null) return RelationshipTier.Neutral;
            bool hostile = AreHostile(npcFaction, playerFaction, playerFaction, state);
            bool allied = TryGetStandingSide(npcFaction, playerFaction, playerFaction, state, out FactionSO npcSide)
                ? TierOf(state.GetEffective(npcSide)) == RelationshipTier.Friendly
                : npcFaction.IsAlliedWith(playerFaction) || playerFaction.IsAlliedWith(npcFaction);
            return Resolve(hostile, allied, ov, conditionMet);
        }

        /// <summary>Pure tier rule (tested by PlayerRelationshipTests).</summary>
        public static RelationshipTier Resolve(bool hostile, bool allied, PlayerRelationshipOverride ov, bool conditionMet)
        {
            if (hostile) return RelationshipTier.Hostile;
            if (conditionMet && ov == PlayerRelationshipOverride.Friendly) return RelationshipTier.Friendly;
            if (conditionMet && ov == PlayerRelationshipOverride.Neutral) return RelationshipTier.Neutral;
            return allied ? RelationshipTier.Friendly : RelationshipTier.Neutral;
        }

        // The non-player side, when exactly one of a / b is the player's faction and the other holds a standing.
        private static bool TryGetStandingSide(FactionSO a, FactionSO b, FactionSO playerFaction, PlayerFactionState state,
            out FactionSO npcSide)
        {
            npcSide = null;
            if (playerFaction == null || state == null || a == b) return false;
            if (a == playerFaction) npcSide = b;
            else if (b == playerFaction) npcSide = a;
            else return false;
            return state.IsListed(npcSide);
        }

        // Empty list = always; no WorldStateManager = no condition can be read → false.
        private static bool AnyFactTrue(IReadOnlyList<Fact> conditions)
        {
            if (conditions == null || conditions.Count == 0) return true;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return false;
            for (int i = 0; i < conditions.Count; i++)
                if (conditions[i] != null && wsm.GetFact(conditions[i])) return true;
            return false;
        }
    }
}
