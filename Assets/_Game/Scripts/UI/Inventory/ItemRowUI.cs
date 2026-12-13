using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One row of the inventory list (<c>InventoryRow.prefab</c>): icon, name with stack count and state badge,
    /// type, value. Click, double-click, right-click and drag come from <see cref="ItemSlotUI"/>;
    /// this class only fills the columns (<see cref="ItemRowRules"/>) and paints the selected / hover state.
    /// </summary>
    public class ItemRowUI : ItemSlotUI
    {
        [SerializeField] private TMP_Text _typeText;
        [SerializeField] private TMP_Text _valueText;
        [Tooltip("Lozenge glyph + word shown after the name (quest item). Hidden when the item has no badge.")]
        [SerializeField] private GameObject _badgeRoot;
        [SerializeField] private TMP_Text _badgeText;
        [Tooltip("The lozenge box of the badge; hidden while the row shows the plain \"in use\" word (crafting).")]
        [SerializeField] private GameObject _badgeGlyph;
        [Tooltip("6 px bone bar on the row's left edge, shown while selected.")]
        [SerializeField] private GameObject _selectedBar;

        private bool _selected;
        private bool _hovered;
        private bool _inUse;

        public override void Bind(ItemSO item, int index, int stackCount = 1)
        {
            _inUse = false; // before base.Bind, which repaints through SetSelected
            base.Bind(item, index, stackCount);

            if (NameText != null)
            {
                NameText.gameObject.SetActive(true); // the grid slot shows it on hover only
                NameText.text = ItemRowRules.Name(item, stackCount);
            }
            if (_typeText != null) _typeText.text = ItemRowRules.Type(item);
            if (_valueText != null) _valueText.text = ItemRowRules.Value(item);

            PaintBadge();
        }

        /// <summary>
        /// Crafting: the row is used by the picked recipe or lies in the pot — raised fill and the word "in use"
        /// in place of the badge (no lozenge). Call after Bind (Bind clears it).
        /// </summary>
        public void SetInUse(bool inUse)
        {
            _inUse = inUse;
            PaintBadge();
            Paint();
        }

        private void PaintBadge()
        {
            string badge = _inUse ? ItemRowRules.IN_USE_WORD : ItemRowRules.Badge(Item);
            if (_badgeRoot != null) _badgeRoot.SetActive(badge.Length > 0);
            if (_badgeText != null) _badgeText.text = badge;
            if (_badgeGlyph != null) _badgeGlyph.SetActive(!_inUse);
        }

        /// <summary>Value column shows the buy price instead of the sell value (trader's list). Call after Bind.</summary>
        public void ShowBuyValue()
        {
            if (_valueText != null) _valueText.text = ItemRowRules.BuyValue(Item);
        }

        public override void SetSelected(bool selected)
        {
            _selected = selected;
            Paint();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Paint();
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Paint();
        }

        private void Paint()
        {
            if (Background != null)
                Background.color = _selected ? UiSlate.RowSelected : _hovered || _inUse ? UiSlate.Raised : Color.clear;
            if (_selectedBar != null) _selectedBar.SetActive(_selected);
        }
    }
}
