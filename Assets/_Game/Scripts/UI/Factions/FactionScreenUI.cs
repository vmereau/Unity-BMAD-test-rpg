using System;
using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The Factions tab (O; spec-stats-skills-factions-slate-and-bone, UX pick 20B): one row per catalog faction in the
    /// slate column (emblem well, name, standing word — Shunned / Hostile in danger; undiscovered "? ? ?" greyed), the
    /// picked one as a page on the right. Cards come from <see cref="FactionScreenModel"/>, read live from
    /// <c>WorldStateManager.Factions</c>. Refreshes on open and, while open, on faction changes, any fact change (reveal /
    /// lore / relation facts) and a finished load (Restore raises nothing), coalesced to once per frame.
    /// </summary>
    public class FactionScreenUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[FactionScreenUI]";

        [Header("Column and page (built by HubTabsSlateLayoutBuilder)")]
        [SerializeField] private Transform _listRoot;
        [SerializeField] private HubListRowUI _rowPrefab;
        [SerializeField] private FactionPageUI _page;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Faction _onPlayerFactionChanged;
        [Tooltip("OnWorldFactChanged: reveal, lore and relation-switch facts.")]
        [SerializeField] private GameEventSO_Fact _onFactChanged;
        [Tooltip("OnLoadFinished: Restore raises no faction event.")]
        [SerializeField] private GameEventSO_Void _onLoadFinished;

        private HubListPool _pool;
        private List<FactionCardModel> _cards = new();
        private FactionSO _selected;
        private bool _refreshPending;
        private bool _warnedNoState;
        private bool _warnedNoList;
        private Action<HubListRowUI> _onPick;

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
            if (_page != null) _page.ScrollToTop(); // every open starts at the top of the page, as before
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
            _selected = faction;
            if (_pool != null) ApplySelection(); // before the first paint it is only stored; every open repaints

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
            Paint(FactionScreenModel.Build(state));
        }

        /// <summary>Fills the column and the page from <paramref name="cards"/>; public for the editor layout preview.</summary>
        public void Paint(List<FactionCardModel> cards)
        {
            _cards = cards ?? new List<FactionCardModel>();
            _onPick ??= HandlePick;
            _pool ??= new HubListPool(_listRoot, null, _rowPrefab);
            if (!_pool.IsUsable)
            {
                if (!_warnedNoList) GameLog.Warn(TAG, "_listRoot / _rowPrefab not assigned — no faction list");
                _warnedNoList = true;
            }
            else
            {
                _pool.Begin();
                foreach (var card in _cards)
                {
                    if (card == null) continue;
                    Color name = card.discovered ? UiSlate.Bone : UiSlate.Disabled;
                    Color word = FactionScreenModel.IsDanger(card.standing) ? UiSlate.Danger : UiSlate.TextSecond;
                    _pool.Row()?.Bind(card.faction, card.name, card.discovered ? card.standingLabel : null, name, word,
                        _onPick, card.discovered ? card.emblem : null);
                }
                _pool.End();
                if (_pool.MadeNew && _textScaleGroup != null) _textScaleGroup.Refresh();
            }
            ApplySelection();
        }

        private void HandlePick(HubListRowUI row)
        {
            if (row != null && row.Key is FactionSO faction) Select(faction);
        }

        private void ApplySelection()
        {
            FactionCardModel shown = null;
            foreach (var card in _cards)
                if (card != null && card.faction == _selected) { shown = card; break; }
            if (shown == null) shown = _cards.Find(c => c != null);
            _selected = shown?.faction;

            if (_pool != null)
                foreach (var row in _pool.Rows)
                    row.SetSelected(shown != null && ReferenceEquals(row.Key, shown.faction));

            if (_page == null) return;
            if (shown != null) _page.Show(shown);
            else _page.Hide();
        }
    }
}
