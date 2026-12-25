using Game.Core;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class InventoryDetailActions : MonoBehaviour
    {
        private const string TAG = "[InventoryDetailActions]";

        [SerializeField] private Button _dropButton;
        [SerializeField] private Button _useButton;
        [SerializeField] private Button _equipButton;
        [SerializeField] private Button _readButton;

        private static readonly EquipmentSlot[] AllSlots =
            (EquipmentSlot[])System.Enum.GetValues(typeof(EquipmentSlot));

        public void Bind(InventoryUI owner, int slotIndex, ItemSO item, EquipmentSystem equipmentSystem)
        {
            if (item == null)  { GameLog.Warn(TAG, "Bind: item is null");  return; }
            if (owner == null) { GameLog.Warn(TAG, "Bind: owner is null"); return; }
            ManageDropButton(owner, slotIndex, item, equipmentSystem);
            ManageReadButton(owner, slotIndex, item);
            ManageUseButton(owner, slotIndex, item);
            ManageEquipButton(item, equipmentSystem);
        }

        /// <summary>An equipped item selected on the paper doll: Drop (unequip + drop, hidden for quest items) / Unequip.</summary>
        public void BindForEquipmentSlot(InventoryUI owner, EquipmentSlot slot, ItemSO item, EquipmentSystem equipmentSystem)
        {
            if (item == null)  { GameLog.Warn(TAG, "BindForEquipmentSlot: item is null");  return; }
            if (owner == null) { GameLog.Warn(TAG, "BindForEquipmentSlot: owner is null"); return; }
            if (_useButton != null) _useButton.gameObject.SetActive(false);
            if (_readButton != null) _readButton.gameObject.SetActive(false);

            if (_dropButton != null)
            {
                _dropButton.onClick.RemoveAllListeners();
                bool canDrop = ItemSO.CanPlayerPart(item) && item.worldItemPrefab != null; // DropEquipped refuses otherwise
                _dropButton.gameObject.SetActive(canDrop);
                if (canDrop) _dropButton.onClick.AddListener(() => owner.DropEquipped(slot));
            }

            if (_equipButton != null)
            {
                _equipButton.onClick.RemoveAllListeners();
                _equipButton.gameObject.SetActive(true);
                var label = _equipButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = "Unequip";
                _equipButton.onClick.AddListener(() => { if (equipmentSystem != null) equipmentSystem.Unequip(slot); });
            }
        }

        private void ManageDropButton(InventoryUI owner, int slotIndex, ItemSO item, EquipmentSystem es)
        {
            if (_dropButton == null) return;
            _dropButton.onClick.RemoveAllListeners();

            bool canDrop = ItemSO.CanPlayerPart(item) && item.worldItemPrefab != null; // quest items can't be dropped; DropItem refuses without a prefab
            _dropButton.gameObject.SetActive(canDrop);
            if (canDrop) _dropButton.onClick.AddListener(() => owner.DropItem(slotIndex));
        }

        private void ManageReadButton(InventoryUI owner, int slotIndex, ItemSO item)
        {
            if (_readButton == null) return;
            _readButton.onClick.RemoveAllListeners();
            _readButton.gameObject.SetActive(item.IsReadable);
            if (item.IsReadable) _readButton.onClick.AddListener(() => owner.ReadItem(slotIndex));
        }

        private void ManageUseButton(InventoryUI owner, int slotIndex, ItemSO item)
        {
            if (_useButton == null) return;
            _useButton.onClick.RemoveAllListeners();

            if (item is not UsableItemSO usable) { _useButton.gameObject.SetActive(false); return; }

            _useButton.gameObject.SetActive(true);
            _useButton.interactable = usable.CanUse();
            _useButton.onClick.AddListener(() => owner.UseItem(slotIndex));
        }

        private void ManageEquipButton(ItemSO item, EquipmentSystem es)
        {
            if (_equipButton == null) return;
            _equipButton.onClick.RemoveAllListeners();

            if (item is not EquipableItemSO) { _equipButton.gameObject.SetActive(false); return; }

            _equipButton.gameObject.SetActive(true);
            bool isEquipped = es != null && es.IsEquipped(item);

            var label = _equipButton.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = isEquipped ? "Unequip" : "Equip";

            if (isEquipped)
                _equipButton.onClick.AddListener(() => OnUnequipClicked(item, es));
            else
                _equipButton.onClick.AddListener(() => OnEquipClicked(item, es));
        }

        private void OnEquipClicked(ItemSO item, EquipmentSystem es)
        {
            if (es == null) { GameLog.Warn(TAG, "OnEquipClicked: equipmentSystem is null"); return; }
            es.Equip(item);
        }

        private void OnUnequipClicked(ItemSO item, EquipmentSystem es)
        {
            if (es == null) return;
            foreach (var slot in AllSlots)
            {
                if (es.GetEquipped(slot) == item) { es.Unequip(slot); return; }
            }
        }
    }
}
