using System.Collections.Generic;
using Game.Quest;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>spec-quest-banner: label, title fallback, queue dedup and animation of the quest banner.</summary>
    public class QuestBannerRulesTests
    {
        private QuestSO _a;
        private QuestSO _b;

        [SetUp]
        public void SetUp()
        {
            _a = ScriptableObject.CreateInstance<QuestSO>();
            _b = ScriptableObject.CreateInstance<QuestSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        [TestCase(QuestBannerKind.Started, "QUEST STARTED")]
        [TestCase(QuestBannerKind.Completed, "QUEST COMPLETED")]
        [TestCase(QuestBannerKind.Failed, "QUEST FAILED")]
        public void Label_PerKind(QuestBannerKind kind, string expected) =>
            Assert.AreEqual(expected, QuestBannerRules.Label(kind));

        [TestCase(" The Count ", "Warehouse", "The Count")]
        [TestCase("", "Warehouse", "Warehouse")]
        [TestCase("  ", null, "")]
        [TestCase(null, null, "")]
        public void DisplayTitle_FallsBackToIdThenEmpty(string title, string id, string expected) =>
            Assert.AreEqual(expected, QuestBannerRules.DisplayTitle(title, id));

        [Test]
        public void TryEnqueue_Burst_KeepsOrder()
        {
            var q = new List<QuestBannerEntry>();
            Assert.IsTrue(QuestBannerRules.TryEnqueue(q, new QuestBannerEntry(QuestBannerKind.Started, _a), false, default));
            Assert.IsTrue(QuestBannerRules.TryEnqueue(q, new QuestBannerEntry(QuestBannerKind.Completed, _a), false, default));
            Assert.AreEqual(2, q.Count);
            Assert.AreEqual(QuestBannerKind.Started, q[0].Kind);
            Assert.AreEqual(QuestBannerKind.Completed, q[1].Kind);
        }

        [Test]
        public void TryEnqueue_DuplicateQueuedOrShowing_Ignored()
        {
            var q = new List<QuestBannerEntry>();
            var started = new QuestBannerEntry(QuestBannerKind.Started, _a);
            QuestBannerRules.TryEnqueue(q, started, false, default);
            Assert.IsFalse(QuestBannerRules.TryEnqueue(q, started, false, default), "already queued");

            var empty = new List<QuestBannerEntry>();
            Assert.IsFalse(QuestBannerRules.TryEnqueue(empty, started, true, started), "already showing");
            Assert.IsTrue(QuestBannerRules.TryEnqueue(empty, new QuestBannerEntry(QuestBannerKind.Started, _b), true, started),
                "another quest");
        }

        [Test]
        public void TryEnqueue_PastCap_DropsOldest()
        {
            var q = new List<QuestBannerEntry>();
            var quests = new List<QuestSO>();
            for (int i = 0; i <= QuestBannerRules.MaxQueued; i++)
            {
                var quest = ScriptableObject.CreateInstance<QuestSO>();
                quests.Add(quest);
                QuestBannerRules.TryEnqueue(q, new QuestBannerEntry(QuestBannerKind.Started, quest), false, default);
            }
            Assert.AreEqual(QuestBannerRules.MaxQueued, q.Count);
            Assert.AreSame(quests[1], q[0].Quest, "oldest dropped");
            Assert.AreSame(quests[quests.Count - 1], q[q.Count - 1].Quest, "newest kept last");
            foreach (var quest in quests) Object.DestroyImmediate(quest);
        }

        [Test]
        public void TryEnqueue_NullQuest_Ignored()
        {
            var q = new List<QuestBannerEntry>();
            Assert.IsFalse(QuestBannerRules.TryEnqueue(q, new QuestBannerEntry(QuestBannerKind.Started, null), false, default));
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void Evaluate_Endpoints()
        {
            QuestBannerFrame start = QuestBannerRules.Evaluate(0f);
            Assert.AreEqual(0f, start.Alpha, 1e-4f);
            Assert.AreEqual(QuestBannerRules.TitleStartScale, start.TitleScale, 1e-4f);
            Assert.AreEqual(0f, start.DividerWidth, 1e-4f);
            Assert.IsFalse(start.Done);

            QuestBannerFrame hold = QuestBannerRules.Evaluate(QuestBannerRules.FadeInSeconds + 1f);
            Assert.AreEqual(1f, hold.Alpha, 1e-4f);
            Assert.AreEqual(1f, hold.TitleScale, 1e-4f);
            Assert.AreEqual(1f, hold.DividerWidth, 1e-4f);

            float midOut = QuestBannerRules.FadeInSeconds + QuestBannerRules.HoldSeconds + QuestBannerRules.FadeOutSeconds * 0.5f;
            Assert.AreEqual(0.5f, QuestBannerRules.Evaluate(midOut).Alpha, 1e-3f);

            QuestBannerFrame end = QuestBannerRules.Evaluate(QuestBannerRules.TotalSeconds + 0.01f);
            Assert.AreEqual(0f, end.Alpha, 1e-4f);
            Assert.IsTrue(end.Done);
        }
    }
}
