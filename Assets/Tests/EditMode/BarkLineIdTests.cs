using System.Collections.Generic;
using System.Linq;
using Game.Dialogue;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="BarkSetSO.AssignIds"/>: a line keeps its id, whatever happens to the list.</summary>
    public class BarkLineIdTests
    {
        private static BarkLine Line(int id, string text) => new() { id = id, text = text };
        private static int[] Ids(IEnumerable<BarkLine> lines) => lines.Select(l => l.id).ToArray();

        [Test]
        public void NewLines_GetSuccessiveIds()
        {
            int next = 0;
            var lines = new List<BarkLine> { Line(0, "A"), Line(0, "B") };
            Assert.IsTrue(BarkSetSO.AssignIds(lines, ref next));
            CollectionAssert.AreEqual(new[] { 1, 2 }, Ids(lines));
            Assert.AreEqual(3, next);
            Assert.IsFalse(BarkSetSO.AssignIds(lines, ref next), "nothing left to assign");
        }

        [Test]
        public void Reorder_KeepsIds()
        {
            int next = 4;
            var lines = new List<BarkLine> { Line(3, "C"), Line(1, "A"), Line(2, "B") };
            Assert.IsFalse(BarkSetSO.AssignIds(lines, ref next));
            CollectionAssert.AreEqual(new[] { 3, 1, 2 }, Ids(lines));
        }

        [Test]
        public void InsertedCopy_GetsANewId_OriginalKeepsIts()
        {
            int next = 4;
            var lines = new List<BarkLine> { Line(1, "A"), Line(1, "A"), Line(2, "B"), Line(3, "C") };
            Assert.IsTrue(BarkSetSO.AssignIds(lines, ref next));
            CollectionAssert.AreEqual(new[] { 1, 4, 2, 3 }, Ids(lines));
        }

        [Test]
        public void DeletedId_IsNeverReused()
        {
            int next = 4; // line 3 was deleted
            var lines = new List<BarkLine> { Line(1, "A"), Line(2, "B"), Line(0, "New") };
            BarkSetSO.AssignIds(lines, ref next);
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, Ids(lines));
        }

        [Test]
        public void StaleCounter_CatchesUpWithTheLines()
        {
            int next = 1;
            var lines = new List<BarkLine> { Line(7, "A"), Line(0, "New") };
            BarkSetSO.AssignIds(lines, ref next);
            CollectionAssert.AreEqual(new[] { 7, 8 }, Ids(lines));
        }
    }
}
