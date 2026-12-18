using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Quest;

namespace Game.Editor.QuestExplorer
{
    public enum IssueSeverity { Error, Warning, Info }

    public sealed class ValidationIssue
    {
        public IssueSeverity Severity;
        public string Message;
        /// <summary>Object to ping when the issue is clicked (fact, QuestFact, quest). May be null.</summary>
        public UnityEngine.Object Context;
        /// <summary>Part / step row to scroll to when the issue is clicked. May be null.</summary>
        public QuestPartLocation? Location;
        /// <summary>Rule id (V1..V29) — for tests and tooling.</summary>
        public string Rule;

        public override string ToString() => $"{Severity} {Rule}: {Message}";
    }

    /// <summary>Pure validation rules over a <see cref="QuestReferenceIndex"/>. Results sorted Error → Warning → Info.</summary>
    public static class QuestValidator
    {
        private static readonly Regex CountRegex = new Regex(
            @"\b(\d+|two|three|four|five|six|seven|eight|nine|ten)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Dictionary<string, int> NumberWords = new Dictionary<string, int>
        {
            { "two", 2 }, { "three", 3 }, { "four", 4 }, { "five", 5 }, { "six", 6 },
            { "seven", 7 }, { "eight", 8 }, { "nine", 9 }, { "ten", 10 }
        };

        public static List<ValidationIssue> Validate(QuestSO quest, QuestReferenceIndex index, IReadOnlyList<QuestSO> allQuests)
        {
            var issues = new List<ValidationIssue>();
            if (quest == null || index == null) return issues;

            ValidateStartAndNullFacts(quest, issues);
            ValidateSetters(quest, index, issues);
            ValidateStructure(quest, issues);
            ValidateRegistration(quest, index, issues);
            ValidateIdentity(quest, allQuests, issues);
            ValidateQuestFacts(quest, index, issues);
            ValidateMemories(quest, index, issues);
            ValidateDescriptionCount(quest, issues);
            ValidateOutcomes(quest, index, issues);
            ValidateProgressLabels(quest, issues);
            ValidatePullOnlyParts(quest, issues);
            ValidateJoinChain(quest, index, issues);

            return issues.OrderBy(i => (int)i.Severity).ToList(); // OrderBy is stable
        }

        // V1, V2
        private static void ValidateStartAndNullFacts(QuestSO quest, List<ValidationIssue> issues)
        {
            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
            {
                if (part.fact != null) continue;
                if (loc.Slot == QuestPartSlot.Start)
                    Add(issues, "V1", IssueSeverity.Error, "Quest can never start — Start part has no fact", quest, loc);
                else
                    Add(issues, "V2", IssueSeverity.Error, $"{loc} has no fact", quest, loc);
            }
        }

        // V3, V4, V5
        private static void ValidateSetters(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            var reported = new HashSet<Fact>();
            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
            {
                var fact = part.fact;
                if (fact is ElapsedFact elapsed) AddElapsedIssue(elapsed, quest, loc, issues);
                AddComputedSourceIssue(fact, quest, loc, issues);
                if (fact is CraftedFact crafted && CraftedFact.Problem(crafted.Recipe) == null && index.GetSetters(fact).Count == 0)
                    Add(issues, "V19", IssueSeverity.Error,
                        $"'{fact.name}': no RecipeSO uses recipe fact '{crafted.Recipe.name}' — never crafted, {loc} can't complete", fact, loc);
                if (!IsStored(fact)) continue;
                var setters = index.GetSetters(fact);

                if (setters.Count == 0)
                {
                    string msg = loc.Slot == QuestPartSlot.Note
                        ? $"'{fact.name}' is never set — {loc} never shows"
                        : $"'{fact.name}' is never set — {loc} can't complete";
                    if (fact is WorldFact) msg += " (no WorldFact setter exists in code yet)";
                    Add(issues, "V3", IssueSeverity.Error, msg, fact, loc);
                    continue;
                }

                if (!reported.Add(fact)) continue;

                if (fact is DialogueFact && setters.All(s => s.Npc == null))
                    Add(issues, "V4", IssueSeverity.Warning,
                        $"'{fact.name}' is set only by dialogue not reachable from any NPC memory", fact, loc);

                if (fact is KilledFact)
                {
                    int sceneSetters = setters.Count(s => s.Source == FactLinkSource.ScenePersistentID || s.Source == FactLinkSource.ClosedScene);
                    bool prefabSetter = setters.Any(s => s.Source == FactLinkSource.PrefabPersistentID);
                    if (sceneSetters > 1 || prefabSetter)
                        Add(issues, "V5", IssueSeverity.Warning,
                            $"'{fact.name}' is shared by several entities (duplicate GUID)", fact, loc);
                }
            }
        }

        // V6, V7, V8
        private static void ValidateStructure(QuestSO quest, List<ValidationIssue> issues)
        {
            if (quest.steps != null)
                for (int i = 0; i < quest.steps.Count; i++)
                    if (quest.steps[i].parts == null || quest.steps[i].parts.Count == 0)
                        Add(issues, "V6", IssueSeverity.Warning, $"Step {i + 1} has no parts — step can never complete",
                            quest, QuestPartLocation.Step(i));

            if (quest.completedParts == null || quest.completedParts.Count == 0)
                Add(issues, "V7", IssueSeverity.Info, "No completed parts — quest never completes", quest, null);

            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
            {
                if (!string.IsNullOrWhiteSpace(part.entry)) continue;
                if (loc.Slot == QuestPartSlot.Step)
                    Add(issues, "V8", IssueSeverity.Info, $"{loc} has an empty entry", quest, loc);
                else
                    Add(issues, "V8", IssueSeverity.Warning, $"{loc} has an empty entry (shown in the quest log)", quest, loc);
            }
        }

        // V25 — a step with several countable parts and no progress label: its toast reads "<step title>: k/n".
        private static void ValidateProgressLabels(QuestSO quest, List<ValidationIssue> issues)
        {
            if (quest.steps == null) return;
            int[] totals = QuestProgressRules.CountableTotals(quest);
            for (int i = 0; i < quest.steps.Count; i++)
            {
                if (totals[i] < 2 || !string.IsNullOrWhiteSpace(quest.steps[i].progressLabel)) continue;
                string title = string.IsNullOrWhiteSpace(quest.steps[i].title) ? $"Step {i + 1}" : quest.steps[i].title;
                Add(issues, "V25", IssueSeverity.Info,
                    $"Step {i + 1} counts {totals[i]} parts but has no progress label — the progress toast reads \"{title}: 1/{totals[i]}\"",
                    quest, QuestPartLocation.Step(i));
            }
        }

        // V9
        private static void ValidateRegistration(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            if (!index.IsInEventsManager(quest))
                Add(issues, "V9", IssueSeverity.Warning, "Not registered in QuestEventsManager — use Sync (Fix)", quest, null);
            if (!index.IsInQuestLog(quest))
                Add(issues, "V9", IssueSeverity.Warning, "Not listed in QuestLogUI — the quest log won't show it (Fix)", quest, null);
        }

        // V10
        private static void ValidateIdentity(QuestSO quest, IReadOnlyList<QuestSO> allQuests, List<ValidationIssue> issues)
        {
            if (string.IsNullOrWhiteSpace(quest.questId))
            {
                Add(issues, "V10", IssueSeverity.Error, "questId is empty", quest, null);
                return;
            }

            if (allQuests != null)
            {
                var duplicate = allQuests.FirstOrDefault(q => q != null && q != quest && q.questId == quest.questId);
                if (duplicate != null)
                    Add(issues, "V10", IssueSeverity.Error, $"questId '{quest.questId}' is also used by '{duplicate.name}'", duplicate, null);
            }

            string expected = $"Quest_{quest.questId}";
            if (quest.name != expected)
                Add(issues, "V10", IssueSeverity.Warning, $"Asset name '{quest.name}' should be '{expected}'", quest, null);
        }

        // V11, V12
        private static void ValidateQuestFacts(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            int stepCount = quest.steps?.Count ?? 0;
            foreach (var qf in index.GetQuestFactsTargeting(quest))
            {
                if (qf.IsStepState && qf.QuestStepIndex >= stepCount)
                    Add(issues, "V11", IssueSeverity.Error,
                        $"QuestFact '{qf.name}' targets step {qf.QuestStepIndex + 1}, quest has {stepCount} step(s)", qf, null);
            }

            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
            {
                if (loc.Slot == QuestPartSlot.Note) continue; // a note may read its own quest's state: not progress
                if (!(part.fact is QuestFact qf) || qf.Quest != quest) continue;
                if (FactOrder(qf, stepCount) >= SlotOrder(loc, stepCount))
                    Add(issues, "V12", IssueSeverity.Warning,
                        $"{loc} depends on its own quest state '{QuestReferenceIndex.QuestFactStateLabel(qf)}' (self-dependency)", qf, loc);
            }
        }

        /// <summary>
        /// V14–V17 over every memory in the index (not only the ones involved in a quest) — catches a broken
        /// memory whose last quest link is gone. Sorted Error → Warning.
        /// </summary>
        public static List<ValidationIssue> ValidateAllMemories(QuestReferenceIndex index)
        {
            var issues = new List<ValidationIssue>();
            if (index == null) return issues;
            foreach (var memory in index.AllMemories) ValidateMemory(memory, index, issues);
            return issues.OrderBy(i => (int)i.Severity).ToList();
        }

        /// <summary>
        /// V26 over every pickpocket entry in the index (spec-pickpocket-npc-lacks-item-fact): an item the NPC needs — the
        /// key to a door NPCs cross, or an item feeding a fact a quest part reads — must be read by a quest note through an
        /// <see cref="NpcLacksItemFact"/> for the same NPC + item, so losing it tells the player what it broke. Plus V27
        /// for event-driven scene readers (FactRemovedObject, FactSeizure, FactStock) of an <see cref="NpcLacksItemFact"/>. Warnings, in pocket order.
        /// </summary>
        public static List<ValidationIssue> ValidatePockets(QuestReferenceIndex index)
        {
            var issues = new List<ValidationIssue>();
            if (index == null) return issues;
            foreach (var pocket in index.Pockets)
            {
                string why = PocketNeed(pocket, index);
                if (why == null) continue;
                string who = $"{pocket.NpcLabel} carries '{pocket.Item.name}' ({why})";
                if (pocket.Npc == null)
                {
                    Add(issues, "V26", IssueSeverity.Warning,
                        $"{who}, pickpocketable, but its GameObject has no NPCEntity (PersistentID) — no NpcLacksItemFact can match it",
                        pocket.Owner, null);
                    continue;
                }
                var facts = index.GetLacksFacts(pocket.Npc, pocket.Item).ToList();
                if (facts.Any(index.IsReadByQuestNote)) continue;
                string fix = facts.Count == 0
                    ? $"create NpcLacksItemFact_{NpcFolderName(pocket.Npc)}_{pocket.Item.name} (NPC + item)"
                    : $"'{facts[0].name}' exists";
                Add(issues, "V26", IssueSeverity.Warning,
                    $"{who}, pickpocketable, and no quest note reads an NpcLacksItemFact for it — losing it leaves nothing in the journal; {fix} and add a note reading it to the related quest",
                    facts.Count > 0 ? facts[0] : pocket.Owner, null);
            }
            foreach (var pullOnly in index.AllFacts.Where(f => f is NpcLacksItemFact || f is BareHandedFact || f is ArenaRungReachedFact))
                foreach (var link in index.GetReaders(pullOnly).Where(l => EventDrivenReaders.Contains(l.Source)))
                    Add(issues, "V27", IssueSeverity.Warning,
                        $"{link.Label} ([{link.Source}]) reads '{pullOnly.name}', which raises no change event — it never reacts; use it in a note or a memory condition",
                        link.Owner != null ? link.Owner : pullOnly, null);
            return issues;
        }

        // Readers that act on a fact change event, not on a read when needed: a pull-only fact never triggers them.
        private static readonly HashSet<FactLinkSource> EventDrivenReaders = new HashSet<FactLinkSource>
        {
            FactLinkSource.FactRemovedObject, FactLinkSource.FactSeizure, FactLinkSource.FactStock
        };

        private static string NpcFolderName(NPCEntity npc) =>
            npc.name.StartsWith("NPC_", System.StringComparison.Ordinal) ? npc.name.Substring(4) : npc.name;

        // V27 — a pull-only fact (NpcLacksItemFact, BareHandedFact, ArenaRungReachedFact) in a quest part other than a note: no change event, so the quest never
        // reacts to it. Use it in a note or a memory condition.
        private static void ValidatePullOnlyParts(QuestSO quest, List<ValidationIssue> issues)
        {
            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
                if (loc.Slot != QuestPartSlot.Note && (part.fact is NpcLacksItemFact || part.fact is BareHandedFact || part.fact is ArenaRungReachedFact))
                    Add(issues, "V27", IssueSeverity.Warning,
                        $"{loc} reads '{part.fact.name}', which raises no change event — the quest never reacts to it; use it in a note or a memory condition",
                        part.fact, loc);
        }

        /// <summary>Why the NPC needs this pocketed item ("opens X", "feeds Y"), or null when it is an ordinary item.</summary>
        public static string PocketNeed(PocketBinding pocket, QuestReferenceIndex index)
        {
            if (pocket?.Item == null || index == null) return null;
            var reasons = new List<string>();
            var doors = index.GetNpcDoorsOpenedBy(pocket.Item);
            if (doors.Count > 0) reasons.Add($"opens {string.Join(", ", doors)}");
            var feeds = index.GetQuestFeeds(pocket.Item);
            if (feeds.Count > 0) reasons.Add($"feeds {string.Join(", ", feeds.Select(f => $"'{f.Fact.name}' ({f.Label})"))}");
            return reasons.Count == 0 ? null : string.Join("; ", reasons);
        }

        // V14, V15, V16, V17 — only memories involved in this quest, so they surface in its Issues list.
        private static void ValidateMemories(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            foreach (var im in index.GetInvolvedMemories(quest)) ValidateMemory(im.Memory, index, issues);
        }

        private static void ValidateMemory(NPCMemoryEntrySO memory, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            var unlock = memory.unlockConditions;
            if (unlock != null)
                for (int i = 0; i < unlock.Length; i++)
                    if (unlock[i] == null)
                        Add(issues, "V14", IssueSeverity.Error,
                            $"{memory.name}: unlock condition #{i + 1} is missing — skipped at runtime, so the memory unlocks without it",
                            memory, null);
            var invalidation = memory.invalidationConditions;
            if (invalidation != null)
                for (int i = 0; i < invalidation.Length; i++)
                    if (invalidation[i] == null)
                        Add(issues, "V14", IssueSeverity.Error,
                            $"{memory.name}: invalidation condition #{i + 1} is missing — skipped at runtime, so it never closes the memory",
                            memory, null);

            foreach (var condition in (unlock ?? System.Array.Empty<Fact>()).Concat(invalidation ?? System.Array.Empty<Fact>()))
            {
                if (condition is ElapsedFact elapsed) AddElapsedIssue(elapsed, memory, null, issues);
                AddComputedSourceIssue(condition, memory, null, issues);
            }

            var gates = index.GetGates(memory);
            if (memory.effects?.startdialog == null && gates.Count == 0)
                Add(issues, "V15", IssueSeverity.Warning,
                    $"{memory.name} has no start dialogue and gates no choice — it has no effect", memory, null);

            if (!index.IsOwnedByNpc(memory))
                Add(issues, "V16", IssueSeverity.Warning,
                    $"{memory.name} is not listed on any NPC — move it under Data/NPCs/NPC_X/Memories/ (NPCMemoriesAutoSync)",
                    memory, null);

            foreach (var gate in gates)
            {
                if (gate.Npc == null) continue;
                if (gate.Npc.memories != null && gate.Npc.memories.Contains(memory)) continue;
                Add(issues, "V17", IssueSeverity.Error,
                    $"{gate.Label} requires {memory.name}, which {QuestReferenceIndex.NpcDisplayName(gate.Npc)} doesn't have — the choice never shows",
                    memory, null);
            }

            AddShunnedAccessIssue(memory, index, issues);
        }

        // V30 (spec-faction-4-shunned-behavior): a start topic marked to stay reachable while shunned that never can.
        private static void AddShunnedAccessIssue(NPCMemoryEntrySO memory, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            var start = memory.effects?.startdialog;
            if (start == null) return;
            if (start.shunnedAccess == ShunnedAccess.QuestInProgress && start.shunnedQuest == null)
            {
                Add(issues, "V30", IssueSeverity.Error,
                    $"{memory.name}: start topic '{start.name}' is marked QuestInProgress with no quest — hidden while shunned",
                    memory, null);
                return;
            }
            var owner = index.GetMemoryOwner(memory);
            if (start.shunnedAccess == ShunnedAccess.QuestInProgress)
            {
                // A rival's join chain for this NPC: KeepsTopic never keeps it.
                var chain = start.shunnedQuest.joinChainOf;
                if (owner != null && chain != null && owner.Faction != chain && owner.ServiceFaction != chain)
                    Add(issues, "V30", IssueSeverity.Warning,
                        $"{memory.name}: start topic '{start.name}' keeps quest '{start.shunnedQuest.name}', the join chain of '{chain.name}', which isn't {QuestReferenceIndex.NpcDisplayName(owner)}'s faction — a rival's chain, never kept while shunned",
                        memory, null);
                return;
            }
            if (start.shunnedAccess != ShunnedAccess.FineTopic) return;
            var catalog = index.FactionCatalog;
            if (owner == null || catalog == null) return; // V16 / no catalog: nothing to check against
            foreach (var faction in catalog.Factions)
                if (faction != null && faction.AuthorityNpc == owner) return;
            Add(issues, "V30", IssueSeverity.Warning,
                $"{memory.name}: start topic '{start.name}' is a FineTopic, but {QuestReferenceIndex.NpcDisplayName(owner)} is no catalog faction's authority NPC — never shown",
                memory, null);
        }

        // Progression order: Start (0) → step i (1 + i) → Completed / Failed (1 + stepCount). Notes are skipped by V12.
        private static int SlotOrder(QuestPartLocation loc, int stepCount) => loc.Slot switch
        {
            QuestPartSlot.Start => 0,
            QuestPartSlot.Step => 1 + loc.StepIndex,
            _ => 1 + stepCount
        };

        private static int FactOrder(QuestFact qf, int stepCount)
        {
            if (qf.IsStepState) return 1 + qf.QuestStepIndex;
            return qf.QuestState == QuestState.IsStarted ? 0 : 1 + stepCount;
        }

        // V13
        private static void ValidateDescriptionCount(QuestSO quest, List<ValidationIssue> issues)
        {
            if (string.IsNullOrEmpty(quest.description)) return;
            var counts = (quest.steps ?? new List<QuestStep>()).Select(s => s.parts?.Count ?? 0).ToList();
            var seen = new HashSet<int>();
            foreach (Match m in CountRegex.Matches(quest.description))
            {
                string token = m.Groups[1].Value;
                int n;
                if (!int.TryParse(token, out n) && !NumberWords.TryGetValue(token.ToLowerInvariant(), out n)) continue;
                if (n < 2 || n > 20 || !seen.Add(n)) continue;
                if (counts.Contains(n)) continue;
                string list = counts.Count == 0 ? "(no steps)" : string.Join(", ", counts);
                Add(issues, "V13", IssueSeverity.Info, $"Description says {n} but step part counts are {list}", quest, null);
            }
        }

        // V20–V24 — outcome logic: rewards, gates and fail paths that don't match the quest's outcomes.
        private static void ValidateOutcomes(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            int completedCount = quest.completedParts?.Where(p => p.fact != null).Select(p => p.fact).Distinct().Count() ?? 0;
            // A join-chain tag fails the quest too, once an exclusive join closes the chain (spec-faction-3).
            bool hasFailedParts = (quest.failedParts?.Any(p => p.fact != null) ?? false) || quest.joinChainOf != null;

            foreach (var qf in index.GetQuestFactsTargeting(quest))
            {
                if (qf.IsStepState) continue;
                var readers = index.GetReaders(qf);
                if (qf.QuestState == QuestState.IsCompleted && completedCount >= 2)
                {
                    foreach (var link in readers.Where(l => l.Source == FactLinkSource.PlayerReward))
                        Add(issues, "V20", IssueSeverity.Warning,
                            $"'{qf.name}' pays reward '{link.Owner?.name}' — the quest has {completedCount} completion outcomes, every one pays the same; put per-outcome rewards on the completed parts' facts",
                            link.Owner != null ? link.Owner : qf, null);
                    var gated = Gates(readers, quest).Where(l => l.Source != FactLinkSource.PlayerReward).ToList();
                    if (gated.Count > 0)
                        Add(issues, "V21", IssueSeverity.Info,
                            $"{ReaderList(gated)} read{(gated.Count == 1 ? "s" : "")} '{qf.name}' — any of the {completedCount} completion outcomes opens it; was one outcome meant?",
                            qf, null);
                }
                else if (qf.QuestState == QuestState.IsFailed && !hasFailedParts)
                {
                    var dead = Gates(readers, quest).ToList();
                    if (dead.Count > 0)
                        Add(issues, "V22", IssueSeverity.Warning,
                            $"{ReaderList(dead)} read{(dead.Count == 1 ? "s" : "")} '{qf.name}', but the quest has no failed parts — that condition is never true",
                            qf, null);
                }
            }

            var rewardChecked = new HashSet<Fact>();
            foreach (var (loc, part) in QuestReferenceIndex.EnumerateParts(quest))
            {
                if (loc.Slot == QuestPartSlot.Note) continue; // notes are not outcomes
                if (!(part.fact is DialogueFact fact) || !rewardChecked.Add(fact)) continue;
                // Nodes no NPC plays (V4) can't fire, so they don't count.
                var npcSetters = index.GetSetters(fact).Where(s => s.Npc != null).ToList();
                int setterCount = npcSetters.Count;
                if (setterCount < 2) continue;
                // Every setter in a topic the fact itself closes: the first one to fire shuts all of them (stored
                // fact), so it pays once — e.g. an early hand-in at the offer next to the usual hand-in topic.
                if (npcSetters.All(s => ClosedByOwnFact(s, fact))) continue;
                foreach (var link in index.GetReaders(fact))
                    if (link.Source == FactLinkSource.PlayerReward)
                        Add(issues, "V23", IssueSeverity.Warning,
                            $"'{fact.name}' pays reward '{link.Owner?.name}' and has {setterCount} setters — dialogue rewards have no once-only guard, so it can pay again",
                            link.Owner != null ? link.Owner : fact, loc);
            }

            // V24 — the quest's NPC (its giver, or the one who takes every hand-in) dies and the quest stays open.
            var giver = SoleStartNpc(quest, index);
            var handIn = SoleCompletionNpc(quest, index);
            foreach (var npc in new[] { giver, handIn }.Where(n => n != null).Distinct())
            {
                var killed = npc.KilledFact;
                if (killed == null || (quest.failedParts?.Any(p => p.fact == killed) ?? false)) continue;
                string role = npc == giver && npc == handIn ? "gives the quest and takes every hand-in"
                            : npc == giver ? "gives the quest" : "takes every hand-in";
                string effect = npc == handIn ? "killing them leaves the quest started forever" : "killing them doesn't fail it";
                Add(issues, "V24", IssueSeverity.Warning,
                    $"{QuestReferenceIndex.NpcDisplayName(npc)} {role}, but '{killed.name}' is not a failed part — {effect}",
                    quest, null);
            }
        }

        // Readers that open or gate something, one per label. Closers (memory invalidations, legal-until) are left out:
        // closing on any ending is the normal case, and a closer that never fires does no harm.
        private static IEnumerable<FactLink> Gates(IReadOnlyList<FactLink> readers, QuestSO quest) =>
            readers.Where(l => l.Source != FactLinkSource.QuestFactTarget
                               && !(l.Source == FactLinkSource.QuestPart && l.Location?.Slot == QuestPartSlot.Note) // notes gate nothing
                               && l.Source != FactLinkSource.MemoryInvalidation
                               && l.Source != FactLinkSource.OwnershipUntil
                               && l.Source != FactLinkSource.AreaLegalUntil
                               && !IsOwnPart(l, quest))
                   .GroupBy(l => l.Label).Select(g => g.First());

        private static bool ClosedByOwnFact(FactLink setter, Fact fact) =>
            setter.Memory != null && setter.Memory.invalidationConditions != null
                                  && System.Array.IndexOf(setter.Memory.invalidationConditions, fact) >= 0;

        private static string ReaderList(List<FactLink> links) => string.Join(", ", links.Select(l => l.Label));

        private static bool IsOwnPart(FactLink link, QuestSO quest) =>
            link.Source == FactLinkSource.QuestPart && link.Owner == quest;

        // The one NPC whose dialogue sets the start fact (the quest giver), or null. Nodes no NPC plays are ignored.
        private static NPCEntity SoleStartNpc(QuestSO quest, QuestReferenceIndex index)
        {
            if (!(quest.startPart.fact is DialogueFact fact)) return null;
            var npcs = index.GetSetters(fact).Where(s => s.Npc != null).Select(s => s.Npc).Distinct().ToList();
            return npcs.Count == 1 ? npcs[0] : null;
        }

        // The one NPC whose dialogue sets every completed part (all DialogueFacts), or null. Nodes no NPC plays are ignored.
        private static NPCEntity SoleCompletionNpc(QuestSO quest, QuestReferenceIndex index)
        {
            if (quest.completedParts == null || quest.completedParts.Count == 0) return null;
            NPCEntity npc = null;
            foreach (var part in quest.completedParts)
            {
                if (!(part.fact is DialogueFact fact)) return null;
                var setters = index.GetSetters(fact).Where(s => s.Npc != null).ToList();
                if (setters.Count == 0) return null;
                foreach (var setter in setters)
                {
                    if (npc != null && setter.Npc != npc) return null;
                    npc = setter.Npc;
                }
            }
            return npc;
        }

        public static bool IsStored(Fact fact) => fact is KilledFact || fact is DialogueFact || fact is WorldFact || fact is RecipeFact;

        // V18 — an ElapsedFact that can never time correctly.
        private static void AddElapsedIssue(ElapsedFact fact, UnityEngine.Object owner, QuestPartLocation? loc,
            List<ValidationIssue> issues)
        {
            string problem = ElapsedFactProblem(fact);
            if (problem != null)
                Add(issues, "V18", IssueSeverity.Error, $"{owner.name}: ElapsedFact '{fact.name}' {problem}", fact, loc);
        }

        // V19 — a MealEatenFact / CraftedFact that can never become true.
        private static void AddComputedSourceIssue(Fact fact, UnityEngine.Object owner, QuestPartLocation? loc,
            List<ValidationIssue> issues)
        {
            string problem = ComputedSourceProblem(fact);
            if (problem != null)
                Add(issues, "V19", IssueSeverity.Error, $"{owner.name}: '{fact.name}' {problem}", fact, loc);
        }

        /// <summary>Why a <see cref="MealEatenFact"/> / <see cref="CraftedFact"/> can never be true, or null (other facts: null).</summary>
        public static string ComputedSourceProblem(Fact fact) => fact switch
        {
            MealEatenFact meal => MealEatenFact.Problem(meal.Meal),
            CraftedFact crafted => CraftedFact.Problem(crafted.Recipe),
            NpcLacksItemFact lacks => NpcLacksItemFact.Problem(lacks.Npc, lacks.Item),
            FactionFact faction => faction.Problem(),
            ArenaRungReachedFact reached => reached.Problem(),
            _ => null
        };

        // V29 — a join-chain-tagged quest (QuestSO.joinChainOf) counts as failed once its chain closes, started or not.
        // Its offer must close too: every memory whose dialogue sets the start fact needs the quest's IsFailed QuestFact
        // among its invalidations, or the offer stays and a later start shows the quest failed at once.
        private static void ValidateJoinChain(QuestSO quest, QuestReferenceIndex index, List<ValidationIssue> issues)
        {
            if (quest.joinChainOf == null) return;
            if (string.IsNullOrWhiteSpace(quest.joinChainClosedEntry))
                Add(issues, "V29", IssueSeverity.Info,
                    $"Join-chain quest has no closed-chain entry — once {quest.joinChainOf.name}'s chain closes, the log shows it failed with no reason",
                    quest, null);
            if (quest.startPart.fact == null) return;
            var failedFacts = index.GetQuestFactsTargeting(quest)
                .Where(qf => qf != null && !qf.IsStepState && qf.QuestState == QuestState.IsFailed).ToList();
            var offerMemories = index.GetSetters(quest.startPart.fact)
                .Where(l => l.Memory != null &&
                            (l.Source == FactLinkSource.StartDialogueNode || l.Source == FactLinkSource.ChoiceOption))
                .Select(l => l.Memory).Distinct();
            foreach (var memory in offerMemories)
            {
                var invalidations = memory.invalidationConditions ?? System.Array.Empty<Fact>();
                if (failedFacts.Any(qf => System.Array.IndexOf(invalidations, qf) >= 0)) continue;
                Add(issues, "V29", IssueSeverity.Warning,
                    $"'{memory.name}' offers this {quest.joinChainOf.name} join-chain quest but isn't invalidated by its IsFailed " +
                    "QuestFact — the offer stays after the chain closes" +
                    (failedFacts.Count == 0 ? " (create the IsFailed QuestFact)" : ""),
                    memory, QuestPartLocation.Start);
            }
        }

        /// <summary>
        /// V28 (Error, audit) over every faction act, every faction fact and every join-chain tag in the index
        /// (spec-faction-3-authoring-surface): no faction, a faction outside the faction catalog, an unknown rank or a
        /// standing that can't be set — the act is always refused / the fact never true.
        /// </summary>
        public static List<ValidationIssue> ValidateFactions(QuestReferenceIndex index)
        {
            var issues = new List<ValidationIssue>();
            if (index == null) return issues;
            var catalog = index.FactionCatalog;
            foreach (var binding in index.FactionActs)
            {
                string problem = Game.Factions.FactionAct.Problem(binding.Act, catalog);
                if (problem != null)
                    Add(issues, "V28", IssueSeverity.Error, $"{binding.Label}: the act {problem} — always refused", binding.Owner, null);
            }
            foreach (var fact in index.AllFacts.OfType<FactionFact>())
            {
                // Only the faction itself: a rank / standing set that can never be true is V19 where the fact is read.
                string problem = fact.Faction == null ? "names no faction — always false" : OutsideCatalog(fact.Faction, catalog);
                if (problem != null) Add(issues, "V28", IssueSeverity.Error, $"'{fact.name}' {problem}", fact, null);
            }
            foreach (var quest in index.Quests)
            {
                string problem = quest != null ? OutsideCatalog(quest.joinChainOf, catalog) : null;
                if (problem != null)
                    Add(issues, "V28", IssueSeverity.Error, $"Quest '{quest.name}' join-chain tag: {problem}", quest, null);
            }
            AddFineIssues(index, catalog, issues);
            // V30: a service faction outside the catalog never shuns the player (spec-faction-4-shunned-behavior).
            foreach (var npc in index.Npcs)
            {
                if (npc == null || npc.ServiceFaction == null || catalog == null) continue;
                if (catalog.FindById(npc.ServiceFaction.FactionId) == npc.ServiceFaction) continue;
                Add(issues, "V30", IssueSeverity.Warning,
                    $"{QuestReferenceIndex.NpcDisplayName(npc)}: service faction '{npc.ServiceFaction.name}' is not in the faction catalog — it never shuns the player",
                    npc, null);
            }
            return issues;
        }

        // V31 (Warning, audit — spec-faction-5-witnessed-murder-and-fine): the fine can't be paid as authored.
        private static void AddFineIssues(QuestReferenceIndex index, Game.Factions.FactionCatalogSO catalog,
            List<ValidationIssue> issues)
        {
            // A PayFine choice on an NPC that isn't that faction's authority: its fine topic never shows there.
            foreach (var binding in index.FactionActs)
            {
                var act = binding.Act;
                if (act == null || act.kind != Game.Factions.FactionActKind.PayFine || act.faction == null) continue;
                if (binding.Source != FactLinkSource.FactionChoiceAct || binding.Npc == null) continue;
                if (act.faction.AuthorityNpc == binding.Npc) continue;
                Add(issues, "V31", IssueSeverity.Warning,
                    $"{binding.Label}: {QuestReferenceIndex.NpcDisplayName(binding.Npc)} isn't the authority NPC of '{act.faction.name}' — the fine can't be paid there",
                    binding.Owner, null);
            }
            if (catalog == null) return;
            foreach (var faction in catalog.Factions)
            {
                if (faction == null) continue;
                var authority = faction.AuthorityNpc;
                if (authority == null)
                {
                    // Optional (faction-rules: "may name an authority NPC"), but a witnessed murder then shuns for good.
                    Add(issues, "V31", IssueSeverity.Info,
                        $"'{faction.name}' has no authority NPC — a witnessed murder's Shunned can never be paid off",
                        faction, null);
                    continue;
                }
                bool hasFineTopic = authority.memories != null && authority.memories.Any(m =>
                    m != null && m.effects?.startdialog != null && m.effects.startdialog.shunnedAccess == ShunnedAccess.FineTopic);
                if (!hasFineTopic)
                    Add(issues, "V31", IssueSeverity.Warning,
                        $"'{faction.name}': its authority NPC {QuestReferenceIndex.NpcDisplayName(authority)} has no FineTopic topic — a murder's Shunned can't be paid off",
                        faction, null);
                // The fine topic shows for any faction this NPC is authority of: each needs its own PayFine choice there.
                bool paysThisFaction = index.FactionActs.Any(b => b.Act != null && b.Act.kind == Game.Factions.FactionActKind.PayFine
                    && b.Act.faction == faction && b.Source == FactLinkSource.FactionChoiceAct && b.Npc == authority);
                if (!paysThisFaction)
                    Add(issues, "V31", IssueSeverity.Warning,
                        $"'{faction.name}': no dialogue choice of {QuestReferenceIndex.NpcDisplayName(authority)} pays its fine ([PayFine {faction.name}])",
                        faction, null);
                if (faction.FineGold <= 0)
                    Add(issues, "V31", IssueSeverity.Warning,
                        $"'{faction.name}': has an authority NPC but a fine of 0 — paying costs nothing",
                        faction, null);
            }
        }

        private static string OutsideCatalog(Game.Factions.FactionSO faction, Game.Factions.FactionCatalogSO catalog)
        {
            if (faction == null || catalog == null) return null;
            return catalog.FindById(faction.FactionId) == faction
                ? null
                : $"names '{faction.name}', which is not in the faction catalog — never changes";
        }

        /// <summary>Why an <see cref="ElapsedFact"/> is misconfigured, or null when it is fine.</summary>
        public static string ElapsedFactProblem(ElapsedFact fact)
        {
            if (fact == null) return null;
            if (fact.Source == null) return "has no source — always false";
            if (fact.Source is ElapsedFact) return "uses another ElapsedFact as its source — always false";
            if (!IsStored(fact.Source))
                return $"source '{fact.Source.name}' is computed — it has no \"became true\" time, so the delay never applies";
            if (fact.Hours < 0f) return "has negative hours";
            return null;
        }

        /// <summary>
        /// False for computed facts missing their target (WorldStateManager would log a warning on every
        /// evaluation) — live polling skips them.
        /// </summary>
        public static bool IsEvaluable(Fact fact) => fact switch
        {
            null => false,
            QuestFact qf => qf.Quest != null,
            SkillFact sf => sf.Skill != null,
            ElapsedFact ef => ef.Source != null && !(ef.Source is ElapsedFact) && IsEvaluable(ef.Source),
            _ => true
        };

        private static void Add(List<ValidationIssue> issues, string rule, IssueSeverity severity, string message,
            UnityEngine.Object context, QuestPartLocation? location)
        {
            issues.Add(new ValidationIssue { Rule = rule, Severity = severity, Message = message, Context = context, Location = location });
        }
    }
}
