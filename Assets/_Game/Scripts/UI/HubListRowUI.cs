using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One Slate list row of the Stats, Skills and Factions tabs (spec-stats-skills-factions-slate-and-bone, DESIGN list-row):
    /// an optional emblem well, the name, and a value or word on the right. A row bound with a pick callback is pickable
    /// (hover = raised, picked = row-selected + the 6 px bone bar); without one it is a plain name–value line.
    /// </summary>
    public class HubListRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string TAG = "[HubListRowUI]";

        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [Tooltip("The 6 px bone bar on the left of the picked row.")]
        [SerializeField] private GameObject _selectedBar;
        [Tooltip("Optional emblem inside a well (faction rows); hidden when the sprite is null.")]
        [SerializeField] private Image _icon;
        [Tooltip("Left shift of a sub-row's name (Slash / Blunt / Pierce under Defense).")]
        [SerializeField, Min(0f)] private float _subRowIndent = 28f;
        [SerializeField] private Color _normalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color _hoverColor = UiSlate.Raised;
        [SerializeField] private Color _selectedColor = UiSlate.RowSelected;

        private Action<HubListRowUI> _onPick;
        private Vector4? _nameMargin; // the prefab's own margin
        private bool _hovered;
        private bool _selected;

        /// <summary>What the row stands for (a stat, a skill, a faction), for the host's selection.</summary>
        public object Key { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        private void OnEnable()
        {
            if (_button != null) _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
            // uGUI sends no pointer-exit when a row is deactivated under the cursor.
            _hovered = false;
            UpdateColor();
        }

        /// <summary>False when the row could not be bound (missing references): it then hides itself and keeps no key.</summary>
        public bool Bind(object key, string name, string value, Color nameColor, Color valueColor,
            Action<HubListRowUI> onPick, Sprite icon = null, bool subRow = false)
        {
            if (_nameText == null)
            {
                GameLog.Warn(TAG, "_nameText is not assigned.");
                Key = null;
                _onPick = null;
                gameObject.SetActive(false);
                return false;
            }
            if (!Equals(key, Key)) _hovered = false; // a refresh rebinding the same key keeps the hover under a resting pointer
            Key = key;
            _onPick = onPick;
            _nameText.text = name ?? string.Empty;
            _nameText.color = nameColor;
            if (!_nameMargin.HasValue) _nameMargin = _nameText.margin;
            Vector4 margin = _nameMargin.Value;
            if (subRow) margin.x += _subRowIndent;
            _nameText.margin = margin; // rows are reused: a row that was a sub-row must lose its indent
            if (_valueText != null)
            {
                _valueText.text = value ?? string.Empty;
                _valueText.color = valueColor;
                _valueText.gameObject.SetActive(!string.IsNullOrEmpty(value));
            }
            if (_icon != null)
            {
                _icon.sprite = icon;
                _icon.enabled = icon != null;
            }
            if (_button != null) _button.interactable = onPick != null;
            if (_backgroundImage != null) _backgroundImage.raycastTarget = onPick != null;
            _selected = false;
            UpdateColor();
            return true;
        }

        /// <summary>Changes only the value text (a live vital), leaving key, colours and pick state alone.</summary>
        public void SetValue(string value)
        {
            if (_valueText == null || _valueText.text == value) return;
            _valueText.text = value ?? string.Empty;
            _valueText.gameObject.SetActive(!string.IsNullOrEmpty(value));
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            UpdateColor();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_onPick == null) return;
            _hovered = true;
            UpdateColor();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            UpdateColor();
        }

        private void HandleClick() => _onPick?.Invoke(this);

        private void UpdateColor()
        {
            if (_selectedBar != null) _selectedBar.SetActive(_selected);
            if (_backgroundImage == null) return;
            _backgroundImage.color = _selected ? _selectedColor : _hovered ? _hoverColor : _normalColor;
        }
    }
}
