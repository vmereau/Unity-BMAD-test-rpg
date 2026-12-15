using Game.Player;
using Game.Progression;
using UnityEngine;

namespace Game.Dialogue
{
    public enum TeachingType { SkillBased, StatBased }

    /// <summary>Costs of a teach choice the player can't currently meet (flags).</summary>
    [System.Flags]
    public enum TeachCostShortfall
    {
        None = 0,
        Gold = 1 << 0,
        LearningPoints = 1 << 1,
        Stats = 1 << 2,
        /// <summary>Another skill must be learned first (<c>SkillSO.skillRequirements</c>).</summary>
        Skills = 1 << 3,
    }

    [System.Serializable]
    public class TeachChoiceOption : ChoiceOption
    {
        // Note: no [Header] attributes here — TeachChoiceOptionDrawer controls all rendering.
        // Headers on fields drawn via EditorGUI.PropertyField with a fixed-height rect cause
        // the header label to overflow into the next field's rect.

        [Tooltip("Select SkillBased to teach a skill; StatBased to upgrade a stat.")]
        public TeachingType teachingType;

        // goldCost (gold deducted on selection, 0 = free) is inherited from ChoiceOption and prices SkillBased choices
        // only: a StatBased choice takes its LP and gold from the stat training curve (StatTraining.Quote).

        [Tooltip("If set, this choice calls PlayerSkills.LearnSkill(). Visible only when teachingType = SkillBased.")]
        public SkillSO skill;
        [Tooltip("Stat to upgrade. Visible only when teachingType = StatBased.")]
        public StatType statToUpgrade;
        [Tooltip("Points added to the stat. Each one is priced by the training curve at the current base stat. Visible only when teachingType = StatBased.")]
        [Min(1)] public int statPoints = 1;
        [Tooltip("Training never raises the BASE stat (no equipment bonuses) past this value: only the points left are sold, and at the cap training is denied (nothing consumed). 0 = no cap. Visible only when teachingType = StatBased.")]
        public int limitStat;
        [Tooltip("Prices this choice with another curve than ProgressionConfig's default (e.g. a special trainer who takes no gold). Null = default. Visible only when teachingType = StatBased.")]
        public StatTrainingCurveSO trainingCurveOverride;

        [Tooltip("Node to advance to when teaching executes successfully.")]
        public DialogueNode confirmNextNode;
        [Tooltip("Node to advance to when player stat is at the limit (no cost consumed). Visible only when teachingType = StatBased.")]
        public DialogueNode denyNextNode;

        /// <summary>The type decides, never a leftover <see cref="skill"/> the Inspector hides on a stat choice.</summary>
        public bool IsSkill => teachingType == TeachingType.SkillBased;
    }

    [CreateAssetMenu(menuName = "Game/Dialogue/Teach Choice Node", fileName = "TeachChoice_")]
    public class TeachChoiceDialogueNode : DialogueNode
    {
        [Header("Teaching Choices")]
        [Tooltip("Options shown to the player. Each option teaches a stat or skill at a cost.")]
        public TeachChoiceOption[] choices;

        public override bool IsEndNode() => false;
    }
}
