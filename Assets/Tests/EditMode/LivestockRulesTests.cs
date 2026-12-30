using Game.AI;
using NUnit.Framework;
using UnityEngine;

/// <summary>Edit Mode tests for <see cref="LivestockRules"/> (spec-ox-livestock): what a farm animal does next, and how it walks.</summary>
public class LivestockRulesTests
{
    private static LivestockPhase FromStanding(float roll, bool canWalk = true) =>
        LivestockRules.Next(LivestockPhase.Standing, roll, 6f, 2f, 2f, canWalk);

    [TestCase(LivestockPhase.Grazing)]
    [TestCase(LivestockPhase.Looking)]
    [TestCase(LivestockPhase.Walking)]
    public void EveryActivity_EndsStanding(LivestockPhase phase) =>
        Assert.AreEqual(LivestockPhase.Standing, LivestockRules.Next(phase, 0.5f, 6f, 2f, 2f, true));

    [TestCase(0f, LivestockPhase.Grazing)]
    [TestCase(0.59f, LivestockPhase.Grazing)]
    [TestCase(0.7f, LivestockPhase.Looking)]
    [TestCase(0.9f, LivestockPhase.Walking)]
    [TestCase(1f, LivestockPhase.Walking)]
    public void Standing_PicksByWeight(float roll, LivestockPhase expected) => Assert.AreEqual(expected, FromStanding(roll));

    [Test]
    public void AnAnimalThatCannotWalk_NeverWalks()
    {
        for (float roll = 0f; roll <= 1f; roll += 0.05f) Assert.AreNotEqual(LivestockPhase.Walking, FromStanding(roll, canWalk: false));
    }

    [Test]
    public void NoWeights_StaysStanding() =>
        Assert.AreEqual(LivestockPhase.Standing, LivestockRules.Next(LivestockPhase.Standing, 0.5f, 0f, 0f, 0f, true));

    [Test]
    public void AZeroWeight_IsNeverPicked()
    {
        for (float roll = 0f; roll <= 1f; roll += 0.05f)
            Assert.AreEqual(LivestockPhase.Looking, LivestockRules.Next(LivestockPhase.Standing, roll, 0f, 1f, 0f, true));
    }

    // Every target it accepts is reached: nothing is circled for ever.
    [Test]
    public void EveryTargetItAccepts_IsReached([Values(0.5f, 0.7f, 1f)] float speed, [Values(25f, 35f, 60f)] float turn)
    {
        const float dt = 0.05f, arrive = 0.4f;
        for (float x = -3f; x <= 3f; x += 0.5f)
            for (float z = -3f; z <= 3f; z += 0.5f)
            {
                var target = new Vector3(x, 0f, z);
                if (!LivestockRules.CanReach(target, speed, turn, arrive)) continue;
                Vector3 position = Vector3.zero;
                float yaw = 0f;
                bool arrived = false;
                for (float t = 0f; t < 60f && !arrived; t += dt)
                {
                    LivestockRules.Step(ref position, ref yaw, target, speed * dt, turn * dt);
                    arrived = Vector3.Distance(position, target) <= arrive + 0.06f;
                }
                Assert.IsTrue(arrived, $"{target} at {speed} m/s, {turn} deg/s");
            }
    }

    [Test]
    public void ATargetInsideTheTurningCircle_IsRefused() =>
        Assert.IsFalse(LivestockRules.CanReach(new Vector3(1.1f, 0f, 0f), 0.7f, 35f, 0.4f));
}
