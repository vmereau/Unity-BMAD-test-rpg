using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.Editor.QuestExplorer;
using Game.NPC;
using Game.Progression;
using Game.Quest;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="QuestValidator"/> (positive tests per rule V1–V18, positive and negative ones for V20–V24, plus a clean
    /// quest) and <see cref="QuestStepRemap"/>. Every test starts from a clean quest and breaks one thing.
    /// </summary>
    public class QuestValidatorTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private QuestSO _quest;
        private IndexSources _sources;
        private KilledFact _killFact;
        private GameObject _spider;
        private NPCEntity _npc;
        private NPCMemoryEntrySO _offer;
        private StartDialogueNode _acceptNode;

        [SetUp]
        public void SetUp()
        {
            var startFact = Make<DialogueFact>("DialogueFact_Accept").Init("Accept");
            var doneFact = Make<DialogueFact>("DialogueFact_TurnIn").Init("TurnIn");
            _killFact = Make<KilledFact>("KilledFact_Spider").Init("guid-spider");

            var acceptNode = _acceptNode = Make<StartDialogueNode>();
            acceptNode.dialogueFact = startFact;
            var turnInNode = Make<StartDialogueNode>();
            turnInNode.dialogueFact = doneFact;

            var npc = _npc = Make<NPCEntity>("NPC_Guard");
            npc.entityName = "Guard";
            var offer = _offer = Make<NPCMemoryEntrySO>("Mem_Offer");
            offer.effects.startdialog = acceptNode;
            var reward = Make<NPCMemoryEntrySO>("Mem_Reward");
            reward.effects.startdialog = turnInNode;
            npc.memories = new List<NPCMemoryEntrySO> { offer, reward };

            _spider = new GameObject("Spider");
            _cleanup.Add(_spider);

            _quest = Make<QuestSO>("Quest_Clean");
            _quest.questId = "Clean";
            _quest.title = "Clean quest";
            _quest.description = "Help the guard with the spider.";
            _quest.startPart = Part(startFact);
            _quest.steps.Add(new QuestStep { title = "Kill", parts = new List<QuestPart> { Part(_killFact) } });
            _quest.completedParts.Add(Part(doneFact));

            _sources = new IndexSources
            {
                Quests = new[] { _quest },
                Npcs = new[] { npc },
                AllFacts = new Fact[] { startFact, doneFact, _killFact },
                KilledBindings = { new KilledFactBinding { Fact = _killFact, GameObject = _spider, ScenePath = "Assets/Town.unity" } },
                EventsManagerQuests = new HashSet<QuestSO> { _quest },
                QuestLogQuests = new HashSet<QuestSO> { _quest }
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.name = name ?? typeof(T).Name;
            _cleanup.Add(so);
            return so;
        }

        private static QuestPart Part(Fact fact, string entry = "entry") => new QuestPart { fact = fact, entry = entry };

        private List<ValidationIssue> Validate() =>
            QuestValidator.Validate(_quest, QuestReferenceIndex.Build(_sources), _sources.Quests);

        private static ValidationIssue Single(List<ValidationIssue> issues, string rule, IssueSeverity severity)
        {
            var matches = issues.Where(i => i.Rule == rule && i.Severity == severity).ToList();
            Assert.AreEqual(1, matches.Count, $"Expected one {severity} {rule}; got: {string.Join(" | ", issues)}");
            return matches[0];
        }

        [Test]
        public void CleanQuest_HasNoIssues()
        {
            var issues = Validate();
            Assert.IsEmpty(issues, string.Join(" | ", issues));
        }

        [Test]
        public void V1_StartWithoutFact_IsError()
        {
            _quest.startPart = Part(null);
            var issue = Single(Validate(), "V1", IssueSeverity.Error);
            Assert.AreEqual(QuestPartLocation.Start, issue.Location);
        }

        [Test]
        public void V2_StepPartWithoutFact_IsError()
        {
            _quest.steps[0].parts.Add(Part(null));
            var issue = Single(Validate(), "V2", IssueSeverity.Error);
            Assert.AreEqual(QuestPartLocation.StepPart(0, 1), issue.Location);
        }

        [Test]
        public void V3_KilledFactWithoutSetter_IsError()
        {
            _sources.KilledBindings.Clear();
            var issue = Single(Validate(), "V3", IssueSeverity.Error);
            StringAssert.Contains("'KilledFact_Spider' is never set — Step 1 › Part 1", issue.Message);
        }

        [Test]
        public void V3_WorldFact_MentionsMissingSetterMechanism()
        {
            var world = Make<WorldFact>("WorldFact_Camp").Init("camp");
            _quest.steps[0].parts.Add(Part(world));
            var issue = Single(Validate(), "V3", IssueSeverity.Error);
            StringAssert.Contains("no WorldFact setter exists", issue.Message);
        }

        [Test]
        public void V3_WorldFactSetByStorySequence_IsNotOrphan()
        {
            var world = Make<WorldFact>("WorldFact_Arrival_Done").Init("Arrival_Done");
            var arrival = Make<Game.World.ArrivalSequenceSO>("ArrivalSequence_Test");
            _quest.steps[0].parts.Add(Part(world));
            _sources.AssetFactSetters.Add(new FactLink
            {
                Fact = world, Kind = FactLinkKind.Setter, Source = FactLinkSource.StorySequence, Owner = arrival,
                Label = "Story sequence ends: ArrivalSequence_Test"
            });
            Assert.IsFalse(Validate().Any(i => i.Rule == "V3"), "a story-sequence setter counts as a setter");
        }

        [Test]
        public void V18_ElapsedFactWithoutSource_IsError()
        {
            _quest.steps[0].parts.Add(Part(Make<ElapsedFact>("ElapsedFact_None").Init(null, 2f)));
            StringAssert.Contains("has no source", Single(Validate(), "V18", IssueSeverity.Error).Message);
        }

        [Test]
        public void V18_ElapsedFactOverComputedSource_IsError()
        {
            var skill = Make<SkillFact>("SkillFact_Any");
            _quest.steps[0].parts.Add(Part(Make<ElapsedFact>("ElapsedFact_Skill").Init(skill, 2f)));
            StringAssert.Contains("is computed", Single(Validate(), "V18", IssueSeverity.Error).Message);
        }

        [Test]
        public void V18_ElapsedFactInMemoryCondition_IsChecked()
        {
            var inner = Make<ElapsedFact>("ElapsedFact_Inner").Init(_killFact, 1f);
            _offer.unlockConditions = new Fact[] { Make<ElapsedFact>("ElapsedFact_Nested").Init(inner, 1f) };
            Assert.IsTrue(Validate().Any(i => i.Rule == "V18" && i.Message.Contains("another ElapsedFact")));
        }

        [Test]
        public void V19_CraftedFactWithoutRecipe_IsError()
        {
            _quest.steps[0].parts.Add(Part(Make<CraftedFact>("CraftedFact_None")));
            StringAssert.Contains("has no recipe fact", Single(Validate(), "V19", IssueSeverity.Error).Message);
        }

        [Test]
        public void V19_MealEatenFactWithoutMeal_InMemory_IsError()
        {
            _offer.unlockConditions = new Fact[] { Make<MealEatenFact>("MealEatenFact_None") };
            Assert.IsTrue(Validate().Any(i => i.Rule == "V19" && i.Message.Contains("has no meal")));
        }

        [Test]
        public void V19_CraftedFactNoRecipeSO_IsError()
        {
            var recipe = Make<RecipeFact>("RecipeFact_Any").Init("Any");
            var crafted = Make<CraftedFact>("CraftedFact_Any").Init(recipe);
            _quest.steps[0].parts.Add(Part(crafted));
            _sources.AllFacts = new Fact[] { crafted };
            StringAssert.Contains("no RecipeSO uses", Single(Validate(), "V19", IssueSeverity.Error).Message);
        }

        [Test]
        public void V19_CraftedFactWithRecipeSO_IsClean()
        {
            var recipe = Make<RecipeFact>("RecipeFact_Any").Init("Any");
            var crafted = Make<CraftedFact>("CraftedFact_Any").Init(recipe);
            var recipeSO = Make<Game.Crafting.RecipeSO>("Recipe_Any");
            recipeSO.knownFact = recipe;
            _quest.steps[0].parts.Add(Part(crafted));
            _sources.AllFacts = new Fact[] { crafted };
            _sources.Recipes = new[] { recipeSO };
            Assert.IsFalse(Validate().Any(i => i.Rule == "V19"));
        }

        [Test]
        public void V18_ElapsedFactOverStoredSource_IsClean()
        {
            _quest.steps[0].parts.Add(Part(Make<ElapsedFact>("ElapsedFact_Kill").Init(_killFact, 2f)));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V18"));
        }

        [Test]
        public void V4_DialogueFactOnlySetByUnreachableNode_IsWarning()
        {
            var fact = Make<DialogueFact>().Init("Lost");
            var node = Make<StartDialogueNode>();
            node.dialogueFact = fact;
            _sources.DialogueNodes = new DialogueNode[] { node };
            _quest.completedParts.Add(Part(fact));
            Single(Validate(), "V4", IssueSeverity.Warning);
        }

        [Test]
        public void V5_KilledFactSharedByTwoSceneEntities_IsWarning()
        {
            var other = new GameObject("Spider2");
            _cleanup.Add(other);
            _sources.KilledBindings.Add(new KilledFactBinding { Fact = _killFact, GameObject = other, ScenePath = "Assets/Town.unity" });
            Single(Validate(), "V5", IssueSeverity.Warning);
        }

        [Test]
        public void V6_StepWithoutParts_IsWarning()
        {
            _quest.steps.Add(new QuestStep { title = "Empty", parts = new List<QuestPart>() });
            var issue = Single(Validate(), "V6", IssueSeverity.Warning);
            Assert.AreEqual(QuestPartLocation.Step(1), issue.Location);
        }

        [Test]
        public void V7_NoCompletedParts_IsInfo()
        {
            _quest.completedParts.Clear();
            Single(Validate(), "V7", IssueSeverity.Info);
        }

        [Test]
        public void V8_EmptyStartEntry_IsWarning_EmptyStepEntry_IsInfo()
        {
            _quest.startPart = Part(_quest.startPart.fact, "");
            _quest.steps[0].parts[0] = Part(_killFact, "");
            var issues = Validate();
            Single(issues, "V8", IssueSeverity.Warning);
            Single(issues, "V8", IssueSeverity.Info);
        }

        [Test]
        public void V9_NotRegistered_WarnsForEventsManagerAndQuestLog()
        {
            _sources.EventsManagerQuests.Clear();
            _sources.QuestLogQuests.Clear();
            var issues = Validate().Where(i => i.Rule == "V9").ToList();
            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues.All(i => i.Severity == IssueSeverity.Warning));
        }

        [Test]
        public void V10_EmptyQuestId_IsError()
        {
            _quest.questId = "";
            Single(Validate(), "V10", IssueSeverity.Error);
        }

        [Test]
        public void V10_DuplicateQuestId_IsError()
        {
            var other = Make<QuestSO>("Quest_Other");
            other.questId = "Clean";
            _sources.Quests = new[] { _quest, other };
            _sources.EventsManagerQuests.Add(other);
            _sources.QuestLogQuests.Add(other);
            StringAssert.Contains("Quest_Other", Single(Validate(), "V10", IssueSeverity.Error).Message);
        }

        [Test]
        public void V10_AssetNameMismatch_IsWarning()
        {
            _quest.name = "Quest_Renamed";
            Single(Validate(), "V10", IssueSeverity.Warning);
        }

        [Test]
        public void V11_QuestFactTargetingMissingStep_IsError()
        {
            var qf = Make<QuestFact>().InitStep(_quest, 4);
            _sources.QuestFacts = new[] { qf };
            Assert.AreSame(qf, Single(Validate(), "V11", IssueSeverity.Error).Context);
        }

        [Test]
        public void V12_PartDependingOnOwnLaterState_IsWarning()
        {
            var qf = Make<QuestFact>().InitStep(_quest, 0);
            _quest.steps[0].parts.Add(Part(qf)); // step 1 requires "step 1 completed"
            var issue = Single(Validate(), "V12", IssueSeverity.Warning);
            Assert.AreEqual(QuestPartLocation.StepPart(0, 1), issue.Location);
        }

        [Test]
        public void V12_PartDependingOnEarlierStep_IsFine()
        {
            var qf = Make<QuestFact>().InitStep(_quest, 0);
            _quest.steps.Add(new QuestStep { title = "Return", parts = new List<QuestPart> { Part(qf) } });
            Assert.IsFalse(Validate().Any(i => i.Rule == "V12"));
        }

        // ── V20–V24: outcome logic ─────────────────────────────────────────

        private DialogueFact CompletionFact => (DialogueFact)_quest.completedParts[0].fact;

        // A DialogueFact set by a new start node on a new Guard memory.
        private DialogueFact AddGuardDialogueFact(string name)
        {
            var fact = Make<DialogueFact>(name).Init(name);
            AddGuardSetter(fact);
            _sources.AllFacts = _sources.AllFacts.Append(fact).ToArray();
            return fact;
        }

        private void AddGuardSetter(DialogueFact fact)
        {
            var node = Make<StartDialogueNode>();
            node.dialogueFact = fact;
            var memory = Make<NPCMemoryEntrySO>($"Mem_Set_{fact.name}_{_npc.memories.Count}");
            memory.effects.startdialog = node;
            _npc.memories.Add(memory);
        }

        private void AddSecondCompletion() => _quest.completedParts.Add(Part(AddGuardDialogueFact("DialogueFact_Lied")));

        private PlayerRewardSO Reward(RewardFactType type, string field, Fact fact)
        {
            var reward = Make<PlayerRewardSO>("PlayerReward_Test");
            using (var so = new SerializedObject(reward))
            {
                so.FindProperty("_factType").enumValueIndex = (int)type;
                so.FindProperty(field).objectReferenceValue = fact;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            _sources.Rewards = new[] { reward };
            return reward;
        }

        private QuestFact MakeQuestFact(QuestState state)
        {
            var qf = Make<QuestFact>().Init(_quest, state);
            _sources.QuestFacts = new[] { qf };
            return qf;
        }

        private NPCMemoryEntrySO MemoryUnlockedBy(Fact fact)
        {
            var memory = Make<NPCMemoryEntrySO>("Mem_Gated");
            memory.unlockConditions = new[] { fact };
            _sources.Memories = new[] { memory };
            return memory;
        }

        [Test]
        public void V20_CompletionRewardWithSeveralOutcomes_IsWarning()
        {
            AddSecondCompletion();
            var reward = Reward(RewardFactType.Quest, "_questFact", MakeQuestFact(QuestState.IsCompleted));
            Assert.AreSame(reward, Single(Validate(), "V20", IssueSeverity.Warning).Context);
        }

        [Test]
        public void V20_PerOutcomeDialogueReward_IsFine()
        {
            AddSecondCompletion();
            Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V20"));
        }

        [Test]
        public void V20_CompletionRewardWithOneOutcome_IsFine()
        {
            Reward(RewardFactType.Quest, "_questFact", MakeQuestFact(QuestState.IsCompleted));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V20"));
        }

        [Test]
        public void V21_MemoryGatedOnAnyCompletion_IsInfo()
        {
            AddSecondCompletion();
            MemoryUnlockedBy(MakeQuestFact(QuestState.IsCompleted));
            StringAssert.Contains("Mem_Gated", Single(Validate(), "V21", IssueSeverity.Info).Message);
        }

        [Test]
        public void V21_MemoryClosedOnAnyCompletion_IsFine()
        {
            AddSecondCompletion();
            var memory = Make<NPCMemoryEntrySO>("Mem_Closed");
            memory.invalidationConditions = new Fact[] { MakeQuestFact(QuestState.IsCompleted) };
            _sources.Memories = new[] { memory };
            Assert.IsFalse(Validate().Any(i => i.Rule == "V21"));
        }

        [Test]
        public void V21_MemoryGatedOnCompletionWithOneOutcome_IsFine()
        {
            MemoryUnlockedBy(MakeQuestFact(QuestState.IsCompleted));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V21"));
        }

        [Test]
        public void V22_FailedFactReadWithoutFailedParts_IsWarning()
        {
            MemoryUnlockedBy(MakeQuestFact(QuestState.IsFailed));
            StringAssert.Contains("never true", Single(Validate(), "V22", IssueSeverity.Warning).Message);
        }

        [Test]
        public void V22_FailedFactReadByLegalWhile_IsWarning()
        {
            var qf = MakeQuestFact(QuestState.IsFailed);
            _sources.SceneFactReaders.Add(new FactLink
            {
                Fact = qf, Kind = FactLinkKind.Reader, Source = FactLinkSource.OwnershipWhile, Label = "Legal while: Crate"
            });
            StringAssert.Contains("Legal while: Crate reads", Single(Validate(), "V22", IssueSeverity.Warning).Message);
        }

        [Test]
        public void V22_FailedFactReadOnlyByClosers_IsFine()
        {
            var qf = MakeQuestFact(QuestState.IsFailed);
            var memory = Make<NPCMemoryEntrySO>("Mem_Closed");
            memory.invalidationConditions = new Fact[] { qf };
            _sources.Memories = new[] { memory };
            _sources.SceneFactReaders.Add(new FactLink
            {
                Fact = qf, Kind = FactLinkKind.Reader, Source = FactLinkSource.OwnershipUntil, Label = "Legal until: Crate"
            });
            Assert.IsFalse(Validate().Any(i => i.Rule == "V22"));
        }

        [Test]
        public void V22_FailedFactReadOnlyByAreaLegalUntil_IsFine()
        {
            var qf = MakeQuestFact(QuestState.IsFailed);
            _sources.SceneFactReaders.Add(new FactLink
            {
                Fact = qf, Kind = FactLinkKind.Reader, Source = FactLinkSource.AreaLegalUntil, Label = "Area legal until: RA"
            });
            Assert.IsFalse(Validate().Any(i => i.Rule == "V22"));
        }

        [Test]
        public void V22_FailedFactReadWithFailedPart_IsFine()
        {
            _quest.failedParts.Add(Part(_killFact));
            MemoryUnlockedBy(MakeQuestFact(QuestState.IsFailed));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V22"));
        }

        [Test]
        public void V23_DialogueRewardOnFactWithTwoSetters_IsWarning()
        {
            AddGuardSetter(CompletionFact);
            var reward = Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Assert.AreSame(reward, Single(Validate(), "V23", IssueSeverity.Warning).Context);
        }

        [Test]
        public void V23_EverySetterTopicClosedByTheFact_IsFine()
        {
            AddGuardSetter(CompletionFact);
            foreach (var memory in _npc.memories.Where(m => m.name != "Mem_Offer"))
                memory.invalidationConditions = new Fact[] { CompletionFact };
            Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V23"));
        }

        [Test]
        public void V23_OneSetterTopicNotClosedByTheFact_IsWarning()
        {
            AddGuardSetter(CompletionFact);
            _npc.memories.Single(m => m.name == "Mem_Reward").invalidationConditions = new Fact[] { CompletionFact };
            Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Single(Validate(), "V23", IssueSeverity.Warning);
        }

        [Test]
        public void V23_SecondSetterOnNoNpc_IsFine()
        {
            var orphan = Make<StartDialogueNode>();
            orphan.dialogueFact = CompletionFact;
            _sources.DialogueNodes = new DialogueNode[] { orphan };
            Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V23"));
        }

        [Test]
        public void V23_DialogueRewardOnFactWithOneSetter_IsFine()
        {
            Reward(RewardFactType.Dialogue, "_dialogueFact", CompletionFact);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V23"));
        }

        private KilledFact GiveAKilledFact(NPCEntity npc, string name)
        {
            var killed = Make<KilledFact>(name).Init("guid-" + name);
            using (var so = new SerializedObject(npc))
            {
                so.FindProperty("_killedFact").objectReferenceValue = killed;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return killed;
        }

        private KilledFact GiveGuardAKilledFact() => GiveAKilledFact(_npc, "KilledFact_Guard");

        // A second NPC whose start node sets a new DialogueFact; returns that fact.
        private DialogueFact AddOtherNpc(out NPCEntity npc)
        {
            var node = Make<StartDialogueNode>();
            var fact = Make<DialogueFact>("DialogueFact_Other").Init("Other");
            node.dialogueFact = fact;
            var memory = Make<NPCMemoryEntrySO>("Mem_Other");
            memory.effects.startdialog = node;
            npc = Make<NPCEntity>("NPC_Other");
            npc.entityName = "Other";
            npc.memories = new List<NPCMemoryEntrySO> { memory };
            _sources.Npcs = new[] { _npc, npc };
            return fact;
        }

        [Test]
        public void V24_GiverAndHandInKillNotAFailedPart_IsWarning()
        {
            GiveGuardAKilledFact();
            var issue = Single(Validate(), "V24", IssueSeverity.Warning);
            StringAssert.Contains("Guard gives the quest and takes every hand-in", issue.Message);
        }

        [Test]
        public void V24_GiverKillIsAFailedPart_IsFine()
        {
            _quest.failedParts.Add(Part(GiveGuardAKilledFact()));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V24"));
        }

        [Test]
        public void V24_CompletionSplitBetweenNpcs_StillFlagsTheGiver()
        {
            GiveGuardAKilledFact();
            _quest.completedParts.Add(Part(AddOtherNpc(out _)));
            StringAssert.Contains("Guard gives the quest,", Single(Validate(), "V24", IssueSeverity.Warning).Message);
        }

        [Test]
        public void V24_HandInByAnotherNpc_FlagsTheHandInNpc()
        {
            var other = AddOtherNpc(out var otherNpc);
            GiveAKilledFact(otherNpc, "KilledFact_Other");
            _quest.completedParts.Clear();
            _quest.completedParts.Add(Part(other));
            StringAssert.Contains("Other takes every hand-in", Single(Validate(), "V24", IssueSeverity.Warning).Message);
        }

        [Test]
        public void V24_StartSetBySeveralNpcs_HasNoGiver()
        {
            GiveGuardAKilledFact();
            var other = AddOtherNpc(out var otherNpc);
            ((StartDialogueNode)otherNpc.memories[0].effects.startdialog).dialogueFact = _quest.startPart.fact as DialogueFact;
            _quest.completedParts.Add(Part(other)); // hand-ins split too
            Assert.IsFalse(Validate().Any(i => i.Rule == "V24"));
        }

        [Test]
        public void V24_GiverWithoutKilledFact_IsFine()
        {
            Assert.IsFalse(Validate().Any(i => i.Rule == "V24"));
        }

        [Test]
        public void V13_DescriptionCountMismatch_IsInfo()
        {
            _quest.description = "Kill all FIVE spiders.";
            var issue = Single(Validate(), "V13", IssueSeverity.Info);
            StringAssert.Contains("Description says 5 but step part counts are 1", issue.Message);
        }

        [Test]
        public void V13_DescriptionCountMatchingAStep_IsFine()
        {
            _quest.description = "Kill 1 spider, then the other 2.";
            _quest.steps[0].parts.Add(Part(_killFact));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V13"));
        }

        [Test]
        public void Issues_AreSortedErrorWarningInfo()
        {
            _quest.completedParts.Clear();          // V7 info
            _sources.QuestLogQuests.Clear();        // V9 warning
            _quest.startPart = Part(null);          // V1 error
            var severities = Validate().Select(i => (int)i.Severity).ToList();
            CollectionAssert.IsOrdered(severities);
            Assert.AreEqual(IssueSeverity.Error, (IssueSeverity)severities[0]);
        }

        // ── NPC memories (V14–V17) ────────────────────────────────────────────

        /// <summary>A memory reading the quest's step fact, listed on the Guard, with a start dialogue.</summary>
        private NPCMemoryEntrySO AddInvolvedMemory(string name, bool onNpc = true, bool withDialogue = true)
        {
            var memory = Make<NPCMemoryEntrySO>(name);
            memory.unlockConditions = new Fact[] { _killFact };
            if (withDialogue) memory.effects.startdialog = Make<StartDialogueNode>();
            if (onNpc) _npc.memories.Add(memory);
            else _sources.Memories = _sources.Memories.Append(memory).ToArray();
            return memory;
        }

        private ChoiceDialogueNode AddGuardChoiceRequiring(NPCMemoryEntrySO memory)
        {
            var choice = Make<ChoiceDialogueNode>("Choice_Guard");
            choice.choices = new[] { new ChoiceOption { text = "I already did it", requiredMemory = memory } };
            _acceptNode.nextNode = choice;
            return choice;
        }

        [Test]
        public void V14_NullUnlockCondition_IsError()
        {
            _offer.unlockConditions = new Fact[] { _killFact, null };
            var issue = Single(Validate(), "V14", IssueSeverity.Error);
            StringAssert.Contains("unlock condition #2", issue.Message);
            Assert.AreSame(_offer, issue.Context);
        }

        [Test]
        public void V14_NullInvalidationCondition_IsError()
        {
            _offer.invalidationConditions = new Fact[] { null };
            StringAssert.Contains("invalidation condition #1", Single(Validate(), "V14", IssueSeverity.Error).Message);
        }

        [Test]
        public void V14_MemoryNotInvolvedInQuest_IsNotReported()
        {
            var other = Make<NPCMemoryEntrySO>("Mem_Unrelated");
            other.unlockConditions = new Fact[] { Make<DialogueFact>().Init("Unrelated"), null };
            _npc.memories.Add(other);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V14"));
        }

        [Test]
        public void V15_MemoryWithoutDialogueOrGate_IsWarning()
        {
            var memory = AddInvolvedMemory("Mem_Silent", withDialogue: false);
            Assert.AreSame(memory, Single(Validate(), "V15", IssueSeverity.Warning).Context);
        }

        [Test]
        public void V15_MemoryGatingAChoice_IsFine()
        {
            var memory = AddInvolvedMemory("Mem_Gate", withDialogue: false);
            AddGuardChoiceRequiring(memory);
            Assert.IsFalse(Validate().Any(i => i.Rule == "V15"));
        }

        [Test]
        public void V16_MemoryOnNoNpc_IsWarning()
        {
            var memory = AddInvolvedMemory("Mem_Loose", onNpc: false);
            Assert.AreSame(memory, Single(Validate(), "V16", IssueSeverity.Warning).Context);
        }

        [Test]
        public void V17_RequiredMemoryOwnedByAnotherNpc_IsError()
        {
            var memory = Make<NPCMemoryEntrySO>("Mem_Other");
            memory.unlockConditions = new Fact[] { _killFact };
            var other = Make<NPCEntity>("NPC_Other");
            other.entityName = "Other";
            other.memories = new List<NPCMemoryEntrySO> { memory };
            _sources.Npcs = new[] { _npc, other };
            AddGuardChoiceRequiring(memory);

            var issue = Single(Validate(), "V17", IssueSeverity.Error);
            StringAssert.Contains("Choice_Guard", issue.Message);
            StringAssert.Contains("Guard doesn't have", issue.Message);
        }

        [Test]
        public void V17_RequiredMemoryOwnedBySameNpc_IsFine()
        {
            var memory = AddInvolvedMemory("Mem_Own", withDialogue: false);
            AddGuardChoiceRequiring(memory);
            var issues = Validate();
            Assert.IsFalse(issues.Any(i => i.Rule == "V17"), string.Join(" | ", issues));
            Assert.IsEmpty(issues, string.Join(" | ", issues));
        }

        [Test]
        public void MemoryIssues_ErrorsBeforeWarnings()
        {
            AddInvolvedMemory("Mem_Loose", onNpc: false, withDialogue: false); // V15 + V16 warnings
            _offer.unlockConditions = new Fact[] { null };                      // V14 error
            var issues = Validate().Where(i => i.Rule == "V14" || i.Rule == "V15" || i.Rule == "V16").ToList();
            CollectionAssert.AreEqual(new[] { "V14", "V15", "V16" }, issues.Select(i => i.Rule).ToArray());
        }

        [Test]
        public void ValidateAllMemories_ReportsMemoryNotInvolvedInAnyQuest()
        {
            var orphan = Make<NPCMemoryEntrySO>("Mem_Broken");
            orphan.unlockConditions = new Fact[] { null }; // its only quest link was lost
            orphan.effects.startdialog = Make<StartDialogueNode>();
            _npc.memories.Add(orphan);

            var index = QuestReferenceIndex.Build(_sources);
            Assert.IsFalse(QuestValidator.Validate(_quest, index, _sources.Quests).Any(i => i.Rule == "V14"));
            var issue = QuestValidator.ValidateAllMemories(index).Single();
            Assert.AreEqual("V14", issue.Rule);
            Assert.AreSame(orphan, issue.Context);
        }

        // ── QuestReport ───────────────────────────────────────────────────────

        [Test]
        public void Report_ResolvesQuestFactMemoryListAndAudit()
        {
            var orphan = Make<NPCMemoryEntrySO>("Mem_Broken");
            orphan.unlockConditions = new Fact[] { null };
            _npc.memories.Add(orphan);
            var index = QuestReferenceIndex.Build(_sources);

            string quest = QuestReport.Run("clean", index); // questId, case-insensitive
            StringAssert.Contains("# Quest: Clean quest (Quest_Clean)", quest);
            StringAssert.Contains("### Step 1 \"Kill\"", quest);
            StringAssert.Contains("set by [ScenePersistentID] Spider [Town]", quest);
            StringAssert.Contains("### Mem_Offer — Guard · dialogue sets Start", quest);

            StringAssert.Contains("# Fact: KilledFact_Spider", QuestReport.Run("KilledFact_Spider", index));
            StringAssert.Contains("#1 MISSING", QuestReport.Run("mem_broken", index));
            StringAssert.Contains("| Clean | Quest_Clean |", QuestReport.Run("list", index));

            string audit = QuestReport.Run("audit", index);
            StringAssert.Contains("**Error V14**", audit);
            StringAssert.Contains("No quest, fact or memory named 'nope'", QuestReport.Run("nope", index));
        }

        // ── V25 (spec-quest-progress-toast) ───────────────────────────────────

        private void AddCountedPart()
        {
            var fact = Make<DialogueFact>("DialogueFact_Second").Init("Second");
            _quest.steps[0].parts.Add(Part(fact));
        }

        [Test]
        public void V25_TwoCountedPartsWithoutLabel_IsInfo()
        {
            AddCountedPart();
            var issue = Single(Validate(), "V25", IssueSeverity.Info);
            Assert.AreEqual(QuestPartLocation.Step(0), issue.Location);
            StringAssert.Contains("\"Kill: 1/2\"", issue.Message);
        }

        [Test]
        public void V25_LabelledStep_IsQuiet()
        {
            AddCountedPart();
            var step = _quest.steps[0];
            step.progressLabel = "Things done";
            _quest.steps[0] = step;
            Assert.IsFalse(Validate().Any(i => i.Rule == "V25"));
        }

        [Test]
        public void V25_StartFactAndOwnQuestFactNotCounted_IsQuiet()
        {
            _quest.steps[0].parts.Add(Part(_quest.startPart.fact));
            _quest.steps[0].parts.Add(Part(Make<QuestFact>().Init(_quest, QuestState.IsCompleted)));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V25"));
        }

        // ── QuestStepRemap ────────────────────────────────────────────────────

        [Test]
        public void Remap_RemoveMiddle_ShiftsLaterSteps()
        {
            var map = QuestStepRemap.Compute(3, new StepOp(StepOpKind.Remove, 1));
            Assert.AreEqual(0, map[0]);
            Assert.IsNull(map[1]);
            Assert.AreEqual(1, map[2]);
        }

        [Test]
        public void Remap_RemoveFirst_ShiftsAll()
        {
            var map = QuestStepRemap.Compute(2, new StepOp(StepOpKind.Remove, 0));
            Assert.IsNull(map[0]);
            Assert.AreEqual(0, map[1]);
        }

        [Test]
        public void Remap_RemoveLast_KeepsOthers()
        {
            var map = QuestStepRemap.Compute(3, new StepOp(StepOpKind.Remove, 2));
            Assert.AreEqual(0, map[0]);
            Assert.AreEqual(1, map[1]);
            Assert.IsNull(map[2]);
        }

        [Test]
        public void Remap_MoveUpFirst_IsIdentity()
        {
            var map = QuestStepRemap.Compute(3, new StepOp(StepOpKind.MoveUp, 0));
            for (int i = 0; i < 3; i++) Assert.AreEqual(i, map[i]);
        }

        [Test]
        public void Remap_MoveDownLast_IsIdentity()
        {
            var map = QuestStepRemap.Compute(3, new StepOp(StepOpKind.MoveDown, 2));
            for (int i = 0; i < 3; i++) Assert.AreEqual(i, map[i]);
        }

        [Test]
        public void Remap_MoveDownMiddle_SwapsWithNext()
        {
            var map = QuestStepRemap.Compute(3, new StepOp(StepOpKind.MoveDown, 1));
            Assert.AreEqual(0, map[0]);
            Assert.AreEqual(2, map[1]);
            Assert.AreEqual(1, map[2]);
        }

        [Test]
        public void Remap_OutOfRange_IsIdentity()
        {
            var map = QuestStepRemap.Compute(2, new StepOp(StepOpKind.Remove, 5));
            Assert.AreEqual(0, map[0]);
            Assert.AreEqual(1, map[1]);
        }

        // ── V26 + notes (spec-pickpocket-consequence-notes) ───────────────────

        private Game.Inventory.KeyItemSO _key;
        private NpcLacksItemFact _lacksFact;

        // The Guard carries a key to a door NPCs cross; withFact adds the NpcLacksItemFact (Guard, key).
        private void AddGuardKeyPocket(bool withFact)
        {
            _key = Make<Game.Inventory.KeyItemSO>("Key_Tunnel");
            _lacksFact = Make<NpcLacksItemFact>("NpcLacksItemFact_Guard_Key_Tunnel").Init(_npc, _key);
            if (withFact) _sources.AllFacts = _sources.AllFacts.Concat(new Fact[] { _lacksFact }).ToArray();
            _sources.NpcDoorKeys.Add(new NpcDoorKey { Key = _key, DoorLabel = "TunnelDoor" });
            _sources.Pockets.Add(new PocketBinding
            {
                NpcLabel = "Guard", Npc = _npc, Item = _key, ScenePath = "Assets/Town.unity", SourceKey = 1
            });
        }

        private List<ValidationIssue> ValidatePockets() => QuestValidator.ValidatePockets(QuestReferenceIndex.Build(_sources));

        [Test]
        public void V26_DoorKeyWithoutLacksFact_IsWarning()
        {
            AddGuardKeyPocket(withFact: false);
            var issue = Single(ValidatePockets(), "V26", IssueSeverity.Warning);
            StringAssert.Contains("create NpcLacksItemFact_Guard_Key_Tunnel", issue.Message);
            StringAssert.Contains("TunnelDoor", issue.Message);
        }

        [Test]
        public void V26_NoteReadsLacksFactOfAnotherNpc_IsWarning()
        {
            AddGuardKeyPocket(withFact: false);
            var other = Make<NPCEntity>("NPC_Other");
            var wrong = Make<NpcLacksItemFact>("NpcLacksItemFact_Other_Key").Init(other, _key);
            _sources.AllFacts = _sources.AllFacts.Concat(new Fact[] { wrong }).ToArray();
            _quest.notes.Add(Part(wrong));
            Single(ValidatePockets(), "V26", IssueSeverity.Warning);
        }

        [Test]
        public void V26_NoteReadsLacksFactOfAnotherItem_IsWarning()
        {
            AddGuardKeyPocket(withFact: false);
            var ring = Make<Game.Inventory.ItemSO>("Item_Ring");
            var wrong = Make<NpcLacksItemFact>("NpcLacksItemFact_Guard_Ring").Init(_npc, ring);
            _sources.AllFacts = _sources.AllFacts.Concat(new Fact[] { wrong }).ToArray();
            _quest.notes.Add(Part(wrong));
            Single(ValidatePockets(), "V26", IssueSeverity.Warning);
        }

        [Test]
        public void V27_LacksFactReadByFactRemovedObject_IsWarning()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.notes.Add(Part(_lacksFact));
            _sources.SceneFactReaders.Add(new FactLink
            {
                Fact = _lacksFact, Kind = FactLinkKind.Reader, Source = FactLinkSource.FactRemovedObject, Label = "Removes object: Ketch"
            });
            var issue = Single(ValidatePockets(), "V27", IssueSeverity.Warning);
            StringAssert.Contains("Removes object: Ketch", issue.Message);
        }

        [Test]
        public void V26_PocketWithoutNpcEntity_IsWarning()
        {
            _key = Make<Game.Inventory.KeyItemSO>("Key_Tunnel");
            _sources.NpcDoorKeys.Add(new NpcDoorKey { Key = _key, DoorLabel = "TunnelDoor" });
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Crate", Item = _key, ScenePath = "Assets/Town.unity", SourceKey = 2 });
            var issue = Single(ValidatePockets(), "V26", IssueSeverity.Warning);
            StringAssert.Contains("no NPCEntity", issue.Message);
        }

        [Test]
        public void V27_LacksFactInCompletedPart_IsWarning()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.completedParts.Add(Part(_lacksFact));
            Single(Validate(), "V27", IssueSeverity.Warning);
        }

        [Test]
        public void V27_LacksFactInNote_IsQuiet()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.notes.Add(Part(_lacksFact));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V27"));
        }

        [Test]
        public void V19_LacksFactWithoutNpc_IsError()
        {
            var item = Make<Game.Inventory.ItemSO>("Item_Ring");
            var broken = Make<NpcLacksItemFact>("NpcLacksItemFact_Broken").Init(null, item);
            _quest.notes.Add(Part(broken));
            var issue = Single(Validate(), "V19", IssueSeverity.Error);
            StringAssert.Contains("has no NPC", issue.Message);
        }

        [Test]
        public void V26_LacksFactWithoutNote_IsWarning()
        {
            AddGuardKeyPocket(withFact: true);
            var memory = Make<NPCMemoryEntrySO>("Mem_Guard_KeyGone");
            memory.unlockConditions = new Fact[] { _lacksFact };
            _sources.Memories = new[] { memory };
            var issue = Single(ValidatePockets(), "V26", IssueSeverity.Warning);
            StringAssert.Contains("'NpcLacksItemFact_Guard_Key_Tunnel' exists", issue.Message);
        }

        [Test]
        public void V26_LacksFactReadByNote_IsQuiet()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.notes.Add(Part(_lacksFact, "I took the guard's key."));
            Assert.IsEmpty(ValidatePockets());
            Assert.IsEmpty(Validate(), string.Join(" | ", Validate()));
        }

        [Test]
        public void V26_OrdinaryItem_IsQuiet()
        {
            var ring = Make<Game.Inventory.ItemSO>("Item_Ring");
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Guard", Item = ring, ScenePath = "Assets/Town.unity" });
            Assert.IsEmpty(ValidatePockets());
        }

        [Test]
        public void V26_ItemHandedOverForQuestPart_IsWarning()
        {
            var letter = Make<Game.Inventory.ItemSO>("Item_Letter");
            var turnIn = _quest.completedParts[0].fact as DialogueFact;
            Assert.IsNotNull(turnIn, "fixture: the completed part is a DialogueFact");
            var choice = Make<ChoiceDialogueNode>("Choice_Guard_Letter");
            choice.choices = new[] { new ChoiceOption { text = "Here's the letter", requiredItem = letter, dialogueFact = turnIn } };
            _sources.DialogueNodes = new DialogueNode[] { choice };
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Courier", Item = letter, ScenePath = "Assets/Town.unity" });
            var issue = Single(ValidatePockets(), "V26", IssueSeverity.Warning);
            StringAssert.Contains("feeds 'DialogueFact_TurnIn'", issue.Message);
        }

        [Test]
        public void V26_ItemFeedingOnlyANote_IsQuiet()
        {
            var letter = Make<Game.Inventory.ItemSO>("Item_Letter");
            var noteFact = Make<WorldFact>("WorldFact_LetterStowed").Init("LetterStowed");
            _sources.AllFacts = _sources.AllFacts.Concat(new Fact[] { noteFact }).ToArray();
            _quest.notes.Add(Part(noteFact));
            _sources.ItemPuts.Add(new ItemFactFeed { Item = letter, Fact = noteFact, Label = "Container put: Box" });
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Courier", Item = letter, ScenePath = "Assets/Town.unity" });
            Assert.IsEmpty(ValidatePockets());
        }

        [Test]
        public void V26_PrefabEntryRepeatedByScene_ReportedOnce()
        {
            AddGuardKeyPocket(withFact: false);
            // The prefab's label differs (no entity on the asset): the shared source decides, not the name.
            _sources.Pockets.Add(new PocketBinding
            {
                NpcLabel = "NPC_Guard", Item = _key, ScenePath = "Assets/NPC_Guard.prefab", IsPrefab = true, SourceKey = 1
            });
            Single(ValidatePockets(), "V26", IssueSeverity.Warning);
        }

        [Test]
        public void V26_SceneInstanceRemovedTheEntry_PrefabNotReported()
        {
            _key = Make<Game.Inventory.KeyItemSO>("Key_Tunnel");
            var ring = Make<Game.Inventory.ItemSO>("Item_Ring");
            _sources.NpcDoorKeys.Add(new NpcDoorKey { Key = _key, DoorLabel = "TunnelDoor" });
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Guard", Item = ring, ScenePath = "Assets/Town.unity", SourceKey = 7 });
            _sources.Pockets.Add(new PocketBinding
            {
                NpcLabel = "Guard", Item = _key, ScenePath = "Assets/NPC_Guard.prefab", IsPrefab = true, SourceKey = 7
            });
            Assert.IsEmpty(ValidatePockets());
        }

        [Test]
        public void V26_BasePrefabAndVariant_ReportedOnce()
        {
            _key = Make<Game.Inventory.KeyItemSO>("Key_Tunnel");
            _sources.NpcDoorKeys.Add(new NpcDoorKey { Key = _key, DoorLabel = "TunnelDoor" });
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Guard", Item = _key, ScenePath = "Assets/NPC_Guard.prefab", IsPrefab = true, SourceKey = 3 });
            _sources.Pockets.Add(new PocketBinding { NpcLabel = "Guard", Item = _key, ScenePath = "Assets/NPC_Guard Variant.prefab", IsPrefab = true, SourceKey = 3 });
            Single(ValidatePockets(), "V26", IssueSeverity.Warning);
        }

        [Test]
        public void Note_WithoutFact_IsV2Error()
        {
            _quest.notes.Add(Part(null));
            var issue = Single(Validate(), "V2", IssueSeverity.Error);
            StringAssert.Contains("Note #1", issue.Message);
        }

        [Test]
        public void Note_IsIndexedAsNoteReader_NotProgress()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.notes.Add(Part(_lacksFact));
            var index = QuestReferenceIndex.Build(_sources);
            var reader = index.GetReaders(_lacksFact).Single();
            Assert.AreEqual(QuestPartSlot.Note, reader.Location?.Slot);
            Assert.IsTrue(index.IsReadByQuestNote(_lacksFact));
            Assert.IsFalse(index.IsReadByQuestProgress(_lacksFact));
        }

        [Test]
        public void Note_ReadingOwnCompletedState_IsNotV12()
        {
            var completed = Make<QuestFact>("QuestFact_Clean_Completed").Init(_quest, QuestState.IsCompleted);
            _sources.QuestFacts = new[] { completed };
            _quest.notes.Add(Part(completed));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V12"), string.Join(" | ", Validate()));
        }

        [Test]
        public void Note_WithoutSetter_IsV3NeverShows()
        {
            var fact = Make<WorldFact>("WorldFact_Orphan").Init("Orphan");
            _quest.notes.Add(Part(fact));
            var issue = Single(Validate(), "V3", IssueSeverity.Error);
            StringAssert.Contains("Note #1 never shows", issue.Message);
        }

        [Test]
        public void Note_EmptyEntry_IsV8Warning()
        {
            AddGuardKeyPocket(withFact: true);
            _quest.notes.Add(Part(_lacksFact, ""));
            Single(Validate(), "V8", IssueSeverity.Warning);
        }

        [Test]
        public void PocketEntry_IsPickpocketSetterOfLacksFact()
        {
            AddGuardKeyPocket(withFact: true);
            var setter = QuestReferenceIndex.Build(_sources).GetSetters(_lacksFact).Single();
            Assert.AreEqual(FactLinkSource.Pickpocket, setter.Source);
            StringAssert.Contains("Guard", setter.Label);
        }

        // ── Faction authoring (spec-faction-3-authoring-surface) ─────────────────

        private Game.Factions.FactionSO Faction(string id)
        {
            var f = Make<Game.Factions.FactionSO>("Faction_" + id).InitPlayerFactionForTest(id,
                new List<Game.Factions.FactionRank> { new Game.Factions.FactionRank { rankId = "r1", title = "r1" } });
            return f;
        }

        private Game.Factions.FactionSO ListedFaction(string id)
        {
            var f = Faction(id);
            _sources.FactionCatalog = Make<Game.Factions.FactionCatalogSO>().Init(new List<Game.Factions.FactionSO> { f });
            return f;
        }

        private static void SetRewardActs(PlayerRewardSO reward, params Game.Factions.FactionAct[] acts) =>
            typeof(PlayerRewardSO).GetField("_factionActs", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(reward, new List<Game.Factions.FactionAct>(acts));

        [Test]
        public void V29_TaggedQuestOfferNotInvalidatedByFailed_IsWarning()
        {
            _quest.joinChainOf = ListedFaction("gang");
            var issue = Single(Validate(), "V29", IssueSeverity.Warning);
            Assert.AreSame(_offer, issue.Context);
        }

        [Test]
        public void V29_OfferInvalidatedByFailed_IsFine_AndNoV22()
        {
            _quest.joinChainOf = ListedFaction("gang");
            _quest.joinChainClosedEntry = "You joined their rivals.";
            _offer.invalidationConditions = new Fact[] { MakeQuestFact(QuestState.IsFailed) };
            var issues = Validate();
            Assert.IsFalse(issues.Any(i => i.Rule == "V29" || i.Rule == "V22"), string.Join(" | ", issues));
        }

        [Test]
        public void V29_TaggedQuestWithoutClosedEntry_IsInfo()
        {
            _quest.joinChainOf = ListedFaction("gang");
            StringAssert.Contains("no closed-chain entry", Single(Validate(), "V29", IssueSeverity.Info).Message);
        }

        [Test]
        public void V22_TaggedQuest_FailedFactRead_IsFine()
        {
            _quest.joinChainOf = ListedFaction("gang");
            MemoryUnlockedBy(MakeQuestFact(QuestState.IsFailed));
            Assert.IsFalse(Validate().Any(i => i.Rule == "V22"));
        }

        [Test]
        public void V19_FactionRankFactAboveLadder_IsError()
        {
            var rank = Make<FactionRankFact>("FactionRankFact_Gang_5").Init(ListedFaction("gang"), 5);
            _quest.steps[0].parts.Add(Part(rank));
            StringAssert.Contains("ranks go to 1", Single(Validate(), "V19", IssueSeverity.Error).Message);
        }

        [Test]
        public void V28_BadActsFactsAndTags_AreErrors()
        {
            var listed = ListedFaction("company");
            var outside = Faction("gang");
            var reward = Reward(RewardFactType.Quest, "_questFact", MakeQuestFact(QuestState.IsCompleted));
            SetRewardActs(reward,
                new Game.Factions.FactionAct(Game.Factions.FactionActKind.Join, listed, "nope"),
                new Game.Factions.FactionAct(Game.Factions.FactionActKind.Join, listed));
            var outsideFact = Make<FactionMemberFact>("FactionMemberFact_Gang").Init(outside);
            _sources.AllFacts = _sources.AllFacts.Append(outsideFact).ToArray();
            _quest.joinChainOf = outside;

            var issues = QuestValidator.ValidateFactions(QuestReferenceIndex.Build(_sources));
            Assert.AreEqual(3, issues.Count(i => i.Rule == "V28" && i.Severity == IssueSeverity.Error), string.Join(" | ", issues));
            Assert.IsTrue(issues.Any(i => i.Message.Contains("nope")));
        }

        [Test]
        public void FactionActs_AreSettersOfFactsOnTheirFaction()
        {
            var faction = ListedFaction("company");
            var other = Faction("gang");
            var member = Make<FactionMemberFact>("FactionMemberFact_Company").Init(faction);
            var otherFact = Make<FactionMemberFact>("FactionMemberFact_Gang").Init(other);
            _sources.AllFacts = _sources.AllFacts.Append(member).Append(otherFact).ToArray();

            var node = Make<ChoiceDialogueNode>("Choice_Join");
            node.choices = new[]
            {
                new ChoiceOption { text = "I'll join", factionActs = new[] { new Game.Factions.FactionAct(Game.Factions.FactionActKind.Join, faction) } }
            };
            _sources.DialogueNodes = new DialogueNode[] { node };
            var reward = Reward(RewardFactType.Quest, "_questFact", MakeQuestFact(QuestState.IsCompleted));
            SetRewardActs(reward, new Game.Factions.FactionAct(Game.Factions.FactionActKind.SetRank, faction, "r1"));

            var index = QuestReferenceIndex.Build(_sources);
            var setters = index.GetSetters(member);
            Assert.IsTrue(setters.Any(l => l.Source == FactLinkSource.FactionChoiceAct && l.Owner == node));
            Assert.IsTrue(setters.Any(l => l.Source == FactLinkSource.FactionRewardAct && l.Owner == reward));
            Assert.IsEmpty(index.GetSetters(otherFact));
            Assert.AreEqual(2, index.FactionActs.Count);
        }

        // ── Shunned access (spec-faction-4-shunned-behavior) ─────────────────────

        private const System.Reflection.BindingFlags PrivateField =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        private static void SetField(object target, System.Type type, string name, object value) =>
            type.GetField(name, PrivateField).SetValue(target, value);

        private List<ValidationIssue> AllMemoryIssues() =>
            QuestValidator.ValidateAllMemories(QuestReferenceIndex.Build(_sources));

        [Test]
        public void V30_QuestInProgressWithoutQuest_IsError()
        {
            _acceptNode.shunnedAccess = ShunnedAccess.QuestInProgress;
            var issue = Single(AllMemoryIssues(), "V30", IssueSeverity.Error);
            Assert.AreSame(_offer, issue.Context);
            _acceptNode.shunnedQuest = _quest;
            Assert.IsFalse(AllMemoryIssues().Any(i => i.Rule == "V30"));
        }

        [Test]
        public void V30_FineTopicOnNonAuthority_IsWarning_FineOnAnAuthority()
        {
            var company = ListedFaction("company");
            _acceptNode.shunnedAccess = ShunnedAccess.FineTopic;
            Single(AllMemoryIssues(), "V30", IssueSeverity.Warning);

            SetField(company, typeof(Game.Factions.FactionSO), "_authorityNpc", _npc);
            Assert.IsFalse(AllMemoryIssues().Any(i => i.Rule == "V30"));
        }

        [Test]
        public void V30_QuestInProgressOnARivalsJoinChain_IsWarning()
        {
            var company = ListedFaction("company");
            _acceptNode.shunnedAccess = ShunnedAccess.QuestInProgress;
            _acceptNode.shunnedQuest = _quest;
            _quest.joinChainOf = Faction("gang");
            StringAssert.Contains("rival", Single(AllMemoryIssues(), "V30", IssueSeverity.Warning).Message);

            _quest.joinChainOf = company;
            SetField(_npc, typeof(NPCEntity), "_serviceFaction", company);
            Assert.IsFalse(AllMemoryIssues().Any(i => i.Rule == "V30"), "its own faction's chain");
        }

        // ── Fines (spec-faction-5-witnessed-murder-and-fine) ─────────────────────

        private ChoiceDialogueNode PayFineChoice(Game.Factions.FactionSO faction)
        {
            var node = Make<ChoiceDialogueNode>("Choice_Fine");
            node.choices = new[]
            {
                new ChoiceOption { text = "Pay", factionActs = new[] { new Game.Factions.FactionAct(Game.Factions.FactionActKind.PayFine, faction) } }
            };
            _acceptNode.nextNode = node; // reached from the guard's offer memory: the guard owns the choice
            _sources.DialogueNodes = new DialogueNode[] { node };
            return node;
        }

        private List<ValidationIssue> FactionIssues() => QuestValidator.ValidateFactions(QuestReferenceIndex.Build(_sources));

        [Test]
        public void V31_PayFineOnNonAuthority_IsWarning()
        {
            var company = ListedFaction("company");
            var node = PayFineChoice(company);
            var issue = Single(FactionIssues(), "V31", IssueSeverity.Warning);
            Assert.AreSame(node, issue.Context);
            StringAssert.Contains("isn't the authority", issue.Message);
        }

        [Test]
        public void V31_AuthorityWithFineTopicAndFine_IsClean()
        {
            var company = ListedFaction("company").InitFineForTest(_npc, 50, 25);
            PayFineChoice(company);
            _acceptNode.shunnedAccess = ShunnedAccess.FineTopic;
            var issues = FactionIssues();
            Assert.IsFalse(issues.Any(i => i.Rule == "V31"), string.Join(" | ", issues));
        }

        [Test]
        public void V31_AuthorityWithoutFineTopicPayChoiceOrFine_IsWarning()
        {
            var company = ListedFaction("company").InitFineForTest(_npc, 0);
            var issues = FactionIssues().Where(i => i.Rule == "V31").ToList();
            Assert.AreEqual(3, issues.Count, string.Join(" | ", issues));
            Assert.IsTrue(issues.All(i => i.Severity == IssueSeverity.Warning && i.Context == company));
            Assert.IsTrue(issues.Any(i => i.Message.Contains("no FineTopic")));
            Assert.IsTrue(issues.Any(i => i.Message.Contains("pays its fine")));
            Assert.IsTrue(issues.Any(i => i.Message.Contains("fine of 0")));
        }

        [Test]
        public void V31_PayChoiceForAnotherFaction_IsWarning()
        {
            var company = ListedFaction("company").InitFineForTest(_npc, 50);
            var sub = Faction("company_sub");
            _sources.FactionCatalog.Init(new List<Game.Factions.FactionSO> { company, sub });
            sub.InitFineForTest(_npc, 20);
            PayFineChoice(company);
            _acceptNode.shunnedAccess = ShunnedAccess.FineTopic;
            var issue = Single(FactionIssues(), "V31", IssueSeverity.Warning);
            Assert.AreSame(sub, issue.Context);
        }

        [Test]
        public void V31_FactionWithoutAuthority_IsInfo()
        {
            var company = ListedFaction("company");
            Assert.AreSame(company, Single(FactionIssues(), "V31", IssueSeverity.Info).Context);
        }

        [Test]
        public void V31_RewardPardon_IsNotTiedToTheAuthority()
        {
            var company = ListedFaction("company");
            var reward = Reward(RewardFactType.Quest, "_questFact", MakeQuestFact(QuestState.IsCompleted));
            SetRewardActs(reward, new Game.Factions.FactionAct(Game.Factions.FactionActKind.PayFine, company));
            Assert.IsFalse(FactionIssues().Any(i => i.Rule == "V31" && i.Severity == IssueSeverity.Warning));
        }

        [Test]
        public void V30_ServiceFactionOutsideCatalog_IsWarning()
        {
            ListedFaction("company");
            SetField(_npc, typeof(NPCEntity), "_serviceFaction", Faction("gang"));
            var issue = Single(QuestValidator.ValidateFactions(QuestReferenceIndex.Build(_sources)), "V30", IssueSeverity.Warning);
            Assert.AreSame(_npc, issue.Context);
        }
    }
}
