using Game.Combat;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Edit Mode tests for BlockArc (spec-player-block-front-arc, spec-ai-npc-blocking): the front arc of a raised block, for
/// the player (75°) and the NPC guards (60°).
/// </summary>
public class BlockArcTests
{
    private const float PLAYER = 75f;

    private static Vector3 At(float degrees, float distance = 2f) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * distance;

    [TestCase(0f, true)]
    [TestCase(74f, true)]
    [TestCase(-74f, true)]
    [TestCase(76f, false)]
    [TestCase(-76f, false)]
    [TestCase(180f, false)]
    public void PlayerArc_CoversTheFrontOnly(float degrees, bool covered)
    {
        Assert.AreEqual(covered, BlockArc.IsInFrontArc(Vector3.forward, At(degrees), PLAYER));
        Assert.AreEqual(covered, BlockArc.IsInFrontArc(Vector3.forward, At(degrees, 40f), PLAYER), "a distant archer: same rule");
    }

    [Test]
    public void Arc_TurnsWithTheBody()
    {
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.back, At(180f), PLAYER));
        Assert.IsFalse(BlockArc.IsInFrontArc(Vector3.back, At(0f), PLAYER));
    }

    [Test]
    public void SameSpotOrStraightAbove_IsInFront()
    {
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.forward, Vector3.zero, PLAYER));
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.forward, Vector3.up * 3f, PLAYER));
    }

    [Test]
    public void ZeroForward_IsNotInFront()
    {
        Assert.IsFalse(BlockArc.IsInFrontArc(Vector3.zero, Vector3.forward, 60f));
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.forward, Vector3.back, 180f));
    }

    [Test]
    public void InsideAndOutside_HeightIgnored()
    {
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.forward, new Vector3(0.5f, 0f, 1f), 60f));
        Assert.IsFalse(BlockArc.IsInFrontArc(Vector3.forward, new Vector3(1f, 0f, 0f), 60f));
        Assert.IsFalse(BlockArc.IsInFrontArc(Vector3.forward, Vector3.back, 60f));
        Assert.IsTrue(BlockArc.IsInFrontArc(Vector3.forward, new Vector3(0f, 5f, 1f), 10f), "height ignored");
    }
}
