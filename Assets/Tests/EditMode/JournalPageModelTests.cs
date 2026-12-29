using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Quest;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-journal-tab-and-seven-tab-hub: what the Journal page shows (paragraph order, NEXT, the state line), NEW ENTRY,
    /// and the seen counts kept by <see cref="WorldStateManager"/> (null vs empty restore).
    /// </summary>
    public class JournalPageModelTests
    {
        private static readonly FieldInfo s_instanceField =
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);

        private WorldStateManager _wsm;
        private readonly List<Object> _cleanup = new List<Object>();
        private readonly List<string> _paragraphs = new List<string>();

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("WorldStateManager_Test");
            _wsm = go.AddComponent<WorldStateManager>();
            _cleanup.Add(go);
            s_instanceField.SetValue(null, _wsm);
        }

        [TearDown]
        public void TearDown()
        {
            s_instanceField.SetValue(null, null);
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private WorldFact Fact(string key)
        {
            var fact = ScriptableObject.CreateInstance<WorldFact>().Init(key);
            _cleanup.Add(fact);
            return fact;
        }

        private void Set(WorldFact fact) => _wsm.SetWorldEvent(fact, true);

        private static QuestPart Part(WorldFact fact, string entry) => new QuestPart { fact = fact, entry = entry };

        private static QuestStep Step(string lead, params QuestPart[] parts) =>
            new QuestStep { title = "Step", description = lead, parts = new List<QuestPart>(parts) };

        // Counted Twice in small: start, two steps done, a third open with no active part.
        private WorldFact _start, _a1, _a2, _b1, _c1, _note, _done, _failed;

        private QuestSO CountedTwice()
        {
            _start = Fact("Start"); _a1 = Fact("A1"); _a2 = Fact("A2"); _b1 = Fact("B1"); _c1 = Fact("C1");
            _note = Fact("Note"); _done = Fact("Done"); _failed = Fact("Failed");
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            _cleanup.Add(quest);
            quest.questId = "CountedTwice";
            quest.title = "Counted Twice";
            quest.giver = "Reeve Tellier";
            quest.startPart = Part(_start, "The barn is short every dawn.");
            quest.steps = new List<QuestStep>
            {
                Step("Ask around the farm.", Part(_a1, "Pim says nobody watches."), Part(_a2, "Gerrit doubts a worker.")),
                Step("Ask the cook.", Part(_b1, "Aldo says after midnight.")),
                Step("Wait by the tithe barn after midnight.", Part(_c1, "I caught Vogel.")),
            };
            quest.notes = new List<QuestPart> { Part(_note, "Vogel lost his key.") };
            quest.completedParts = new List<QuestPart> { Part(_done, "I gave Tellier the name.") };
            quest.failedParts = new List<QuestPart> { Part(_failed, "Tellier is dead.") };
            return quest;
        }

        private List<string> Paragraphs(QuestSO quest)
        {
            JournalPageModel.Paragraphs(quest, _paragraphs);
            return _paragraphs;
        }

        // ── Paragraphs ────────────────────────────────────────────────────────

        [Test]
        public void NotStarted_NoParagraphsNoNext()
        {
            var quest = CountedTwice();
            Assert.AreEqual(0, Paragraphs(quest).Count);
            Assert.IsNull(JournalPageModel.NextLead(quest));
        }

        [Test]
        public void OpenQuest_StartThenStepEntriesInOrder_NextIsFirstOpenStepLead()
        {
            var quest = CountedTwice();
            Set(_start); Set(_a1); Set(_a2); Set(_b1);
            CollectionAssert.AreEqual(new[]
            {
                "The barn is short every dawn.", "Pim says nobody watches.", "Gerrit doubts a worker.", "Aldo says after midnight.",
            }, Paragraphs(quest));
            Assert.AreEqual("Wait by the tithe barn after midnight.", JournalPageModel.NextLead(quest));
        }

        [Test]
        public void PartlyDoneStep_ShowsItsActivePartsAndStaysNext()
        {
            var quest = CountedTwice();
            Set(_start); Set(_a2);
            CollectionAssert.AreEqual(new[] { "The barn is short every dawn.", "Gerrit doubts a worker." }, Paragraphs(quest));
            Assert.AreEqual("Ask around the farm.", JournalPageModel.NextLead(quest));
        }

        [Test]
        public void Notes_AfterStepEntries_WhileStarted()
        {
            var quest = CountedTwice();
            Set(_note);
            Assert.AreEqual(0, Paragraphs(quest).Count, "not started: no note");
            Set(_start); Set(_a1);
            CollectionAssert.AreEqual(new[] { "The barn is short every dawn.", "Pim says nobody watches.", "Vogel lost his key." },
                Paragraphs(quest));
        }

        [Test]
        public void Done_EndsWithOutcomeEntry_NoNext()
        {
            var quest = CountedTwice();
            Set(_start); Set(_a1); Set(_done);
            var list = Paragraphs(quest);
            Assert.AreEqual("I gave Tellier the name.", list[list.Count - 1]);
            Assert.IsNull(JournalPageModel.NextLead(quest));
            Assert.AreEqual("Reeve Tellier · done", JournalPageModel.StateLine(quest.giver, JournalPageModel.StateWord(quest)));
        }

        [Test]
        public void Failed_EndsWithFailedEntry_NoNext()
        {
            var quest = CountedTwice();
            Set(_start); Set(_failed);
            CollectionAssert.AreEqual(new[] { "The barn is short every dawn.", "Tellier is dead." }, Paragraphs(quest));
            Assert.IsNull(JournalPageModel.NextLead(quest));
            Assert.AreEqual(JournalPageModel.FailedWord, JournalPageModel.StateWord(quest));
        }

        [Test]
        public void EmptyEntries_AreSkipped()
        {
            var quest = CountedTwice();
            quest.steps[0] = Step("Ask around the farm.", Part(_a1, ""), Part(_a2, "  "));
            Set(_start); Set(_a1); Set(_a2);
            Assert.AreEqual(1, Paragraphs(quest).Count);
        }

        [Test]
        public void NextLead_Empty_OrNoSteps_IsNull()
        {
            var quest = CountedTwice();
            Set(_start);
            quest.steps[0] = Step("   ", Part(_a1, "x"));
            Assert.IsNull(JournalPageModel.NextLead(quest), "blank lead");
            quest.steps = new List<QuestStep>();
            Assert.IsNull(JournalPageModel.NextLead(quest), "no steps");
        }

        [Test]
        public void CompletedWithoutStart_ShowsStepAndOutcomeEntries()
        {
            var quest = CountedTwice();
            Set(_b1); Set(_note); Set(_done);
            CollectionAssert.AreEqual(new[] { "Aldo says after midnight.", "I gave Tellier the name." }, Paragraphs(quest),
                "listed under Done: no start entry, no notes, but its entries");
        }

        [Test]
        public void NextLead_SkipsStepsWithoutParts()
        {
            var quest = CountedTwice();
            quest.steps.Insert(0, new QuestStep { title = "Empty", description = "Never completes.", parts = new List<QuestPart>() });
            Set(_start);
            Assert.AreEqual("Ask around the farm.", JournalPageModel.NextLead(quest));
        }

        [Test]
        public void NextLead_StepSkippedByALaterOne_ShowsTheStepAfterIt()
        {
            var quest = CountedTwice();
            Set(_start); Set(_b1);
            Assert.AreEqual("Wait by the tithe barn after midnight.", JournalPageModel.NextLead(quest));
        }

        [Test]
        public void NextLead_LastStepDoneFirst_ShowsTheClosestOpenStepBefore()
        {
            var quest = CountedTwice();
            Set(_start); Set(_c1);
            Assert.AreEqual("Ask the cook.", JournalPageModel.NextLead(quest));
        }

        [Test]
        public void NextLead_EveryStepDone_IsNull()
        {
            var quest = CountedTwice();
            Set(_start); Set(_a1); Set(_a2); Set(_b1); Set(_c1);
            Assert.IsNull(JournalPageModel.NextLead(quest));
        }

        /// <summary>The real quests whose last thing to do is to tell somebody: NEXT names that step, and every ending closes it.</summary>
        [TestCase("WarehouseInventory", "Tell Basile")]
        [TestCase("SealedPassage", "Tell Stefan")]
        [TestCase("SnoringGuard", "Tell Ansel")]
        [TestCase("WorkersRation", "Tell Tonio")]
        [TestCase("WorkersSandwich", "Tell Tonio")]
        [TestCase("CooksExperiment", "Tell Tonio")]
        public void NextLead_WorkDone_SaysWhoToTell_UntilAnyEnding(string questId, string title)
        {
            var quest = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestSO>($"Assets/_Game/Data/Quests/{questId}/Quest_{questId}.asset");
            Assert.IsNotNull(quest, questId);
            MakeTrue(quest.startPart.fact);
            for (int i = 0; i < quest.steps.Count - 1; i++)
                foreach (QuestPart part in quest.steps[i].parts) MakeTrue(part.fact);

            QuestStep last = quest.steps[quest.steps.Count - 1];
            Assert.AreEqual(title, last.title);
            Assert.AreEqual(last.description, JournalPageModel.NextLead(quest));

            foreach (QuestPart ending in quest.completedParts)
            {
                _wsm.SetFact(ending.fact, true);
                Assert.IsTrue(_wsm.GetFact(last.parts[0].fact), ending.fact.name);
                _wsm.SetFact(ending.fact, false);
                Assert.IsFalse(_wsm.GetFact(last.parts[0].fact), ending.fact.name);
            }
        }

        private void MakeTrue(Fact fact)
        {
            switch (fact)
            {
                case MealEatenFact meal: _wsm.ClaimMealBonus(meal.Meal); break;
                case CraftedFact crafted: _wsm.AddRecipeCraft(crafted.Recipe); break;
                case RecipeFact recipe: _wsm.SetRecipeKnown(recipe); break;
                default: _wsm.SetFact(fact, true); break;
            }
            Assert.IsTrue(_wsm.GetFact(fact), fact.name);
        }

        [Test]
        public void StateLine_GiverOrStateAlone()
        {
            Assert.AreEqual("Reeve Tellier · in progress", JournalPageModel.StateLine("Reeve Tellier", JournalPageModel.InProgressWord));
            Assert.AreEqual("in progress", JournalPageModel.StateLine("", JournalPageModel.InProgressWord));
            Assert.AreEqual("in progress", JournalPageModel.StateLine(null, JournalPageModel.InProgressWord));
        }

        // ── NEW ENTRY and seen counts ─────────────────────────────────────────

        [Test]
        public void HasNewEntry_OnlyWhenMoreThanSeen()
        {
            Assert.IsTrue(JournalPageModel.HasNewEntry(3, 2));
            Assert.IsTrue(JournalPageModel.HasNewEntry(1, 0), "a quest started since the journal was closed");
            Assert.IsFalse(JournalPageModel.HasNewEntry(3, 3));
            Assert.IsFalse(JournalPageModel.HasNewEntry(0, 0));
        }

        [Test]
        public void JournalSeen_MarkCaptureRestore_RoundTrip()
        {
            _wsm.MarkJournalSeen("CountedTwice", 3);
            Assert.AreEqual(3, _wsm.GetJournalSeen("CountedTwice"));
            var saved = _wsm.CaptureJournalSeen();
            _wsm.MarkJournalSeen("CountedTwice", 5);
            _wsm.RestoreJournalSeen(saved);
            Assert.AreEqual(3, _wsm.GetJournalSeen("CountedTwice"));
            Assert.IsFalse(_wsm.JournalSeenUnknown);
        }

        [Test]
        public void JournalSeen_RestoreNull_IsUnknownUntilMarked()
        {
            _wsm.MarkJournalSeen("CountedTwice", 3);
            _wsm.RestoreJournalSeen(null);
            Assert.IsTrue(_wsm.JournalSeenUnknown, "old save: take a baseline on the next open");
            Assert.AreEqual(0, _wsm.GetJournalSeen("CountedTwice"));
            _wsm.MarkJournalSeen("CountedTwice", 2);
            Assert.IsFalse(_wsm.JournalSeenUnknown);
        }

        [Test]
        public void JournalSeen_CaptureWhileUnknown_IsNull_SoAResaveStaysUnknown()
        {
            _wsm.RestoreJournalSeen(null);
            Assert.IsNull(_wsm.CaptureJournalSeen(), "old save saved again before the journal was opened");
            _wsm.RestoreJournalSeen(_wsm.CaptureJournalSeen());
            Assert.IsTrue(_wsm.JournalSeenUnknown);
            _wsm.MarkJournalSeen("CountedTwice", 1);
            Assert.IsNotNull(_wsm.CaptureJournalSeen());
        }

        [Test]
        public void JournalSeen_RestoreEmpty_NothingSeenAndKnown()
        {
            _wsm.MarkJournalSeen("CountedTwice", 3);
            _wsm.RestoreJournalSeen(new Dictionary<string, int>());
            Assert.IsFalse(_wsm.JournalSeenUnknown, "new game: quests started later are marked");
            Assert.AreEqual(0, _wsm.GetJournalSeen("CountedTwice"));
        }

        [Test]
        public void JournalSeen_EmptyId_Ignored()
        {
            _wsm.MarkJournalSeen("", 3);
            Assert.AreEqual(0, _wsm.GetJournalSeen(""));
            Assert.AreEqual(0, _wsm.CaptureJournalSeen().Count);
        }
    }
}
