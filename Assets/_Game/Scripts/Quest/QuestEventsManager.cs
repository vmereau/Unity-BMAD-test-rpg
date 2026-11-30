using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Quest
{
    /// <summary>
    /// Monitors registered quests for state transitions (started, completed, failed)
    /// by reacting to world fact changes. Fires GameEventSO_Quest channels on each transition.
    /// Attach to a standalone QuestEventsManager GameObject in the scene.
    /// </summary>
    public class QuestEventsManager : MonoBehaviour
    {
        private const string TAG = "[QuestEvents]";

        [SerializeField] private List<QuestSO> _quests = new List<QuestSO>();
        [SerializeField] private GameEventSO_Fact onFactChanged;

        [Header("Output Event Channels")]
        [SerializeField] private GameEventSO_Quest _onQuestStarted;
        [SerializeField] private GameEventSO_Quest _onQuestCompleted;
        [SerializeField] private GameEventSO_Quest _onQuestFailed;
        [SerializeField] private GameEventSO_QuestStep _onQuestStepCompleted;
        [Tooltip("Progress toast feed: a step's countable parts went up, or the step completed (spec-quest-progress-toast).")]
        [SerializeField] private GameEventSO_QuestProgress _onQuestProgressed;

        private readonly Dictionary<QuestSO, QuestReportedState> _lastState
            = new Dictionary<QuestSO, QuestReportedState>();
        private readonly Dictionary<QuestSO, int[]> _lastPartsDone = new Dictionary<QuestSO, int[]>(); // highest counts reached
        private readonly List<QuestEventEntry> _events = new List<QuestEventEntry>();
        private readonly List<QuestProgressEntry> _progress = new List<QuestProgressEntry>();
        private bool _evaluating;
        private bool _dirty; // a fact changed while events were being raised: evaluate again once they are done

        private void Awake()
        {
            if (_onQuestProgressed == null)
                GameLog.Warn(TAG, "OnQuestProgressed not assigned — no quest progress toasts");
        }

        private void Start() => ReseedState();

        /// <summary>
        /// Re-reads every quest's reported state without firing events. Called on start and after a save is
        /// loaded, so the next real fact change doesn't raise stale started / completed events.
        /// </summary>
        public void ReseedState()
        {
            _lastState.Clear();
            _lastPartsDone.Clear();
            foreach (var quest in _quests)
            {
                if (quest == null) continue;
                if (quest.startPart.fact == null)
                    GameLog.Warn(TAG, $"Quest '{quest.title}' has no start fact — it never starts, so it raises no step / completed / failed event");
                _lastState[quest] = ReadReportedState(quest, default);
                _lastPartsDone[quest] = ReadPartsDone(quest);
            }
        }

        // Countable step parts (QuestProgressRules.IsCountable) whose fact is currently true, per step.
        private static int[] ReadPartsDone(QuestSO quest)
        {
            int count = quest.steps?.Count ?? 0;
            var done = new int[count];
            var wsm = WorldStateManager.Instance;
            if (wsm == null) return done;
            for (int i = 0; i < count; i++)
            {
                var parts = quest.steps[i].parts;
                if (parts == null) continue;
                foreach (var part in parts)
                    if (QuestProgressRules.IsCountable(quest, part.fact) && wsm.GetFact(part.fact)) done[i]++;
            }
            return done;
        }


        // Completed, failed and steps only count once the quest is started (spec-quest-events-start-guard).
        // A quest already reported as started stays started (prev).
        private static QuestReportedState ReadReportedState(QuestSO quest, in QuestReportedState prev)
        {
            int count = quest.steps?.Count ?? 0;
            var steps = count == 0 ? System.Array.Empty<bool>() : new bool[count];
            for (int i = 0; i < count; i++)
                steps[i] = quest.IsStepCompleted(i);
            return QuestEventRules.Report(prev, quest.IsStarted, quest.IsCompleted, quest.IsFailed, steps);
        }

        private void OnEnable()
        {
            if (onFactChanged == null)
            {
                GameLog.Warn(TAG, "OnWorldFactChanged not assigned — QuestEventsManager will not respond to fact changes");
                return;
            }
            onFactChanged.AddListener(HandleWorldFactChanged);
        }

        private void OnDisable()
        {
            if (onFactChanged == null) return;
            onFactChanged.RemoveListener(HandleWorldFactChanged);
        }

        private void HandleWorldFactChanged(FactData _)
        {
            // A listener setting a fact while events are raised re-enters here: run that evaluation after the current
            // one, so every quest's events keep their order (started → steps → completed → failed).
            if (_evaluating) { _dirty = true; return; }
            _evaluating = true;
            try
            {
                do
                {
                    _dirty = false;
                    foreach (var quest in _quests)
                    {
                        if (quest == null) continue;
                        EvaluateQuest(quest);
                    }
                } while (_dirty);
            }
            finally { _evaluating = false; }
        }

        private void EvaluateQuest(QuestSO quest)
        {
            if (!_lastState.TryGetValue(quest, out var prev))
            {
                // Quest not yet tracked — seed snapshot without firing events.
                _lastState[quest] = ReadReportedState(quest, default);
                _lastPartsDone[quest] = ReadPartsDone(quest);
                return;
            }
            QuestReportedState now = ReadReportedState(quest, prev);
            _lastState[quest] = now;
            _lastPartsDone.TryGetValue(quest, out var prevDone);
            int[] nowDone = ReadPartsDone(quest);
            _lastPartsDone[quest] = QuestProgressRules.HighWater(prevDone, nowDone);

            _events.Clear();
            QuestEventRules.Transitions(prev, now, _events);
            _progress.Clear();
            // Totals are recomputed (cheap) so edits to the quest in Play mode never leave a stale "k/n".
            QuestProgressRules.Progress(prev, now, prevDone, nowDone, QuestProgressRules.CountableTotals(quest), _progress);

            // A completed step's entry goes right before its StepCompleted, so PlayerRewards can attach the step's XP to
            // a toast that already exists. Open-step entries follow the step events: they never share an evaluation with
            // Started, Completed or Failed (QuestProgressRules.Progress), so the raise order is unchanged.
            foreach (var e in _events)
            {
                switch (e.kind)
                {
                    case QuestEventKind.Started:
                        GameLog.Info(TAG, $"Quest started: '{quest.title}'");
                        _onQuestStarted?.Raise(quest);
                        break;
                    case QuestEventKind.StepCompleted:
                        GameLog.Info(TAG, $"Quest step completed: '{quest.title}' step [{e.stepIndex}] '{quest.steps[e.stepIndex].title}'");
                        foreach (var p in _progress)
                            if (p.stepCompleted && p.stepIndex == e.stepIndex) RaiseProgress(quest, p);
                        _onQuestStepCompleted?.Raise(new QuestStepData { quest = quest, stepIndex = e.stepIndex });
                        break;
                    case QuestEventKind.Completed:
                        GameLog.Info(TAG, $"Quest completed: '{quest.title}'");
                        _onQuestCompleted?.Raise(quest);
                        break;
                    case QuestEventKind.Failed:
                        GameLog.Info(TAG, $"Quest failed: '{quest.title}'");
                        _onQuestFailed?.Raise(quest);
                        break;
                }
            }

            foreach (var p in _progress)
                if (!p.stepCompleted) RaiseProgress(quest, p);
        }

        private void RaiseProgress(QuestSO quest, in QuestProgressEntry p)
        {
            if (_onQuestProgressed == null) return;
            _onQuestProgressed.Raise(new QuestProgressData
            {
                quest = quest, stepIndex = p.stepIndex, done = p.done, total = p.total, stepCompleted = p.stepCompleted
            });
        }
    }
}
