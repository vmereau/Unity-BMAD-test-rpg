using Game.Stealth;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for the pure vision-cone / awareness math in <see cref="StealthDetection"/>
    /// (used by EntityPerception). Values mirror the spec's tuning start points.
    /// </summary>
    public class StealthDetectionTests
    {
        private const float EPS = 0.0001f;
        private const float SIGHT = 8f;
        private const float VIEW = 110f;
        private const float PROX = 2f;
        private const float EDGE = 0.2f;
        private const float PERIPH = 0.5f;

        private static float Vis(float distance, float angle, float sight = SIGHT, float view = VIEW, float prox = PROX) =>
            StealthDetection.ComputeVisibility(distance, angle, sight, view, prox, EDGE, PERIPH);

        // --- AngleToTarget ---

        [Test]
        public void AngleToTarget_StraightAhead_IsZero() =>
            Assert.That(StealthDetection.AngleToTarget(Vector3.forward, new Vector3(0, 0, 5)), Is.EqualTo(0f).Within(EPS));

        [Test]
        public void AngleToTarget_DirectlyBehind_Is180() =>
            Assert.That(StealthDetection.AngleToTarget(Vector3.forward, new Vector3(0, 0, -5)), Is.EqualTo(180f).Within(EPS));

        [Test]
        public void AngleToTarget_IgnoresY() =>
            Assert.That(StealthDetection.AngleToTarget(Vector3.forward, new Vector3(0, 10, 5)), Is.EqualTo(0f).Within(EPS));

        [Test]
        public void AngleToTarget_ZeroVector_IsZero() =>
            Assert.That(StealthDetection.AngleToTarget(Vector3.forward, Vector3.zero), Is.EqualTo(0f));

        // --- ComputeVisibility ---

        [Test]
        public void ComputeVisibility_InsideProximity_IsOne_AtAnyAngle() =>
            Assert.That(Vis(1.5f, 180f), Is.EqualTo(1f));

        [Test]
        public void ComputeVisibility_OutsideRange_IsZero() =>
            Assert.That(Vis(8.5f, 0f), Is.EqualTo(0f));

        [Test]
        public void ComputeVisibility_OutsideHalfAngle_IsZero() =>
            Assert.That(Vis(4f, 56f), Is.EqualTo(0f));

        [Test]
        public void ComputeVisibility_CentreAtDistanceZero_IsOne() =>
            Assert.That(Vis(0f, 0f, prox: 0f), Is.EqualTo(1f).Within(EPS));

        [Test]
        public void ComputeVisibility_FarEdgeOnAxis_IsEdgeFactor() =>
            Assert.That(Vis(SIGHT, 0f), Is.EqualTo(EDGE).Within(EPS));

        [Test]
        public void ComputeVisibility_SideEdgeAtDistanceZero_IsPeripheralFactor() =>
            Assert.That(Vis(0f, VIEW / 2f, prox: 0f), Is.EqualTo(PERIPH).Within(EPS));

        [Test]
        public void ComputeVisibility_DecreasesWithDistance()
        {
            float previous = float.MaxValue;
            for (float d = 2.5f; d <= SIGHT; d += 0.5f)
            {
                float v = Vis(d, 10f);
                Assert.That(v, Is.LessThan(previous));
                previous = v;
            }
        }

        [Test]
        public void ComputeVisibility_DecreasesWithAngle()
        {
            float previous = float.MaxValue;
            for (float a = 0f; a <= VIEW / 2f; a += 5f)
            {
                float v = Vis(4f, a);
                Assert.That(v, Is.LessThan(previous));
                previous = v;
            }
        }

        [Test]
        public void ComputeVisibility_FullCircleView_SeesBehind() =>
            Assert.That(Vis(4f, 180f, view: 360f), Is.GreaterThan(0f));

        // --- Sneak modifiers ---

        [Test]
        public void EffectiveSightRange_StandingUnchanged_SneakingMultiplied()
        {
            Assert.That(StealthDetection.EffectiveSightRange(8f, false, 0.6f), Is.EqualTo(8f));
            Assert.That(StealthDetection.EffectiveSightRange(8f, true, 0.6f), Is.EqualTo(4.8f).Within(EPS));
        }

        [Test]
        public void EffectiveProximityRadius_StandingUnchanged_SneakingMultiplied()
        {
            Assert.That(StealthDetection.EffectiveProximityRadius(2f, false, 0.35f), Is.EqualTo(2f));
            Assert.That(StealthDetection.EffectiveProximityRadius(2f, true, 0.35f), Is.EqualTo(0.7f).Within(EPS));
        }

        // --- FillPerSecond ---

        [Test]
        public void FillPerSecond_StandingFullVisibility_IsOnePerSecond() =>
            Assert.That(StealthDetection.FillPerSecond(1f, 1f, false, 0.5f), Is.EqualTo(1f).Within(EPS));

        [Test]
        public void FillPerSecond_Sneaking_IsHalved() =>
            Assert.That(StealthDetection.FillPerSecond(1f, 1f, true, 0.5f), Is.EqualTo(0.5f).Within(EPS));

        [Test]
        public void FillPerSecond_ZeroFillTime_IsZero() =>
            Assert.That(StealthDetection.FillPerSecond(1f, 0f, false, 0.5f), Is.EqualTo(0f));

        // --- StepAwareness ---

        [Test]
        public void StepAwareness_FillsWhenVisible() =>
            Assert.That(StealthDetection.StepAwareness(0.2f, 1f, 0.25f, true, 0.1f), Is.EqualTo(0.3f).Within(EPS));

        [Test]
        public void StepAwareness_DrainsWhenNotVisible() =>
            Assert.That(StealthDetection.StepAwareness(0.5f, 1f, 0.25f, false, 1f), Is.EqualTo(0.25f).Within(EPS));

        [Test]
        public void StepAwareness_ClampsToZeroAndOne()
        {
            Assert.That(StealthDetection.StepAwareness(0.95f, 1f, 0.25f, true, 1f), Is.EqualTo(1f));
            Assert.That(StealthDetection.StepAwareness(0.1f, 1f, 0.25f, false, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void StepAwareness_VisibleWithZeroFill_Drains() =>
            Assert.That(StealthDetection.StepAwareness(0.5f, 0f, 0.25f, true, 1f), Is.EqualTo(0.25f).Within(EPS));

        // --- Scenario (AC 13) ---

        [Test]
        public void Scenario_SneakingAtSixMetres_Invisible_StandingVisible()
        {
            float sneakSight = StealthDetection.EffectiveSightRange(SIGHT, true, 0.6f);
            float sneakProx = StealthDetection.EffectiveProximityRadius(PROX, true, 0.35f);
            Assert.That(Vis(6f, 0f, sight: sneakSight, prox: sneakProx), Is.EqualTo(0f));
            Assert.That(Vis(6f, 0f), Is.GreaterThan(0f));
        }

        // --- ComputeWitnessVisibility ---

        private const float WITNESS = 6f;

        private static float WitnessVis(bool sneaking, float distance, float angle) =>
            StealthDetection.ComputeWitnessVisibility(sneaking, distance, angle, WITNESS, VIEW, PROX, EDGE, PERIPH);

        [Test]
        public void WitnessVisibility_NotSneaking_IsZero()
        {
            Assert.That(WitnessVis(false, 3f, 0f), Is.EqualTo(0f));
            Assert.That(WitnessVis(false, 0.5f, 180f), Is.EqualTo(0f)); // even inside the proximity radius
        }

        [Test]
        public void WitnessVisibility_Sneaking_EqualsComputeVisibility()
        {
            foreach (var (d, a) in new[] { (0.5f, 180f), (3f, 0f), (5f, 40f), (7f, 0f), (3f, 70f) })
                Assert.That(WitnessVis(true, d, a), Is.EqualTo(Vis(d, a, sight: WITNESS)).Within(EPS), $"d {d}, a {a}");
        }

        // --- Hearing ---

        private const float NOISE_MIN = 0.5f;
        private const float RUN_NOISE = 4.5f;
        private const float WALK_HEAR = 4f;
        private const float RUN_HEAR = 9f;
        private const float OCCLUDED = 0.5f;

        private static MovementNoise Noise(float speed, bool sneaking = false, bool swimming = false, bool swimSprint = false) =>
            StealthDetection.ClassifyNoise(sneaking, swimming, swimSprint, speed, NOISE_MIN, RUN_NOISE);

        private static float Hear(MovementNoise noise, bool los = true) =>
            StealthDetection.HearingRadius(noise, WALK_HEAR, RUN_HEAR, los, OCCLUDED);

        [Test]
        public void ClassifyNoise_StandingStill_IsSilent() => Assert.That(Noise(0f), Is.EqualTo(MovementNoise.Silent));

        [Test]
        public void ClassifyNoise_BelowMinSpeed_IsSilent() => Assert.That(Noise(0.4f), Is.EqualTo(MovementNoise.Silent));

        [Test]
        public void ClassifyNoise_Sneaking_IsSilent_EvenFast() =>
            Assert.That(Noise(6f, sneaking: true), Is.EqualTo(MovementNoise.Silent));

        [Test]
        public void ClassifyNoise_Walking_IsWalk() => Assert.That(Noise(3f), Is.EqualTo(MovementNoise.Walk));

        [Test]
        public void ClassifyNoise_AtRunThreshold_IsRun() => Assert.That(Noise(4.5f), Is.EqualTo(MovementNoise.Run));

        [Test]
        public void ClassifyNoise_Running_IsRun() => Assert.That(Noise(6f), Is.EqualTo(MovementNoise.Run));

        [Test]
        public void ClassifyNoise_Swimming_IsWalk() =>
            Assert.That(Noise(2f, swimming: true), Is.EqualTo(MovementNoise.Walk));

        [Test]
        public void ClassifyNoise_SwimSprinting_IsRun_BelowRunSpeed() =>
            Assert.That(Noise(3.5f, swimming: true, swimSprint: true), Is.EqualTo(MovementNoise.Run));

        [Test]
        public void ClassifyNoise_FloatingStill_IsSilent() =>
            Assert.That(Noise(0f, swimming: true, swimSprint: true), Is.EqualTo(MovementNoise.Silent));

        [Test]
        public void HearingRadius_Silent_IsZero() => Assert.That(Hear(MovementNoise.Silent), Is.EqualTo(0f));

        [Test]
        public void HearingRadius_Walk_IsWalkRadius() => Assert.That(Hear(MovementNoise.Walk), Is.EqualTo(WALK_HEAR));

        [Test]
        public void HearingRadius_Run_IsRunRadius() => Assert.That(Hear(MovementNoise.Run), Is.EqualTo(RUN_HEAR));

        [Test]
        public void HearingRadius_Occluded_IsScaled() =>
            Assert.That(Hear(MovementNoise.Run, los: false), Is.EqualTo(RUN_HEAR * OCCLUDED).Within(EPS));

        [Test]
        public void IsHeard_InsideAndOnEdge_True()
        {
            Assert.That(StealthDetection.IsHeard(3f, WALK_HEAR), Is.True);
            Assert.That(StealthDetection.IsHeard(WALK_HEAR, WALK_HEAR), Is.True);
        }

        [Test]
        public void IsHeard_Outside_False() => Assert.That(StealthDetection.IsHeard(4.1f, WALK_HEAR), Is.False);

        [Test]
        public void IsHeard_ZeroRadius_FalseEvenAtZeroDistance() =>
            Assert.That(StealthDetection.IsHeard(0f, 0f), Is.False);

        [Test]
        public void HearingFillPerSecond_Heard_IsInverseFillTime() =>
            Assert.That(StealthDetection.HearingFillPerSecond(true, 2f), Is.EqualTo(0.5f).Within(EPS));

        [Test]
        public void HearingFillPerSecond_NotHeardOrZeroTime_IsZero()
        {
            Assert.That(StealthDetection.HearingFillPerSecond(false, 2f), Is.EqualTo(0f));
            Assert.That(StealthDetection.HearingFillPerSecond(true, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void OccludedFactor_MufflesMoreForASleeper()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<StealthConfigSO>(
                UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("t:StealthConfigSO")[0]));
            float Radius(bool asleep, bool sight) => StealthDetection.HearingRadius(MovementNoise.Run, WALK_HEAR, 8f, sight,
                StealthDetection.OccludedFactor(asleep, config.occludedHearingFactor, config.asleepOccludedHearingFactor));
            Assert.That(Radius(true, true), Is.EqualTo(8f), "in his room a run wakes him as before");
            Assert.That(Radius(false, false), Is.EqualTo(4f).Within(EPS), "awake: unchanged");
            Assert.That(Radius(true, false), Is.LessThanOrEqualTo(2f), "through a wall: only right against it");
        }

        [Test]
        public void HearingFillTime_AwakeTrespass_UsesTrespassTime() =>
            Assert.That(StealthDetection.HearingFillTime(true, false, 2f, 1f), Is.EqualTo(1f));

        [Test]
        public void HearingFillTime_AsleepTrespass_UsesNormalTime() =>
            Assert.That(StealthDetection.HearingFillTime(true, true, 2f, 1f), Is.EqualTo(2f));

        [Test]
        public void HearingFillTime_Hostile_UsesNormalTime()
        {
            Assert.That(StealthDetection.HearingFillTime(false, false, 2f, 1f), Is.EqualTo(2f));
            Assert.That(StealthDetection.HearingFillTime(false, true, 2f, 1f), Is.EqualTo(2f));
        }
    }
}
