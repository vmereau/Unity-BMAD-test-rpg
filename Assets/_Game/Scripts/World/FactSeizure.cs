using System.Collections.Generic;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Seizes goods once any of <see cref="_facts"/> is true: every item not in <see cref="_spareItems"/> leaves
    /// <see cref="_containers"/>, and every coin leaves <see cref="_purses"/> (NPC <see cref="GoldSystem"/>s), all of it
    /// moved into <see cref="_destination"/> (gold as <see cref="_goldItem"/> coins) or destroyed when it has none. Then
    /// it sets <see cref="_doneFact"/>, its only memory: once true it never seizes again, so a reload (facts restore
    /// before the region, saved inventories one frame after) or a second trigger fact changes nothing. Reads the facts
    /// on <c>Start</c>, on <c>OnFactChanged</c> (applied on the next <c>Update</c>, outside the dispatch) and on a slow
    /// poll for computed facts, never while a load is running (the saved inventories are not restored yet). Saving is
    /// blocked from a matching fact event until the seizure ran, so no save holds "trigger true, done false". Nobody is
    /// removed. Decisions: <see cref="FactSeizureRules"/>. spec-fact-driven-seizure.
    /// </summary>
    public class FactSeizure : MonoBehaviour
    {
        private const string TAG = "[FactSeizure]";
        private const float MIN_POLL_INTERVAL = 0.1f;

        [Tooltip("Any of these facts (stored or computed) being true starts the seizure.")]
        [SerializeField] private Fact[] _facts;
        [Tooltip("Set once the seizure ran; while true it never runs again (saved with the facts).")]
        [SerializeField] private WorldFact _doneFact;
        [SerializeField] private GameEventSO_Fact _onFactChanged;

        [Header("What is seized")]
        [Tooltip("Containers (or NPC inventories) emptied of every item not spared.")]
        [SerializeField] private InventorySystem[] _containers;
        [Tooltip("Items left where they are (quest proofs, keys).")]
        [SerializeField] private ItemSO[] _spareItems;
        [Tooltip("NPC purses emptied to 0.")]
        [SerializeField] private GoldSystem[] _purses;

        [Header("Where it goes")]
        [Tooltip("Receives the items and the purses' coins. Empty = everything seized is destroyed.")]
        [SerializeField] private InventorySystem _destination;
        [Tooltip("The coin item a purse's gold becomes in the destination (Item_Gold).")]
        [SerializeField] private GoldItemSO _goldItem;

        [Tooltip("Seconds between fact reads, for computed facts that raise no event.")]
        [SerializeField] private float _pollInterval = 1f;

        private readonly List<ItemSO> _slotItems = new();
        private float _pollTimer;
        private bool _started;
        private bool _blockingSave;

        private float PollInterval => Mathf.Max(MIN_POLL_INTERVAL, _pollInterval);

        private void Awake()
        {
            if (_facts != null && _facts.Length > 0 && _doneFact != null && _onFactChanged != null)
            {
                for (int i = 0; i < _facts.Length; i++)
                    if (_facts[i] == null) GameLog.Warn(TAG, $"{name}: _facts[{i}] is empty — skipped");
                if (_destination == null)
                    GameLog.Warn(TAG, $"{name}: no destination — seized goods and gold will be destroyed");
                else if (_containers != null && System.Array.IndexOf(_containers, _destination) >= 0)
                    GameLog.Warn(TAG, $"{name}: the destination is also listed as a container — it is not emptied");
                else if (_goldItem == null && _purses != null && _purses.Length > 0)
                    GameLog.Warn(TAG, $"{name}: no gold item — seized purse gold will be destroyed");
                return;
            }
            GameLog.Error(TAG, $"{name}: needs at least one fact, a done fact and the fact event — disabled.");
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
                GameLog.Warn(TAG, $"{name}: no WorldStateManager loaded — nothing is seized until one is.");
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
                    // The seizure lands on the next Update: refuse saves until then (autosave / F5 in this frame).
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
            // Mid-load the region's saved inventories are not restored yet: seizing now would be overwritten.
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;
            bool done = wsm.GetFact(_doneFact);
            if (done)
            {
                ReleaseSave();
                enabled = false; // nothing left to do; the fact is saved, so this holds after a reload too
                return;
            }
            if (!FactSeizureRules.ShouldSeize(AnyFactTrue(wsm), done))
            {
                ReleaseSave();
                return;
            }
            Seize();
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

        private void Seize()
        {
            int items = 0, gold = 0;
            if (_containers != null)
                for (int c = 0; c < _containers.Length; c++)
                {
                    InventorySystem container = _containers[c];
                    if (container == null)
                    {
                        GameLog.Warn(TAG, $"{name}: _containers[{c}] is empty — skipped");
                        continue;
                    }
                    if (container == _destination) continue; // warned in Awake
                    items += EmptyContainer(container);
                }
            if (_purses != null)
                for (int p = 0; p < _purses.Length; p++)
                {
                    GoldSystem purse = _purses[p];
                    if (purse == null)
                    {
                        GameLog.Warn(TAG, $"{name}: _purses[{p}] is empty — skipped");
                        continue;
                    }
                    int taken = purse.TakeAll();
                    gold += taken;
                    if (taken > 0) Deliver(_goldItem, taken, purse.name);
                }
            string where = _destination != null ? _destination.name : "nowhere (destroyed)";
            GameLog.Info(TAG, $"{name}: seized {items} item(s) and {gold} purse gold into {where}");
        }

        private int EmptyContainer(InventorySystem container)
        {
            _slotItems.Clear();
            IReadOnlyList<InventorySlot> slots = container.Items;
            for (int i = 0; i < slots.Count; i++)
            {
                ItemSO item = slots[i].Item;
                // Unity null: a deleted item asset. A real null makes the rules skip the slot.
                if (item == null)
                {
                    GameLog.Warn(TAG, $"{name}: {container.name} slot {i} holds a missing item — left in place");
                    item = null;
                }
                _slotItems.Add(item);
            }
            int moved = 0;
            foreach (int index in FactSeizureRules.PlanTakes<ItemSO>(_slotItems, _spareItems))
            {
                int count = container.Items[index].Count;
                ItemSO item = container.RemoveItem(index);
                if (item == null) continue;
                moved += count;
                Deliver(item, count, container.name);
            }
            return moved;
        }

        private void Deliver(ItemSO item, int count, string from)
        {
            if (_destination == null || item == null) return;
            int added = _destination.AddItems(item, count);
            if (added < count)
                GameLog.Warn(TAG, $"{name}: {_destination.name} took {added}/{count} × {item.name} from {from} — the rest is destroyed");
        }
    }
}
