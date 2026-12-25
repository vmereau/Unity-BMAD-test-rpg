using System.Collections.Generic;
using Game.Editor.NPCs;
using NUnit.Framework;

/// <summary>The review file of <c>/NPC:review-voice</c> is read as it is written: entry number, asset, old and new line.</summary>
public class VoiceReviewTests
{
    private const string REVIEW = "folder: Wat\n\n## Lines to change\n\n" +
        "### 1. Text_Wat_Work\r\n- **Was:** Old line, with **stars**.\r\n- **Now:** New line.\r\n- **Why:** too long\r\n\r\n" +
        "### 12. Choice_Wat_Work · RECORDED\n- **Was:** Another.\n- **Now:** Better.\n\n## Kept\n\n- **Now:** not an entry\n";

    [Test]
    public void Parse_ReadsEveryEntryAndNothingElse()
    {
        List<VoiceReview.Entry> entries = VoiceReview.Parse(REVIEW);

        Assert.AreEqual(2, entries.Count);
        Assert.AreEqual(1, entries[0].Number);
        Assert.AreEqual("Text_Wat_Work", entries[0].Asset);
        Assert.AreEqual("Old line, with **stars**.", entries[0].Was);
        Assert.AreEqual("New line.", entries[0].Now);
        Assert.AreEqual(12, entries[1].Number);
        Assert.AreEqual("Choice_Wat_Work", entries[1].Asset);
        Assert.AreEqual("Better.", entries[1].Now);
    }

    [Test]
    public void Parse_AnEntryWithoutItsNewLine_HasNone()
    {
        Assert.AreEqual("", VoiceReview.Parse("### 3. Text_Wat_Work\n- **Was:** Old.\n")[0].Now);
    }
}
