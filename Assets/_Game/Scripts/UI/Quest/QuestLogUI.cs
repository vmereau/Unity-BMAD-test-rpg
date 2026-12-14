using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The Journal tab (J; spec-journal-tab-and-seven-tab-hub): the column of quests under In progress / Done / Failed and
    /// the diary page of the picked quest. Closing it stores every quest's paragraph count as seen
    /// (<see cref="WorldStateManager.MarkJournalSeen"/>), which clears the NEW ENTRY marks.
    /// </summary>
    public class QuestLogUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[QuestLogUI]";

        [SerializeField] private List<QuestSO> _allQuests = new List<QuestSO>();
        [SerializeField] private QuestListPanelUI _listPanel;
        [SerializeField] private QuestInfoPanelUI _infoPanel;

        /// <summary>Every quest the journal lists (read by the playtest note recorder).</summary>
        public IReadOnlyList<QuestSO> AllQuests => _allQuests;

        [Header("Event Channels (optional — for live refresh)")]
        [SerializeField] private GameEventSO_Quest _onQuestStarted;
        [SerializeField] private GameEventSO_Quest _onQuestCompleted;
        [SerializeField] private GameEventSO_Quest _onQuestFailed;
        [Tooltip("Any world fact change — refreshes parts / steps that raise no quest event.")]
        [SerializeField] private GameEventSO_Fact _onFactChanged;

        private bool _refreshPending;
        private bool _warnedEmptyId;

        private void OnEnable()
        {
            _onQuestStarted?.AddListener(HandleQuestStateChanged);
            _onQuestCompleted?.AddListener(HandleQuestStateChanged);
            _onQuestFailed?.AddListener(HandleQuestStateChanged);
            _onFactChanged?.AddListener(HandleFactChanged);
            if (_listPanel != null) _listPanel.SelectionChanged += HandleSelectionChanged;
        }

        private void OnDisable()
        {
            _onQuestStarted?.RemoveListener(HandleQuestStateChanged);
            _onQuestCompleted?.RemoveListener(HandleQuestStateChanged);
            _onQuestFailed?.RemoveListener(HandleQuestStateChanged);
            _onFactChanged?.RemoveListener(HandleFactChanged);
            if (_listPanel != null) _listPanel.SelectionChanged -= HandleSelectionChanged;
        }

        public void OnScreenOpen()
        {
            if (_listPanel == null) { GameLog.Warn(TAG, "_listPanel is not assigned."); return; }
            if (_infoPanel == null) { GameLog.Warn(TAG, "_infoPanel is not assigned."); return; }
            CursorManager.Unlock();
            // A save made before the seen counts existed: take what is written now as seen (no marks after the load).
            if (WorldStateManager.Instance != null && WorldStateManager.Instance.JournalSeenUnknown) MarkAllSeen();
            RefreshList(); // auto-selects → HandleSelectionChanged shows the quest or the empty state
            GameLog.Info(TAG, "Journal opened");
        }

        public void OnScreenClose()
        {
            MarkAllSeen();
            if (_infoPanel != null) _infoPanel.Hide();
            CursorManager.Lock();
            GameLog.Info(TAG, "Journal closed");
        }

        // Every quest's paragraphs count as read once the journal closes (NEW ENTRY = gained since then).
        private void MarkAllSeen()
        {
            var wsm = WorldStateManager.Instance;
            if (wsm == null || _allQuests == null) return;
            foreach (var quest in _allQuests)
            {
                if (quest == null) continue;
                if (string.IsNullOrEmpty(quest.questId))
                {
                    if (!_warnedEmptyId) GameLog.Warn(TAG, $"Quest '{quest.name}' has no questId — it is never marked NEW ENTRY.");
                    _warnedEmptyId = true;
                    continue;
                }
                wsm.MarkJournalSeen(quest.questId, JournalPageModel.ParagraphCount(quest));
            }
        }

        public void SelectQuest(QuestSO quest)
        {
            if (_listPanel == null) { GameLog.Warn(TAG, "_listPanel is not assigned."); return; }
            _listPanel.Select(quest);
        }

        /// <summary>Shows <paramref name="quest"/>: switches to the word that lists it, then picks it (Glossary "Appears in").</summary>
        public void ShowQuest(QuestSO quest)
        {
            if (_listPanel == null) { GameLog.Warn(TAG, "_listPanel is not assigned."); return; }
            _listPanel.Reveal(quest);
        }

        // Coalesces bursts of fact / quest events (e.g. several kills in one frame) into one rebuild
        private void LateUpdate()
        {
            if (_refreshPending) RefreshList();
        }

        private void HandleSelectionChanged(QuestSO quest)
        {
            if (_infoPanel == null) return;
            if (quest != null) _infoPanel.Show(quest);
            else               _infoPanel.Hide();
        }

        private void HandleQuestStateChanged(QuestSO _) => _refreshPending = true;
        private void HandleFactChanged(FactData _) => _refreshPending = true;

        private void RefreshList()
        {
            _refreshPending = false;
            if (_listPanel == null) return;
            _listPanel.Refresh(_allQuests);
        }
    }
}
