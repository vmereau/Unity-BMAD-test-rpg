using System;
using System.Collections.Generic;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Quest;

namespace Game.Factions
{
    /// <summary>
    /// What a faction that shuns the player refuses (spec-faction-4-shunned-behavior, faction-rules.md → Shunned).
    /// Pure reads of the live <see cref="PlayerFactionState"/>: nothing is cached, so a join, leave, load or fact flip
    /// shows on the next call. A null state (no <c>WorldStateManager</c>) = nobody shuns the player.
    /// </summary>
    public static class ShunnedRules
    {
        private const string TAG = "[Factions]";

        /// <summary>Said when neither the NPC nor the shunning faction has brush-off barks (warned once per NPC).</summary>
        public const string FALLBACK_BRUSH_OFF = "I've nothing to say to you.";

        private static readonly HashSet<NPCEntity> s_noBarksWarned = new();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => s_noBarksWarned.Clear();

        /// <summary>True when <paramref name="faction"/> is in the catalog and the player's effective standing with it is Shunned.</summary>
        public static bool Shuns(FactionSO faction, PlayerFactionState state) =>
            faction != null && state != null && state.IsListed(faction) &&
            state.GetEffective(faction) == FactionStanding.Shunned;

        /// <summary>True when any of <paramref name="factions"/> shuns the player.</summary>
        public static bool AnyShuns(IReadOnlyList<FactionSO> factions, PlayerFactionState state)
        {
            if (factions == null || state == null) return false;
            for (int i = 0; i < factions.Count; i++)
                if (Shuns(factions[i], state)) return true;
            return false;
        }

        /// <summary>
        /// The NPC's faction that shuns the player: its service faction first, then its combat faction. Null when none does.
        /// </summary>
        public static FactionSO ShunningFaction(NPCEntity npc, PlayerFactionState state)
        {
            if (npc == null || state == null) return null;
            if (Shuns(npc.ServiceFaction, state)) return npc.ServiceFaction;
            if (Shuns(npc.Faction, state)) return npc.Faction;
            return null;
        }

        /// <summary>True when <paramref name="faction"/> is the NPC's combat or service faction.</summary>
        public static bool IsNpcFaction(NPCEntity npc, FactionSO faction) =>
            npc != null && faction != null && (npc.Faction == faction || npc.ServiceFaction == faction);

        /// <summary>Adds the NPC's combat and service factions (non-null, distinct) to <paramref name="into"/>.</summary>
        public static void AddNpcFactions(NPCEntity npc, List<FactionSO> into)
        {
            if (npc == null || into == null) return;
            if (npc.Faction != null && !into.Contains(npc.Faction)) into.Add(npc.Faction);
            if (npc.ServiceFaction != null && !into.Contains(npc.ServiceFaction)) into.Add(npc.ServiceFaction);
        }

        /// <summary>Started, not completed and not failed (live <see cref="QuestSO"/> reads).</summary>
        public static bool IsInProgress(QuestSO quest) =>
            quest != null && quest.IsStarted && !quest.IsCompleted && !quest.IsFailed;

        /// <summary>Whether <paramref name="node"/> stays shown while this NPC shuns the player.</summary>
        public static bool KeepsTopic(StartDialogueNode node, NPCEntity npc, PlayerFactionState state) =>
            KeepsTopic(node, npc, state, IsInProgress);

        /// <summary>
        /// <see cref="KeepsTopic(StartDialogueNode, NPCEntity, PlayerFactionState)"/> with the quest progress read through
        /// <paramref name="inProgress"/> (tests).
        /// </summary>
        public static bool KeepsTopic(StartDialogueNode node, NPCEntity npc, PlayerFactionState state,
            Func<QuestSO, bool> inProgress)
        {
            if (node == null) return false;
            switch (node.shunnedAccess)
            {
                case ShunnedAccess.StoryCritical:
                    return true;
                case ShunnedAccess.QuestInProgress:
                    QuestSO quest = node.shunnedQuest;
                    if (quest == null || inProgress == null || !inProgress(quest)) return false;
                    // A rival's join chain: tagged with a faction that isn't this NPC's.
                    return quest.joinChainOf == null || IsNpcFaction(npc, quest.joinChainOf);
                case ShunnedAccess.FineTopic:
                    return OwesFineTo(npc, state);
                default:
                    return false;
            }
        }

        /// <summary>
        /// True when the NPC is the authority NPC of a catalog faction that earned-shuns the player: there is a fine to pay
        /// it (spec-faction-5-witnessed-murder-and-fine). A derived shunning has no fine. <c>FineTopic</c> topics show only
        /// then, whether or not the NPC shuns the player.
        /// </summary>
        public static bool OwesFineTo(NPCEntity npc, PlayerFactionState state)
        {
            if (npc == null || state == null || state.Catalog == null) return false;
            IReadOnlyList<FactionSO> factions = state.Catalog.Factions;
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null && factions[i].AuthorityNpc == npc && state.IsListed(factions[i]) &&
                    state.IsEarnedShunned(factions[i]))
                    return true;
            return false;
        }

        /// <summary>
        /// Whether <paramref name="node"/> shows in the topic list when the NPC doesn't shun the player: every topic except
        /// a <c>FineTopic</c> with no fine owed to this NPC.
        /// </summary>
        public static bool ShowsWhenNotShunned(StartDialogueNode node, NPCEntity npc, PlayerFactionState state) =>
            node != null && (node.shunnedAccess != ShunnedAccess.FineTopic || OwesFineTo(npc, state));

        /// <summary>
        /// <paramref name="topics"/> without the fine topics that owe nothing (<see cref="ShowsWhenNotShunned"/>), order
        /// kept. Returns the same array when nothing is removed.
        /// </summary>
        public static StartDialogueNode[] TopicsWhenNotShunned(StartDialogueNode[] topics, NPCEntity npc,
            PlayerFactionState state)
        {
            if (topics == null || topics.Length == 0) return topics ?? Array.Empty<StartDialogueNode>();
            bool all = true;
            for (int i = 0; i < topics.Length && all; i++) all = ShowsWhenNotShunned(topics[i], npc, state);
            if (all) return topics;
            var shown = new List<StartDialogueNode>(topics.Length);
            for (int i = 0; i < topics.Length; i++)
                if (ShowsWhenNotShunned(topics[i], npc, state)) shown.Add(topics[i]);
            return shown.ToArray();
        }

        /// <summary>The topics of <paramref name="topics"/> this NPC keeps while it shuns the player (order kept).</summary>
        public static StartDialogueNode[] KeptTopics(IReadOnlyList<StartDialogueNode> topics, NPCEntity npc,
            PlayerFactionState state)
        {
            if (topics == null || topics.Count == 0) return Array.Empty<StartDialogueNode>();
            var kept = new List<StartDialogueNode>(topics.Count);
            for (int i = 0; i < topics.Count; i++)
                if (KeepsTopic(topics[i], npc, state)) kept.Add(topics[i]);
            return kept.ToArray();
        }

        /// <summary>
        /// The bark set the NPC brushes the player off with: its own, else <paramref name="shunningFaction"/>'s. Null when
        /// neither holds a line.
        /// </summary>
        public static BarkSetSO BrushOffBarks(NPCEntity npc, FactionSO shunningFaction)
        {
            if (npc != null && npc.BrushOffBarks != null && npc.BrushOffBarks.Count > 0) return npc.BrushOffBarks;
            if (shunningFaction != null && shunningFaction.BrushOffBarks != null && shunningFaction.BrushOffBarks.Count > 0)
                return shunningFaction.BrushOffBarks;
            return null;
        }

        /// <summary>A brush-off line (never the same twice in a row through <paramref name="lastIndex"/>); the fallback
        /// line, warned once, when no bark set holds one.</summary>
        public static SpokenLine BrushOffLine(NPCEntity npc, FactionSO shunningFaction, ref int lastIndex)
        {
            BarkSetSO barks = BrushOffBarks(npc, shunningFaction);
            SpokenLine line = barks != null ? barks.GetRandomLine(ref lastIndex) : default;
            if (line.HasText) return line;
            if (npc == null || s_noBarksWarned.Add(npc))
            {
                GameLog.Warn(TAG, $"No brush-off barks on {(npc != null ? npc.name : "the NPC")} or " +
                                  $"{(shunningFaction != null ? shunningFaction.name : "its faction")} — using the fallback line");
            }
            return SpokenLine.Unvoiced(FALLBACK_BRUSH_OFF);
        }
    }
}
