using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>spec-quest-progress-toast: which step progress raises a toast, and its short texts.</summary>
    public class QuestProgressRulesTests
    {
        private readonly List<QuestProgressEntry> _entries = new List<QuestProgressEntry>();
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private static QuestReportedState State(bool started, bool completed = false, bool failed = false, params bool[] steps) =>
            QuestEventRules.Report(started, completed, failed, (bool[])steps.Clone());

        private List<QuestProgressEntry> Progress(QuestReportedState prev, QuestReportedState now, int[] prevDone, int[] nowDone, int[] totals)
        {
            _entries.Clear();
            QuestProgressRules.Progress(prev, now, prevDone, nowDone, totals, _entries);
            return _entries;
        }

        private static void AssertEntry(QuestProgressEntry e, int step, int done, int total, bool completed)
        {
            Assert.AreEqual(step, e.stepIndex, "step");
            Assert.AreEqual(done, e.done, "done");
            Assert.AreEqual(total, e.total, "total");
            Assert.AreEqual(completed, e.stepCompleted, "stepCompleted");
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(so);
            return so;
        }

        // ── Progress ──────────────────────────────────────────────────────────

        [Test]
        public void PartProgress_OpenStep_RaisesCount()
        {
            var list = Progress(State(true, steps: false), State(true, steps: false), new[] { 1 }, new[] { 2 }, new[] { 4 });
            Assert.AreEqual(1, list.Count);
            AssertEntry(list[0], 0, 2, 4, false);
        }

        [Test]
        public void StepCompleted_RaisesDoneWithFullCount()
        {
            var list = Progress(State(true, steps: false), State(true, steps: true), new[] { 3 }, new[] { 4 }, new[] { 4 });
            Assert.AreEqual(1, list.Count);
            AssertEntry(list[0], 0, 4, 4, true);
        }

        [Test]
        public void NoCountChange_RaisesNothing()
        {
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, steps: false), new[] { 2 }, new[] { 2 }, new[] { 4 }));
        }

        [Test]
        public void CountDrops_RaisesNothing()
        {
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, steps: false), new[] { 2 }, new[] { 1 }, new[] { 4 }));
        }

        [Test]
        public void SingleCountablePart_NoOpenStepToast()
        {
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, steps: false), new[] { 0 }, new[] { 1 }, new[] { 1 }));
        }

        [Test]
        public void NotStarted_RaisesNothing()
        {
            Assert.IsEmpty(Progress(State(false, steps: false), State(false, steps: false), new[] { 0 }, new[] { 2 }, new[] { 4 }));
        }

        [Test]
        public void StartEvaluation_NoPartToasts_ButDoneSteps()
        {
            var list = Progress(State(false, steps: new[] { false, false }), State(true, steps: new[] { true, false }),
                new[] { 1, 0 }, new[] { 1, 2 }, new[] { 1, 4 });
            Assert.AreEqual(1, list.Count);
            AssertEntry(list[0], 0, 1, 1, true);
        }

        [Test]
        public void QuestCompletesThisEvaluation_RaisesNothing()
        {
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, completed: true, steps: true),
                new[] { 1 }, new[] { 2 }, new[] { 2 }));
        }

        [Test]
        public void QuestFailedOrEnded_RaisesNothing()
        {
            Assert.IsEmpty(Progress(State(true, failed: true, steps: false), State(true, failed: true, steps: false),
                new[] { 1 }, new[] { 2 }, new[] { 4 }));
            Assert.IsEmpty(Progress(State(true, completed: true, steps: false), State(true, completed: true, steps: false),
                new[] { 1 }, new[] { 2 }, new[] { 4 }));
        }

        [Test]
        public void AllCountedPartsTrueButStepOpen_WaitsForCompletion()
        {
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, steps: false), new[] { 1 }, new[] { 2 }, new[] { 2 }));
        }

        [Test]
        public void NoCountablePart_OnlyTheDoneEntry()
        {
            var list = Progress(State(true, steps: false), State(true, steps: true), new[] { 0 }, new[] { 0 }, new[] { 0 });
            Assert.AreEqual(1, list.Count);
            AssertEntry(list[0], 0, 0, 0, true);
        }

        [Test]
        public void HighWater_KeepsBestCountSoAFlipDoesNotToastAgain()
        {
            int[] best = QuestProgressRules.HighWater(new[] { 2, 0 }, new[] { 1, 1 });
            CollectionAssert.AreEqual(new[] { 2, 1 }, best);
            CollectionAssert.AreEqual(new[] { 3 }, QuestProgressRules.HighWater(null, new[] { 3 }));
            // the count dropped to 1 then came back to 2: nothing new
            Assert.IsEmpty(Progress(State(true, steps: false), State(true, steps: false), new[] { 2 }, new[] { 2 }, new[] { 4 }));
        }

        [Test]
        public void MissingCounts_ReadAsZero()
        {
            var list = Progress(State(true, steps: false), State(true, steps: false), null, new[] { 1 }, new[] { 3 });
            Assert.AreEqual(1, list.Count);
            AssertEntry(list[0], 0, 1, 3, false);
        }

        // ── Countable parts ───────────────────────────────────────────────────

        [Test]
        public void StartFactAndOwnQuestFact_AreNotCountable()
        {
            var quest = Make<QuestSO>();
            var other = Make<QuestSO>();
            var start = Make<DialogueFact>().Init("Start");
            var crate = Make<DialogueFact>().Init("Crate");
            quest.startPart = new QuestPart { fact = start };
            var own = Make<QuestFact>().Init(quest, QuestState.IsCompleted);
            var foreign = Make<QuestFact>().Init(other, QuestState.IsCompleted);

            Assert.IsFalse(QuestProgressRules.IsCountable(quest, start));
            Assert.IsFalse(QuestProgressRules.IsCountable(quest, own));
            Assert.IsFalse(QuestProgressRules.IsCountable(quest, null));
            Assert.IsTrue(QuestProgressRules.IsCountable(quest, crate));
            Assert.IsTrue(QuestProgressRules.IsCountable(quest, foreign));

            quest.steps.Add(new QuestStep { parts = new List<QuestPart>
            {
                new QuestPart { fact = start }, new QuestPart { fact = crate }, new QuestPart { fact = own },
                new QuestPart { fact = foreign }
            } });
            CollectionAssert.AreEqual(new[] { 2 }, QuestProgressRules.CountableTotals(quest));
        }

        // ── Texts ─────────────────────────────────────────────────────────────

        [Test]
        public void Reason_Formats()
        {
            Assert.AreEqual("Crates checked: 1/4", QuestProgressRules.Reason("Crates checked", "Check the crates", 0, 1, 4, false));
            Assert.AreEqual("Check the crates: 1/4", QuestProgressRules.Reason("", "Check the crates", 0, 1, 4, false));
            Assert.AreEqual("Tunnel followed: 2/2", QuestProgressRules.Reason("Tunnel followed", "Where the tunnel goes", 1, 2, 2, true));
            Assert.AreEqual("The cellar's other door — done", QuestProgressRules.Reason("", "The cellar's other door", 0, 1, 1, true));
            Assert.AreEqual("Into the cellar — done", QuestProgressRules.Reason("Label", "Into the cellar", 0, 1, 1, true));
            Assert.AreEqual("Step 3 — done", QuestProgressRules.Reason(null, " ", 2, 0, 0, true));
        }

        [Test]
        public void Header_FallsBackToQuestId()
        {
            Assert.AreEqual("COUNTED ONCE MORE", QuestProgressRules.Header("Counted Once More", "WarehouseInventory"));
            Assert.AreEqual("WAREHOUSEINVENTORY", QuestProgressRules.Header("", "WarehouseInventory"));
            Assert.AreEqual(string.Empty, QuestProgressRules.Header(null, null));
        }

        [Test]
        public void Xp_FormatAndBudget()
        {
            Assert.AreEqual("+50 XP", QuestProgressRules.FormatXp(50));
            Assert.AreEqual(string.Empty, QuestProgressRules.FormatXp(0));

            int budget = 50;
            Assert.IsTrue(QuestProgressRules.TryConsumeXp(ref budget, 30));
            Assert.IsFalse(QuestProgressRules.TryConsumeXp(ref budget, 30), "more than what is left is not covered");
            Assert.IsTrue(QuestProgressRules.TryConsumeXp(ref budget, 20));
            Assert.AreEqual(0, budget);
            Assert.IsFalse(QuestProgressRules.TryConsumeXp(ref budget, 0));
        }
    }
}
