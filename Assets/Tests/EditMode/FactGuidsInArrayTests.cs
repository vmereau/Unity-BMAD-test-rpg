using Game.Editor.QuestExplorer;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>
    /// <see cref="QuestIndexCollector.FactGuidsInArray"/>: closed-scene scan of fact arrays
    /// (<c>FactRemovedObject._anyOfFacts</c>, <c>FactSeizure._facts</c>).
    /// </summary>
    public class FactGuidsInArrayTests
    {
        private const string GUID_A = "e9a8939663dfd304ca7170ade154ddeb";
        private const string GUID_B = "0123456789abcdef0123456789abcdef";

        [Test]
        public void ReadsEveryEntry_StopsAtTheNextField()
        {
            string block = "  _facts:\n  - {fileID: 11400000, guid: " + GUID_A + ", type: 2}\n" +
                           "  - {fileID: 11400000, guid: " + GUID_B + ", type: 2}\n" +
                           "  _doneFact: {fileID: 11400000, guid: " + GUID_A + ", type: 2}\n";
            CollectionAssert.AreEqual(new[] { GUID_A, GUID_B }, QuestIndexCollector.FactGuidsInArray(block, "_facts"));
        }

        [Test]
        public void EmptyArray_NoneEntry_AndMissingField_GiveNothingForThem()
        {
            Assert.IsEmpty(QuestIndexCollector.FactGuidsInArray("  _anyOfFacts: []\n  _target: {fileID: 1}\n", "_anyOfFacts"));
            CollectionAssert.AreEqual(new[] { GUID_B },
                QuestIndexCollector.FactGuidsInArray("  _facts:\r\n  - {fileID: 0}\r\n  - {fileID: 11400000, guid: " + GUID_B + ", type: 2}\r\n", "_facts"));
            Assert.IsEmpty(QuestIndexCollector.FactGuidsInArray("  _fact: {fileID: 0}\n", "_facts"));
            Assert.IsEmpty(QuestIndexCollector.FactGuidsInArray(null, "_facts"));
        }

        [Test]
        public void MatchesTheWholeFieldName() =>
            Assert.IsEmpty(QuestIndexCollector.FactGuidsInArray(
                "  _otherFacts:\n  - {fileID: 11400000, guid: " + GUID_A + ", type: 2}\n", "_facts"));
    }
}
