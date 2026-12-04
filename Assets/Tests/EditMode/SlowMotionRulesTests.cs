using Game.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Perfect-parry slow-mo (spec-perfect-parry-moment): the unscaled timeline, the timeScale ownership rule, the pulse
    /// weight, which contacts trigger it, and the shipped config / Player wiring.
    /// </summary>
    public class SlowMotionRulesTests
    {
        private const float TOLERANCE = 1e-4f;
        private const float FRAME = 1f / 60f;
        private const float DELAY = 0.14f;
        private const float SCALE = 0.3f;
        private const float HOLD = 0.3f;
        private const float RECOVER = 0.12f;
        private const string CONFIG = "Assets/_Game/Data/Config/HitStopConfig.asset";
        private const string PLAYER = "Assets/_Game/Prefabs/Player/Player.prefab";

        private static SlowMotionTimeline Started(float delay = DELAY)
        {
            var timeline = new SlowMotionTimeline();
            timeline.Start(delay, SCALE, HOLD, RECOVER);
            return timeline;
        }

        // Whole frames, then the remainder: no float drift from summing frame times.
        private static void Run(SlowMotionTimeline timeline, float seconds)
        {
            int frames = Mathf.FloorToInt(seconds / FRAME);
            for (int i = 0; i < frames; i++) timeline.Tick(FRAME);
            float rest = seconds - frames * FRAME;
            if (rest > 0f) timeline.Tick(rest);
        }

        // --- Timeline --------------------------------------------------------------------------

        [Test]
        public void Parry_WaitsTheFreezeAtNormalSpeed()
        {
            var timeline = Started();
            Assert.AreEqual(SlowMotionPhase.Waiting, timeline.Phase);
            Run(timeline, DELAY - 0.01f);
            Assert.AreEqual(SlowMotionPhase.Waiting, timeline.Phase);
            Assert.AreEqual(1f, timeline.Scale, TOLERANCE);
            Assert.IsFalse(timeline.IsSlowing);
        }

        [Test]
        public void AfterTheFreeze_HoldsSlowScale()
        {
            var timeline = Started();
            Run(timeline, DELAY + 0.05f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
            Assert.AreEqual(SCALE, timeline.Scale, TOLERANCE);
            Run(timeline, HOLD - 0.1f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
        }

        [Test]
        public void Recovery_EasesBackMonotonicallyThenEnds()
        {
            var timeline = Started();
            Run(timeline, DELAY + HOLD + 0.001f);
            Assert.AreEqual(SlowMotionPhase.Recovering, timeline.Phase);
            float previous = timeline.Scale;
            Assert.GreaterOrEqual(previous, SCALE);
            while (timeline.Phase == SlowMotionPhase.Recovering)
            {
                timeline.Tick(0.01f);
                Assert.GreaterOrEqual(timeline.Scale, previous - TOLERANCE);
                previous = timeline.Scale;
            }
            Assert.AreEqual(SlowMotionPhase.Idle, timeline.Phase);
            Assert.AreEqual(1f, timeline.Scale, TOLERANCE);
        }

        [Test]
        public void Recovery_Midpoint_IsHalfway()
        {
            var timeline = Started(0f);
            timeline.Tick(HOLD + RECOVER * 0.5f);
            Assert.AreEqual(SCALE + (1f - SCALE) * 0.5f, timeline.Scale, TOLERANCE); // smoothstep(0.5) = 0.5
        }

        [Test]
        public void WholeMoment_EndsWithinDelayHoldRecover()
        {
            var timeline = Started();
            Run(timeline, DELAY + HOLD + RECOVER + FRAME);
            Assert.IsFalse(timeline.IsActive);
        }

        [Test]
        public void OneLongTick_CarriesAcrossPhases()
        {
            var timeline = Started();
            timeline.Tick(DELAY + HOLD + RECOVER * 0.25f);
            Assert.AreEqual(SlowMotionPhase.Recovering, timeline.Phase);
            timeline.Tick(10f);
            Assert.AreEqual(SlowMotionPhase.Idle, timeline.Phase);
        }

        [Test]
        public void ZeroDelay_SlowsAtOnce()
        {
            var timeline = Started(0f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
            Assert.AreEqual(SCALE, timeline.Scale, TOLERANCE);
        }

        [Test]
        public void NothingToPlay_StaysIdle()
        {
            var timeline = new SlowMotionTimeline();
            timeline.Start(DELAY, SCALE, 0f, 0f);
            Assert.IsFalse(timeline.IsActive);
        }

        [Test]
        public void EmptyRequest_LeavesARunningSlowMoUntouched()
        {
            var timeline = Started();
            Run(timeline, DELAY + HOLD + RECOVER * 0.5f);
            float scale = timeline.Scale;
            timeline.Start(0f, 1f, 0f, 0f);
            Assert.AreEqual(SlowMotionPhase.Recovering, timeline.Phase);
            Assert.AreEqual(scale, timeline.Scale, TOLERANCE);
        }

        [Test]
        public void ZeroScale_IsClamped_NeverReadsAsAPause()
        {
            var timeline = new SlowMotionTimeline();
            timeline.Start(0f, 0f, HOLD, RECOVER);
            Assert.AreEqual(SlowMotionRules.MIN_SCALE, timeline.Scale, TOLERANCE);
        }

        [Test]
        public void NegativeTick_DoesNothing()
        {
            var timeline = Started(0f);
            timeline.Tick(-1f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
            Assert.AreEqual(SCALE, timeline.Scale, TOLERANCE);
        }

        [Test]
        public void SecondParry_WhileHeld_RunsTheFullHoldAgain()
        {
            var timeline = Started(0f);
            Run(timeline, HOLD - 0.05f);
            timeline.Start(DELAY, SCALE, HOLD, RECOVER);
            Run(timeline, HOLD - 0.01f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
            Run(timeline, 0.02f);
            Assert.AreEqual(SlowMotionPhase.Recovering, timeline.Phase);
        }

        [Test]
        public void SecondParry_WhileWaiting_RestartsTheDelay()
        {
            var timeline = Started();
            Run(timeline, 0.1f);
            timeline.Start(DELAY, SCALE, HOLD, RECOVER);
            Run(timeline, 0.1f);
            Assert.AreEqual(SlowMotionPhase.Waiting, timeline.Phase);
            Run(timeline, DELAY - 0.1f + FRAME);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
        }

        [Test]
        public void SecondParry_WhileRecovering_RestartsTheHoldWithoutDelay()
        {
            var timeline = Started();
            Run(timeline, DELAY + HOLD + RECOVER * 0.5f);
            Assert.AreEqual(SlowMotionPhase.Recovering, timeline.Phase);
            timeline.Start(DELAY, SCALE, HOLD, RECOVER);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
            Assert.AreEqual(SCALE, timeline.Scale, TOLERANCE);
            Run(timeline, HOLD - 0.05f);
            Assert.AreEqual(SlowMotionPhase.Slow, timeline.Phase);
        }

        [Test]
        public void Cancel_GoesIdleAtNormalScale()
        {
            var timeline = Started(0f);
            timeline.Cancel();
            Assert.IsFalse(timeline.IsActive);
            Assert.AreEqual(1f, timeline.Scale, TOLERANCE);
        }

        // --- Ownership (pause / load safety) ----------------------------------------------------

        [Test]
        public void Owns_WhenTimeScaleIsWhatItWrote() => Assert.IsTrue(SlowMotionRules.OwnsTimeScale(0.3f, 0.3f));

        [TestCase(0f, Description = "Game menu / death screen paused")]
        [TestCase(1f, Description = "Load finished")]
        public void MenuOrLoadTookOver_NotOwned(float current) => Assert.IsFalse(SlowMotionRules.OwnsTimeScale(current, 0.3f));

        [TestCase(1f, true)]
        [TestCase(0f, false)]
        [TestCase(0.3f, false)]
        public void StartsOnlyAtNormalSpeed(float current, bool expected) =>
            Assert.AreEqual(expected, SlowMotionRules.IsNormalTimeScale(current));

        [TestCase(true, 0.3f, 0.3f, false, Description = "Slowed, untouched: keep going")]
        [TestCase(true, 0f, 0.3f, true, Description = "Menu / death screen paused during the slow-mo")]
        [TestCase(true, 1f, 0.3f, true, Description = "Load finished during the slow-mo")]
        [TestCase(false, 1f, 1f, false, Description = "Waiting on the freeze at normal speed")]
        [TestCase(false, 0f, 1f, true, Description = "Menu opened during the freeze delay: never starts")]
        public void Gate_PerMatrixRow(bool owned, float current, float lastWritten, bool abort) =>
            Assert.AreEqual(abort, SlowMotionRules.MustAbort(owned, current, lastWritten));

        // --- Pulse ------------------------------------------------------------------------------

        [TestCase(0.3f, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(0.65f, 0.5f)]
        public void Pulse_FollowsTheTimeScale(float scale, float expected) =>
            Assert.AreEqual(expected, SlowMotionRules.PulseWeight(scale, SCALE, 1f), TOLERANCE);

        [Test]
        public void Pulse_ScaledByMaxWeight_AndZeroWithoutSlowMo()
        {
            Assert.AreEqual(1f, SlowMotionRules.PulseWeight(SCALE, SCALE, 3f), TOLERANCE);
            Assert.AreEqual(0.6f, SlowMotionRules.PulseWeight(SCALE, SCALE, 0.6f), TOLERANCE);
            Assert.AreEqual(0f, SlowMotionRules.PulseWeight(SCALE, SCALE, 0f), TOLERANCE);
            Assert.AreEqual(0f, SlowMotionRules.PulseWeight(1f, 1f, 1f), TOLERANCE);
        }

        // --- Trigger ----------------------------------------------------------------------------

        [TestCase(HitStopRole.PlayerVictim, CombatImpactKind.PerfectBlock, true, Description = "Player parries an NPC")]
        [TestCase(HitStopRole.PlayerAttacker, CombatImpactKind.PerfectBlock, false, Description = "NPC parries the player")]
        [TestCase(HitStopRole.PlayerVictim, CombatImpactKind.Block, false)]
        [TestCase(HitStopRole.PlayerVictim, CombatImpactKind.Hit, false)]
        [TestCase(HitStopRole.None, CombatImpactKind.PerfectBlock, false, Description = "NPC vs NPC")]
        public void OnlyThePlayersParry_Triggers(HitStopRole role, CombatImpactKind kind, bool expected) =>
            Assert.AreEqual(expected, HitStopRules.TriggersParrySlowMo(role, kind));

        // --- Shipped data -----------------------------------------------------------------------

        [Test]
        public void Config_PerfectBlockFreezesLongerThanBlock_AndSlowMoValuesAreSane()
        {
            var config = AssetDatabase.LoadAssetAtPath<HitStopConfigSO>(CONFIG);
            Assert.IsNotNull(config);
            Assert.Greater(config.perfectBlockDuration, config.blockDuration);
            Assert.LessOrEqual(config.perfectBlockDuration, config.maxDuration);
            Assert.That(config.slowMoScale, Is.InRange(0.05f, 0.99f));
            Assert.Greater(config.slowMoHold + config.slowMoRecover, 0f);
        }

        [Test]
        public void Player_WiresTheSlowMo()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER);
            Assert.IsNotNull(player);
            var slowMo = player.GetComponent<ParrySlowMotion>();
            Assert.IsNotNull(slowMo, "ParrySlowMotion on the Player root");
            var so = new SerializedObject(slowMo);
            Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue, "_config");
            Assert.IsNotNull(so.FindProperty("_pulseVolume").objectReferenceValue, "_pulseVolume");
            Assert.IsNotNull(so.FindProperty("_onPlayerDied").objectReferenceValue, "_onPlayerDied");
            Assert.IsNotNull(so.FindProperty("_onPlayerKnockedOut").objectReferenceValue, "_onPlayerKnockedOut");
            Assert.IsNotNull(so.FindProperty("_onLoadStarted").objectReferenceValue, "_onLoadStarted");
            var feedbackComponent = player.GetComponent<CombatImpactFeedback>();
            Assert.IsNotNull(feedbackComponent, "CombatImpactFeedback on the Player root");
            var feedback = new SerializedObject(feedbackComponent);
            Assert.AreEqual(slowMo, feedback.FindProperty("_parrySlowMotion").objectReferenceValue);
        }
    }
}
