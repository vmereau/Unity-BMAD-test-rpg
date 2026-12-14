using Game.Inventory;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure content and placement rules of the inventory list (spec-inventory-slate-and-bone-proof):
    /// what each column of a row shows, and where the detail card sits beside the selected row.
    /// Covered by <c>ItemRowRulesTests</c>.
    /// </summary>
    public static class ItemRowRules
    {
        public const string QUEST_BADGE = "quest";
        /// <summary>Badge word of an item not yet looked at (Inventory tab only, spec-inventory-new-item-badge).</summary>
        public const string NEW_BADGE = "new";
        /// <summary>Word after the name of a row a crafting recipe uses or that lies in the pot.</summary>
        public const string IN_USE_WORD = "in use";

        public static string Name(ItemSO item, int count)
        {
            if (item == null) return string.Empty;
            return count > 1 ? $"{item.itemName} ×{count}" : item.itemName;
        }

        public static string Type(ItemSO item) => item == null ? string.Empty : ItemDetailFormatter.GetCategory(item);

        /// <summary>Unit sell value, whatever the stack size.</summary>
        public static string Value(ItemSO item) => item == null ? string.Empty : item.sellValue.ToString();

        /// <summary>Unit buy price: the trader's list shows what the player pays (spec-two-list-screens-slate-and-bone).</summary>
        public static string BuyValue(ItemSO item) => item == null ? string.Empty : item.buyValue.ToString();

        /// <summary>State word shown after the name with a lozenge glyph; empty = no badge.</summary>
        public static string Badge(ItemSO item) => item != null && item.isQuestItem ? QUEST_BADGE : string.Empty;

        /// <summary>
        /// Top edge of the detail card, in pixels down from the top of the screen. The card starts level with
        /// the selected row; a row scrolled out of the list keeps the card at the nearest end of the list;
        /// the card never leaves <paramref name="minTop"/>–<paramref name="maxBottom"/>.
        /// </summary>
        public static float CardTop(float rowTop, float cardHeight, float listTop, float listBottom, float minTop, float maxBottom)
        {
            float top = Mathf.Clamp(rowTop, listTop, Mathf.Max(listTop, listBottom));
            float lowest = maxBottom - cardHeight;
            if (lowest < minTop) return minTop; // card taller than the allowed band: pin it to the top
            return Mathf.Clamp(top, minTop, lowest);
        }
    }
}
