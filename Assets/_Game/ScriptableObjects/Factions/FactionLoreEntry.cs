using System;
using Game.Core;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>One lore entry of a faction, unlocked by a fact (none = unlocked with the faction's discovery).</summary>
    [Serializable]
    public class FactionLoreEntry
    {
        public string title;
        [TextArea(2, 8)] public string text;
        [Tooltip("Unlocks the entry while true. Empty = unlocked as soon as the faction is discovered.")]
        public Fact unlockFact;
    }
}
