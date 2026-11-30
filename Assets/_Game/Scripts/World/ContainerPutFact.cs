using System;
using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Sets a WorldFact once the player has stowed the listed goods in this container: on a put of a listed good into this inventory
    /// (<c>OnContainerItemPut</c>, raised only by <c>ContainerUI</c>, never by seizures, restores or NPCs), when the fact
    /// is not set yet, the optional <c>_requiredFact</c> is true at that moment (any Fact, pull, so an
    /// <see cref="HourWindowFact"/> works) and the inventory holds at least each listed count. A put while the required
    /// fact is false is not recorded: the next put after it turns true counts.
    /// </summary>
    [RequireComponent(typeof(InventorySystem))]
    public class ContainerPutFact : MonoBehaviour
    {
        private const string TAG = "[ContainerPutFact]";

        [Serializable]
        public struct RequiredItem
        {
            public ItemSO item;
            [Min(1)] public int count;
        }

        [SerializeField] private GameEventSO_ContainerItemPut _onItemPut;

        [Tooltip("WorldFact set once, when the container first holds every listed item after a player put.")]
        [SerializeField] private WorldFact _fact;

        [Tooltip("Goods to stow: the container must hold at least each count (all of them).")]
        [SerializeField] private List<RequiredItem> _items = new();

        [Tooltip("Optional. Puts only count while this fact is true (any Fact, e.g. an HourWindowFact). Null = no gate.")]
        [SerializeField] private Fact _requiredFact;

        private InventorySystem _inventory;

        // A slot that points at a deleted asset (Missing) blocks the gate, never loosens it.
        private bool RequiredMissing => !ReferenceEquals(_requiredFact, null) && _requiredFact == null;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            if (RequiredMissing)
                GameLog.Warn(TAG, $"{name}: required fact is Missing (deleted asset) — puts are never recorded");
            if (_onItemPut != null && _fact != null && HasValidItems(_items)) return;
            GameLog.Error(TAG, $"{name}: needs a put event, a fact and at least one item (count ≥ 1) — disabled.");
            enabled = false;
        }

        private void OnEnable() => _onItemPut?.AddListener(HandleItemPut);
        private void OnDisable() => _onItemPut?.RemoveListener(HandleItemPut);

        private void HandleItemPut(ContainerItemPutData data)
        {
            if (_inventory == null || data.targetInventory != _inventory || _fact == null ||
                !IsListed(_items, data.item)) return;
            var state = WorldStateManager.Instance;
            if (state == null)
            {
                GameLog.Warn(TAG, $"{name}: put without a WorldStateManager — '{_fact.name}' not recorded");
                return;
            }
            bool requiredTrue = !RequiredMissing && (_requiredFact == null || state.GetFact(_requiredFact));
            if (!ShouldRecord(state.GetFact(_fact), requiredTrue, HoldsAll(_items, _inventory.CountOf))) return;
            state.SetWorldEvent(_fact, true);
            GameLog.Info(TAG, $"{name}: goods stowed → {_fact.name}");
        }

        /// <summary>Pure: record when the fact is not set yet, the required fact (if any) is true and every good is in.</summary>
        public static bool ShouldRecord(bool alreadySet, bool requiredFactTrue, bool holdsAll) =>
            !alreadySet && requiredFactTrue && holdsAll;

        /// <summary>Pure: the container holds at least each listed count. An empty or broken list never matches.</summary>
        public static bool HoldsAll(IReadOnlyList<RequiredItem> items, Func<ItemSO, int> countOf)
        {
            if (countOf == null || !HasValidItems(items)) return false;
            for (int i = 0; i < items.Count; i++)
                if (countOf(items[i].item) < items[i].count) return false;
            return true;
        }

        /// <summary>Pure: <paramref name="item"/> is one of the listed goods (a put of anything else never counts).</summary>
        public static bool IsListed(IReadOnlyList<RequiredItem> items, ItemSO item)
        {
            if (items == null || item == null) return false;
            for (int i = 0; i < items.Count; i++)
                if (items[i].item == item) return true;
            return false;
        }

        /// <summary>Pure: at least one entry, and every entry names an item with a count of 1 or more.</summary>
        public static bool HasValidItems(IReadOnlyList<RequiredItem> items)
        {
            if (items == null || items.Count == 0) return false;
            for (int i = 0; i < items.Count; i++)
                if (items[i].item == null || items[i].count < 1) return false;
            return true;
        }
    }
}
