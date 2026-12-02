using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEngine;
using Piece = Game.Editor.World.CampClutterEdits.Piece;

namespace Tests.EditMode
{
    public class CampClutterEditsTests
    {
        private static Piece P(string id, float x, string prefab = "Stone_0") => new Piece
        {
            Id = id, Prefab = prefab, Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Euler(0f, x * 10f, 0f), Scale = Vector3.one,
        };

        private static List<Piece> Rules() => new List<Piece> { P("a", 1f), P("b", 2f), P("c", 3f) };

        private static CampClutterEdits Placed()
        {
            var e = new CampClutterEdits();
            e.SetLast(Rules());
            return e;
        }

        [Test]
        public void Recapture_UntouchedSceneHasNoEdits()
        {
            CampClutterEdits e = Placed();
            List<Piece> live = Rules();
            live[0].Position += new Vector3(0.001f, 0f, 0f); // inside the tolerance
            e.Recapture(live, out var renamed);
            Assert.AreEqual(0, e.EditCount);
            Assert.IsEmpty(renamed);
        }

        [Test]
        public void Recapture_FindsMovedRemovedAndAdded()
        {
            CampClutterEdits e = Placed();
            List<Piece> live = Rules();
            live[0].Position = new Vector3(5f, 0f, 0f);  // a moved
            live.RemoveAt(1);                             // b removed
            live.Add(P("c", 9f));                         // a duplicate of c
            live.Add(P("Clutter_Straw", 7f, "Straw"));    // dropped in by hand
            e.Recapture(live, out var renamed);

            CollectionAssert.AreEquivalent(new[] { "a" }, e.Moved.Keys);
            CollectionAssert.AreEquivalent(new[] { "b" }, e.Removed);
            CollectionAssert.AreEquivalent(new[] { "hand-001", "hand-002" }, e.Added.Keys);
            CollectionAssert.AreEquivalent(new[] { (2, "hand-001"), (3, "hand-002") }, renamed);
            Assert.AreEqual("Straw", e.Added["hand-002"].Prefab);
        }

        [Test]
        public void Recapture_KeepsExistingHandIds()
        {
            CampClutterEdits e = Placed();
            List<Piece> live = Rules();
            live.Add(P("hand-001", 4f));
            live.Add(P("loose", 6f));
            e.Recapture(live, out var renamed);
            CollectionAssert.AreEquivalent(new[] { "hand-001", "hand-002" }, e.Added.Keys);
            CollectionAssert.AreEqual(new[] { (4, "hand-002") }, renamed);
        }

        [Test]
        public void Apply_LaysEditsOverTheRulesAndCountsStale()
        {
            CampClutterEdits e = Placed();
            e.Moved["a"] = P("a", 5f);
            e.Moved["gone"] = P("gone", 6f);
            e.Removed.Add("b");
            e.Added["hand-001"] = P("hand-001", 8f);
            List<Piece> result = e.Apply(Rules(), out int stale);

            CollectionAssert.AreEqual(new[] { "a", "c", "hand-001" }, result.Select(p => p.Id));
            Assert.AreEqual(5f, result[0].Position.x);
            Assert.AreEqual(1, stale);
        }

        [Test]
        public void Matches_TheLastScatterWithItsEdits()
        {
            CampClutterEdits e = Placed();
            e.Moved["a"] = P("a", 5f);
            e.Removed.Add("b");
            e.Added["hand-001"] = P("hand-001", 8f);
            var live = new List<Piece> { P("a", 5f), P("c", 3f), P("hand-001", 8f) };
            Assert.IsTrue(e.Matches(live));

            live[1].Position += new Vector3(0.0019f, 0f, 0f);   // under the tolerance, across a hash rounding step
            Assert.IsTrue(e.Matches(live));
            live[1].Position += new Vector3(0.01f, 0f, 0f);
            Assert.IsFalse(e.Matches(live));
        }

        [Test]
        public void Matches_RefusesMissingExtraAndDuplicatedPieces()
        {
            CampClutterEdits e = Placed();
            Assert.IsFalse(e.Matches(new List<Piece> { P("a", 1f), P("b", 2f) }));
            Assert.IsFalse(e.Matches(new List<Piece> { P("a", 1f), P("b", 2f), P("c", 3f), P("d", 4f) }));
            Assert.IsFalse(e.Matches(new List<Piece> { P("a", 1f), P("a", 1f), P("c", 3f) }));
        }

        [Test]
        public void Hash_IgnoresOrderAndTinyChanges()
        {
            List<Piece> a = Rules();
            List<Piece> b = Rules();
            b.Reverse();
            b[0].Position += new Vector3(0.0004f, 0f, 0f);
            Assert.AreEqual(CampClutterEdits.Hash(a), CampClutterEdits.Hash(b));
            b[0].Position += new Vector3(0.05f, 0f, 0f);
            Assert.AreNotEqual(CampClutterEdits.Hash(a), CampClutterEdits.Hash(b));
        }

        [Test]
        public void SaveAndLoad_RoundTrip()
        {
            CampClutterEdits e = Placed();
            e.PlacedHash = 1234u;
            e.Moved["a"] = P("a", 5f);
            e.Removed.Add("b");
            e.Added["hand-001"] = P("hand-001", 8f, "Straw");
            string path = Path.Combine(Path.GetTempPath(), "camp-clutter-edits-test.json");
            try
            {
                e.Save(path);
                Assert.IsTrue(CampClutterEdits.TryLoad(out CampClutterEdits back, out string problem, path), problem);
                Assert.AreEqual(1234u, back.PlacedHash);
                Assert.AreEqual(3, back.Last.Count);
                Assert.IsTrue(back.Moved["a"].SameAs(e.Moved["a"]));
                CollectionAssert.AreEquivalent(new[] { "b" }, back.Removed);
                Assert.AreEqual("Straw", back.Added["hand-001"].Prefab);
            }
            finally { File.Delete(path); }
        }

        [Test]
        public void TryLoad_NoFileIsNotAnError()
        {
            Assert.IsTrue(CampClutterEdits.TryLoad(out CampClutterEdits e, out string problem, "no/such/file.json"));
            Assert.IsNull(e);
            Assert.IsNull(problem);
        }

        [Test]
        public void TryParse_RefusesBrokenFiles()
        {
            const string ok = @"{ ""version"": 1, ""placedHash"": 1, ""moved"": [], ""removed"": [], ""added"": [], ""last"": [] }";
            Assert.IsTrue(CampClutterEdits.TryParse(ok, out _, out string p0), p0);
            Assert.IsFalse(CampClutterEdits.TryParse(ok.Replace(@"""version"": 1", @"""version"": 3"), out _, out _));
            Assert.IsFalse(CampClutterEdits.TryParse(ok.Replace(@"""removed"": []", @"""removed"": [""x"", ""x""]"), out _, out _));
            Assert.IsFalse(CampClutterEdits.TryParse(ok.Replace(@"""added"": []",
                @"""added"": [ { ""id"": ""loose"", ""prefab"": ""S"", ""p"": [0,0,0], ""r"": [0,0,0,1], ""s"": [1,1,1] } ]"), out _, out string p1));
            StringAssert.Contains("hand-", p1);
            Assert.IsFalse(CampClutterEdits.TryParse(ok.Replace(@"""last"": []",
                @"""last"": [ { ""id"": ""a"", ""prefab"": ""S"", ""p"": [0,0,0], ""r"": [0,0,0,1], ""s"": [0,1,1] } ]"), out _, out _));
            Assert.IsFalse(CampClutterEdits.TryParse("{ not json", out _, out _));
        }
    }
}
