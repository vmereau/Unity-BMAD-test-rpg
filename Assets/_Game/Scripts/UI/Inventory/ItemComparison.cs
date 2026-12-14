using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Inventory;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure rules of the item card's comparison with what is worn (UX 33A, spec-item-card-comparison): which worn items
    /// equipping would push out, the "Compared with … (equipped)" line, and the signed difference after each stat value.
    /// Covered by <c>ItemComparisonTests</c>.
    /// </summary>
    public static class ItemComparison
    {
        private const string LINE_PREFIX = "Compared with ";
        private const string LINE_SUFFIX = " (equipped)";
        private const string NAME_SEPARATOR = ", ";
        private const string LAST_NAME_SEPARATOR = " and ";
        private const string WAS_PREFIX = "was ";
        /// <summary>Value of a stat only the worn item has.</summary>
        public const string LOST_VALUE = "—";
        private const string PLUS = "+";
        private const string MINUS = "−"; // the real minus sign (in the body font's atlas)
        private const float EPSILON = 0.0001f;

        private static readonly StringBuilder Builder = new();

        /// <summary>
        /// Fills <paramref name="into"/> with the worn items equipping <paramref name="item"/> would push out: the target slot's
        /// item, then the conflicting slot's (a two-hander's shield, a shield's two-hander). Empty when nothing would go.
        /// </summary>
        public static void ComparedItems(ItemSO item, IReadOnlyDictionary<EquipmentSlot, ItemSO> worn, List<ItemSO> into)
        {
            if (into == null) return;
            into.Clear();
            if (item == null || worn == null) return;
            if (EquipmentRules.TryGetTargetSlot(item, worn, out EquipmentSlot target)) AddWorn(worn, target, into);
            if (EquipmentRules.TryGetConflictingSlot(item, worn, out EquipmentSlot conflict)) AddWorn(worn, conflict, into);
        }

        /// <summary>"Compared with A (equipped)" / "Compared with A and B (equipped)"; null when nothing is compared.</summary>
        public static string Line(IReadOnlyList<ItemSO> compared)
        {
            if (compared == null || compared.Count == 0) return null;
            Builder.Clear().Append(LINE_PREFIX);
            for (int i = 0; i < compared.Count; i++)
            {
                if (i > 0) Builder.Append(i == compared.Count - 1 ? LAST_NAME_SEPARATOR : NAME_SEPARATOR);
                Builder.Append(compared[i] != null ? compared[i].itemName : "");
            }
            return Builder.Append(LINE_SUFFIX).ToString();
        }

        /// <summary>
        /// Adds the differences to <paramref name="lines"/> (the carded item's rows) against <paramref name="comparedLines"/>
        /// (the rows of every compared item, one after the other; numbers with the same label are summed; null = no
        /// comparison, rows left as they are):
        /// numbers on both sides get "+4" / "−2" (none for 0), coloured by gain unless the stat is lower-is-better; a changed
        /// word gets "was X" in neutral; a number only the worn items have is appended as its own row, value "—", difference
        /// −old. A number on one side only is coloured by what it is: gaining a bonus or a lower-is-better stat (the ability to
        /// block) is good, gaining a penalty bad; losing them the reverse.
        /// </summary>
        public static void Apply(List<ItemStatLine> lines, IReadOnlyList<ItemStatLine> comparedLines)
        {
            // Empty = compared with items that have no stat rows (a torch): every number is then a gain.
            if (lines == null || comparedLines == null) return;

            for (int i = 0; i < lines.Count; i++)
            {
                ItemStatLine line = lines[i];
                if (string.IsNullOrEmpty(line.Value)) continue; // tag rows ("Consumable") carry nothing to compare
                if (line.IsNumeric)
                {
                    bool wornHasIt = HasNumber(comparedLines, line.Label);
                    float diff = line.Number - SumOf(comparedLines, line.Label);
                    if (Mathf.Abs(diff) < EPSILON) continue;
                    bool better = wornHasIt ? diff > 0f != line.LowerIsBetter : IsGoodToHave(line.Number, line.LowerIsBetter);
                    lines[i] = line.WithDiff(FormatDiff(diff, line.Decimals, line.Unit),
                        better ? StatPolarity.Positive : StatPolarity.Negative);
                }
                else if (TryGetWord(comparedLines, line.Label, out string old) && old != line.Value)
                {
                    lines[i] = line.WithDiff(WAS_PREFIX + old, StatPolarity.Neutral);
                }
            }

            for (int i = 0; i < comparedLines.Count; i++)
            {
                ItemStatLine old = comparedLines[i];
                if (!old.IsNumeric || HasLabel(lines, old.Label)) continue; // own row, or a lost row already added
                float sum = SumOf(comparedLines, old.Label);
                if (Mathf.Abs(sum) < EPSILON) continue;
                // Losing a lower-is-better stat is bad news too: the shield's block goes with it.
                lines.Add(ItemStatLine.Numeric(old.Label, LOST_VALUE, 0f, StatPolarity.Muted, old.LowerIsBetter, old.Decimals, old.Unit)
                    .WithDiff(FormatDiff(-sum, old.Decimals, old.Unit),
                        IsGoodToHave(sum, old.LowerIsBetter) ? StatPolarity.Negative : StatPolarity.Positive));
            }
        }

        /// <summary>"+4", "−2", "+0.05 s": the sign always shown, the magnitude with the value's decimals and unit.</summary>
        public static string FormatDiff(float diff, int decimals, string unit)
        {
            float magnitude = Mathf.Abs(diff);
            string number = decimals <= 0
                ? Mathf.RoundToInt(magnitude).ToString(CultureInfo.InvariantCulture)
                : magnitude.ToString("F" + decimals, CultureInfo.InvariantCulture);
            return (diff > 0f ? PLUS : MINUS) + number + unit;
        }

        private static void AddWorn(IReadOnlyDictionary<EquipmentSlot, ItemSO> worn, EquipmentSlot slot, List<ItemSO> into)
        {
            if (worn.TryGetValue(slot, out ItemSO item) && item != null && !into.Contains(item)) into.Add(item);
        }

        // A stat on one side only: a lower-is-better one is an ability (block), any other is good when it is a bonus.
        private static bool IsGoodToHave(float value, bool lowerIsBetter) => lowerIsBetter || value > 0f;

        private static bool HasNumber(IReadOnlyList<ItemStatLine> lines, string label)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].IsNumeric && lines[i].Label == label) return true;
            return false;
        }

        private static float SumOf(IReadOnlyList<ItemStatLine> lines, string label)
        {
            float sum = 0f;
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].IsNumeric && lines[i].Label == label) sum += lines[i].Number;
            return sum;
        }

        private static bool TryGetWord(IReadOnlyList<ItemStatLine> lines, string label, out string word)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].IsNumeric || lines[i].Label != label || string.IsNullOrEmpty(lines[i].Value)) continue;
                word = lines[i].Value;
                return true;
            }
            word = null;
            return false;
        }

        private static bool HasLabel(List<ItemStatLine> lines, string label)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].Label == label) return true;
            return false;
        }
    }
}
