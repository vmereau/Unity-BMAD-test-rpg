using Game.Core;
using UnityEngine;

namespace Game.Quest
{
    [System.Serializable]
    public struct QuestProgressData
    {
        public QuestSO quest;
        public int stepIndex;
        public int done;          // countable parts true (= total when stepCompleted)
        public int total;         // countable parts in the step (QuestProgressRules.IsCountable)
        public bool stepCompleted;
    }

    /// <summary>
    /// Raised by QuestEventsManager when a started quest's step gains a countable part or completes
    /// (spec-quest-progress-toast). Consumed by NotificationToastUI.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Events/Quest Progress Event", fileName = "OnQuestProgressed")]
    public class GameEventSO_QuestProgress : GameEventSO<QuestProgressData> { }
}
