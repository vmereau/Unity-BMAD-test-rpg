using System.Collections.Generic;
using Game.AI;
using Game.Audio;
using Game.Dialogue;
using Game.Editor.Audio;
using NUnit.Framework;
using UnityEngine;

/// <summary>spec-npc-talking-head-prototype: the rules behind a moving NPC face, and the lip sync data they read.</summary>
public class FaceRulesTests
{
    private static MouthTrack Track() => MouthTrack.From(new List<(float, MouthShape)>
    {
        (0f, MouthShape.Rest), (0.2f, MouthShape.A), (0.5f, MouthShape.D), (300.25f, MouthShape.Rest),
    });

    [TestCase(0f, MouthShape.Rest)]
    [TestCase(0.19f, MouthShape.Rest)]
    [TestCase(0.2f, MouthShape.A)]
    [TestCase(0.49f, MouthShape.A)]
    [TestCase(0.5f, MouthShape.D)]
    [TestCase(300.2f, MouthShape.D)]
    [TestCase(301f, MouthShape.Rest)]
    public void Track_GivesTheShapeOfItsTime(float time, MouthShape expected) => Assert.AreEqual(expected, Track().ShapeAt(time));

    [Test]
    public void Track_Empty_IsRest()
    {
        Assert.IsTrue(new MouthTrack().IsEmpty);
        Assert.AreEqual(MouthShape.Rest, new MouthTrack().ShapeAt(1f));
    }

    [Test]
    public void Mouth_LeadsTheSound() => Assert.AreEqual(MouthShape.A, FaceRules.MouthAt(Track(), 0.17f, 0.04f));

    [Test]
    public void Mouth_IsAtRest_WithoutTrackOrSound()
    {
        Assert.AreEqual(MouthShape.Rest, FaceRules.MouthAt(null, 1f, 0f));
        Assert.AreEqual(MouthShape.Rest, FaceRules.MouthAt(new MouthTrack(), 1f, 0f));
        Assert.AreEqual(MouthShape.Rest, FaceRules.MouthAt(Track(), 0f, 0.3f), "a clip that has run out reports 0");
    }

    [Test]
    public void Approach_ClosesWithinItsTime_AndHoldsWhilePaused()
    {
        float weight = 1f;
        for (int i = 0; i < 6; i++) weight = FaceRules.Approach(weight, 0f, 0.1f, 1f / 60f);
        Assert.AreEqual(0f, weight, 1e-4f);
        Assert.AreEqual(0.6f, FaceRules.Approach(0.6f, 0f, 0.1f, 0f), "paused");
        Assert.AreEqual(1f, FaceRules.Approach(0f, 1f, 0f, 0.01f), "no time = at once");
    }

    [TestCase(-1f, 0f)]
    [TestCase(0.05f, 0.5f)]
    [TestCase(0.12f, 1f)]
    [TestCase(0.25f, 0.5f)]
    [TestCase(1f, 0f)]
    public void Blink_ClosesHoldsAndOpens(float time, float expected)
        => Assert.AreEqual(expected, FaceRules.Blink(time, 0.1f, 0.1f, 0.1f), 1e-3f);

    [Test]
    public void Angles_RightAndUpArePositive()
    {
        Vector2 angles = FaceRules.AnglesTo(new Vector3(1f, 0f, 1f));
        Assert.AreEqual(45f, angles.x, 1e-3f);
        Assert.AreEqual(0f, angles.y, 1e-3f);
        Assert.AreEqual(45f, FaceRules.AnglesTo(new Vector3(0f, 1f, 1f)).y, 1e-3f);
    }

    [Test]
    public void Gaze_StopsAtTheLimits_ThenGoesBackToTheMiddle()
    {
        Assert.AreEqual(new Vector2(10f, 5f), FaceRules.Gaze(new Vector2(10f, 5f), 15f, 10f, 12f, 55f));
        Assert.AreEqual(new Vector2(-15f, 10f), FaceRules.Gaze(new Vector2(-40f, 20f), 15f, 10f, 12f, 55f));
        Assert.AreEqual(new Vector2(0f, -12f), FaceRules.Gaze(new Vector2(0f, -30f), 15f, 10f, 12f, 55f));
        Assert.AreEqual(Vector2.zero, FaceRules.Gaze(new Vector2(60f, 0f), 15f, 10f, 12f, 55f));
    }

    [Test]
    public void Mood_OnlyWarmAndSadShow()
    {
        foreach (DialogueMood mood in System.Enum.GetValues(typeof(DialogueMood)))
        {
            (float smile, float sad) = FaceRules.Mood(mood, 0.9f, 0.8f);
            Assert.AreEqual(mood == DialogueMood.Warm ? 0.9f : 0f, smile, mood.ToString());
            Assert.AreEqual(mood == DialogueMood.Sad ? 0.8f : 0f, sad, mood.ToString());
        }
    }

    private static FacePlan Plan(bool visible = true, bool near = true, bool dead = false, bool unconscious = false,
        bool gettingUp = false, bool asleep = false, bool staged = false)
        => FaceRules.Plan(visible, near, dead, unconscious, gettingUp, asleep, staged);

    [Test]
    public void Plan_Bark_MovesTheLipsWithoutGaze()
    {
        FacePlan plan = Plan();
        Assert.IsTrue(plan.Moves && plan.MaySpeak);
        Assert.IsFalse(plan.InDialogue || plan.EyesShut);
        Assert.IsTrue(Plan(staged: true).InDialogue);
    }

    [Test]
    public void Plan_Down_ShutsEyesAndMouth_UntilItGetsUp()
    {
        foreach (FacePlan plan in new[] { Plan(dead: true, staged: true), Plan(unconscious: true, staged: true) })
        {
            Assert.IsTrue(plan.EyesShut);
            Assert.IsFalse(plan.MaySpeak || plan.InDialogue);
        }
        Assert.IsFalse(Plan(unconscious: true, gettingUp: true).EyesShut);
        Assert.IsTrue(Plan(asleep: true).EyesShut);
    }

    [Test]
    public void Plan_UnseenOrFar_DoesNotMove_ButKnowsItsLids()
    {
        Assert.IsFalse(Plan(visible: false).Moves);
        Assert.IsFalse(Plan(near: false).Moves);
        Assert.IsTrue(Plan(near: false, dead: true).EyesShut);
    }

    [Test]
    public void Look_FadesUnderAClosingLid()
    {
        Assert.AreEqual(0.5f, FaceRules.LookWeight(5f, 10f, 0f), 1e-4f);
        Assert.AreEqual(0.25f, FaceRules.LookWeight(5f, 10f, 0.5f), 1e-4f);
        Assert.AreEqual(0f, FaceRules.LookWeight(5f, 10f, 1f), 1e-4f);
        Assert.AreEqual(0f, FaceRules.LookWeight(-5f, 10f, 0f), 1e-4f, "the opposite shape's job");
    }

    [Test]
    public void Mood_IsLighterWhileSpeaking()
    {
        Assert.AreEqual(0.7f, FaceRules.MoodShare(true, 0.7f));
        Assert.AreEqual(1f, FaceRules.MoodShare(false, 0.7f));
    }

    [Test]
    public void LipSync_ReadsRhubarbAndMergesRepeats()
    {
        MouthTrack track = LipSyncBaker.Read("{\"metadata\":{},\"mouthCues\":[{\"start\":0.00,\"end\":0.10,\"value\":\"X\"}," +
            "{\"start\":0.10,\"end\":0.20,\"value\":\"B\"},{\"start\":0.20,\"end\":0.30,\"value\":\"B\"},{\"start\":0.30,\"end\":0.40,\"value\":\"H\"}]}");
        Assert.AreEqual(3, track.Count);
        Assert.AreEqual(MouthShape.B, track.ShapeAt(0.25f));
        Assert.AreEqual(MouthShape.H, track.ShapeAt(0.3f));
        Assert.Throws<System.InvalidOperationException>(() => LipSyncBaker.Read("{\"mouthCues\":[{\"start\":0,\"value\":\"Q\"}]}"));
        Assert.Throws<System.InvalidOperationException>(() => LipSyncBaker.Read("{}"));
    }
}
