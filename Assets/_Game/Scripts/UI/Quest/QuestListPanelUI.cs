using System;
using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public class QuestListPanelUI : MonoBehaviour
    {
        private const string TAG = "[QuestListPanelUI]";

        [SerializeField] private Transform _contentRoot;
        [SerializeField] private GameObject _questButtonPrefab;
        [Tooltip("Grey line shown when the picked word lists no quest (\"I have not written anything yet.\").")]
        [SerializeField] private GameObject _emptyLine;

        [Header("Words (In progress / Done / Failed): the open one is non-interactable and shows its ActiveBar child")]
        [SerializeField] private Button _tabStarted;
        [SerializeField] private Button _tabCompleted;
        [SerializeField] private Button _tabFailed;

        [Header("Word labels (count appended)")]
        [SerializeField] private TMP_Text _tabStartedLabel;
        [SerializeField] private TMP_Text _tabCompletedLabel;
        [SerializeField] private TMP_Text _tabFailedLabel;
        [SerializeField] private string _startedLabel   = "In progress";
        [SerializeField] private string _completedLabel = "Done";
        [SerializeField] private string _failedLabel    = "Failed";

        /// <summary>Raised after every refresh / tab switch / click with the selected quest (null = none visible).</summary>
        public event Action<QuestSO> SelectionChanged;

        private List<QuestSO> _allQuests;
        private QuestTab _activeTab = QuestTab.Started;
        private QuestSO _selected;
        private readonly List<QuestButtonUI> _buttons = new List<QuestButtonUI>();
        private readonly List<string> _paragraphs = new List<string>();

        private UnityAction _onTabStarted;
        private UnityAction _onTabCompleted;
        private UnityAction _onTabFailed;

        private void Awake()
        {
            _onTabStarted   = () => SwitchTab(QuestTab.Started);
            _onTabCompleted = () => SwitchTab(QuestTab.Completed);
            _onTabFailed    = () => SwitchTab(QuestTab.Failed);
        }

        private void OnEnable()
        {
            if (_tabStarted   != null) _tabStarted.onClick.AddListener(_onTabStarted);
            if (_tabCompleted != null) _tabCompleted.onClick.AddListener(_onTabCompleted);
            if (_tabFailed    != null) _tabFailed.onClick.AddListener(_onTabFailed);
        }

        private void OnDisable()
        {
            if (_tabStarted   != null) _tabStarted.onClick.RemoveListener(_onTabStarted);
            if (_tabCompleted != null) _tabCompleted.onClick.RemoveListener(_onTabCompleted);
            if (_tabFailed    != null) _tabFailed.onClick.RemoveListener(_onTabFailed);
        }

        public void Refresh(List<QuestSO> allQuests)
        {
            _allQuests = allQuests;
            RefreshButtons();
            UpdateTabStyles();
            UpdateTabCounts();
            EnsureSelection();
        }

        /// <summary>Selects <paramref name="quest"/> if it is in the visible list; ignored otherwise.</summary>
        public void Select(QuestSO quest)
        {
            if (quest == null || quest == _selected || _buttons.Find(b => b.Quest == quest) == null) return;
            _selected = quest;
            ApplySelection();
        }

        /// <summary>
        /// Switches to the word that lists <paramref name="quest"/> and selects it. A quest no word lists (not started) is
        /// ignored with a warning.
        /// </summary>
        public void Reveal(QuestSO quest)
        {
            if (quest == null) return;
            QuestTab? tab = IsInTab(quest, QuestTab.Started) ? QuestTab.Started
                : IsInTab(quest, QuestTab.Completed) ? QuestTab.Completed
                : IsInTab(quest, QuestTab.Failed) ? QuestTab.Failed
                : (QuestTab?)null;
            // Not listed (taken out of _allQuests, a stale Glossary bake): Select would ignore it and the word's first quest
            // would show instead, so stop with a warning.
            if (tab == null || _allQuests == null || !_allQuests.Contains(quest))
            {
                GameLog.Warn(TAG, $"Reveal: '{quest.name}' is not in the journal.");
                return;
            }
            if (tab.Value != _activeTab) SwitchTab(tab.Value);
            Select(quest);
            if (_selected != quest) GameLog.Warn(TAG, $"Reveal: '{quest.name}' has no row in the journal.");
        }

        private void SwitchTab(QuestTab tab)
        {
            _activeTab = tab;
            RefreshButtons();
            UpdateTabStyles();
            EnsureSelection();
        }

        // Keep the selected quest if still visible, otherwise fall back to the first row (or none)
        private void EnsureSelection()
        {
            if (_selected == null || _buttons.Find(b => b.Quest == _selected) == null)
                _selected = _buttons.Count > 0 ? _buttons[0].Quest : null;
            ApplySelection();
        }

        private void ApplySelection()
        {
            foreach (var btn in _buttons)
                btn.SetSelected(btn.Quest == _selected);
            SelectionChanged?.Invoke(_selected);
        }

        private void RefreshButtons()
        {
            _buttons.Clear();
            if (_contentRoot == null)       { GameLog.Warn(TAG, "_contentRoot is not assigned."); return; }
            if (_questButtonPrefab == null) { GameLog.Warn(TAG, "_questButtonPrefab is not assigned."); return; }

            foreach (Transform child in _contentRoot)
            {
                child.gameObject.SetActive(false); // out of the layout now; Destroy runs at end of frame
                Destroy(child.gameObject);
            }

            if (_allQuests == null) { UpdateEmptyLine(); return; }

            foreach (var quest in _allQuests)
            {
                if (!IsInTab(quest, _activeTab)) continue;

                var go  = Instantiate(_questButtonPrefab, _contentRoot);
                var btn = go.GetComponent<QuestButtonUI>();
                if (btn == null)
                {
                    GameLog.Error(TAG, $"_questButtonPrefab is missing QuestButtonUI component on '{go.name}'.");
                    Destroy(go);
                    continue;
                }
                if (!btn.Bind(quest, HasNewEntry(quest))) { Destroy(go); continue; }
                _buttons.Add(btn);
            }
            UpdateEmptyLine();
        }

        private void UpdateEmptyLine()
        {
            if (_emptyLine != null) _emptyLine.SetActive(_buttons.Count == 0);
        }

        // NEW ENTRY: more paragraphs than the player had seen when the journal was last closed.
        private bool HasNewEntry(QuestSO quest)
        {
            var wsm = WorldStateManager.Instance;
            if (wsm == null || string.IsNullOrEmpty(quest.questId)) return false;
            JournalPageModel.Paragraphs(quest, _paragraphs);
            return JournalPageModel.HasNewEntry(_paragraphs.Count, wsm.GetJournalSeen(quest.questId));
        }

        /// <summary>
        /// Tab filter. A quest that failed before it started is never listed: its offer just closed (a closed join
        /// chain, a dead quest giver, a side the player took against it).
        /// </summary>
        public static bool IsInTab(QuestSO quest, QuestTab tab)
        {
            if (quest == null) return false;
            return tab switch
            {
                QuestTab.Started   => quest.IsStarted && !quest.IsCompleted && !quest.IsFailed,
                QuestTab.Completed => quest.IsCompleted,
                QuestTab.Failed    => quest.IsFailed && quest.IsStarted,
                _                  => false
            };
        }

        private void UpdateTabCounts()
        {
            int started = 0, completed = 0, failed = 0;
            if (_allQuests != null)
            {
                foreach (var quest in _allQuests)
                {
                    if (IsInTab(quest, QuestTab.Started))   started++;
                    if (IsInTab(quest, QuestTab.Completed)) completed++;
                    if (IsInTab(quest, QuestTab.Failed))    failed++;
                }
            }
            if (_tabStartedLabel   != null) _tabStartedLabel.text   = $"{_startedLabel} ({started})";
            if (_tabCompletedLabel != null) _tabCompletedLabel.text = $"{_completedLabel} ({completed})";
            if (_tabFailedLabel    != null) _tabFailedLabel.text    = $"{_failedLabel} ({failed})";
        }

        private void UpdateTabStyles()
        {
            SetWordOpen(_tabStarted,   _activeTab == QuestTab.Started);
            SetWordOpen(_tabCompleted, _activeTab == QuestTab.Completed);
            SetWordOpen(_tabFailed,    _activeTab == QuestTab.Failed);
        }

        // The open word is the non-interactable one (bone through the button's disabled tint) over its 3 px bar.
        private static void SetWordOpen(Button word, bool open)
        {
            if (word == null) return;
            word.interactable = !open;
            var bar = word.transform.Find("ActiveBar");
            if (bar != null) bar.gameObject.SetActive(open);
        }
    }
}
