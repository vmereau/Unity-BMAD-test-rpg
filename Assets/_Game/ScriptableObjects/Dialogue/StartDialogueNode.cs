using Game.Core;
using Game.NPC;
using Game.Quest;
using UnityEngine;

namespace Game.Dialogue
{
    [CreateAssetMenu(menuName = "Game/Dialogue/Start Node", fileName = "Start_")]
    public class StartDialogueNode : DialogueNode
    {
        [Tooltip("Fact asset used to track and check played state in WorldStateManager")]
        public DialogueFact dialogueFact;

        [Header("While shunned (spec-faction-4-shunned-behavior)")]
        [Tooltip("Whether this topic stays reachable while a faction of the NPC shuns the player. Hidden = brushed off " +
                 "with the rest; StoryCritical = always; QuestInProgress = while Shunned Quest is in progress (not a " +
                 "rival's join chain); FineTopic = only on the authority NPC of a faction the player owes a fine " +
                 "to (earned Shunned), and hidden from everyone otherwise.")]
        public ShunnedAccess shunnedAccess = ShunnedAccess.Hidden;

        [Tooltip("QuestInProgress only: the quest this topic belongs to.")]
        public QuestSO shunnedQuest;

#if UNITY_EDITOR
        private const string TAG = "[Dialogue]";

        protected override void OnValidate()
        {
            base.OnValidate();
            if (shunnedAccess == ShunnedAccess.QuestInProgress && shunnedQuest == null)
                GameLog.Warn(TAG,$"'{name}': shunned access QuestInProgress needs a Shunned Quest — the topic stays hidden while shunned");
        }
#endif
    }
}
