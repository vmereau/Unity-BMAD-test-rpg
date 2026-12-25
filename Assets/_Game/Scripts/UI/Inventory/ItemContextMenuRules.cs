using System.Collections.Generic;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>What a context-menu row does; the host routes it.</summary>
    public enum ContextMenuAction { Equip, Use, Unequip, QuickBar, Split, Drop, Transfer, Read }

    /// <summary>Which list the right-clicked row belongs to.</summary>
    public enum ContextMenuHost
    {
        /// <summary>The Inventory tab's list.</summary>
        InventoryList,
        /// <summary>An occupied paper-doll slot (the worn item).</summary>
        PaperDoll,
        /// <summary>The container's or the trader's list of a two-list screen.</summary>
        OtherList,
        /// <summary>The player's list of a two-list screen (container, trade).</summary>
        PlayerList
    }

    /// <summary>One row of the menu. <see cref="Danger"/> = Drop (danger red); <see cref="HasSubmenu"/> = the quick-bar row.</summary>
    public readonly struct ContextMenuEntry
    {
        public readonly string Label;
        public readonly ContextMenuAction Action;
        public readonly bool Enabled;
        public readonly bool Danger;

        public ContextMenuEntry(string label, ContextMenuAction action, bool enabled = true, bool danger = false)
        {
            Label = label;
            Action = action;
            Enabled = enabled;
            Danger = danger;
        }

        public bool HasSubmenu => Action == ContextMenuAction.QuickBar;
    }

    /// <summary>
    /// Facts the host knows about the right-clicked item (the rules stay pure: no system is queried here).
    /// <see cref="TransferLabel"/> null = no Take / Put / Buy / Sell row (take-only loot, a quest item at a trader).
    /// </summary>
    public struct ContextMenuFacts
    {
        public ItemSO Item;
        public int Count;
        /// <summary>Equippable and not already worn.</summary>
        public bool CanEquip;
        /// <summary>A usable item's <c>CanUse()</c> (the row is shown disabled when false).</summary>
        public bool UseEnabled;
        public string TransferLabel;
        public bool TransferEnabled;
    }

    /// <summary>The menu to paint: the title (item name in capitals) and the non-empty groups, in order.</summary>
    public sealed class ContextMenuModel
    {
        public string Title;
        public readonly List<List<ContextMenuEntry>> Groups = new List<List<ContextMenuEntry>>();

        public bool IsEmpty => Groups.Count == 0;
    }

    /// <summary>
    /// Pure rules of the item context menu (UX 34C, spec-inventory-context-menu): which rows each list shows, in which
    /// groups, and the quick-bar submenu rows. Covered by <c>ItemContextMenuRulesTests</c>.
    /// </summary>
    public static class ItemContextMenuRules
    {
        public const string EQUIP = "Equip";
        public const string USE = "Use";
        public const string READ = "Read";
        public const string UNEQUIP = "Unequip";
        public const string QUICK_BAR = "Put on quick bar";
        public const string SPLIT = "Split stack";
        public const string DROP = "Drop";
        public const string EMPTY_SLOT = "empty";
        public const int QUICK_BAR_SLOTS = 6;

        public static ContextMenuModel Build(ContextMenuHost host, ContextMenuFacts facts)
        {
            var model = new ContextMenuModel();
            ItemSO item = facts.Item;
            if (item == null) return model;
            model.Title = string.IsNullOrEmpty(item.itemName) ? "" : item.itemName.ToUpperInvariant();

            bool canPart = ItemSO.CanPlayerPart(item);
            bool canDrop = canPart && item.worldItemPrefab != null; // the drop refuses otherwise: nothing to put on the ground
            var first = new List<ContextMenuEntry>();
            var second = new List<ContextMenuEntry>();
            var third = new List<ContextMenuEntry>();

            switch (host)
            {
                case ContextMenuHost.InventoryList:
                    if (facts.CanEquip) first.Add(new ContextMenuEntry(EQUIP, ContextMenuAction.Equip));
                    if (item.IsReadable) first.Add(new ContextMenuEntry(READ, ContextMenuAction.Read));
                    if (item is UsableItemSO) first.Add(new ContextMenuEntry(USE, ContextMenuAction.Use, facts.UseEnabled));
                    if (canPart) first.Add(new ContextMenuEntry(QUICK_BAR, ContextMenuAction.QuickBar));
                    if (SplitStackRules.CanSplit(facts.Count)) second.Add(new ContextMenuEntry(SPLIT, ContextMenuAction.Split));
                    if (canDrop) third.Add(new ContextMenuEntry(DROP, ContextMenuAction.Drop, danger: true));
                    break;

                case ContextMenuHost.PaperDoll:
                    first.Add(new ContextMenuEntry(UNEQUIP, ContextMenuAction.Unequip));
                    if (canPart) first.Add(new ContextMenuEntry(QUICK_BAR, ContextMenuAction.QuickBar));
                    if (canDrop) third.Add(new ContextMenuEntry(DROP, ContextMenuAction.Drop, danger: true));
                    break;

                case ContextMenuHost.OtherList:
                    if (facts.TransferLabel != null)
                        first.Add(new ContextMenuEntry(facts.TransferLabel, ContextMenuAction.Transfer, facts.TransferEnabled));
                    break;

                case ContextMenuHost.PlayerList:
                    if (facts.TransferLabel != null)
                        first.Add(new ContextMenuEntry(facts.TransferLabel, ContextMenuAction.Transfer, facts.TransferEnabled));
                    if (facts.CanEquip) second.Add(new ContextMenuEntry(EQUIP, ContextMenuAction.Equip));
                    if (canPart) second.Add(new ContextMenuEntry(QUICK_BAR, ContextMenuAction.QuickBar));
                    if (SplitStackRules.CanSplit(facts.Count)) third.Add(new ContextMenuEntry(SPLIT, ContextMenuAction.Split));
                    break;
            }

            if (first.Count > 0) model.Groups.Add(first);
            if (second.Count > 0) model.Groups.Add(second);
            if (third.Count > 0) model.Groups.Add(third);
            return model;
        }

        /// <summary>Quick-bar submenu row: "Slot 3" and what it holds ("empty" when nothing).</summary>
        public static string SlotLabel(int slotIndex) => $"Slot {slotIndex + 1}";

        public static string SlotHolding(ItemSO held) =>
            held == null ? EMPTY_SLOT : (string.IsNullOrEmpty(held.itemName) ? held.name : held.itemName);
    }

    /// <summary>Split-stack count card rules: default half, range 1 … count − 1, Shift steps 10.</summary>
    public static class SplitStackRules
    {
        public const int BULK_STEP = 10;

        public static bool CanSplit(int count) => count > 1;

        public static int Default(int count) => Clamp(count / 2, count);

        public static int Clamp(int value, int count)
        {
            if (count < 2) return 1;
            if (value < 1) return 1;
            return value > count - 1 ? count - 1 : value;
        }

        /// <summary>One − / + press: ±1, ±<see cref="BULK_STEP"/> with Shift, clamped.</summary>
        public static int Step(int value, int direction, bool bulk, int count) =>
            Clamp(value + direction * (bulk ? BULK_STEP : 1), count);
    }

    /// <summary>"Sell all trade goods" arithmetic and texts (the selling itself goes through the one-unit trade rule).</summary>
    public static class TradeGoodsSale
    {
        public const string TOAST_TITLE = "Sold";
        public const string REFUSED = "The trader can't pay for them.";

        /// <summary>A trade good the player may sell for more than 0g (0g can't be paid: <c>GoldSystem.TrySpend</c>).</summary>
        public static bool IsSellable(ItemSO item) => item != null && item.isTradeGood && ItemSO.CanPlayerPart(item) && item.sellValue > 0;

        public static int Units(IReadOnlyList<InventorySlot> slots)
        {
            int units = 0;
            if (slots == null) return 0;
            for (int i = 0; i < slots.Count; i++)
                if (IsSellable(slots[i].Item)) units += slots[i].Count;
            return units;
        }

        public static int TotalValue(IReadOnlyList<InventorySlot> slots)
        {
            int total = 0;
            if (slots == null) return 0;
            for (int i = 0; i < slots.Count; i++)
                if (IsSellable(slots[i].Item)) total += slots[i].Count * slots[i].Item.sellValue;
            return total;
        }

        /// <summary>
        /// How many units of each trade-good stack the trader can pay for, in list order: each stack sells while the
        /// budget covers one more unit; a stack the budget can't finish still lets the cheaper stacks after it sell.
        /// Entries are (slot index, units), units &gt; 0, in ascending index order — sell them from the last entry back
        /// so the earlier indices stay valid when a whole stack goes.
        /// </summary>
        public static List<(int index, int units)> Plan(IReadOnlyList<InventorySlot> slots, int traderGold)
        {
            var plan = new List<(int, int)>();
            if (slots == null) return plan;
            int budget = traderGold;
            for (int i = 0; i < slots.Count; i++)
            {
                var item = slots[i].Item;
                if (!IsSellable(item)) continue;
                int units = System.Math.Min(slots[i].Count, System.Math.Max(0, budget) / item.sellValue);
                if (units <= 0) continue;
                plan.Add((i, units));
                budget -= units * item.sellValue;
            }
            return plan;
        }

        public static string ButtonLabel(int total) => $"Sell all trade goods ({total}g)";

        /// <summary>Toast / log line: "5 trade goods for 42g", "3 of 5 trade goods for 30g", "1 trade good for 6g".</summary>
        public static string ResultLine(int sold, int carried, int gold)
        {
            string noun = carried == 1 ? "trade good" : "trade goods";
            return sold >= carried ? $"{sold} {noun} for {gold}g" : $"{sold} of {carried} {noun} for {gold}g";
        }
    }
}
