using System.Collections.Generic;
using Game.Quest;

namespace Game.UI
{
    /// <summary>
    /// What the Journal page shows for a quest (spec-journal-tab-and-seven-tab-hub, UX pick 14A): the entries written so
    /// far as paragraphs, the open step's lead under NEXT, and the "giver · state" line. The paragraph count is also what
    /// NEW ENTRY compares with the count the player has seen, so the row mark and the page never disagree.
    /// </summary>
    public static class JournalPageModel
    {
        public const string InProgressWord = "in progress";
        public const string DoneWord = "done";
        public const string FailedWord = "failed";
        private const string Separator = " · ";

        /// <summary>
        /// Fills <paramref name="result"/> (cleared first) with the quest's entries in order: the start entry, the entries
        /// of active step parts (step order, part order), the active notes while the quest is started, then the outcome
        /// entries (active completed parts, or active failed parts + the join-chain entry). Empty entries are skipped.
        /// Nothing for a quest neither started nor completed; a quest completed without its start fact (listed under
        /// Done) shows its step and outcome entries, as the old quest log did.
        /// </summary>
        public static void Paragraphs(QuestSO quest, List<string> result)
        {
            result.Clear();
            if (quest == null) return;
            bool started = quest.IsStarted;
            if (!started && !quest.IsCompleted) return;

            if (started) Add(result, quest.startPart.entry);

            if (quest.steps != null)
                foreach (var step in quest.steps)
                    AddActive(result, step.parts);

            if (started) AddActive(result, quest.notes);

            if (quest.IsCompleted)
            {
                AddActive(result, quest.completedParts);
            }
            else if (quest.IsFailed)
            {
                AddActive(result, quest.failedParts);
                if (quest.IsJoinChainClosed) Add(result, quest.joinChainClosedEntry);
            }
        }

        /// <summary>Number of paragraphs <see cref="Paragraphs"/> would give (allocates a scratch list).</summary>
        public static int ParagraphCount(QuestSO quest)
        {
            var scratch = new List<string>();
            Paragraphs(quest, scratch);
            return scratch.Count;
        }

        /// <summary>
        /// The lead shown under NEXT while the quest is in progress: the description of the first open step after the last
        /// completed one, so a step the player went past (its topics may have closed) never holds the line. With no open
        /// step after it, the closest open one before. Steps without parts are skipped (they can never complete). Null
        /// when the quest is not started, done or failed, has no open step, or that step has no description.
        /// </summary>
        public static string NextLead(QuestSO quest)
        {
            if (quest == null || !quest.IsStarted || quest.IsCompleted || quest.IsFailed || quest.steps == null) return null;
            int open = -1;
            bool pastLastDone = false; // walking back: true once a completed step was met
            for (int i = quest.steps.Count - 1; i >= 0 && !(pastLastDone && open >= 0); i--)
            {
                var parts = quest.steps[i].parts;
                if (parts == null || parts.Count == 0) continue;
                if (quest.IsStepCompleted(i)) pastLastDone = true;
                else open = i;
            }
            if (open < 0) return null;
            string lead = quest.steps[open].description;
            return string.IsNullOrWhiteSpace(lead) ? null : lead.Trim();
        }

        /// <summary>State word of a quest: done, failed or in progress.</summary>
        public static string StateWord(QuestSO quest) =>
            quest != null && quest.IsCompleted ? DoneWord
            : quest != null && quest.IsFailed ? FailedWord
            : InProgressWord;

        /// <summary>"Reeve Tellier · in progress"; the state word alone when the giver is empty.</summary>
        public static string StateLine(string giver, string stateWord) =>
            string.IsNullOrWhiteSpace(giver) ? stateWord : giver.Trim() + Separator + stateWord;

        /// <summary>True when the quest has more paragraphs than the player has seen.</summary>
        public static bool HasNewEntry(int paragraphCount, int seenCount) => paragraphCount > seenCount;

        private static void AddActive(List<string> result, List<QuestPart> parts)
        {
            if (parts == null || parts.Count == 0) return;
            foreach (var part in QuestSO.GetActiveParts(parts))
                Add(result, part.entry);
        }

        private static void Add(List<string> result, string entry)
        {
            if (!string.IsNullOrWhiteSpace(entry)) result.Add(entry.Trim());
        }
    }
}
