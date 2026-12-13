using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// <see cref="IItemSlotContainer"/> adapter on the crafting screen's materials column (<c>PlayerSide</c>): a click picks the
    /// row (its card in the lane), a double-click fills the first empty well of the pot (Experiment only); no context menu,
    /// no reorder.
    /// </summary>
    public class CookingInventorySideUI : MonoBehaviour, IItemSlotContainer
    {
        private CookingUI _owner;

        private void Awake()
        {
            _owner = GetComponentInParent<CookingUI>();
        }

        public void SelectSlot(int slotIndex, IItemSlotContainer source) => _owner?.SelectMaterial(slotIndex);

        public void ShowContextMenu(int slotIndex, Vector2 screenPos, IItemSlotContainer source) { }

        public void PrimaryAction(int slotIndex, IItemSlotContainer source) => _owner?.SetIngredientFromInventory(slotIndex);

        public void SwapSlots(int fromIndex, int toIndex, IItemSlotContainer source) { }
    }
}
