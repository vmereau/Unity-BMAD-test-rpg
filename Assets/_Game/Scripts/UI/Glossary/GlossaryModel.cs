using System;
using System.Collections.Generic;
using Game.Core;
using Game.Glossary;
using Game.Quest;

namespace Game.UI
{
    /// <summary>One heading of the Glossary column with the known entries under it, in catalog order.</summary>
    public sealed class GlossaryGroup
    {
        public string Heading;
        public readonly List<GlossaryEntrySO> Entries = new List<GlossaryEntrySO>();
    }

    /// <summary>
    /// Pure rules of the Glossary tab (spec-glossary-tab, tested by <c>GlossaryModelTests</c>): who is listed, under
    /// which heading, the row word, the page line, the note paragraphs and the "Appears in" quests.
    /// Facts are read through <paramref name="getFact"/> (WorldStateManager.GetFact in game).
    /// </summary>
    public static class GlossaryModel
    {
        public const string NoPeopleLine = "I know no one yet.";
        public const string NoPlacesLine = "I have found nothing yet.";
        public const string Separator = " · ";

        /// <summary>Listed: its known fact (met / found) or, for a person, any introduced-by fact is true.</summary>
        public static bool IsKnown(GlossaryEntrySO entry, Func<Fact, bool> getFact)
        {
            if (entry == null || getFact == null || entry.Problem() != null) return false;
            if (getFact(entry.KnownFact)) return true;
            if (entry.Kind != GlossaryKind.Person) return false;
            foreach (var fact in entry.IntroducedBy)
                if (fact != null && getFact(fact)) return true;
            return false;
        }

        /// <summary>People only: true once the NPC's KilledFact is set.</summary>
        public static bool IsDead(GlossaryEntrySO entry, Func<Fact, bool> getFact)
        {
            var death = entry != null ? entry.DeathFact : null;
            return death != null && getFact != null && getFact(death);
        }

        /// <summary>
        /// The known entries grouped under their headings. Heading order is where each heading first appears in
        /// <paramref name="entries"/> (known or not), so a heading never moves when an earlier entry becomes known;
        /// headings with no known entry are left out.
        /// </summary>
        public static void Groups(IReadOnlyList<GlossaryEntrySO> entries, Func<Fact, bool> getFact, List<GlossaryGroup> result)
        {
            result.Clear();
            if (entries == null) return;
            var byHeading = new Dictionary<string, GlossaryGroup>();
            var order = new List<GlossaryGroup>();
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Group)) continue;
                if (!byHeading.TryGetValue(entry.Group, out var group))
                {
                    group = new GlossaryGroup { Heading = entry.Group };
                    byHeading.Add(entry.Group, group);
                    order.Add(group);
                }
                if (IsKnown(entry, getFact)) group.Entries.Add(entry);
            }
            foreach (var group in order)
                if (group.Entries.Count > 0) result.Add(group);
        }

        /// <summary>Row word: Dead, else Trainer / Trader / "Trainer · Trader", else empty (shown in capitals).</summary>
        public static string RowWord(bool isDead, bool isTrainer, bool isTrader)
        {
            if (isDead) return "Dead";
            if (isTrainer && isTrader) return "Trainer" + Separator + "Trader";
            if (isTrainer) return "Trainer";
            return isTrader ? "Trader" : string.Empty;
        }

        /// <summary>Page line: a person "group · role" (+ " · dead"); a place its heading.</summary>
        public static string PageLine(GlossaryEntrySO entry, bool isDead)
        {
            if (entry == null) return string.Empty;
            if (entry.Kind == GlossaryKind.Place) return entry.Group ?? string.Empty;
            string line = entry.Group ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(entry.Role)) line += Separator + entry.Role;
            if (isDead) line += Separator + "dead";
            return line;
        }

        /// <summary>The note, then the later note once its fact is true. Blank texts are skipped.</summary>
        public static void NoteParagraphs(GlossaryEntrySO entry, Func<Fact, bool> getFact, List<string> result)
        {
            result.Clear();
            if (entry == null) return;
            if (!string.IsNullOrWhiteSpace(entry.Note)) result.Add(entry.Note.Trim());
            if (!string.IsNullOrWhiteSpace(entry.LaterNote) && entry.LaterNoteFact != null && getFact != null &&
                getFact(entry.LaterNoteFact))
                result.Add(entry.LaterNote.Trim());
        }

        /// <summary>People only: the baked quests the Journal lists (<paramref name="isInJournal"/>), in baked order.</summary>
        public static void VisibleQuests(GlossaryEntrySO entry, Func<QuestSO, bool> isInJournal, List<QuestSO> result)
        {
            result.Clear();
            if (entry == null || entry.Kind != GlossaryKind.Person || isInJournal == null) return;
            foreach (var quest in entry.AppearsIn)
                if (quest != null && !result.Contains(quest) && isInJournal(quest)) result.Add(quest);
        }

        public static string EmptyLine(GlossaryKind kind) => kind == GlossaryKind.Person ? NoPeopleLine : NoPlacesLine;
    }
}
