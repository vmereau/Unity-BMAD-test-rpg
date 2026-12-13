using System;
using System.Collections.Generic;
using Game.Core;
using Game.Glossary;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The Glossary tab (G; spec-glossary-tab, UX pick 16B): the column holds the words People · Places and the known
    /// entries under their headings; the page on the right shows the picked one. Only met people and found places are
    /// listed (<see cref="GlossaryModel.IsKnown"/>). An "Appears in" quest opens the Journal on it.
    /// </summary>
    public class GlossaryUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[GlossaryUI]";

        [SerializeField] private GlossaryCatalogSO _catalog;
        [Tooltip("Opens the Journal on an Appears-in quest.")]
        [SerializeField] private UIScreenManager _screenManager;
        [SerializeField] private GlossaryPageUI _page;

        [Header("Column")]
        [Tooltip("People · Places: the open one is non-interactable (bone through its disabled tint) over its ActiveBar child.")]
        [SerializeField] private Button _wordPeople;
        [SerializeField] private Button _wordPlaces;
        [SerializeField] private Transform _contentRoot;
        [SerializeField] private GlossaryRowUI _rowPrefab;
        [Tooltip("Group heading prefab: a TMP text on its root or a child.")]
        [SerializeField] private GameObject _headingPrefab;
        [Tooltip("Grey line shown when the picked word lists nothing (outside the content: the list destroys its children).")]
        [SerializeField] private TMP_Text _emptyLine;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        [Header("Event Channels")]
        [Tooltip("Any world fact change: someone met, somewhere found, a death, a later note unlocked.")]
        [SerializeField] private GameEventSO_Fact _onFactChanged;

        private GlossaryKind _kind = GlossaryKind.Person;
        private GlossaryEntrySO _selected;
        private bool _refreshPending;
        private bool _warnedProblems;
        private readonly List<GlossaryGroup> _groups = new List<GlossaryGroup>();
        private readonly List<GlossaryRowUI> _rows = new List<GlossaryRowUI>();
        private Func<Fact, bool> _getFact;
        private Func<QuestSO, bool> _isInJournal;
        private Action<GlossaryEntrySO> _onPick;
        private Action<QuestSO> _onOpenQuest;
        private UnityAction _onWordPeople;
        private UnityAction _onWordPlaces;

        private void Awake()
        {
            _getFact = fact => fact != null && WorldStateManager.Instance != null && WorldStateManager.Instance.GetFact(fact);
            _isInJournal = quest => QuestListPanelUI.IsInTab(quest, QuestTab.Started) ||
                                    QuestListPanelUI.IsInTab(quest, QuestTab.Completed) ||
                                    QuestListPanelUI.IsInTab(quest, QuestTab.Failed);
            _onPick = Select;
            _onOpenQuest = OpenQuest;
            _onWordPeople = () => SwitchKind(GlossaryKind.Person);
            _onWordPlaces = () => SwitchKind(GlossaryKind.Place);
        }

        private void OnEnable()
        {
            _onFactChanged?.AddListener(HandleFactChanged);
            if (_wordPeople != null) _wordPeople.onClick.AddListener(_onWordPeople);
            if (_wordPlaces != null) _wordPlaces.onClick.AddListener(_onWordPlaces);
        }

        private void OnDisable()
        {
            _onFactChanged?.RemoveListener(HandleFactChanged);
            if (_wordPeople != null) _wordPeople.onClick.RemoveListener(_onWordPeople);
            if (_wordPlaces != null) _wordPlaces.onClick.RemoveListener(_onWordPlaces);
        }

        public void OnScreenOpen()
        {
            CursorManager.Unlock(); // first: OnScreenClose locks it again even when the tab has nothing to show
            if (_catalog == null) { GameLog.Warn(TAG, "_catalog is not assigned."); return; }
            WarnProblems();
            Refresh();
            GameLog.Info(TAG, "Glossary opened");
        }

        public void OnScreenClose()
        {
            if (_page != null) _page.Hide();
            CursorManager.Lock();
            GameLog.Info(TAG, "Glossary closed");
        }

        private void LateUpdate()
        {
            if (_refreshPending) Refresh();
        }

        private void HandleFactChanged(FactData _) => _refreshPending = true;

        private void SwitchKind(GlossaryKind kind)
        {
            _kind = kind;
            Refresh();
        }

        private void Select(GlossaryEntrySO entry)
        {
            _selected = entry;
            ApplySelection();
        }

        private void OpenQuest(QuestSO quest)
        {
            if (_screenManager == null) { GameLog.Warn(TAG, "_screenManager is not assigned — cannot open the Journal."); return; }
            _screenManager.OpenJournal(quest);
        }

        private void Refresh()
        {
            _refreshPending = false;
            UpdateWords();
            RebuildList();
            // Keep the pick while it is still listed, else the first row (or none).
            if (_selected == null || _rows.Find(r => r.Entry == _selected) == null)
                _selected = _rows.Count > 0 ? _rows[0].Entry : null;
            ApplySelection();
        }

        private void RebuildList()
        {
            _rows.Clear();
            if (_contentRoot == null || _rowPrefab == null || _headingPrefab == null)
            {
                GameLog.Warn(TAG, "_contentRoot, _rowPrefab or _headingPrefab is not assigned.");
                return;
            }
            foreach (Transform child in _contentRoot)
            {
                child.gameObject.SetActive(false); // out of the layout now; Destroy runs at end of frame
                Destroy(child.gameObject);
            }

            if (_catalog != null) GlossaryModel.Groups(_catalog.Entries(_kind), _getFact, _groups);
            else _groups.Clear();
            foreach (var group in _groups)
            {
                var heading = Instantiate(_headingPrefab, _contentRoot);
                var headingText = heading.GetComponentInChildren<TMP_Text>(true);
                if (headingText != null) headingText.text = group.Heading;
                foreach (var entry in group.Entries)
                {
                    var row = Instantiate(_rowPrefab, _contentRoot);
                    string word = GlossaryModel.RowWord(GlossaryModel.IsDead(entry, _getFact), entry.IsTrainer, entry.IsTrader);
                    if (!row.Bind(entry, word, _onPick)) { Destroy(row.gameObject); continue; }
                    _rows.Add(row);
                }
            }
            if (_emptyLine != null)
            {
                _emptyLine.text = GlossaryModel.EmptyLine(_kind);
                _emptyLine.gameObject.SetActive(_rows.Count == 0);
            }
            if (_textScaleGroup != null) _textScaleGroup.Refresh(); // headings added after OnEnable
        }

        private void ApplySelection()
        {
            foreach (var row in _rows) row.SetSelected(row.Entry == _selected);
            if (_page == null) return;
            if (_selected != null) _page.Show(_selected, _getFact, _isInJournal, _onOpenQuest);
            else _page.Hide();
        }

        private void UpdateWords()
        {
            SetWordOpen(_wordPeople, _kind == GlossaryKind.Person);
            SetWordOpen(_wordPlaces, _kind == GlossaryKind.Place);
        }

        private static void SetWordOpen(Button word, bool open)
        {
            if (word == null) return;
            word.interactable = !open;
            var bar = word.transform.Find("ActiveBar");
            if (bar != null) bar.gameObject.SetActive(open);
        }

        // An incomplete entry is never listed: say so once per session, by name.
        private void WarnProblems()
        {
            if (_warnedProblems || _catalog == null) return;
            _warnedProblems = true;
            foreach (var kind in new[] { GlossaryKind.Person, GlossaryKind.Place })
                foreach (var entry in _catalog.Entries(kind))
                {
                    if (entry == null) { GameLog.Warn(TAG, "The catalog holds an empty slot."); continue; }
                    string problem = entry.Problem();
                    if (problem != null) GameLog.Warn(TAG, $"{entry.name} is never listed: {problem}");
                }
        }
    }
}
