using System;
using Game.Core;
using Game.Glossary;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One Glossary row (Slate list row, spec-glossary-tab): the name and, right-aligned, its word (DEAD / TRAINER /
    /// TRADER) in grey capitals. Hover = raised, picked = row-selected + the 6 px bone bar on the left.
    /// </summary>
    public class GlossaryRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string TAG = "[GlossaryRowUI]";

        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _wordText;
        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [Tooltip("The 6 px bone bar on the left of the picked row.")]
        [SerializeField] private GameObject _selectedBar;
        [SerializeField] private Color _normalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color _hoverColor = UiSlate.Raised;
        [SerializeField] private Color _selectedColor = UiSlate.RowSelected;

        private GlossaryEntrySO _entry;
        private Action<GlossaryEntrySO> _onPick;
        private bool _hovered;
        private bool _selected;

        public GlossaryEntrySO Entry => _entry;

        private void OnEnable()
        {
            if (_button != null) _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
        }

        /// <summary>False when the row could not be bound (missing references): the caller discards it.</summary>
        public bool Bind(GlossaryEntrySO entry, string word, Action<GlossaryEntrySO> onPick)
        {
            if (_nameText == null || _button == null)
            {
                GameLog.Warn(TAG, "_nameText or _button is not assigned.");
                return false;
            }
            _entry = entry;
            _onPick = onPick;
            _nameText.text = entry.DisplayName;
            if (_wordText != null)
            {
                _wordText.text = word ?? string.Empty;
                _wordText.gameObject.SetActive(!string.IsNullOrEmpty(word));
            }
            _hovered = false;
            _selected = false;
            UpdateColor();
            return true;
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            UpdateColor();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; UpdateColor(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; UpdateColor(); }

        private void HandleClick()
        {
            if (_entry != null) _onPick?.Invoke(_entry);
        }

        private void UpdateColor()
        {
            if (_selectedBar != null) _selectedBar.SetActive(_selected);
            if (_backgroundImage == null) return;
            _backgroundImage.color = _selected ? _selectedColor : _hovered ? _hoverColor : _normalColor;
        }
    }
}
