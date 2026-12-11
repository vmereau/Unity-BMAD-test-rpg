using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Factions tab (spec-faction-6-faction-screen-and-stats-line): one list row per catalog faction on the left, the
    /// selected card's details on the right. Cards come from <see cref="FactionScreenModel"/>, read live from
    /// <c>WorldStateManager.Factions</c>. Refreshes on open and, while open, on faction changes, any fact change (reveal /
    /// lore / relation facts) and a finished load (Restore raises nothing), coalesced to once per frame.
    /// </summary>
    public class FactionScreenUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[FactionScreenUI]";

        [Header("List")]
        [SerializeField] private Transform _listRoot;
        [SerializeField] private FactionRowUI _rowPrefab;

        [Header("Details")]
        [Tooltip("Emblem inside the SlotWell frame; hidden when the faction has none or is undiscovered.")]
        [SerializeField] private Image _emblemImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _standingText;
        [Tooltip("Rank lines, Shunned cause / fix and lore entries (rich text).")]
        [SerializeField] private TMP_Text _detailsText;
        [SerializeField] private ScrollRect _detailsScroll;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Faction _onPlayerFactionChanged;
        [Tooltip("OnWorldFactChanged: reveal, lore and relation-switch facts.")]
        [SerializeField] private GameEventSO_Fact _onFactChanged;
        [Tooltip("OnLoadFinished: Restore raises no faction event.")]
        [SerializeField] private GameEventSO_Void _onLoadFinished;

        private readonly List<FactionRowUI> _rows = new();
        private List<FactionCardModel> _cards = new();
        private FactionSO _selected;
        private bool _refreshPending;
        private bool _warnedNoState;
        private bool _warnedNoList;

        private void OnEnable()
        {
            _onPlayerFactionChanged?.AddListener(HandleFactionChanged);
            _onFactChanged?.AddListener(HandleFactChanged);
            _onLoadFinished?.AddListener(HandleLoadFinished);
        }

        private void OnDisable()
        {
            _onPlayerFactionChanged?.RemoveListener(HandleFactionChanged);
            _onFactChanged?.RemoveListener(HandleFactChanged);
            _onLoadFinished?.RemoveListener(HandleLoadFinished);
        }

        public void OnScreenOpen()
        {
            CursorManager.Unlock();
            Refresh();
            if (_detailsScroll != null) _detailsScroll.verticalNormalizedPosition = 1f;
            GameLog.Info(TAG, "Factions opened");
        }

        public void OnScreenClose()
        {
            _refreshPending = false;
            CursorManager.Lock();
            GameLog.Info(TAG, "Factions closed");
        }

        /// <summary>Selects <paramref name="faction"/> (kept for the next open when the tab is closed).</summary>
        public void Select(FactionSO faction)
        {
            bool changed = _selected != faction;
            _selected = faction;
            if (!isActiveAndEnabled) return;
            ApplySelection();
            if (changed && _detailsScroll != null) _detailsScroll.verticalNormalizedPosition = 1f;
        }

        private void LateUpdate()
        {
            if (_refreshPending) Refresh();
        }

        private void HandleFactionChanged(FactionSO _) => _refreshPending = true;
        private void HandleFactChanged(FactData _) => _refreshPending = true;
        private void HandleLoadFinished(bool _) => _refreshPending = true;

        private void Refresh()
        {
            _refreshPending = false;
            var state = WorldStateManager.Instance != null ? WorldStateManager.Instance.Factions : null;
            if (state?.Catalog == null && !_warnedNoState)
            {
                _warnedNoState = true;
                GameLog.Warn(TAG, "No WorldStateManager or faction catalog — the Factions tab is empty");
            }

            _cards = FactionScreenModel.Build(state);
            RebuildRows();
            ApplySelection();
        }

        private void RebuildRows()
        {
            if (_listRoot == null || _rowPrefab == null)
            {
                if (!_warnedNoList) GameLog.Warn(TAG, "_listRoot / _rowPrefab not assigned — no faction list");
                _warnedNoList = true;
                return;
            }

            // Reuse rows: a refresh while open must not churn GameObjects.
            while (_rows.Count < _cards.Count)
                _rows.Add(Instantiate(_rowPrefab, _listRoot));
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < _cards.Count && _rows[i].Bind(_cards[i], Select);
                _rows[i].gameObject.SetActive(used);
            }
        }

        private void ApplySelection()
        {
            FactionCardModel shown = null;
            foreach (var card in _cards)
                if (card.faction == _selected) { shown = card; break; }
            if (shown == null && _cards.Count > 0) shown = _cards[0];
            _selected = shown?.faction;

            for (int i = 0; i < _rows.Count && i < _cards.Count; i++)
                _rows[i].SetSelected(_cards[i] == shown);

            ShowDetails(shown);
        }

        private void ShowDetails(FactionCardModel card)
        {
            if (_nameText != null) _nameText.text = card?.name ?? string.Empty;
            if (_standingText != null) _standingText.text = card != null && card.discovered ? card.standingLabel : string.Empty;
            if (_detailsText != null) _detailsText.text = FactionScreenModel.DetailsText(card);
            if (_emblemImage != null)
            {
                _emblemImage.sprite = card != null && card.discovered ? card.emblem : null;
                _emblemImage.enabled = _emblemImage.sprite != null;
            }
        }
    }
}
