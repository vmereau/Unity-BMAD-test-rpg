using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One save row (SaveSlotEntry.prefab, save row 27C): the capture of the moment of saving in a 112 × 63 well (empty
    /// well without one), the slot name in heading capitals, then region · level · date · played. A click picks the row
    /// (its verbs appear on it), a double-click runs the primary verb. Hover = raised, picked = row-selected + bone bar.
    /// Built and bound by <see cref="SaveSlotListUI"/>, which owns the picture texture.
    /// </summary>
    public class SaveSlotEntryUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _fill;
        [SerializeField] private GameObject _bar;
        [SerializeField] private RawImage _thumbnail;
        [SerializeField] private TMP_Text _labelText;
        [SerializeField] private TMP_Text _detailsText;
        [SerializeField] private GameObject _verbs;
        [SerializeField] private Button _primaryButton;
        [SerializeField] private TMP_Text _primaryLabel;
        [SerializeField] private Button _deleteButton;

        private Action _onPick;
        private Action _onPrimary;
        private Action _onDelete;
        private bool _hasPrimary;
        private bool _hasDelete;
        private bool _picked;
        private bool _hovered;

        public string SlotId { get; private set; }

        private void Awake()
        {
            if (_primaryButton != null) _primaryButton.onClick.AddListener(() => _onPrimary?.Invoke());
            if (_deleteButton != null) _deleteButton.onClick.AddListener(() => _onDelete?.Invoke());
        }

        private void OnDisable() => _hovered = false;

        /// <param name="primaryVerb">"Load" / "Save" shown on the picked row, or null for none (empty slot in Load mode).</param>
        /// <param name="thumbnail">The save's picture (owned by the list), or null for an empty well.</param>
        public void Bind(string slotId, string label, string details, bool detailsMuted, Texture thumbnail,
                         string primaryVerb, bool showDelete, Action onPick, Action onPrimary, Action onDelete)
        {
            SlotId = slotId;
            _onPick = onPick;
            _onPrimary = onPrimary;
            _onDelete = onDelete;
            _hasPrimary = !string.IsNullOrEmpty(primaryVerb);
            _hasDelete = showDelete;

            if (_labelText != null) _labelText.text = label;
            if (_detailsText != null)
            {
                _detailsText.text = details;
                _detailsText.fontStyle = detailsMuted ? FontStyles.Italic : FontStyles.Normal;
                _detailsText.overflowMode = UiSlate.EllipsisCut(_detailsText); // "…" only when upright
            }
            if (_thumbnail != null)
            {
                _thumbnail.texture = thumbnail;
                _thumbnail.gameObject.SetActive(thumbnail != null);
            }
            if (_primaryLabel != null && _hasPrimary) _primaryLabel.text = primaryVerb;
            Paint();
        }

        public void SetPicked(bool picked)
        {
            _picked = picked;
            Paint();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            // A click on a verb button reaches the button, not the row (the button is the raycast hit).
            if (eventData.clickCount == 2 && _picked && _hasPrimary) { _onPrimary?.Invoke(); return; }
            _onPick?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; Paint(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; Paint(); }

        private void Paint()
        {
            if (_fill != null) _fill.color = _picked ? UiSlate.RowSelected : _hovered ? UiSlate.Raised : Color.clear;
            if (_bar != null) _bar.SetActive(_picked);
            bool verbs = _picked && (_hasPrimary || _hasDelete);
            if (_verbs != null) _verbs.SetActive(verbs);
            if (_primaryButton != null) _primaryButton.gameObject.SetActive(verbs && _hasPrimary);
            if (_deleteButton != null) _deleteButton.gameObject.SetActive(verbs && _hasDelete);
        }
    }
}
