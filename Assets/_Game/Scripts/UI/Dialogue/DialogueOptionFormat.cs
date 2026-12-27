using System.Collections.Generic;
using System.Text;
using Game.Dialogue;
using Game.Progression;
using UnityEngine;

namespace Game.UI
{
    /// <summary>What an option leads to, shown as an outlined word before its text.</summary>
    public enum DialogueOptionTag { None, Trade, Teach }

    /// <summary>
    /// How an option row is drawn: <c>Normal</c> (bone, hover highlight), <c>Asked</c> (already picked: second
    /// colour, still pickable), <c>Unavailable</c> (can't be paid / picked: second colour, no hover, does nothing).
    /// </summary>
    public enum DialogueOptionState { Normal, Asked, Unavailable }

    /// <summary>
    /// Pure formatting rules for <see cref="DialogueUI"/> option rows (Slate &amp; Bone, spec-dialogue-panel-slate-and-bone):
    /// Trade / Teach classification, the key cap and tag texts, the row state, the escaped label with its cost suffix
    /// (unpayable parts in <see cref="UiSlate.Danger"/>), and the unseen-first topic order. EditMode-tested.
    /// </summary>
    public static class DialogueOptionFormat
    {
        /// <summary>Nodes walked along <c>nextNode</c> before giving up — also stops authored loops.</summary>
        public const int MAX_CLASSIFY_STEPS = 32;

        /// <summary>Number keys exist for slots 1–10 (key 0 = slot 10).</summary>
        public const int MAX_KEYED_SLOTS = 10;

        /// <summary>Hex (no '#') of unpayable cost parts: <see cref="UiSlate.Danger"/>.</summary>
        public static readonly string ShortfallHex = ColorUtility.ToHtmlStringRGB(UiSlate.Danger);

        private const string GIVE_PREFIX = "Give "; // the option costs the item: it doesn't only ask for it

        private static readonly StringBuilder _sb = new();

        /// <summary>
        /// Follows <paramref name="node"/> and its <c>nextNode</c> chain: Trade at a shop node, Teach at a teach node,
        /// None at a choice node (the player decides there), the end of the chain or after
        /// <see cref="MAX_CLASSIFY_STEPS"/> nodes.
        /// </summary>
        public static DialogueOptionTag Classify(DialogueNode node)
        {
            for (int i = 0; i < MAX_CLASSIFY_STEPS && node != null; i++)
            {
                switch (node)
                {
                    case ShopDialogueNode: return DialogueOptionTag.Trade;
                    case TeachChoiceDialogueNode: return DialogueOptionTag.Teach;
                    case ChoiceDialogueNode: return DialogueOptionTag.None;
                }
                node = node.nextNode;
            }
            return DialogueOptionTag.None;
        }

        /// <summary>Key cap text for an option slot: "1"–"9", "0" for slot 10, null past it (click-only row).</summary>
        public static string KeyLabel(int slot)
        {
            if (slot < 1 || slot > MAX_KEYED_SLOTS) return null;
            return slot == MAX_KEYED_SLOTS ? "0" : slot.ToString();
        }

        /// <summary>Outlined tag word: "Trade" / "Teach"; null for <see cref="DialogueOptionTag.None"/>.</summary>
        public static string TagText(DialogueOptionTag tag) => tag switch
        {
            DialogueOptionTag.Trade => "Trade",
            DialogueOptionTag.Teach => "Teach",
            _ => null,
        };

        /// <summary>Row state: an option that can't be picked is Unavailable (even if seen); else seen = Asked.</summary>
        public static DialogueOptionState State(bool seen, bool pickable)
        {
            if (!pickable) return DialogueOptionState.Unavailable;
            return seen ? DialogueOptionState.Asked : DialogueOptionState.Normal;
        }

        /// <summary>
        /// Row label text: the authored text wrapped in &lt;noparse&gt;, then <paramref name="richSuffix"/> (e.g. a
        /// <see cref="CostLabel"/>) as-is. The key cap and tag are separate elements of the row, not part of the label.
        /// </summary>
        public static string Label(string text, string richSuffix = null)
        {
            _sb.Clear();
            _sb.Append("<noparse>").Append(text ?? string.Empty).Append("</noparse>");
            if (!string.IsNullOrEmpty(richSuffix)) _sb.Append(richSuffix);
            return _sb.ToString();
        }

        /// <summary>" (10g)" for a paid regular choice, red when <paramref name="canAfford"/> is false. Empty when free.</summary>
        public static string GoldCostLabel(int goldCost, bool canAfford) => ChoiceCostLabel(goldCost, canAfford, null, true);

        /// <summary>
        /// " (10g, Give Notice for Overseer Krantz)" for a regular choice: its gold cost and the item it hands over, each part
        /// in red when the player can't pay it / doesn't hold it. Empty when the choice is free and needs no item.
        /// </summary>
        public static string ChoiceCostLabel(int goldCost, bool canAfford, string requiredItemName, bool hasItem)
        {
            bool hasGold = goldCost > 0;
            bool needsItem = !string.IsNullOrEmpty(requiredItemName);
            if (!hasGold && !needsItem) return string.Empty;
            _sb.Clear();
            _sb.Append(" (");
            bool first = true;
            if (hasGold) AppendPart(ref first, $"{goldCost}g", !canAfford);
            if (needsItem) AppendPart(ref first, GIVE_PREFIX + requiredItemName, !hasItem);
            _sb.Append(')');
            return _sb.ToString();
        }

        /// <summary>
        /// Name of what <paramref name="choice"/> hands over, for <see cref="ChoiceCostLabel"/>: its requiredItem's name,
        /// else its category label ("Food" / "Meal"). Null when it hands over nothing or keeps quiet about it (<see cref="ChoiceOption.hideGoodsLabel"/>).
        /// </summary>
        public static string ChoiceGoodsName(ChoiceOption choice)
        {
            if (choice == null || choice.hideGoodsLabel) return null;
            if (choice.requiredItem != null)
                return choice.RequiredCount > 1 ? $"{choice.RequiredCount} {choice.requiredItem.itemName}" : choice.requiredItem.itemName;
            string label = Game.Inventory.GiveItemRules.Label(choice.requiredCategory);
            return string.IsNullOrEmpty(label) ? null : label;
        }

        /// <summary>
        /// " (10 LP, 50g, Strength: 30)" — the price of <paramref name="quote"/> (<c>DialogueSystem.GetTeachQuote</c>), each
        /// part the player can't pay (<paramref name="shortfall"/>) in red. A stat choice cut short by the trainer's cap
        /// starts with what is really sold: " (only +3, 6 LP, 75g)". Empty when there is nothing to pay (stat at the cap,
        /// free choice with no stat requirement). The skills it builds on are named, in red, only while one is missing.
        /// </summary>
        public static string CostLabel(TeachChoiceOption choice, TeachQuote quote, TeachCostShortfall shortfall)
        {
            if (choice == null) return string.Empty;
            int lpCost = quote.Lp;
            int gold = quote.Gold;
            SkillSO skill = choice.IsSkill ? choice.skill : null;
            bool hasStatReqs = skill != null && skill.statsRequirements.Count > 0;
            bool skillsShort = skill != null && (shortfall & TeachCostShortfall.Skills) != 0;
            if (lpCost <= 0 && gold <= 0 && !hasStatReqs && !skillsShort) return string.Empty;

            _sb.Clear();
            _sb.Append(" (");
            bool first = true;
            if (quote.IsReduced)
                AppendPart(ref first, $"only +{quote.Points}", false);
            if (lpCost > 0)
                AppendPart(ref first, $"{lpCost} LP", (shortfall & TeachCostShortfall.LearningPoints) != 0);
            if (gold > 0)
                AppendPart(ref first, $"{gold}g", (shortfall & TeachCostShortfall.Gold) != 0);
            if (hasStatReqs)
            {
                bool statsShort = (shortfall & TeachCostShortfall.Stats) != 0;
                foreach (var req in skill.statsRequirements)
                    AppendPart(ref first, $"{req.statType}: {req.value}", statsShort);
            }
            if (skillsShort)
                foreach (SkillSO required in skill.skillRequirements)
                    if (required != null) AppendPart(ref first, required.displayName, true);
            _sb.Append(')');
            return _sb.ToString();
        }

        /// <summary>Stable partition: unseen items first, then seen ones, each group in its original order.</summary>
        public static List<T> OrderUnseenFirst<T>(IReadOnlyList<T> items, System.Func<T, bool> isSeen)
        {
            var result = new List<T>(items?.Count ?? 0);
            if (items == null) return result;
            foreach (var item in items)
                if (!isSeen(item)) result.Add(item);
            foreach (var item in items)
                if (isSeen(item)) result.Add(item);
            return result;
        }

        private static void AppendPart(ref bool first, string part, bool unpayable)
        {
            if (!first) _sb.Append(", ");
            first = false;
            if (unpayable) _sb.Append("<color=#").Append(ShortfallHex).Append('>').Append(part).Append("</color>");
            else _sb.Append(part);
        }
    }
}
