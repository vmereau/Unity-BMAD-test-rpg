using System.Collections.Generic;
using Game.Core;

namespace Game.Quest
{
    /// <summary>One progress toast to raise: a step's countable parts went up, or the step completed.</summary>
    public readonly struct QuestProgressEntry
    {
        public readonly int stepIndex;
        public readonly int done;
        public readonly int total;
        public readonly bool stepCompleted;

        public QuestProgressEntry(int stepIndex, int done, int total, bool stepCompleted)
        {
            this.stepIndex = stepIndex;
            this.done = done;
            this.total = total;
            this.stepCompleted = stepCompleted;
        }
    }

    /// <summary>
    /// Pure rules behind the quest progress toast (spec-quest-progress-toast): which step parts count, when a step's
    /// count going up or the step completing raises a toast, and the toast's short texts.
    /// </summary>
    public static class QuestProgressRules
    {
        /// <summary>
        /// A part counts toward its step's "k/n" unless its fact is the quest's own start fact or a <see cref="QuestFact"/>
        /// on the same quest (both are true by construction or mirror the quest's own state, e.g. WardensErrand).
        /// </summary>
        public static bool IsCountable(QuestSO quest, Fact fact)
        {
            if (fact == null) return false;
            if (quest == null) return true;
            if (fact == quest.startPart.fact) return false;
            return !(fact is QuestFact questFact && questFact.Quest == quest);
        }

        /// <summary>Number of countable parts in each step (indexed like <c>quest.steps</c>).</summary>
        public static int[] CountableTotals(QuestSO quest)
        {
            int count = quest?.steps?.Count ?? 0;
            var totals = new int[count];
            for (int i = 0; i < count; i++)
            {
                var parts = quest.steps[i].parts;
                if (parts == null) continue;
                foreach (var part in parts)
                    if (IsCountable(quest, part.fact)) totals[i]++;
            }
            return totals;
        }

        /// <summary>
        /// Appends the progress toasts between two evaluations: a completed step (done = total), or a step whose
        /// countable true parts went up while it is still open (≥ 2 countable parts, and not all of them — an "n/n"
        /// waits for the step to complete). Nothing while the quest is not started, ends this evaluation or has ended
        /// (the banner covers it); no part toasts on the start evaluation. Missing counts read as 0.
        /// <paramref name="prevDone"/> is the highest count reached so far (<see cref="HighWater"/>).
        /// </summary>
        public static void Progress(in QuestReportedState prev, in QuestReportedState now,
                                    int[] prevDone, int[] nowDone, int[] totals, List<QuestProgressEntry> entries)
        {
            if (entries == null || !now.started) return;
            if (now.completed || now.failed || prev.completed || prev.failed) return;
            bool startEvaluation = !prev.started;
            int count = now.steps?.Length ?? 0;
            for (int i = 0; i < count; i++)
            {
                int total = At(totals, i);
                if (now.Step(i))
                {
                    if (!prev.Step(i)) entries.Add(new QuestProgressEntry(i, total, total, true));
                    continue;
                }
                if (startEvaluation || total < 2) continue;
                int done = At(nowDone, i);
                if (done > At(prevDone, i) && done < total) entries.Add(new QuestProgressEntry(i, done, total, false));
            }
        }

        /// <summary>
        /// Toast reason: "label: k/n" while the step is open; on completion "label: n/n" for a counted step, else
        /// "title — done". The label falls back to the step title, then to "Step N".
        /// </summary>
        public static string Reason(string progressLabel, string stepTitle, int stepIndex, int done, int total, bool stepCompleted)
        {
            string title = !string.IsNullOrWhiteSpace(stepTitle) ? stepTitle.Trim() : $"Step {stepIndex + 1}";
            string label = !string.IsNullOrWhiteSpace(progressLabel) ? progressLabel.Trim() : title;
            if (stepCompleted)
                return total >= 2 ? $"{label}: {total}/{total}" : $"{title} — done";
            return $"{label}: {done}/{total}";
        }

        /// <summary>
        /// Per-step highest count reached: a part that turns false and true again (an hour-window fact, a hand-in
        /// taken back) doesn't toast the same "k/n" twice. Length of <paramref name="now"/>.
        /// </summary>
        public static int[] HighWater(int[] prev, int[] now)
        {
            if (now == null) return System.Array.Empty<int>();
            var result = new int[now.Length];
            for (int i = 0; i < now.Length; i++)
                result[i] = System.Math.Max(now[i], At(prev, i));
            return result;
        }

        /// <summary>Toast header: the quest title in caps, else its questId, else empty.</summary>
        public static string Header(string questTitle, string questId)
        {
            if (!string.IsNullOrWhiteSpace(questTitle)) return questTitle.Trim().ToUpperInvariant();
            return string.IsNullOrWhiteSpace(questId) ? string.Empty : questId.Trim().ToUpperInvariant();
        }

        /// <summary>XP line on the toast, e.g. "+50 XP"; empty for 0 or less.</summary>
        public static string FormatXp(int xp) => xp > 0 ? $"+{xp} XP" : string.Empty;

        /// <summary>
        /// Spends <paramref name="amount"/> from the XP already shown on a quest toast. True = that XP gain is covered
        /// (skip its generic "Experience +N" toast). A gain larger than what is left is not covered.
        /// </summary>
        public static bool TryConsumeXp(ref int budget, int amount)
        {
            if (amount <= 0 || amount > budget) return false;
            budget -= amount;
            return true;
        }

        private static int At(int[] values, int index) =>
            values != null && index >= 0 && index < values.Length ? values[index] : 0;
    }
}
