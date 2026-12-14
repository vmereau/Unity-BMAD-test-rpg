using UnityEngine;
using Game.Core;
using Game.Inventory;

namespace Game.UI
{
    public class ActionBarUI : MonoBehaviour
    {
        private const string TAG = "[Inventory]";

        [SerializeField] private ActionBarSystem _actionBarSystem;
        [SerializeField] private ActionBarSlotUI[] _slotUIs;
        [SerializeField] private InventorySystem _inventorySystem;
        [SerializeField] private GameEventSO_Int _onActionBarUsed;
        [SerializeField] private GameEventSO_Void _onInventoryChanged;
        [Tooltip("OnEquipmentChanged: re-highlights the equipped slots after any equip / unequip.")]
        [SerializeField] private GameEventSO_Void _onEquipmentChanged;

        private void Awake()
        {
            if (_actionBarSystem == null)
            {
                GameLog.Error(TAG, "ActionBarUI: _actionBarSystem is not assigned.");
                enabled = false;
                return;
            }
            if (_slotUIs == null || _slotUIs.Length != 6)
            {
                GameLog.Error(TAG, "ActionBarUI: _slotUIs must have exactly 6 elements.");
                enabled = false;
                return;
            }

            for (int i = 0; i < _slotUIs.Length; i++)
            {
                if (_slotUIs[i] != null)
                    _slotUIs[i].Initialize(i, this);
            }
        }

        private void OnEnable()
        {
            _onActionBarUsed?.AddListener(HandleActionBarUsed);
            _onInventoryChanged?.AddListener(HandleInventoryChanged);
            _onEquipmentChanged?.AddListener(HandleInventoryChanged);
        }

        private void OnDisable()
        {
            _onActionBarUsed?.RemoveListener(HandleActionBarUsed);
            _onInventoryChanged?.RemoveListener(HandleInventoryChanged);
            _onEquipmentChanged?.RemoveListener(HandleInventoryChanged);
        }

        private void HandleActionBarUsed(int _)
        {
            Refresh();
        }

        // Non-UI changes too (lockpick consumed by DoorSystem / ContainerSystem, pickups, loot).
        private void HandleInventoryChanged(bool _)
        {
            Refresh();
        }

        public void Refresh()
        {
            _actionBarSystem.ValidateSlots();
            for (int i = 0; i < 6; i++)
            {
                var data = _actionBarSystem.GetSlot(i);
                if (data == null)
                {
                    _slotUIs[i].BindEmpty(i);
                }
                else
                {
                    int stackCount = GetStackCount(data.Value.InventoryIndex, data.Value.Item);
                    _slotUIs[i].Bind(i, data.Value.Item, data.Value.InventoryIndex, stackCount,
                        _actionBarSystem.IsSlotEquipped(i));
                }
            }
        }

        private int GetStackCount(int invIndex, Game.Inventory.ItemSO item)
        {
            if (_inventorySystem == null) return 0;
            var items = _inventorySystem.Items;
            if (invIndex < 0 || invIndex >= items.Count) return 0;
            if (items[invIndex].Item != item) return 0;
            return items[invIndex].Count;
        }

        public void OnSlotClicked(int slotIndex)
        {
            _actionBarSystem.TryUseSlot(slotIndex);
        }

        public void OnInventorySlotDroppedOnActionBar(int inventorySlotIndex, Game.Inventory.ItemSO item, int actionBarSlotIndex)
        {
            _actionBarSystem.Assign(actionBarSlotIndex, inventorySlotIndex, item);
            Refresh();
        }

        /// <summary>
        /// Context menu "Put on quick bar" (spec-inventory-context-menu): binds <paramref name="item"/> to the slot,
        /// replacing what it held. <paramref name="inventoryIndex"/> = <see cref="ActionBarSystem.EQUIPPED_INDEX"/> for a
        /// worn item (paper doll).
        /// </summary>
        public void AssignFromMenu(int actionBarSlotIndex, int inventoryIndex, Game.Inventory.ItemSO item)
        {
            if (_actionBarSystem == null || item == null) return;
            _actionBarSystem.Assign(actionBarSlotIndex, inventoryIndex, item);
            _actionBarSystem.ValidateSlots(); // a worn item keeps EQUIPPED_INDEX, a listed one its first index
            Refresh();
        }

        /// <summary>What each of the six slots holds, for the context menu's submenu ("empty" when nothing).</summary>
        public string[] SlotHoldings()
        {
            var holdings = new string[ItemContextMenuRules.QUICK_BAR_SLOTS];
            for (int i = 0; i < holdings.Length; i++)
            {
                var data = _actionBarSystem != null ? _actionBarSystem.GetSlot(i) : null;
                holdings[i] = ItemContextMenuRules.SlotHolding(data.HasValue ? data.Value.Item : null);
            }
            return holdings;
        }

        public void OnActionBarSlotSwap(int fromSlot, int toSlot)
        {
            var fromData = _actionBarSystem.GetSlot(fromSlot);
            var toData = _actionBarSystem.GetSlot(toSlot);

            _actionBarSystem.ClearSlot(fromSlot);
            _actionBarSystem.ClearSlot(toSlot);

            if (toData != null)
                _actionBarSystem.Assign(fromSlot, toData.Value.InventoryIndex, toData.Value.Item);
            if (fromData != null)
                _actionBarSystem.Assign(toSlot, fromData.Value.InventoryIndex, fromData.Value.Item);

            Refresh();
        }

        public void OnActionBarSlotClearedByDragToInventory(int actionBarSlotIndex)
        {
            _actionBarSystem.ClearSlot(actionBarSlotIndex);
            Refresh();
        }
    }
}
