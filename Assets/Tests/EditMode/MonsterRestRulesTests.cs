using Game.AI;
using NUnit.Framework;

/// <summary>
/// Edit Mode tests for <see cref="MonsterRestRules"/> (spec-wolf-pair-meadow): the rest cycle a resting monster (wolf)
/// runs — lie down after standing idle at its spot, get up with a held clip when it leaves Idle, lie down again.
/// </summary>
public class MonsterRestRulesTests
{
    private const float LIE_DOWN_DELAY = 4f;
    private const float GET_UP_HOLD = 1.2f;

    private static RestPhase Step(RestPhase phase, ref float timer, bool idle, bool atSpot, float dt) =>
        MonsterRestRules.Next(phase, ref timer, idle, atSpot, dt, LIE_DOWN_DELAY, GET_UP_HOLD);

    [Test]
    public void Resting_StaysDown_WhileIdle()
    {
        float timer = 0f;
        Assert.AreEqual(RestPhase.Resting, Step(RestPhase.Resting, ref timer, idle: true, atSpot: true, 10f));
        Assert.AreEqual(RestPhase.Resting, Step(RestPhase.Resting, ref timer, idle: true, atSpot: false, 10f));
    }

    [Test]
    public void Resting_LeavesIdle_GetsUpAndHoldsTheBrain()
    {
        // Player detected, hit while lying, or defending a packmate: all take the brain out of Idle.
        float timer = 0f;
        RestPhase phase = Step(RestPhase.Resting, ref timer, idle: false, atSpot: true, 0.02f);
        Assert.AreEqual(RestPhase.GettingUp, phase);
        Assert.AreEqual(GET_UP_HOLD, timer, 1e-5f);
        Assert.IsTrue(MonsterRestRules.HoldsBrain(phase));
    }

    [Test]
    public void GettingUp_ReleasesTheBrain_WhenTheHoldEnds()
    {
        float timer = GET_UP_HOLD;
        RestPhase phase = Step(RestPhase.GettingUp, ref timer, idle: false, atSpot: true, 1f);
        Assert.AreEqual(RestPhase.GettingUp, phase);
        phase = Step(phase, ref timer, idle: false, atSpot: true, 0.3f);
        Assert.AreEqual(RestPhase.Up, phase);
        Assert.IsFalse(MonsterRestRules.HoldsBrain(phase));
    }

    [Test]
    public void GettingUp_EndsEvenIfTheBrainIsBackInIdle()
    {
        // A fight called off at once: the clip still finishes before it can lie down again.
        float timer = GET_UP_HOLD;
        Assert.AreEqual(RestPhase.Up, Step(RestPhase.GettingUp, ref timer, idle: true, atSpot: true, 2f));
    }

    [Test]
    public void Up_LiesDown_AfterTheDelayIdleAtItsSpot()
    {
        // Fight over: back at its spot, it lies down again after the delay.
        float timer = 0f;
        RestPhase phase = Step(RestPhase.Up, ref timer, idle: true, atSpot: true, 3f);
        Assert.AreEqual(RestPhase.Up, phase);
        phase = Step(phase, ref timer, idle: true, atSpot: true, 1.5f);
        Assert.AreEqual(RestPhase.Resting, phase);
        Assert.AreEqual(0f, timer);
    }

    [Test]
    public void Up_AwayFromItsSpot_ResetsTheDelay()
    {
        float timer = 0f;
        Step(RestPhase.Up, ref timer, idle: true, atSpot: true, 3f);
        Assert.AreEqual(RestPhase.Up, Step(RestPhase.Up, ref timer, idle: true, atSpot: false, 0.1f));
        Assert.AreEqual(0f, timer);
        Assert.AreEqual(RestPhase.Up, Step(RestPhase.Up, ref timer, idle: true, atSpot: true, 3f));
    }

    [Test]
    public void Up_InAFight_NeverLiesDown()
    {
        float timer = 0f;
        Assert.AreEqual(RestPhase.Up, Step(RestPhase.Up, ref timer, idle: false, atSpot: true, 100f));
    }

    [Test]
    public void ZeroHold_GetsUpWithoutHoldingTheBrain()
    {
        float timer = 0f;
        RestPhase phase = MonsterRestRules.Next(RestPhase.Resting, ref timer, false, true, 0.02f, LIE_DOWN_DELAY, 0f);
        Assert.AreEqual(RestPhase.Up, phase);
    }
}
