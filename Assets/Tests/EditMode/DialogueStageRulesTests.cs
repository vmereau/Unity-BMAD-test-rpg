using Game.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Edit Mode tests for the dialogue staging rules — DialogueStageRules and the DialogueStage state.
/// </summary>
public class DialogueStageRulesTests
{
    [TearDown]
    public void TearDown() => DialogueStage.End();

    // ── Staged ────────────────────────────────────────────────────────────────

    [TestCase(true, false, false, true, TestName = "ShouldStage_DialogueOpen")]
    [TestCase(false, true, true, true, TestName = "ShouldStage_TradeOpenedFromDialogue")]
    [TestCase(false, true, false, false, TestName = "ShouldStage_TradeClosed_Released")]
    [TestCase(false, false, true, false, TestName = "ShouldStage_TradeNotFromDialogue_NotStaged")]
    [TestCase(false, false, false, false, TestName = "ShouldStage_NothingOpen_NotStaged")]
    public void ShouldStage(bool dialogueOpen, bool openedTrade, bool tradeOpen, bool expected)
        => Assert.That(DialogueStageRules.ShouldStage(dialogueOpen, openedTrade, tradeOpen), Is.EqualTo(expected));

    // ── Interrupted ───────────────────────────────────────────────────────────

    [Test]
    public void IsInterrupted_CalmConversation_No()
        => Assert.That(DialogueStageRules.IsInterrupted(true, true, false, false, 3, 3), Is.False);

    [Test]
    public void IsInterrupted_SpeakerGone_Yes()
        => Assert.That(DialogueStageRules.IsInterrupted(true, false, false, false, 3, 3), Is.True);

    [Test]
    public void IsInterrupted_SpeakerDown_Yes()
        => Assert.That(DialogueStageRules.IsInterrupted(true, true, true, false, 3, 3), Is.True);

    [Test]
    public void IsInterrupted_SpeakerFighting_Yes()
        => Assert.That(DialogueStageRules.IsInterrupted(true, true, false, true, 3, 3), Is.True);

    [Test]
    public void IsInterrupted_PlayerHit_Yes()
        => Assert.That(DialogueStageRules.IsInterrupted(true, true, false, false, 3, 4), Is.True);

    [Test]
    public void IsInterrupted_PlayerHit_RevisionWrapped_Yes()
        => Assert.That(DialogueStageRules.IsInterrupted(true, true, false, false, uint.MaxValue, 0), Is.True);

    [Test]
    public void IsInterrupted_NeverHadASpeaker_OnlyAHitEndsIt()
    {
        Assert.That(DialogueStageRules.IsInterrupted(false, false, false, false, 3, 3), Is.False);
        Assert.That(DialogueStageRules.IsInterrupted(false, false, false, false, 3, 4), Is.True);
    }

    // ── State ─────────────────────────────────────────────────────────────────

    [Test]
    public void Stage_BeginThenEnd_ReleasesTheSpeaker()
    {
        var speaker = new GameObject("Speaker");
        try
        {
            DialogueStage.Begin(speaker.transform, null);
            Assert.That(DialogueStage.IsStaged, Is.True);
            Assert.That(DialogueStage.Speaker, Is.SameAs(speaker.transform));

            DialogueStage.End();
            Assert.That(DialogueStage.IsStaged, Is.False);
            Assert.That(DialogueStage.Speaker, Is.Null);
            Assert.That(DialogueStage.EndedWithCut, Is.False);
        }
        finally { Object.DestroyImmediate(speaker); }
    }

    [Test]
    public void Stage_SpeakerDestroyed_ReadsAsNotStaged()
    {
        var speaker = new GameObject("Speaker");
        DialogueStage.Begin(speaker.transform, null);
        Object.DestroyImmediate(speaker);
        Assert.That(DialogueStage.IsStaged, Is.False);
        Assert.That(ReferenceEquals(DialogueStage.Speaker, null), Is.True); // a true null: ?. is safe on it
    }

    [Test]
    public void Stage_Death_EndsWithACut_NextConversationClearsIt()
    {
        var speaker = new GameObject("Speaker");
        try
        {
            DialogueStage.Begin(speaker.transform, null);
            DialogueStage.End(cut: true);
            Assert.That(DialogueStage.EndedWithCut, Is.True);
            DialogueStage.Begin(speaker.transform, null);
            Assert.That(DialogueStage.EndedWithCut, Is.False);
        }
        finally { Object.DestroyImmediate(speaker); }
    }
}
