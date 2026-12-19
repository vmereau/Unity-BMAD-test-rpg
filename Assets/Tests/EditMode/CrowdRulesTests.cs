using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-7-crowd / spec-camp-brawl-response: who joins the crowd, what an impact means to it, the bark
    /// cooldown, the brawl crowd's take filter and ring angles.
    /// </summary>
    public class CrowdRulesTests
    {
        [Test]
        public void CanTake_AFreeLoadedMan_Yes() =>
            Assert.IsTrue(CrowdRules.CanTake(true, false, false, false, false, true));

        [TestCase(false, false, false, false, false, true, TestName = "CanTake_NotLoaded_No")]
        [TestCase(true, true, false, false, false, true, TestName = "CanTake_InTheFight_No")]
        [TestCase(true, false, true, false, false, true, TestName = "CanTake_Dead_No")]
        [TestCase(true, false, false, true, false, true, TestName = "CanTake_Unconscious_No")]
        [TestCase(true, false, false, false, true, true, TestName = "CanTake_Asleep_No")]
        [TestCase(true, false, false, false, false, false, TestName = "CanTake_BusyFightingOrTalking_No")]
        public void CanTake_Refused(bool loaded, bool fighter, bool dead, bool ko, bool asleep, bool free) =>
            Assert.IsFalse(CrowdRules.CanTake(loaded, fighter, dead, ko, asleep, free));

        [Test]
        public void TryEventOf_PlayerHitsFighter_PlayerHit()
        {
            Assert.IsTrue(CrowdRules.TryEventOf(true, false, false, true, CombatImpactKind.Hit, CombatImpactFlags.None, out var e));
            Assert.AreEqual(CrowdEvent.PlayerHit, e);
        }

        [Test]
        public void TryEventOf_FighterHitsPlayer_FighterHit()
        {
            Assert.IsTrue(CrowdRules.TryEventOf(false, true, true, false, CombatImpactKind.Hit, CombatImpactFlags.Finisher, out var e));
            Assert.AreEqual(CrowdEvent.FighterHit, e);
        }

        [TestCase(CombatImpactKind.Hit)]
        [TestCase(CombatImpactKind.Block)]
        public void TryEventOf_Kick_WinsOverTheHitOrBlock(CombatImpactKind kind)
        {
            Assert.IsTrue(CrowdRules.TryEventOf(true, false, false, true, kind, CombatImpactFlags.Kick, out var e));
            Assert.AreEqual(CrowdEvent.Kick, e);
        }

        [Test]
        public void TryEventOf_PerfectBlock_Parry()
        {
            Assert.IsTrue(CrowdRules.TryEventOf(false, true, true, false, CombatImpactKind.PerfectBlock, CombatImpactFlags.None, out var e));
            Assert.AreEqual(CrowdEvent.Parry, e);
        }

        [Test]
        public void TryEventOf_PlainBlock_Nothing() =>
            Assert.IsFalse(CrowdRules.TryEventOf(true, false, false, true, CombatImpactKind.Block, CombatImpactFlags.None, out _));

        [Test]
        public void TryEventOf_AThirdMan_Nothing()
        {
            Assert.IsFalse(CrowdRules.TryEventOf(true, false, false, false, CombatImpactKind.Hit, CombatImpactFlags.None, out _));
            Assert.IsFalse(CrowdRules.TryEventOf(false, false, false, true, CombatImpactKind.Hit, CombatImpactFlags.None, out _));
        }

        [Test]
        public void MayBark_WithinCooldown_OnlyWhenIgnored()
        {
            Assert.IsFalse(CrowdRules.MayBark(false, 10f, 8f, 4f));
            Assert.IsTrue(CrowdRules.MayBark(true, 10f, 8f, 4f));
            Assert.IsTrue(CrowdRules.MayBark(false, 12f, 8f, 4f));
        }

        [Test]
        public void PickClip_NeverRepeatsTheLastOfSeveral()
        {
            for (float r = 0f; r < 1f; r += 0.05f) Assert.AreNotEqual(1, CrowdRules.PickClip(3, 1, r));
            Assert.AreEqual(-1, CrowdRules.PickClip(0, -1, 0.5f));
        }

        // --- Brawl crowd (spec-camp-brawl-response) ---

        [Test]
        public void CanTakeIntoBrawl_AFreeBystander_Yes() =>
            Assert.IsTrue(CrowdRules.CanTakeIntoBrawl(true, false, false, false));

        [TestCase(false, false, false, false, TestName = "CanTakeIntoBrawl_NotFree_No")]
        [TestCase(true, true, false, false, TestName = "CanTakeIntoBrawl_WouldJoin_No")]
        [TestCase(true, false, true, false, TestName = "CanTakeIntoBrawl_AlreadySpectating_No")]
        [TestCase(true, false, false, true, TestName = "CanTakeIntoBrawl_RoutineHeldBySomeoneElse_No")]
        public void CanTakeIntoBrawl_Refused(bool canTake, bool wouldJoin, bool spectating, bool held) =>
            Assert.IsFalse(CrowdRules.CanTakeIntoBrawl(canTake, wouldJoin, spectating, held));

        private static float MinGap(IList<float> angles)
        {
            var sorted = angles.OrderBy(a => a).ToList();
            float min = 360f;
            for (int i = 0; i < sorted.Count; i++)
            {
                float next = i + 1 < sorted.Count ? sorted[i + 1] : sorted[0] + 360f;
                min = Mathf.Min(min, next - sorted[i]);
            }
            return min;
        }

        [Test]
        public void SpreadAngles_SameBearing_PushedApart()
        {
            var angles = CrowdRules.SpreadAngles(new List<float> { 10f, 10f, 10f }, 60f);
            Assert.GreaterOrEqual(MinGap(angles), 59.9f);
        }

        [Test]
        public void SpreadAngles_AlreadyApart_Unchanged()
        {
            var angles = CrowdRules.SpreadAngles(new List<float> { 0f, 120f, 240f }, 60f);
            CollectionAssert.AreEqual(new[] { 0f, 120f, 240f }, angles);
        }

        [Test]
        public void SpreadAngles_AcrossZero_KeepsTheGapAndRange()
        {
            var angles = CrowdRules.SpreadAngles(new List<float> { 355f, 5f, -720f }, 60f);
            Assert.GreaterOrEqual(MinGap(angles), 59.9f);
            foreach (float a in angles) Assert.That(a, Is.InRange(0f, 360f));
        }

        [Test]
        public void SpreadAngles_TooManyForTheGap_FullRingEvenly()
        {
            var angles = CrowdRules.SpreadAngles(new List<float> { 0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f }, 60f);
            Assert.GreaterOrEqual(MinGap(angles), 360f / 8f - 0.1f);
        }

        [Test]
        public void SpreadAngles_OneOrNone_Unchanged()
        {
            CollectionAssert.AreEqual(new[] { 42f }, CrowdRules.SpreadAngles(new List<float> { 42f }, 60f));
            Assert.AreEqual(0, CrowdRules.SpreadAngles(new List<float>(), 60f).Count);
        }
    }
}
