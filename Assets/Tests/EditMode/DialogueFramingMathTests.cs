using Game.Player;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Edit Mode tests for the dialogue framing rules — DialogueFramingMath.
/// </summary>
public class DialogueFramingMathTests
{
    private const float EPS = 0.001f;
    private const float ASPECT = 16f / 9f;

    // ── Pick order ────────────────────────────────────────────────────────────

    [Test]
    public void PickOrder_RightThenLeftThenClose()
        => Assert.That(DialogueFramingMath.PickOrder, Is.EqualTo(new[]
            { DialogueFraming.RightShoulder, DialogueFraming.LeftShoulder, DialogueFraming.Close }));

    [Test]
    public void TickBlocked_RepicksOnlyWhenTheViewStaysBlocked()
    {
        float blocked = 0f;
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, false, 0.5f, 0.8f), Is.False);
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, true, 0.5f, 0.8f), Is.False); // cleared: starts over
        Assert.That(blocked, Is.Zero);
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, false, 0.5f, 0.8f), Is.False);
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, false, 0.5f, 0.8f), Is.True);
    }

    [Test]
    public void TickBlocked_NoDelay_AClearViewIsKept()
    {
        float blocked = 0f;
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, true, 0.1f, 0f), Is.False);
        Assert.That(DialogueFramingMath.TickBlocked(ref blocked, false, 0.1f, 0f), Is.True);
    }

    [Test]
    public void IsValid_NeedsLengthAndSight()
    {
        Assert.That(DialogueFramingMath.IsValid(1f, 0.75f, true), Is.True);
        Assert.That(DialogueFramingMath.IsValid(0.75f, 0.75f, true), Is.True);
        Assert.That(DialogueFramingMath.IsValid(0.5f, 0.75f, true), Is.False);
        Assert.That(DialogueFramingMath.IsValid(1f, 0.75f, false), Is.False);
    }

    // ── Places ────────────────────────────────────────────────────────────────

    [Test]
    public void TryFlatDirection_IgnoresHeight()
    {
        Assert.That(DialogueFramingMath.TryFlatDirection(new Vector3(1f, 1.6f, 1f), new Vector3(1f, 3f, 4f),
            out Vector3 direction, out float gap), Is.True);
        Assert.That(gap, Is.EqualTo(3f).Within(EPS));
        Assert.That(Vector3.Distance(direction, Vector3.forward), Is.LessThan(EPS));
    }

    [Test]
    public void TryFlatDirection_OneAboveTheOther_Fails()
        => Assert.That(DialogueFramingMath.TryFlatDirection(Vector3.zero, Vector3.up * 2f, out _, out _), Is.False);

    [Test]
    public void ShoulderPosition_RightAndLeftAreMirrored()
    {
        Vector3 right = DialogueFramingMath.ShoulderPosition(Vector3.up, Vector3.forward, 1f, 0.5f, 1f, 0.1f);
        Vector3 left = DialogueFramingMath.ShoulderPosition(Vector3.up, Vector3.forward, -1f, 0.5f, 1f, 0.1f);
        Assert.That(Vector3.Distance(right, new Vector3(0.5f, 1.1f, -1f)), Is.LessThan(EPS));
        Assert.That(Vector3.Distance(left, new Vector3(-0.5f, 1.1f, -1f)), Is.LessThan(EPS));
    }

    [Test]
    public void ClosePosition_KeepsItsDistanceToTheFace()
    {
        Vector3 position = DialogueFramingMath.ClosePosition(Vector3.zero, Vector3.forward, 3f, 1.2f, 0.3f, 0f);
        Assert.That(position.z, Is.EqualTo(1.8f).Within(EPS));
    }

    [Test]
    public void ClosePosition_NeverInsideThePlayer()
    {
        Vector3 position = DialogueFramingMath.ClosePosition(Vector3.zero, Vector3.forward, 1f, 1.2f, 0.3f, 0f);
        Assert.That(position.z, Is.EqualTo(0.3f).Within(EPS));
    }

    // ── Lens ──────────────────────────────────────────────────────────────────

    [Test]
    public void FieldOfView_NarrowsWithDistance()
    {
        float near = DialogueFramingMath.FieldOfView(2f, 1.5f, 10f, 90f);
        float far = DialogueFramingMath.FieldOfView(4f, 1.5f, 10f, 90f);
        Assert.That(far, Is.LessThan(near));
        Assert.That(2f * 4f * Mathf.Tan(far * 0.5f * Mathf.Deg2Rad), Is.EqualTo(1.5f).Within(EPS));
    }

    [Test]
    public void FieldOfView_IsClamped()
    {
        Assert.That(DialogueFramingMath.FieldOfView(0f, 1.5f, 18f, 46f), Is.EqualTo(46f).Within(EPS));
        Assert.That(DialogueFramingMath.FieldOfView(100f, 1.5f, 18f, 46f), Is.EqualTo(18f).Within(EPS));
    }

    // ── Face on screen ────────────────────────────────────────────────────────

    [Test]
    public void FaceScreenX_MirroredForTheLeftShoulder_CentredWhenClose()
    {
        Assert.That(DialogueFramingMath.FaceScreenX(DialogueFraming.RightShoulder, 0.54f), Is.EqualTo(0.54f).Within(EPS));
        Assert.That(DialogueFramingMath.FaceScreenX(DialogueFraming.LeftShoulder, 0.54f), Is.EqualTo(0.46f).Within(EPS));
        Assert.That(DialogueFramingMath.FaceScreenX(DialogueFraming.Close, 0.54f), Is.EqualTo(0.5f).Within(EPS));
    }

    [TestCase(0f, 1.7f, 3f, 0.54f, 0.35f, 30f)]
    [TestCase(-2f, 2.6f, -1.5f, 0.46f, 0.35f, 40f)] // speaker higher, behind
    [TestCase(1.5f, 0.4f, 1f, 0.5f, 0.35f, 46f)]    // speaker lower
    public void AimRotation_PutsTheFaceAtTheAskedPoint_WithoutRoll(float x, float y, float z, float screenX,
        float fromTop, float fov)
    {
        var camera = new Vector3(0.4f, 1.7f, -0.8f);
        var face = new Vector3(x, y, z);
        Quaternion rotation = DialogueFramingMath.AimRotation(camera, face, screenX, fromTop, fov, ASPECT);

        Vector3 local = Quaternion.Inverse(rotation) * (face - camera);
        Assert.That(local.z, Is.GreaterThan(0f), "in front of the camera");
        float halfHeight = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        Assert.That(0.5f + 0.5f * local.x / local.z / (halfHeight * ASPECT), Is.EqualTo(screenX).Within(EPS));
        Assert.That(0.5f - 0.5f * local.y / local.z / halfHeight, Is.EqualTo(fromTop).Within(EPS));
        Assert.That((rotation * Vector3.right).y, Is.EqualTo(0f).Within(EPS), "no roll");
    }

    [Test]
    public void AimRotation_CameraOnTheFace_IsFinite()
        => Assert.That(DialogueFramingMath.AimRotation(Vector3.one, Vector3.one, 0.5f, 0.35f, 40f, ASPECT),
            Is.EqualTo(Quaternion.identity));

    // ── Third-person yaw ──────────────────────────────────────────────────────

    [Test]
    public void YawTo_LooksAtTheTarget()
    {
        Assert.That(DialogueFramingMath.YawTo(Vector3.zero, new Vector3(2f, 5f, 0f), 7f), Is.EqualTo(90f).Within(EPS));
        Assert.That(DialogueFramingMath.YawTo(Vector3.zero, Vector3.up, 7f), Is.EqualTo(7f), "above: keeps the fallback");
    }

    [Test]
    public void EaseYaw_TakesTheShortWay_NeverOvershoots()
    {
        float yaw = 170f, velocity = 0f, previous = yaw;
        for (int i = 0; i < 200; i++)
        {
            yaw = DialogueFramingMath.EaseYaw(yaw, -170f, ref velocity, 0.25f, 0.02f);
            Assert.That(yaw, Is.InRange(previous - EPS, 190f + EPS));
            previous = yaw;
        }
        Assert.That(yaw, Is.EqualTo(190f).Within(0.1f));
    }

    [Test]
    public void EaseYaw_StartsSoftly_AndHoldsWithoutTime()
    {
        float velocity = 0f;
        Assert.That(DialogueFramingMath.EaseYaw(0f, 90f, ref velocity, 0.25f, 0f), Is.EqualTo(0f));
        float first = DialogueFramingMath.EaseYaw(0f, 90f, ref velocity, 0.25f, 0.02f);
        float second = DialogueFramingMath.EaseYaw(first, 90f, ref velocity, 0.25f, 0.02f) - first;
        Assert.That(first, Is.GreaterThan(0f));
        Assert.That(second, Is.GreaterThan(first)); // still speeding up: no jolt on the first frame
    }
}
