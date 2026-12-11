using System;
using Game.Core;
using Game.Factions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One Faction screen list row: emblem well, name and standing (spec-faction-6-faction-screen-and-stats-line).
    /// An undiscovered faction shows "? ? ?", an empty well and no standing. Hover + selected tint like the quest log rows.
    /// </summary>
    public class FactionRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string TAG = "[FactionRowUI]";

        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [Tooltip("Emblem inside the SlotWell frame; hidden when the faction has none or is undiscovered.")]
        [SerializeField] private Image _emblemImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _standingText;
        [SerializeField] private Color _normalColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);
        [SerializeField] private Color _hoverColor = new Color(0.30f, 0.30f, 0.30f, 0.9f);
        [SerializeField] private Color _selectedColor = new Color(0.35f, 0.30f, 0.18f, 0.95f);

        private FactionSO _faction;
        private Action<FactionSO> _onSelect;
        private bool _hovered;
        private bool _selected;

        public FactionSO Faction => _faction;

        private void Awake()
        {
            if (_button != null) _button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
        }

        /// <summary>Returns false when the row could not be bound (missing references): the caller discards it.</summary>
        public bool Bind(FactionCardModel card, Action<FactionSO> onSelect)
        {
            if (_button == null || _nameText == null) { GameLog.Warn(TAG, "_button / _nameText not assigned."); return false; }
            if (card == null) return false;

            // A refresh rebinds the same faction to the same row: keep the hover tint under a resting pointer.
            if (card.faction != _faction) _hovered = false;
            _faction = card.faction;
            _onSelect = onSelect;
            _nameText.text = card.name;
            if (_standingText != null) _standingText.text = card.discovered ? card.standingLabel : string.Empty;
            if (_emblemImage != null)
            {
                _emblemImage.sprite = card.discovered ? card.emblem : null;
                _emblemImage.enabled = _emblemImage.sprite != null;
            }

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

        private void HandleClick() => _onSelect?.Invoke(_faction);

        private void UpdateColor()
        {
            if (_backgroundImage == null) return;
            _backgroundImage.color = _selected ? _selectedColor : _hovered ? _hoverColor : _normalColor;
        }
    }
}
