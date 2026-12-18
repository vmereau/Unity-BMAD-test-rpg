using Game.Combat;
using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>spec-arena-fights-7-crowd: who joins the crowd, what an impact means to it, the bark cooldown.</summary>
    public class ArenaCrowdRulesTests
    {
        [Test]
        public void CanTake_AFreeLoadedMan_Yes() =>
            Assert.IsTrue(ArenaCrowdRules.CanTake(true, false, false, false, false, true));

        [TestCase(false, false, false, false, false, true, TestName = "CanTake_NotLoaded_No")]
        [TestCase(true, true, false, false, false, true, TestName = "CanTake_TheFighter_No")]
        [TestCase(true, false, true, false, false, true, TestName = "CanTake_Dead_No")]
        [TestCase(true, false, false, true, false, true, TestName = "CanTake_Unconscious_No")]
        [TestCase(true, false, false, false, true, true, TestName = "CanTake_Asleep_No")]
        [TestCase(true, false, false, false, false, false, TestName = "CanTake_BusyFightingOrTalking_No")]
        public void CanTake_Refused(bool loaded, bool fighter, bool dead, bool ko, bool asleep, bool free) =>
            Assert.IsFalse(ArenaCrowdRules.CanTake(loaded, fighter, dead, ko, asleep, free));

        [Test]
        public void TryEventOf_PlayerHitsFighter_PlayerHit()
        {
            Assert.IsTrue(ArenaCrowdRules.TryEventOf(true, false, false, true, CombatImpactKind.Hit, CombatImpactFlags.None, out var e));
            Assert.AreEqual(ArenaCrowdEvent.PlayerHit, e);
        }

        [Test]
        public void TryEventOf_FighterHitsPlayer_FighterHit()
        {
            Assert.IsTrue(ArenaCrowdRules.TryEventOf(false, true, true, false, CombatImpactKind.Hit, CombatImpactFlags.Finisher, out var e));
            Assert.AreEqual(ArenaCrowdEvent.FighterHit, e);
        }

        [TestCase(CombatImpactKind.Hit)]
        [TestCase(CombatImpactKind.Block)]
        public void TryEventOf_Kick_WinsOverTheHitOrBlock(CombatImpactKind kind)
        {
            Assert.IsTrue(ArenaCrowdRules.TryEventOf(true, false, false, true, kind, CombatImpactFlags.Kick, out var e));
            Assert.AreEqual(ArenaCrowdEvent.Kick, e);
        }

        [Test]
        public void TryEventOf_PerfectBlock_Parry()
        {
            Assert.IsTrue(ArenaCrowdRules.TryEventOf(false, true, true, false, CombatImpactKind.PerfectBlock, CombatImpactFlags.None, out var e));
            Assert.AreEqual(ArenaCrowdEvent.Parry, e);
        }

        [Test]
        public void TryEventOf_PlainBlock_Nothing() =>
            Assert.IsFalse(ArenaCrowdRules.TryEventOf(true, false, false, true, CombatImpactKind.Block, CombatImpactFlags.None, out _));

        [Test]
        public void TryEventOf_AThirdMan_Nothing()
        {
            Assert.IsFalse(ArenaCrowdRules.TryEventOf(true, false, false, false, CombatImpactKind.Hit, CombatImpactFlags.None, out _));
            Assert.IsFalse(ArenaCrowdRules.TryEventOf(false, false, false, true, CombatImpactKind.Hit, CombatImpactFlags.None, out _));
        }

        [Test]
        public void MayBark_WithinCooldown_OnlyWhenIgnored()
        {
            Assert.IsFalse(ArenaCrowdRules.MayBark(false, 10f, 8f, 4f));
            Assert.IsTrue(ArenaCrowdRules.MayBark(true, 10f, 8f, 4f));
            Assert.IsTrue(ArenaCrowdRules.MayBark(false, 12f, 8f, 4f));
        }

        [Test]
        public void PickClip_NeverRepeatsTheLastOfSeveral()
        {
            for (float r = 0f; r < 1f; r += 0.05f) Assert.AreNotEqual(1, ArenaCrowdRules.PickClip(3, 1, r));
            Assert.AreEqual(-1, ArenaCrowdRules.PickClip(0, -1, 0.5f));
        }
    }
}
