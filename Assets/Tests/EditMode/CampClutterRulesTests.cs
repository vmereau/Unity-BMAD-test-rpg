using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEngine;
using static Game.Editor.World.CampClutterRules;

namespace Tests.EditMode
{
    public class CampClutterRulesTests
    {
        private const string Valid = @"{ ""clutter"": {
            ""version"": 1, ""seed"": 7,
            ""caps"": { ""stone"": 5, ""pebble"": 50 },
            ""cells"": { ""stony"": { ""stone"": 1, ""pebble"": 2 }, ""rockFoot"": { ""stone"": 2 }, ""wallFoot"": { ""straw"": 1 } },
            ""recipes"": { ""fire"": { ""charcoal"": 6, ""ash"": 4 } },
            ""anchors"": [ { ""id"": ""fire"", ""recipe"": ""fire"", ""path"": ""A/B"", ""radius"": 0.8 } ],
            ""areas"": [ { ""id"": ""yard"", ""at"": [1, 2], ""radius"": 3, ""counts"": { ""stone"": 4 } } ]
        } }";

        private static Data Parse(string json)
        {
            Assert.IsTrue(TryParse(json, out Data d, out string problem), problem);
            return d;
        }

        private static void Refused(string json, string expected)
        {
            Assert.IsFalse(TryParse(json, out _, out string problem));
            StringAssert.Contains(expected, problem);
        }

        [Test]
        public void Parse_ReadsEveryPart()
        {
            Data d = Parse(Valid);
            Assert.AreEqual(7, d.Seed);
            Assert.AreEqual(5, d.Caps[(int)Kind.Stone]);
            Assert.AreEqual(2f, d.Stony[(int)Kind.Pebble]);
            Assert.AreEqual(1f, d.WallFoot[(int)Kind.Straw]);
            Assert.AreEqual(6, d.Recipes["fire"][(int)Kind.Charcoal]);
            Assert.AreEqual("A/B", d.Anchors[0].Path);
            Assert.AreEqual(new Vector2(1f, 2f), d.Areas[0].Center);
        }

        [Test]
        public void Parse_RefusesBrokenData()
        {
            Refused("{}", "no clutter block");
            Refused(Valid.Replace(@"""version"": 1", @"""version"": 2"), "version");
            Refused(Valid.Replace(@"""pebble"": 50", $@"""pebble"": {MAX_TOTAL}"), "add up to");
            Refused(Valid.Replace(@"""ash"": 4", @"""ashes"": 4"), "unknown kind");
            Refused(Valid.Replace(@"""ash"": 4", @"""ash"": 4.5"), "whole number");
            Refused(Valid.Replace(@"""recipe"": ""fire""", @"""recipe"": ""oven"""), "unknown recipe");
            Refused(Valid.Replace(@"""radius"": 0.8", @"""radius"": 9"), "radius");
            Refused(Valid.Replace(@"""id"": ""yard""", @"""id"": ""fire"""), "used twice");
            Refused(Valid.Replace(@"""stony"": { ""stone"": 1", @"""stony"": { ""stone"": 9"), "per cell");
            Refused(Valid.Replace(@"""stony"": { ""stone"": 1", @"""stony"": { ""stone"": 7"), "add up"); // 7 + rockFoot 2 > 8
            Refused(Valid.Replace(@"""id"": ""yard""", @"""id"": ""c12_34"""), "lower-case");
            Refused(Valid.Replace(@"""id"": ""yard""", @"""id"": ""hand-1"""), "hand-");
            Refused(Valid.Replace(@"""id"": ""yard""", @"""id"": ""a.b"""), "lower-case");
            Assert.IsFalse(TryParse(Valid.Replace(@"""radius"": 3", @"""radius"": ""NaN"""), out _, out _));
        }

        [Test]
        public void TheProjectDataFileParses()
        {
            Assert.IsTrue(TryParse(File.ReadAllText("docs/World/Areas/area-001/camp-ground.json"), out Data d, out string problem), problem);
            Assert.LessOrEqual(d.Caps.Sum(), MAX_TOTAL);
        }

        [Test]
        public void CellPieces_AreStableAndStayInTheirCell()
        {
            Data d = Parse(Valid);
            var corner = new Vector2(10f, 20f);
            List<Piece> a = CellPieces(d, 3, 4, corner, 1f, 0.5f, true, false);
            List<Piece> b = CellPieces(d, 3, 4, corner, 1f, 0.5f, true, false);
            CollectionAssert.AreEqual(a.Select(p => p.Id + p.Position + p.Yaw), b.Select(p => p.Id + p.Position + p.Yaw));
            Assert.IsTrue(a.All(p => p.Id.StartsWith("c3_4.")));
            Assert.IsTrue(a.All(p => p.Position.x >= 10f && p.Position.x <= 11f && p.Position.y >= 20f && p.Position.y <= 21f));
            Assert.IsTrue(a.All(p => !p.Authored));
            // Stony 1 x 0.5 + rock foot 2 = 2.5 stones expected: 2 or 3, by the dither.
            int stones = a.Count(p => p.Kind == Kind.Stone);
            Assert.That(stones, Is.InRange(2, 3));
            // Over many cells the dither averages to the expected count.
            int total = 0;
            for (int x = 0; x < 200; x++) total += CellPieces(d, x, 9, Vector2.zero, 1f, 0.5f, true, false).Count(p => p.Kind == Kind.Stone);
            Assert.That(total / 200f, Is.InRange(2.3f, 2.7f));
        }

        [Test]
        public void CellPieces_ASlotKeepsItsPieceWhenTheCountChanges()
        {
            Data d = Parse(Valid);
            List<Piece> few = CellPieces(d, 1, 1, Vector2.zero, 1f, 0.3f, false, false);
            List<Piece> many = CellPieces(d, 1, 1, Vector2.zero, 1f, 1f, false, false);
            foreach (Piece p in few)
            {
                Piece same = many.Single(m => m.Id == p.Id);
                Assert.AreEqual(p.Position, same.Position);
                Assert.AreEqual(p.Scale, same.Scale);
            }
        }

        [Test]
        public void CellPieces_NothingOnBareGround()
        {
            Data d = Parse(Valid);
            Assert.IsEmpty(CellPieces(d, 0, 0, Vector2.zero, 1f, 0f, false, true)); // wall-foot litter needs stony ground
        }

        [Test]
        public void AnchorPieces_FollowTheRecipeInTheRing()
        {
            Data d = Parse(Valid);
            Anchor fire = d.Anchors[0];
            var center = new Vector2(5f, 5f);
            List<Piece> pieces = AnchorPieces(d, fire, fire.Id, center, 0.5f);
            Assert.AreEqual(6, pieces.Count(p => p.Kind == Kind.Charcoal));
            Assert.AreEqual(4, pieces.Count(p => p.Kind == Kind.Ash));
            Assert.IsTrue(pieces.All(p => p.Authored));
            foreach (Piece p in pieces)
                Assert.That(Vector2.Distance(p.Position, center), Is.InRange(0.3f - 1e-4f, 1.3f + 1e-4f));
        }

        [Test]
        public void AreaPieces_StayInTheDisc()
        {
            Data d = Parse(Valid);
            List<Piece> pieces = AreaPieces(d, d.Areas[0]);
            Assert.AreEqual(4, pieces.Count);
            Assert.IsTrue(pieces.All(p => Vector2.Distance(p.Position, new Vector2(1f, 2f)) <= 3f + 1e-4f));
            Assert.IsTrue(pieces.All(p => p.Id.StartsWith("yard.stone")));
        }

        [Test]
        public void Cap_KeepsAuthoredFirstThenByRank()
        {
            Data d = Parse(Valid);
            var pieces = new List<Piece>();
            pieces.AddRange(AreaPieces(d, d.Areas[0]));                                   // 4 authored stones
            for (int x = 0; x < 4; x++) pieces.AddRange(CellPieces(d, x, 0, new Vector2(x, 0f), 1f, 1f, true, false));
            List<Piece> capped = Cap(pieces, d.Caps);
            List<Piece> stones = capped.Where(p => p.Kind == Kind.Stone).ToList();
            Assert.AreEqual(5, stones.Count);
            Assert.AreEqual(4, stones.Count(p => p.Authored));
            Piece lowest = pieces.Where(p => p.Kind == Kind.Stone && !p.Authored).OrderBy(p => p.Rank).First();
            Assert.IsTrue(stones.Any(p => p.Id == lowest.Id));
            CollectionAssert.IsOrdered(capped.Select(p => p.Id), System.StringComparer.Ordinal);
        }

        [Test]
        public void Rank_DependsOnTheSeed()
        {
            Data a = Parse(Valid), b = Parse(Valid.Replace(@"""seed"": 7", @"""seed"": 8"));
            List<Piece> pa = CellPieces(a, 1, 1, Vector2.zero, 1f, 1f, true, false);
            List<Piece> pb = CellPieces(b, 1, 1, Vector2.zero, 1f, 1f, true, false);
            Assert.IsTrue(pa.Zip(pb, (x, y) => Mathf.Abs(x.Rank - y.Rank) > 1e-3f).Any());
        }

        [Test]
        public void Looks_CoverEveryKind()
        {
            Assert.AreEqual(KIND_COUNT, Looks.Length);
            Assert.AreEqual(KIND_COUNT, KindNames.Length);
            Assert.IsTrue(Looks.All(l => l.Variants > 0 && l.MinScale > 0f && l.MaxScale >= l.MinScale));
        }
    }
}
