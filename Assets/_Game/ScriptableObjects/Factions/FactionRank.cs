using System;
using System.Collections.Generic;
using Game.Inventory;
using Game.NPC;
using Game.Quest;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>
    /// One rank of a faction's ladder. Ranks chain through <see cref="previousRankId"/> (empty = a first rank), so a
    /// ladder can branch: two ranks naming the same previous rank are alternatives. Rank N = chain depth.
    /// The bundle lists are data only (faction-rules.md → Ranks); the stories that open them read them.
    /// </summary>
    [Serializable]
    public class FactionRank
    {
        [Tooltip("Stable id, saved with the player's membership. Never rename once shipped.")]
        public string rankId;
        [Tooltip("Rank title shown to the player while they hold it.")]
        public string title;
        [Tooltip("rankId of the rank this one follows. Empty = a first rank (tier 1).")]
        public string previousRankId;

        [Header("Bundle (data only)")]
        [Tooltip("Armor given on an authored occasion at this rank — never in normal shop stock.")]
        public List<ItemSO> armor = new();
        [Tooltip("Merchant stock this rank opens.")]
        public List<ItemSO> stock = new();
        [Tooltip("Quests this rank opens.")]
        public List<QuestSO> quests = new();
        [Tooltip("Trainers this rank opens.")]
        public List<NPCEntity> trainers = new();
        [Tooltip("Restricted-area ids this rank grants.")]
        public List<string> areaIds = new();

        public bool IsRoot => string.IsNullOrEmpty(previousRankId);
    }
}
