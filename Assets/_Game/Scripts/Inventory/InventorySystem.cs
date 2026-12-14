using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// Represents a single inventory slot — an item reference paired with a stack count.
    /// Immutable struct: mutate by replacing the slot in the list.
    /// Story 4.10: Introduced to replace the flat List&lt;ItemSO&gt; and support stacking.
    /// </summary>
    public readonly struct InventorySlot
    {
        public readonly ItemSO Item;
        public readonly int Count;

        public InventorySlot(ItemSO item, int count)
        {
            Item = item;
            Count = count;
        }
    }

    [System.Serializable]
    public struct StartingItem
    {
        public ItemSO item;
        public int count;
    }

    public class InventorySystem : MonoBehaviour
    {
        private const string TAG = "[Inventory]";

        [SerializeField] private List<StartingItem> _startingItems = new List<StartingItem>();

        [Tooltip("Optional. Raised after every successful change (not for starting items). Wire on the player only — NPC / monster inventories stay silent.")]
        [SerializeField] private GameEventSO_Void _onInventoryChanged;

        [Tooltip("Player only: collected coins become currency instead of inventory items.")]
        [SerializeField] private bool _collectGoldAsCurrency;
        [SerializeField] private GameEventSO_GoldLootRequest _onGoldLootRequested;

        [Tooltip("Player only. A catching / robbing NPC asks for (and takes back) the stolen items the player still carries.")]
        [SerializeField] private GameEventSO_StolenGoodsRequest _onStolenGoodsRequested;

        private bool _isInitializing;

        private void OnEnable() => _onStolenGoodsRequested?.AddListener(HandleStolenGoodsRequested);
        private void OnDisable() => _onStolenGoodsRequested?.RemoveListener(HandleStolenGoodsRequested);

        // spec-theft-return-or-fight: count (query) or remove (take) the stolen units still carried, clamped per item.
        private void HandleStolenGoodsRequested(StolenGoodsRequest request)
        {
            if (request == null || request.Victim != gameObject || request.ItemsHandled) return;
            var results = new int[request.Items.Count];
            for (int i = 0; i < results.Length; i++)
            {
                StolenItemCount wanted = request.Items[i];
                int available = Mathf.Min(CountOf(wanted.item), wanted.count);
                if (!request.Take) { results[i] = available; continue; }
                int removed = 0;
                while (removed < available && TryConsume(wanted.item)) removed++;
                results[i] = removed;
                if (removed > 0) GameLog.Info(TAG, $"Gave up {removed} × {wanted.item.itemName} (stolen)");
            }
            request.TryHandleItems(results);
        }

        private readonly List<InventorySlot> _slots = new List<InventorySlot>();

        // spec-inventory-new-item-badge: item kinds acquired and not yet looked at in the Inventory tab. Marked by every
        // AddItem / AddItems (not starting items, not ReturnItem), dropped when the last unit leaves. Never raises a change event.
        private readonly HashSet<ItemSO> _newItems = new HashSet<ItemSO>();

        public IReadOnlyList<InventorySlot> Items => _slots;

        public int Count => _slots.Count;

        private void Awake()
        {
            _isInitializing = true;
            try
            {
                foreach (var starting in _startingItems)
                {
                    if (starting.item == null) continue;
                
                    // Use AddItem logic to handle stacking if necessary, 
                    // but since we might want specific stack counts from the start:
                    for (int i = 0; i < starting.count; i++)
                    {
                        AddItem(starting.item);
                    }
                }
            }
            finally { _isInitializing = false; }
        }

        private void RaiseChanged()
        {
            if (_isInitializing) return;
            _onInventoryChanged?.Raise(true);
        }

        /// <summary>
        /// Adds an item. Stackable items (maxStacks > 1) are merged into an existing slot
        /// if one exists with room. Otherwise a new slot is appended with Count = 1.
        /// </summary>
        public bool AddItem(ItemSO item) => AddItemCore(item, log: true);

        /// <summary>
        /// Adds an item the player already had (unequipped, displaced by an equip, handed back, refunded): same rules as
        /// <see cref="AddItem"/> but it is not marked new.
        /// </summary>
        public bool ReturnItem(ItemSO item) => AddItemCore(item, log: true, markNew: false);

        /// <summary>True while the item kind was acquired and not yet looked at (Inventory tab "new" badge).</summary>
        public bool IsNew(ItemSO item) => item != null && _newItems.Contains(item);

        /// <summary>The player looked at the item: clears its "new" mark. Raises no change event.</summary>
        public void MarkSeen(ItemSO item)
        {
            if (item != null) _newItems.Remove(item);
        }

        /// <summary>Save capture: item ids of the kinds still new (items without an id are skipped).</summary>
        public List<string> CaptureNewItemIds()
        {
            var ids = new List<string>(_newItems.Count);
            foreach (var item in _newItems)
                if (item != null && !string.IsNullOrEmpty(item.itemId)) ids.Add(item.itemId);
            ids.Sort(System.StringComparer.Ordinal); // stable save files
            return ids;
        }

        /// <summary>Save restore (after <see cref="RestoreSlots"/>): replaces the marks, keeping only items still held.</summary>
        public void RestoreNewItems(IEnumerable<ItemSO> items)
        {
            _newItems.Clear();
            if (items == null) return;
            foreach (var item in items)
                if (item != null && CountOf(item) > 0) _newItems.Add(item);
        }

        private void DropMarkIfGone(ItemSO item)
        {
            if (item != null && CountOf(item) == 0) _newItems.Remove(item);
        }

        /// <summary>
        /// Adds <paramref name="count"/> units one by one (same stacking / gold rules as <see cref="AddItem"/>) with a
        /// single log line. Stops at the first refused unit; returns how many were added.
        /// </summary>
        public int AddItems(ItemSO item, int count)
        {
            int added = 0;
            while (added < count && AddItemCore(item, log: false)) added++;
            if (added > 0) GameLog.Info(TAG, $"Added {added} × {item.itemName} (total slots: {_slots.Count})");
            if (added < count) GameLog.Warn(TAG, $"AddItems: only {added}/{count} × {(item != null ? item.itemName : "null")} added");
            return added;
        }

        private bool AddItemCore(ItemSO item, bool log, bool markNew = true)
        {
            if (item == null)
            {
                GameLog.Warn(TAG, "AddItem called with null item");
                return false;
            }

            if (_collectGoldAsCurrency && item is GoldItemSO gold)
            {
                // Starting gold belongs to GoldSystem. Never pay during inventory initialization.
                if (_isInitializing)
                {
                    GameLog.Warn(TAG, "Gold in player starting items ignored; configure starting currency on GoldSystem.");
                    return false;
                }
                if (_onGoldLootRequested == null)
                {
                    GameLog.Warn(TAG, "Cannot collect gold: assign OnGoldLootRequested on the player inventory and GoldSystem.");
                    return false;
                }
                var request = new GoldLootRequest(gameObject, gold.GoldValue);
                _onGoldLootRequested.Raise(request);
                if (!request.Accepted)
                    GameLog.Warn(TAG, "Gold collection rejected: check the player's enabled GoldSystem, loot channel and balance capacity.");
                return request.Accepted;
            }

            if (item.IsStackable)
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].Item == item && _slots[i].Count < item.maxStacks)
                    {
                        _slots[i] = new InventorySlot(item, _slots[i].Count + 1);
                        if (log) GameLog.Info(TAG, $"Stacked: {item.itemName} (slot {i}, count={_slots[i].Count})");
                        MarkNew(item, markNew);
                        RaiseChanged();
                        return true;
                    }
                }
            }

            _slots.Add(new InventorySlot(item, 1));
            if (log) GameLog.Info(TAG, $"Picked up: {item.itemName} (total slots: {_slots.Count})");
            MarkNew(item, markNew);
            RaiseChanged();
            return true;
        }

        private void MarkNew(ItemSO item, bool markNew)
        {
            if (markNew && !_isInitializing) _newItems.Add(item);
        }

        /// <summary>
        /// Removes the entire slot at the given index regardless of stack count.
        /// Returns the ItemSO that was removed, or null if index is out of range.
        /// </summary>
        public ItemSO RemoveItem(int index)
        {
            if (index < 0 || index >= _slots.Count)
            {
                GameLog.Warn(TAG, $"RemoveItem: index out of range ({index}, count={_slots.Count})");
                return null;
            }

            var item = _slots[index].Item;
            _slots.RemoveAt(index);
            GameLog.Info(TAG, $"Removed slot: {item.itemName} (total slots: {_slots.Count})");
            DropMarkIfGone(item);
            RaiseChanged();
            return item;
        }

        /// <summary>
        /// Decrements the stack count at the given index by one.
        /// If Count reaches 0 the slot is removed. Returns the ItemSO, or null if out of range.
        /// Use this for UseItem and DropItem — prefer RemoveItem for "remove entire stack" operations.
        /// </summary>
        public ItemSO DecrementStack(int index)
        {
            if (index < 0 || index >= _slots.Count)
            {
                GameLog.Warn(TAG, $"DecrementStack: index out of range ({index}, count={_slots.Count})");
                return null;
            }

            var existing = _slots[index];
            if (existing.Count > 1)
            {
                _slots[index] = new InventorySlot(existing.Item, existing.Count - 1);
                GameLog.Info(TAG, $"Decremented: {existing.Item.itemName} (count={_slots[index].Count})");
            }
            else
            {
                _slots.RemoveAt(index);
                GameLog.Info(TAG, $"Consumed last: {existing.Item.itemName} (total slots: {_slots.Count})");
                DropMarkIfGone(existing.Item);
            }

            RaiseChanged();
            return existing.Item;
        }

        /// <summary>Total count of the given item across all slots (0 for null or absent).</summary>
        public int CountOf(ItemSO item)
        {
            if (item == null) return 0;
            int total = 0;
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].Item == item) total += _slots[i].Count;
            return total;
        }

        /// <summary>
        /// Consumes one unit of the given item from the first slot holding it (via DecrementStack).
        /// Returns false if the item is null or not in the inventory.
        /// </summary>
        public bool TryConsume(ItemSO item)
        {
            if (item == null) return false;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Item != item) continue;
                DecrementStack(i);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Save/load: replaces every slot, one slot per entry in order (no re-stacking, so indices the
        /// action bar relies on are preserved). Counts are clamped to [1, item.maxStacks]; null items skipped.
        /// Runs after Awake, so starting items are overwritten. Clears every "new" mark: restore them with
        /// <see cref="RestoreNewItems"/> afterwards.
        /// </summary>
        public void RestoreSlots(IEnumerable<(ItemSO item, int count)> slots)
        {
            _slots.Clear();
            _newItems.Clear(); // marks come back through RestoreNewItems
            if (slots != null)
            {
                foreach (var (item, count) in slots)
                {
                    if (item == null) continue;
                    _slots.Add(new InventorySlot(item, Mathf.Clamp(count, 1, Mathf.Max(1, item.maxStacks))));
                }
            }
            RaiseChanged();
        }

        /// <summary>
        /// Splits <paramref name="count"/> units off the stack at <paramref name="index"/> into a new stack inserted right
        /// after it (the original keeps the rest). Refused unless 1 ≤ count &lt; the stack's count. One change event.
        /// </summary>
        public bool SplitStack(int index, int count)
        {
            if (index < 0 || index >= _slots.Count)
            {
                GameLog.Warn(TAG, $"SplitStack: index out of range ({index}, count={_slots.Count})");
                return false;
            }
            var existing = _slots[index];
            if (count < 1 || count >= existing.Count)
            {
                GameLog.Warn(TAG, $"SplitStack: {count} can't be split off {existing.Item.itemName} ×{existing.Count}");
                return false;
            }
            _slots[index] = new InventorySlot(existing.Item, existing.Count - count);
            _slots.Insert(index + 1, new InventorySlot(existing.Item, count));
            GameLog.Info(TAG, $"Split {existing.Item.itemName}: ×{existing.Count - count} + ×{count} (slot {index + 1})");
            RaiseChanged();
            return true;
        }

        public void MoveItem(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _slots.Count || toIndex < 0 || toIndex >= _slots.Count)
            {
                GameLog.Warn(TAG, $"MoveItem: index out of range (from={fromIndex}, to={toIndex}, count={_slots.Count})");
                return;
            }
            if (fromIndex == toIndex) return;
            (_slots[fromIndex], _slots[toIndex]) = (_slots[toIndex], _slots[fromIndex]);
            RaiseChanged();
        }
    }
}
