using System;
using System.Collections.Generic;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    [Serializable]
    public struct PocketableItem
    {
        public ItemSO item;
        public PocketDepth depth;
        [Tooltip("Optional (spec-pickpocket-consequence-notes): set true the first time this item is pickpocketed from " +
                 "this NPC. Give one to every key / quest item the NPC needs, and read it from a quest note (validator V26).")]
        public WorldFact takenFact;
    }

    /// <summary>
    /// Optional, on an NPC root next to its <see cref="InventorySystem"/> (spec-pickpocket-core): the carried items a
    /// pickpocket can reach, with their depth. Coins need no entry — the NPC's purse (<see cref="GoldSystem"/>, the same
    /// purse it trades with) and every <see cref="GoldItemSO"/> stack it carries are the first layer, taken whole. Only what
    /// the NPC really holds is reachable; nothing refills.
    /// The static helpers also serve NPCs without this component (coins only).
    /// </summary>
    public class PickpocketPockets : MonoBehaviour
    {
        [Tooltip("Carried items a pickpocket can reach. An item absent from the inventory is simply skipped.")]
        [SerializeField] private List<PocketableItem> _items = new List<PocketableItem>();

        public IReadOnlyList<PocketableItem> Items => _items;

        /// <summary>The <see cref="PocketableItem.takenFact"/> of the first entry listing <paramref name="item"/> (null if none).</summary>
        public WorldFact TakenFactOf(ItemSO item)
        {
            if (item == null) return null;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].item == item && _items[i].takenFact != null) return _items[i].takenFact;
            return null;
        }

        /// <summary>True when the layer holds at least one unit right now.</summary>
        public static bool HasLayer(InventorySystem inventory, GoldSystem purse, PickpocketPockets pockets, PocketLayer layer)
        {
            if (layer == PocketLayer.Coins && purse != null && purse.Gold > 0) return true;
            if (inventory == null) return false;
            if (layer == PocketLayer.Coins)
            {
                IReadOnlyList<InventorySlot> slots = inventory.Items;
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].Item is GoldItemSO && slots[i].Count > 0) return true;
                return false;
            }
            if (pockets == null) return false;
            for (int i = 0; i < pockets._items.Count; i++)
            {
                PocketableItem entry = pockets._items[i];
                if (entry.item != null && entry.item is not GoldItemSO && PickpocketRules.LayerOf(entry.depth) == layer &&
                    inventory.CountOf(entry.item) > 0)
                    return true;
            }
            return false;
        }

        /// <summary>The attempt's reach steps (see <see cref="PickpocketRules.BuildSteps"/>).</summary>
        public static int BuildSteps(InventorySystem inventory, GoldSystem purse, PickpocketPockets pockets, PickpocketTier tier,
            PocketLayer[] steps) =>
            PickpocketRules.BuildSteps(HasLayer(inventory, purse, pockets, PocketLayer.Coins),
                HasLayer(inventory, purse, pockets, PocketLayer.Light), HasLayer(inventory, purse, pockets, PocketLayer.Heavy),
                tier, steps);

        /// <summary>Adds every (item, count) of the layer to <paramref name="result"/> (each item once, full count). The purse
        /// is not an item: the caller takes it (<see cref="GoldSystem.TakeAll"/>).</summary>
        public static void CollectLayer(InventorySystem inventory, PickpocketPockets pockets, PocketLayer layer,
            List<(ItemSO item, int count)> result)
        {
            if (inventory == null) return;
            if (layer == PocketLayer.Coins)
            {
                IReadOnlyList<InventorySlot> slots = inventory.Items;
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].Item is GoldItemSO gold) AddOnce(result, gold, inventory.CountOf(gold));
                return;
            }
            if (pockets == null) return;
            for (int i = 0; i < pockets._items.Count; i++)
            {
                PocketableItem entry = pockets._items[i];
                if (entry.item == null || entry.item is GoldItemSO || PickpocketRules.LayerOf(entry.depth) != layer) continue;
                AddOnce(result, entry.item, inventory.CountOf(entry.item));
            }
        }

        private static void AddOnce(List<(ItemSO item, int count)> result, ItemSO item, int count)
        {
            if (count <= 0) return;
            for (int i = 0; i < result.Count; i++)
                if (result[i].item == item) return;
            result.Add((item, count));
        }
    }
}
