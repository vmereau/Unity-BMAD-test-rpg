using Game.Core;
using UnityEngine;

namespace Game.Quest
{
    [System.Serializable]
    public struct QuestStepRewardData
    {
        public QuestSO quest;
        public int stepIndex;
        public int xp; // total XP of every reward matching this step
    }

    /// <summary>
    /// Raised by PlayerRewards just before it pays a quest step's XP (spec-quest-progress-toast), so the quest toast
    /// can show the XP in place of the generic "Experience +N" toast. Consumed by NotificationToastUI.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Events/Quest Step Reward Event", fileName = "OnQuestStepRewarded")]
    public class GameEventSO_QuestStepReward : GameEventSO<QuestStepRewardData> { }
}
