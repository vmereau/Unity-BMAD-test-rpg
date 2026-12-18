using Game.Combat;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class HitStopRulesTests
    {
        private const float TOLERANCE = 1e-5f;
        private const float FRAME = 1f / 60f;

        private HitStopConfigSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HitStopConfigSO>();
            _config.hitStopEnabled = true;
            _config.impulseEnabled = true;
            _config.maxDuration = 0.2f;
            _config.landedHitDuration = 0.06f;
            _config.finisherDuration = 0.09f;
            _config.staggerDuration = 0.08f;
            _config.killDuration = 0.1f;
            _config.hitTakenDuration = 0.07f;
            _config.blockDuration = 0.05f;
            _config.perfectBlockDuration = 0.085f;
            _config.landedHitForce = 0.04f;
            _config.heavyLandedHitForce = 0.08f;
            _config.hitTakenForce = 0.15f;
            _config.blockForce = 0.12f;
            _config.perfectBlockForce = 0.14f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // --- Role ---

        [Test]
        public void RoleOf_NpcVsNpc_IsNone() =>
            Assert.That(HitStopRules.RoleOf(false, false), Is.EqualTo(HitStopRole.None));

        [Test]
        public void RoleOf_PlayerAttacking_IsAttacker() =>
            Assert.That(HitStopRules.RoleOf(true, false), Is.EqualTo(HitStopRole.PlayerAttacker));

        [Test]
        public void RoleOf_PlayerHit_IsVictim() =>
            Assert.That(HitStopRules.RoleOf(false, true), Is.EqualTo(HitStopRole.PlayerVictim));

        // --- Profiles ---

        [Test]
        public void Resolve_NoRole_IsNothing()
        {
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.None, CombatImpactKind.Hit, CombatImpactFlags.Kill);
            Assert.That(p.Duration, Is.EqualTo(0f));
            Assert.That(p.ImpulseForce, Is.EqualTo(0f));
        }

        [Test]
        public void Resolve_NullConfig_IsNothing()
        {
            HitStopProfile p = HitStopRules.Resolve(null, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0f));
        }

        [Test]
        public void Resolve_LandedHit_UsesLandedValues()
        {
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0.06f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.04f).Within(TOLERANCE));
        }

        [TestCase(CombatImpactFlags.Finisher, 0.09f)]
        [TestCase(CombatImpactFlags.Stagger, 0.08f)]
        [TestCase(CombatImpactFlags.Kill, 0.1f)]
        [TestCase(CombatImpactFlags.Finisher | CombatImpactFlags.Stagger, 0.09f)]
        [TestCase(CombatImpactFlags.Finisher | CombatImpactFlags.Stagger | CombatImpactFlags.Kill, 0.1f)]
        public void Resolve_HeavyLandedHit_TakesTheLongestMatchingDurationAndHeavyForce(CombatImpactFlags flags, float expected)
        {
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, flags);
            Assert.That(p.Duration, Is.EqualTo(expected).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.08f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_KickFlagAlone_IsALightLandedHit()
        {
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, CombatImpactFlags.Kick);
            Assert.That(p.Duration, Is.EqualTo(0.06f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.04f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_HeavyDurationShorterThanLanded_KeepsLanded()
        {
            _config.staggerDuration = 0.02f;
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, CombatImpactFlags.Stagger);
            Assert.That(p.Duration, Is.EqualTo(0.06f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_HitTaken_UsesTakenValuesAndIgnoresFlags()
        {
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerVictim, CombatImpactKind.Hit, CombatImpactFlags.Kill);
            Assert.That(p.Duration, Is.EqualTo(0.07f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.15f).Within(TOLERANCE));
        }

        [TestCase(HitStopRole.PlayerAttacker)]
        [TestCase(HitStopRole.PlayerVictim)]
        public void Resolve_Block_SameEitherDirection(HitStopRole role)
        {
            HitStopProfile p = HitStopRules.Resolve(_config, role, CombatImpactKind.Block, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0.05f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.12f).Within(TOLERANCE));
        }

        [TestCase(HitStopRole.PlayerAttacker)]
        [TestCase(HitStopRole.PlayerVictim)]
        public void Resolve_PerfectBlock_SameEitherDirection(HitStopRole role)
        {
            HitStopProfile p = HitStopRules.Resolve(_config, role, CombatImpactKind.PerfectBlock, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0.085f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.14f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_DurationAboveMax_IsClamped()
        {
            _config.killDuration = 1f;
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerAttacker, CombatImpactKind.Hit, CombatImpactFlags.Kill);
            Assert.That(p.Duration, Is.EqualTo(0.2f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_HitStopOff_KeepsTheImpulse()
        {
            _config.hitStopEnabled = false;
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerVictim, CombatImpactKind.Hit, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0f));
            Assert.That(p.ImpulseForce, Is.EqualTo(0.15f).Within(TOLERANCE));
        }

        [Test]
        public void Resolve_ImpulseOff_KeepsTheFreeze()
        {
            _config.impulseEnabled = false;
            HitStopProfile p = HitStopRules.Resolve(_config, HitStopRole.PlayerVictim, CombatImpactKind.Hit, CombatImpactFlags.None);
            Assert.That(p.Duration, Is.EqualTo(0.07f).Within(TOLERANCE));
            Assert.That(p.ImpulseForce, Is.EqualTo(0f));
        }

        // --- Hit result → kind ---

        [TestCase(HitResult.NotBlocked, CombatImpactKind.Hit)]
        [TestCase(HitResult.Blocked, CombatImpactKind.Block)]
        [TestCase(HitResult.PerfectBlock, CombatImpactKind.PerfectBlock)]
        public void TryKindOf_MapsContacts(HitResult result, CombatImpactKind expected)
        {
            Assert.That(CombatImpact.TryKindOf(result, out CombatImpactKind kind), Is.True);
            Assert.That(kind, Is.EqualTo(expected));
        }

        [Test]
        public void TryKindOf_Dodged_IsNoImpact() =>
            Assert.That(CombatImpact.TryKindOf(HitResult.Dodged, out _), Is.False);

        // --- Clock ---

        [Test]
        public void Clock_Request_ExtendsToTheLongerFreezeWithoutAdding()
        {
            var clock = new HitStopClock();
            clock.Request(0.1f);
            clock.Tick(0.06f, 0f);                     // 0.04 left
            clock.Request(0.06f);
            Assert.That(clock.Remaining, Is.EqualTo(0.06f).Within(TOLERANCE));
            clock.Request(0.02f);                      // shorter: ignored
            Assert.That(clock.Remaining, Is.EqualTo(0.06f).Within(TOLERANCE));
        }

        [Test]
        public void Clock_Tick_ReportsTheEndOnce()
        {
            var clock = new HitStopClock();
            clock.Request(0.05f);
            Assert.That(clock.Tick(0.03f, 0f), Is.False);
            Assert.That(clock.IsFrozen, Is.True);
            Assert.That(clock.Tick(0.03f, 0f), Is.True);
            Assert.That(clock.IsFrozen, Is.False);
            Assert.That(clock.Tick(0.03f, 0f), Is.False);
        }

        [Test]
        public void Clock_LocalTime_SkipsTheFrozenPartOnly()
        {
            var clock = new HitStopClock();
            clock.Request(0.05f);
            clock.Tick(0.08f, 0f);                      // 0.05 frozen + 0.03 running
            Assert.That(clock.LocalTimeAt(10.08f), Is.EqualTo(10.03f).Within(TOLERANCE));
            clock.Tick(0.1f, 0f);                       // running: nothing more lost
            Assert.That(clock.LocalTimeAt(10.18f), Is.EqualTo(10.13f).Within(TOLERANCE));
        }

        [Test]
        public void Clock_LocalTime_SlowsWithANonZeroFactor()
        {
            var clock = new HitStopClock();
            clock.Request(0.1f);
            clock.Tick(0.1f, 0.25f);                    // 0.1 s at quarter speed = 0.075 s lost
            Assert.That(clock.FrozenTime, Is.EqualTo(0.075f).Within(TOLERANCE));
        }

        [Test]
        public void Clock_NotTicked_LocalTimeStillFollowsScaledTime()
        {
            // Component disabled: no Tick, local time must keep running (watchdog / buffer never freeze for good).
            var clock = new HitStopClock();
            Assert.That(clock.LocalTimeAt(5f) - clock.LocalTimeAt(3f), Is.EqualTo(2f).Within(TOLERANCE));
        }

        [Test]
        public void Clock_ZeroDelta_ChangesNothing()
        {
            var clock = new HitStopClock();
            clock.Request(0.05f);
            Assert.That(clock.Tick(0f, 0f), Is.False);
            Assert.That(clock.Remaining, Is.EqualTo(0.05f).Within(TOLERANCE));
            Assert.That(clock.FrozenTime, Is.EqualTo(0f));
        }

        [Test]
        public void Clock_Clear_EndsTheFreeze()
        {
            var clock = new HitStopClock();
            clock.Request(0.1f);
            clock.Clear();
            Assert.That(clock.IsFrozen, Is.False);
        }

        // --- Drift (matrix rows: step during freeze, watchdog during freeze) ---

        // Production order per frame: HitStopBody ticks first (order -20), then the step reads TimeFactor.
        private static float RunStep(AttackStep step, float freezeAt, float freeze, out float travelled)
        {
            var clock = new HitStopClock();
            float elapsed = 0f, realTime = 0f;
            travelled = 0f;
            bool requested = freeze <= 0f;
            for (int frame = 0; frame < 600 && elapsed < step.startTime + step.duration; frame++)
            {
                clock.Tick(FRAME, 0f);
                float factor = clock.IsFrozen ? 0f : 1f;
                float from = elapsed;
                elapsed += FRAME * factor;
                travelled += step.DisplacementBetween(from, elapsed);
                realTime += FRAME;
                if (!requested && realTime >= freezeAt - 1e-6f) { clock.Request(freeze); requested = true; } // hit mid-frame
            }
            return realTime;
        }

        [Test]
        public void StepDuringFreeze_EndsLaterBySameDistance()
        {
            var step = new AttackStep { startTime = 0.05f, duration = 0.25f, distance = 0.6f };
            float plain = RunStep(step, 0f, 0f, out float plainTravel);
            float frozen = RunStep(step, 0.1f, 0.08f, out float frozenTravel);
            Assert.That(frozenTravel, Is.EqualTo(plainTravel).Within(1e-4f));
            Assert.That(frozenTravel, Is.EqualTo(0.6f).Within(1e-3f));
            Assert.That(frozen - plain, Is.EqualTo(0.08f).Within(FRAME * 1.01f));
        }

        [Test]
        public void Watchdog_OnLocalTime_IgnoresTheFreezeButStillFires()
        {
            const float timeout = 1.5f;
            var tracker = new PlayerAttackTracker();
            var clock = new HitStopClock();
            float now = 0f;
            tracker.Press(clock.LocalTimeAt(now), isChainStep: false);
            tracker.Enter(clock.LocalTimeAt(now));
            now += 1.45f;                                // 1.45 s with no attack event
            clock.Request(0.1f);
            clock.Tick(0.1f, 0f);
            now += 0.1f;                                 // 1.55 s real, 1.45 s local
            Assert.That(tracker.IsStalled(true, clock.LocalTimeAt(now), timeout), Is.False);
            now += 0.1f;                                 // 1.55 s local: a real stall still fires
            Assert.That(tracker.IsStalled(true, clock.LocalTimeAt(now), timeout), Is.True);
        }

        [Test]
        public void PressBuffer_OnLocalTime_SurvivesTheFreezeButStillExpires()
        {
            var clock = new HitStopClock();
            float now = 0f;
            var buffer = new ComboPressBuffer();
            buffer.Store(clock.LocalTimeAt(now));
            now += 0.35f;
            clock.Request(0.1f);
            clock.Tick(0.1f, 0f);
            now += 0.1f;                                 // 0.45 s real, 0.35 s local
            Assert.That(buffer.Consume(clock.LocalTimeAt(now), 0.4f), Is.True);

            buffer.Store(clock.LocalTimeAt(now));
            now += 0.45f;                                // no freeze: 0.45 s local
            Assert.That(buffer.Consume(clock.LocalTimeAt(now), 0.4f), Is.False);
        }
    }
}
