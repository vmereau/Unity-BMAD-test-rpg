using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Quest
{
    [System.Serializable]
    public struct QuestPart
    {
        [Tooltip("The fact that represents this quest part's condition.")]
        public Fact fact;

        [Tooltip("The text shown in the quest log for this part.")]
        [TextArea(1, 3)]
        public string entry;
    }

    [System.Serializable]
    public struct QuestStep
    {
        [Tooltip("Short name shown in inspector dropdown and quest log.")]
        public string title;

        [Tooltip("Longer description of this step's objective.")]
        [TextArea(1, 3)]
        public string description;

        [Tooltip("Short counter label for the progress toast, e.g. 'Crates checked' → \"Crates checked: 2/4\". " +
                 "Empty = the step title is used.")]
        public string progressLabel;

        [Tooltip("All parts must be true for this step to be considered completed.")]
        public List<QuestPart> parts;

        /// <summary>True if at least one part's fact is set to true in WorldStateManager. Used to show this step in the quest log UI.</summary>
        public bool IsActive()
        {
            if (parts == null || parts.Count == 0) return false;
            if (WorldStateManager.Instance == null) return false;
            foreach (var p in parts)
                if (p.fact != null && WorldStateManager.Instance.GetFact(p.fact)) return true;
            return false;
        }
    }

    [CreateAssetMenu(menuName = "Game/Quest/Quest", fileName = "Quest_")]
    public class QuestSO : ScriptableObject
    {
        [Tooltip("Unique quest identifier. Used as key in QuestFact. E.g. 'WardensErrand'.")]
        public string questId;

        [Tooltip("Display title shown in Quest Log (Story 6-5).")]
        public string title;

        [Tooltip("Display name of the NPC who gives the quest (e.g. 'Reeve Tellier'), shown on the journal page as " +
                 "\"giver · state\". Empty = the state alone.")]
        public string giver;

        [Tooltip("Quest summary for authoring and the Quest Explorer. The journal page shows the entries, not this text.")]
        [TextArea(3, 6)]
        public string description;

        [Header("Quest State Conditions")]
        [Tooltip("When this part's fact is true, the quest is considered started.")]
        public QuestPart startPart;

        [Tooltip("When ANY parts' facts are true, the quest is considered completed. Empty = never completed.")]
        public List<QuestPart> completedParts = new List<QuestPart>();

        [Tooltip("When ANY part's fact is true, the quest is considered failed. Empty = never failed.")]
        public List<QuestPart> failedParts = new List<QuestPart>();

        [Header("Faction join chain")]
        [Tooltip("Set when this quest leads to joining this faction (spec-faction-3-authoring-surface). Joining a faction " +
                 "exclusive with it closes the chain: the quest then counts as failed (completion still wins). Hide its offer " +
                 "with its IsFailed QuestFact in the offering memory's invalidations (validator V29).")]
        public Game.Factions.FactionSO joinChainOf;

        [Tooltip("Quest log text shown when the quest failed because its join chain closed.")]
        [TextArea(1, 3)]
        public string joinChainClosedEntry;

        [Header("Quest Steps")]
        [Tooltip("Optional sub-goals. Each step is completed when all its parts' facts are true.")]
        public List<QuestStep> steps = new List<QuestStep>();

        [Header("Notes")]
        [Tooltip("Journal notes (spec-pickpocket-consequence-notes): each entry shows under Notes in the quest log while " +
                 "the quest is started and its fact is true (e.g. an NpcLacksItemFact: the NPC lost its key). Notes never complete " +
                 "steps, never fail or complete the quest and raise no quest event or toast.")]
        public List<QuestPart> notes = new List<QuestPart>();

        /// <summary>True if startPart.fact is set to true in WorldStateManager.</summary>
        public bool IsStarted
        {
            get
            {
                if (startPart.fact == null || WorldStateManager.Instance == null) return false;
                return WorldStateManager.Instance.GetFact(startPart.fact);
            }
        }

        /// <summary>True if any completedParts' fact is true in WorldStateManager. Returns false if list is empty.</summary>
        public bool IsCompleted
        {
            get
            {
                if (completedParts == null || completedParts.Count == 0) return false;
                if (WorldStateManager.Instance == null) return false;
                foreach (var p in completedParts)
                    if (p.fact != null && WorldStateManager.Instance.GetFact(p.fact)) return true;
                return false;
            }
        }

        /// <summary>
        /// True when the quest is tagged as a faction's join chain (<see cref="joinChainOf"/>) and an exclusive join
        /// closed that chain (<see cref="Game.Factions.PlayerFactionState.IsJoinChainClosed"/>). Started or not.
        /// </summary>
        public bool IsJoinChainClosed =>
            joinChainOf != null && WorldStateManager.Instance != null &&
            WorldStateManager.Instance.Factions.IsJoinChainClosed(joinChainOf);

        /// <summary>
        /// True if any failedParts' fact is true, or its join chain is closed, and the quest is not completed
        /// (completion wins, e.g. the giver dying after the report). False with no failed part and no closed chain.
        /// </summary>
        public bool IsFailed
        {
            get
            {
                if (WorldStateManager.Instance == null) return false;
                if (IsCompleted) return false;
                if (IsJoinChainClosed) return true;
                if (failedParts == null) return false;
                foreach (var p in failedParts)
                    if (p.fact != null && WorldStateManager.Instance.GetFact(p.fact)) return true;
                return false;
            }
        }

        /// <summary>Returns parts from <paramref name="partsList"/> whose fact is true in WorldStateManager. Returns an empty list if WSM is unavailable.</summary>
        public static List<QuestPart> GetActiveParts(List<QuestPart> partsList)
        {
            var result = new List<QuestPart>();
            if (partsList == null) return result;
            if (WorldStateManager.Instance == null)
            {
                Debug.LogWarning("[QuestSO] GetActiveParts: WorldStateManager.Instance is null — returning empty list.");
                return result;
            }
            foreach (var p in partsList)
                if (p.fact != null && WorldStateManager.Instance.GetFact(p.fact)) result.Add(p);
            return result;
        }

        /// <summary>True if all parts in the step at <paramref name="stepIndex"/> are true. Returns false if index is out of range, parts list is empty, or WSM is unavailable.</summary>
        public bool IsStepCompleted(int stepIndex)
        {
            if (stepIndex < 0 || steps == null || stepIndex >= steps.Count) return false;
            if (WorldStateManager.Instance == null) return false;
            var step = steps[stepIndex];
            if (step.parts == null || step.parts.Count == 0) return false;
            foreach (var p in step.parts)
                if (p.fact == null || !WorldStateManager.Instance.GetFact(p.fact)) return false;
            return true;
        }
    }
}
