using System.Collections.Generic;
using System.Reflection;
using Game.Audio;
using Game.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="SpeechBurst"/>: order, spacing, limit and line reuse in a group reaction.</summary>
    public class SpeechBurstTests
    {
        private const float EPS = 1e-4f;
        private const int MAX = 3;
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private BarkSetSO Set(params string[] lines)
        {
            var set = ScriptableObject.CreateInstance<BarkSetSO>();
            _created.Add(set);
            var entries = new BarkLine[lines.Length];
            for (int i = 0; i < lines.Length; i++) entries[i] = new BarkLine { id = i + 1, text = lines[i] };
            typeof(BarkSetSO).GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(set, entries);
            return set;
        }

        [Test]
        public void Join_FirstSpeaksNow_OthersAreSpaced_FourthHasNoRoom()
        {
            var burst = new SpeechBurst();
            Assert.AreEqual(10f, burst.Join(10f, 0.5f), EPS);
            Assert.AreEqual(10.5f, burst.Join(10f, 0.5f), EPS);
            Assert.IsTrue(burst.HasRoom(MAX));
            Assert.AreEqual(10.8f, burst.Join(10f, 0.3f), EPS);
            Assert.IsFalse(burst.HasRoom(MAX));
        }

        [Test]
        public void Join_LateBark_StartsAtOnceWhenTheGapIsOver()
        {
            var burst = new SpeechBurst();
            burst.Join(10f, 0.5f);
            Assert.AreEqual(10.9f, burst.Join(10.9f, 0.5f), EPS);
        }

        [Test]
        public void Refresh_KeepsTheGroupInsideTheWindow_ThenForgetsIt()
        {
            BarkSetSO set = Set("Thief!");
            var burst = new SpeechBurst();
            burst.MarkUsed(set.GetLine(0));
            for (int i = 0; i < MAX; i++) burst.Join(10f, 0.5f); // last starts at 11
            burst.Refresh(11.9f, 1f);
            Assert.IsFalse(burst.HasRoom(MAX));
            burst.Refresh(12.1f, 1f);
            Assert.IsTrue(burst.HasRoom(MAX));
            Assert.IsFalse(burst.IsUsed(set.GetLine(0)));
            Assert.AreEqual(12.1f, burst.Join(12.1f, 0.5f), EPS);
        }

        [Test]
        public void Refresh_ForgetsLines_EvenWhenNobodyJoined()
        {
            BarkSetSO set = Set("Thief!");
            var burst = new SpeechBurst();
            burst.MarkUsed(set.GetLine(0));
            burst.Refresh(10f, 1f);
            Assert.IsFalse(burst.IsUsed(set.GetLine(0)), "a set must never stay silent for good");
        }

        [Test]
        public void Escalation_OnlyAboveEverythingSaid()
        {
            var burst = new SpeechBurst();
            Assert.IsFalse(burst.IsEscalation(5), "an empty group has nothing to escalate from");
            burst.Join(10f, 0.5f, 1);
            burst.Join(10f, 0.5f, 0);
            Assert.IsFalse(burst.IsEscalation(0));
            Assert.IsFalse(burst.IsEscalation(1));
            Assert.IsTrue(burst.IsEscalation(2));
            burst.Reset();
            Assert.IsFalse(burst.IsEscalation(2));
        }

        [Test]
        public void Release_GivesALineBack()
        {
            BarkSetSO set = Set("A");
            var burst = new SpeechBurst();
            burst.MarkUsed(set.GetLine(0));
            burst.Release(set.GetLine(0));
            Assert.AreEqual(0, burst.PickUnused(set, -1, 0f));
        }

        [Test]
        public void PickUnused_NeverRepeatsALine_ThenRefuses()
        {
            BarkSetSO set = Set("A", "B", "C");
            var burst = new SpeechBurst();
            var said = new HashSet<int>();
            for (int i = 0; i < 3; i++)
            {
                int index = burst.PickUnused(set, -1, 0.99f);
                Assert.IsTrue(said.Add(index), $"line {index} said twice");
                burst.MarkUsed(set.GetLine(index));
            }
            Assert.AreEqual(-1, burst.PickUnused(set, -1, 0.5f));
        }

        [Test]
        public void PickUnused_AvoidsTheLastLine_UnlessItIsTheOnlyOneLeft()
        {
            BarkSetSO set = Set("A", "B");
            var burst = new SpeechBurst();
            foreach (float r in new[] { 0f, 0.5f, 1f }) Assert.AreEqual(1, burst.PickUnused(set, 0, r));
            burst.MarkUsed(set.GetLine(1));
            Assert.AreEqual(0, burst.PickUnused(set, 0, 0.5f));
        }

        [Test]
        public void PickUnused_SameIdInAnotherSet_IsAnotherLine()
        {
            BarkSetSO shared = Set("Thief!"), own = Set("Stop.");
            var burst = new SpeechBurst();
            burst.MarkUsed(shared.GetLine(0));
            Assert.AreEqual(0, burst.PickUnused(own, -1, 0f));
            Assert.AreEqual(-1, burst.PickUnused(null, -1, 0f));
        }

        [TestCase(false, 5, 0, true)]
        [TestCase(true, 1, 0, false)]
        [TestCase(true, 1, 1, true)]
        [TestCase(true, 1, 2, true)]
        public void ShouldReplace_NeedsEqualOrHigherPriority(bool speaking, int current, int next, bool expected) =>
            Assert.AreEqual(expected, SpeechBurst.ShouldReplace(speaking, current, next));
    }
}
