using Game.Core;
using Game.NPC;
using UnityEngine;

namespace Game.Dialogue
{
    [System.Serializable]
    public class ChoiceOption
    {
        [Tooltip("Text shown on the choice button (player's voice).")]
        public string text;
        [Tooltip("Memory that must be active for this choice to appear. Null = always shown.")]
        public NPCMemoryEntrySO requiredMemory;
        [Tooltip("Node to advance to when this choice is selected. Null = the topic ends: back to the topic list " +
                 "(or the dialogue closes when closesDialogue is on).")]
        public DialogueNode nextNode;
        [Tooltip("With no nextNode: the conversation closes once the choice is applied (facts, signal, topic played), " +
                 "instead of returning to the topic list (e.g. an arena fighter's \"Ready.\", the fight starts once the " +
                 "dialogue is closed). Ignored when nextNode is set, and on teaching choices.")]
        public bool closesDialogue;
        [Tooltip("Fact asset used to track and check played state in WorldStateManager. Null = not tracked.")]
        public DialogueFact dialogueFact;
        [Tooltip("More facts this answer establishes, recorded together with dialogueFact when the choice is picked " +
                 "(e.g. accepting Brann's run also means the player knows Ketch). Empty = none; an empty slot is skipped. " +
                 "Not applied on teaching choices.")]
        public DialogueFact[] extraFacts = System.Array.Empty<DialogueFact>();
        [Tooltip("Gold the player pays the NPC when picking this choice (coins go into the NPC's inventory). 0 = free. " +
                 "The button shows the cost and is disabled while the player can't afford it.")]
        [Min(0)] public int goldCost;
        [Tooltip("Item the player hands over when picking this choice (removed from the player's inventory). " +
                 "Null = none. The button names the item and is disabled while the player doesn't have it.")]
        public Game.Inventory.ItemSO requiredItem;
        [Tooltip("How many of the requiredItem he hands over at once (e.g. three hares). 0 or 1 = one. All or nothing. " +
                 "Several = from the bag only: a worn copy doesn't count.")]
        [Min(0)] public int requiredCount;
        [Tooltip("The requiredItem moves into the NPC's inventory (lootable back) instead of being consumed. Off for " +
                 "hand-ins that should vanish (e.g. the Warden's notices).")]
        public bool giveToNpc;
        [Tooltip("Kind of item the player hands over when picking this choice: opens the Give window, where the player " +
                 "picks one matching item (it moves to the NPC's inventory). Ignored when requiredItem is set. None = no give.")]
        public Game.Inventory.GiveItemCategory requiredCategory;
        [Tooltip("Hide this choice (instead of showing it disabled) while the player holds no requiredItem / no item of " +
                 "requiredCategory.")]
        public bool hideWhenMissing;
        [Tooltip("Leave the item out of the button's label: for a lie about it (\"It's gone.\"), where \"Give ...\" would " +
                 "contradict the words. The item is still taken.")]
        public bool hideGoodsLabel;
        [Tooltip("Raised on OnDialogueSignal when this choice is picked (after the gold is paid), for gameplay systems " +
                 "reacting to the answer. Null = none.")]
        public DialogueSignalSO signal;
        [Tooltip("Faction acts this answer performs (join / leave / grant a rank / set a standing), in order, all or " +
                 "nothing (spec-faction-3-authoring-surface). The button is disabled while any act would be refused, and " +
                 "then nothing of the choice applies. Gate the choice with memory conditions so a refusal stays a safety " +
                 "net. Not applied on teaching choices.")]
        public Game.Factions.FactionAct[] factionActs = System.Array.Empty<Game.Factions.FactionAct>();

        /// <summary>Units of <see cref="requiredItem"/> handed over: never under 1.</summary>
        public int RequiredCount => Mathf.Max(1, requiredCount);

        public bool HasFactionActs => factionActs != null && factionActs.Length > 0;

        /// <summary>True when picking this choice closes the conversation (closesDialogue on, no nextNode).</summary>
        public bool EndsConversation => closesDialogue && nextNode == null;
    }

    [CreateAssetMenu(menuName = "Game/Dialogue/Choice Node", fileName = "Choice_")]
    public class ChoiceDialogueNode : DialogueNode
    {
        [Header("Choices")]
        [Tooltip("Player choices shown after NPC text. Each choice can be memory-gated.")]
        public ChoiceOption[] choices;

        public override bool IsEndNode() => false;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (choices == null) return;
            for (int i = 0; i < choices.Length; i++)
            {
                var c = choices[i];
                if (c != null && c.requiredItem != null && c.requiredCategory != Game.Inventory.GiveItemCategory.None)
                    GameLog.Warn("[ChoiceDialogueNode]", $"{name} choice {i}: requiredItem and requiredCategory are both " +
                                                         "set — the item wins, the category is ignored");
                if (c != null && c.closesDialogue && c.nextNode != null)
                    GameLog.Warn("[ChoiceDialogueNode]", $"{name} choice {i}: closesDialogue is on but nextNode is set — " +
                                                         "the choice advances to nextNode, closesDialogue is ignored");
            }
        }
#endif

        /// <summary>
        /// Persisted "seen" key of <paramref name="choice"/>: <c>{Id}.{index in choices}</c>. Empty when this node
        /// has no id or the choice isn't one of its options. Reordering choices reassigns their seen state.
        /// </summary>
        public string ChoiceSeenId(ChoiceOption choice)
        {
            if (string.IsNullOrEmpty(Id) || choice == null || choices == null) return string.Empty;
            int index = System.Array.IndexOf(choices, choice);
            return index < 0 ? string.Empty : $"{Id}.{index}";
        }
    }
}
