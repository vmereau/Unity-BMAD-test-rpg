using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One row of the type menu of <see cref="InventoryFilterBarUI"/> (<c>InventoryFilterTab.prefab</c>): label and
    /// count; the picked type carries the bone bar of a selected list row; a type with no item is dimmed and
    /// ignores clicks. View only: the click is forwarded to the bar.
    /// </summary>
    public class InventoryFilterTabUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private GameObject _selectedBar;
        [Tooltip("Text alpha when the type holds no slot.")]
        [SerializeField, Range(0f, 1f)] private float _emptyAlpha = 0.42f;

        public ItemFilter Filter { get; private set; }

        private InventoryFilterBarUI _bar;
        private bool _isActive;
        private bool _isHovered;
        private bool _isEmpty;

        public void Init(InventoryFilterBarUI bar, ItemFilter filter)
        {
            _bar = bar;
            Filter = filter;
            if (_label != null) _label.text = ItemFilterRules.Label(filter);
            Repaint();
        }

        public void SetActive(bool active)
        {
            _isActive = active;
            Repaint();
        }

        public void SetCount(int count)
        {
            _isEmpty = count <= 0 && Filter != ItemFilter.All;
            float alpha = _isEmpty ? _emptyAlpha : 1f;
            if (_label != null) _label.alpha = alpha;
            if (_countText != null)
            {
                _countText.text = count.ToString();
                _countText.alpha = alpha;
            }
            Repaint();
        }

        private void Repaint()
        {
            if (_backgroundImage != null)
                _backgroundImage.color = _isActive ? UiSlate.RowSelected : _isHovered && !_isEmpty ? UiSlate.Raised : Color.clear;
            if (_selectedBar != null) _selectedBar.SetActive(_isActive);
        }

        // Closing the menu never delivers OnPointerExit — drop the hover state here.
        private void OnDisable()
        {
            _isHovered = false;
            Repaint();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            Repaint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            Repaint();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _isEmpty) return;
            _bar?.Select(Filter);
        }
    }
}
