using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Adds items to an inventory (an NPC's trade stock) once any of <see cref="_facts"/> is true, then sets
    /// <see cref="_doneFact"/>, its only memory: once true it never adds again, so a reload or a second trigger fact
    /// changes nothing. Same reading and save rules as <see cref="FactSeizure"/>: reads the facts on <c>Start</c>, on
    /// <c>OnFactChanged</c> (applied on the next <c>Update</c>) and on a slow poll for computed facts, never while a
    /// load is running (the saved inventories are not restored yet), and blocks saving from a matching fact event until
    /// the stock landed. Decisions: <see cref="FactStockRules"/>. spec-cook-beer-shop.
    /// </summary>
    public class FactStock : MonoBehaviour
    {
        private const string TAG = "[FactStock]";
        private const float MIN_POLL_INTERVAL = 0.1f;

        [System.Serializable]
        public struct Entry
        {
            public ItemSO item;
            [Min(0)] public int count;
        }

        [Tooltip("Any of these facts (stored or computed) being true adds the stock.")]
        [SerializeField] private Fact[] _facts;
        [Tooltip("Set once the stock was added; while true it never adds again (saved with the facts).")]
        [SerializeField] private WorldFact _doneFact;
        [SerializeField] private GameEventSO_Fact _onFactChanged;

        [Tooltip("The inventory that receives the items (an NPC's InventorySystem).")]
        [SerializeField] private InventorySystem _inventory;
        [SerializeField] private Entry[] _items;

        [Tooltip("Seconds between fact reads, for computed facts that raise no event.")]
        [SerializeField] private float _pollInterval = 1f;

        private float _pollTimer;
        private bool _started;
        private bool _blockingSave;

        private float PollInterval => Mathf.Max(MIN_POLL_INTERVAL, _pollInterval);

        private void Awake()
        {
            if (_facts != null && _facts.Length > 0 && _doneFact != null && _onFactChanged != null && _inventory != null)
            {
                for (int i = 0; i < _facts.Length; i++)
                    if (_facts[i] == null) GameLog.Warn(TAG, $"{name}: _facts[{i}] is empty — skipped");
                if (_items == null || _items.Length == 0)
                    GameLog.Warn(TAG, $"{name}: no items to add");
                return;
            }
            GameLog.Error(TAG, $"{name}: needs at least one fact, a done fact, the fact event and an inventory — disabled.");
            enabled = false;
        }

        private void OnEnable()
        {
            if (_onFactChanged != null) _onFactChanged.AddListener(HandleFactChanged);
        }

        private void OnDisable()
        {
            if (_onFactChanged != null) _onFactChanged.RemoveListener(HandleFactChanged);
            ReleaseSave();
        }

        private void Start()
        {
            _started = true;
            _pollTimer = PollInterval;
            if (WorldStateManager.Instance == null)
            {
                GameLog.Warn(TAG, $"{name}: no WorldStateManager loaded — nothing is added until one is.");
                return;
            }
            Evaluate();
        }

        private void Update()
        {
            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0f) return;
            _pollTimer = PollInterval;
            Evaluate();
        }

        private void HandleFactChanged(FactData data)
        {
            if (!_started) return;
            for (int i = 0; i < _facts.Length; i++)
                if (_facts[i] != null && data.key == _facts[i].ToString())
                {
                    // The stock lands on the next Update: refuse saves until then (autosave / F5 in this frame).
                    if (data.value && !_blockingSave)
                    {
                        _blockingSave = true;
                        SaveSystem.BlockSaving(this);
                    }
                    _pollTimer = 0f;
                    return;
                }
        }

        private void ReleaseSave()
        {
            if (!_blockingSave) return;
            _blockingSave = false;
            SaveSystem.UnblockSaving(this);
        }

        private void Evaluate()
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return;
            // Mid-load the region's saved inventories are not restored yet: adding now would be overwritten.
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;
            bool done = wsm.GetFact(_doneFact);
            if (done)
            {
                ReleaseSave();
                enabled = false; // nothing left to do; the fact is saved, so this holds after a reload too
                return;
            }
            if (!FactStockRules.ShouldStock(AnyFactTrue(wsm), done))
            {
                ReleaseSave();
                return;
            }
            AddStock();
            wsm.SetWorldEvent(_doneFact, true);
            ReleaseSave();
            enabled = false;
        }

        private bool AnyFactTrue(WorldStateManager wsm)
        {
            for (int i = 0; i < _facts.Length; i++)
                if (_facts[i] != null && wsm.GetFact(_facts[i])) return true;
            return false;
        }

        private void AddStock()
        {
            if (_items == null) return;
            var items = new List<ItemSO>(_items.Length);
            var counts = new List<int>(_items.Length);
            for (int i = 0; i < _items.Length; i++)
            {
                // Unity null: a deleted item asset. A real null makes the rules skip the entry.
                ItemSO item = _items[i].item;
                if (item == null)
                {
                    GameLog.Warn(TAG, $"{name}: _items[{i}] has no item — skipped");
                    item = null;
                }
                else if (_items[i].count <= 0)
                    GameLog.Warn(TAG, $"{name}: _items[{i}] ({item.name}) has count {_items[i].count} — skipped");
                items.Add(item);
                counts.Add(_items[i].count);
            }
            int total = 0;
            foreach (int index in FactStockRules.PlanGrants<ItemSO>(items, counts))
            {
                int added = _inventory.AddItems(items[index], counts[index]);
                total += added;
                if (added < counts[index])
                    GameLog.Warn(TAG, $"{name}: {_inventory.name} took {added}/{counts[index]} × {items[index].name} — the rest is dropped");
            }
            if (total == 0) GameLog.Warn(TAG, $"{name}: nothing was added to {_inventory.name} — the done fact is set anyway");
            else GameLog.Info(TAG, $"{name}: added {total} item(s) to {_inventory.name}");
        }
    }
}
