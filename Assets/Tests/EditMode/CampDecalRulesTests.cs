using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using Clutter = Game.Editor.World.CampClutterRules;
using Decals = Game.Editor.World.CampDecalRules;
using Ground = Game.Editor.World.CampGroundRules;

namespace Tests.EditMode
{
    /// <summary>The pure rules of the camp ground decals (spec-area-1-camp-ground-decals, spec-area-1-camp-decal-routes), on the project's data file.</summary>
    public class CampDecalRulesTests
    {
        private const string FILE = "docs/World/Areas/area-001/camp-ground.json";

        private string _json;
        private Ground.Data _ground;
        private Clutter.Data _clutter;

        [SetUp]
        public void Load()
        {
            _json = File.ReadAllText(FILE);
            Assert.IsTrue(Ground.TryParse(_json, out _ground, out string p1), p1);
            Assert.IsTrue(Clutter.TryParse(_json, out _clutter, out string p2), p2);
        }

        private Decals.Data Parse(string json)
        {
            Assert.IsTrue(Decals.TryParse(json, _ground, _clutter, out Decals.Data d, out string problem), problem);
            return d;
        }

        /// <summary>The project file with one change made to its decals block.</summary>
        private string With(System.Action<JObject> change)
        {
            JObject root = JObject.Parse(_json);
            change((JObject)root["decals"]);
            return root.ToString();
        }

        /// <summary>The block's first strip along a ground line / along points of its own.</summary>
        private static JObject GroundLineEntry(JObject decals) => ((JArray)decals["lines"]).OfType<JObject>().First(l => l["line"] != null);

        private static JObject RouteEntry(JObject decals) => ((JArray)decals["lines"]).OfType<JObject>().First(l => l["points"] != null);

        private static JArray Points(params float[] xz)
        {
            var list = new JArray();
            for (int i = 0; i < xz.Length; i += 2) list.Add(new JArray(xz[i], xz[i + 1]));
            return list;
        }

        /// <summary>Placements of one prints strip (width 1, tile 2) along a route of its own, alone in the block.</summary>
        private List<Decals.Placement> Route(bool closed, params float[] xz)
        {
            string json = With(d =>
            {
                d["segment"] = 5.0;   // the tests below count pieces: don't follow the project file's tuning
                d["lines"] = new JArray(new JObject
            {
                ["id"] = "test-route", ["kind"] = "prints", ["width"] = 1.0, ["tile"] = 2.0, ["closed"] = closed, ["points"] = Points(xz),
            });
            });
            return Decals.LinePlacements(Parse(json));
        }

        private void Refused(string json, string expected)
        {
            Assert.IsFalse(Decals.TryParse(json, _ground, _clutter, out _, out string problem));
            StringAssert.Contains(expected, problem);
        }

        /// <summary>
        /// Placements of one ruts strip (width 1, tile 2) along a ground line made of <paramref name="points"/>, from the
        /// project file with that line added (segment stays the file's).
        /// </summary>
        private List<Decals.Placement> Strip(float[][] points, out Decals.Data data)
        {
            JObject root = JObject.Parse(_json);
            ((JArray)root["lines"]).Add(new JObject
            {
                ["id"] = "test-line", ["ground"] = "trodden", ["width"] = 1.0,
                ["points"] = new JArray(points.Select(p => new JArray(p[0], p[1]))),
            });
            root["decals"]["lines"] = new JArray(new JObject { ["line"] = "test-line", ["kind"] = "ruts", ["width"] = 1.0, ["tile"] = 2.0 });
            string json = root.ToString();
            Assert.IsTrue(Ground.TryParse(json, out Ground.Data ground, out string p1), p1);
            Assert.IsTrue(Decals.TryParse(json, ground, _clutter, out data, out string p2), p2);
            return Decals.LinePlacements(data);
        }

        private static Vector2 Along(Decals.Placement p) =>
            new Vector2(Mathf.Sin(p.Yaw * Mathf.Deg2Rad), Mathf.Cos(p.Yaw * Mathf.Deg2Rad));

        private static Vector2 Start(Decals.Placement p) => p.Center - Along(p) * (p.Size.y * 0.5f);

        private static Vector2 End(Decals.Placement p) => p.Center + Along(p) * (p.Size.y * 0.5f);

        [Test]
        public void TheProjectDataFileParses()
        {
            Decals.Data d = Parse(_json);
            Assert.IsTrue(d.Lines.Any(l => l.Line == "gate-path" && l.Kind == Decals.Kind.Prints));      // a ground line
            Assert.IsTrue(d.Lines.Any(l => l.Line == "camp-cart-way" && l.Kind == Decals.Kind.Ruts));    // a route of its own
            Assert.IsFalse(d.Lines.Any(l => l.Line == "shelf-lane"), "the quay covers the shelf lane: no strip there");
            CollectionAssert.AreEquivalent(new[] { "home-fire-ring", "stage-ring", "east-court-fire-ring", "wretches-fire-ring" }, d.Lines.Where(l => l.Closed).Select(l => l.Line));
            int squares = Decals.SpotPlacements(d, _ground).Count + _clutter.Anchors.Count(a => d.AnchorRecipes.Contains(a.Recipe));
            Assert.LessOrEqual(Decals.LinePlacements(d).Count + squares, Decals.MAX_DECALS);
            Assert.AreEqual(Decals.Kind.Puddle, d.SpotKind);
            Assert.AreEqual(Decals.Kind.Ash, d.AnchorKind);
            Assert.Greater(d.Lift, 0f);
        }

        [Test]
        public void Parse_RefusesBrokenData()
        {
            Refused("{}", "no decals block");
            Refused(With(d => d["version"] = 2), "version");
            Refused(With(d => d["lift"] = 0.5), "lift");
            Refused(With(d => d["cell"] = 0.05), "cell");
            Refused(With(d => d["segment"] = 20), "segment");
            Refused(With(d => d["drawDistance"] = 1), "drawDistance");
            Refused(With(d => GroundLineEntry(d)["line"] = "nowhere"), "no line 'nowhere'");
            Refused(With(d => d["lines"][0]["kind"] = "puddle"), "not a strip kind");
            Refused(With(d => d["lines"][0]["kind"] = "tracks"), "unknown decal kind");
            Refused(With(d => d["lines"][0]["width"] = 9), "width");
            Refused(With(d => d["lines"][1] = d["lines"][0].DeepClone()), "twice");
            Refused(With(d => d["spots"]["kind"] = "ruts"), "puddle or ash");
            Refused(With(d => d["spots"]["ground"] = "lava"), "unknown ground");
            Refused(With(d => d["anchors"]["recipes"] = new JArray("oven")), "no clutter recipe 'oven'");
            Refused(With(d => d.Remove("lift")), "missing");
            Refused(With(d => d["lift"] = double.NaN), "lift");
            Refused(With(d => d["spots"]["scale"] = double.NaN), "scale");
            Refused(With(d => d["spots"]["scale"] = 0), "scale");
            Refused(With(d => d["anchors"]["scale"] = -1), "scale");
            Refused(With(d => d["lines"][0] = 5), "wrong type");
        }

        [Test]
        public void Parse_RefusesBrokenRoutes()
        {
            Refused(With(d => RouteEntry(d)["line"] = "gate-path"), "not both");
            Refused(With(d => GroundLineEntry(d).Remove("line")), "not both");
            Refused(With(d => RouteEntry(d).Remove("id")), "needs an id");
            Refused(With(d => RouteEntry(d)["id"] = 7), "needs an id");
            Refused(With(d => RouteEntry(d)["id"] = "gate-path"), "ground line's id");
            Refused(With(d => RouteEntry(d)["points"] = Points(1f, 1f)), "2 or more points");
            Refused(With(d => RouteEntry(d)["points"] = Points(1f, 1f, 1.01f, 1f)), "2 or more points");   // one point twice
            Refused(With(d => RouteEntry(d)["points"] = new JArray(new JArray(1.0, 1.0), new JArray(2.0, double.NaN))), "points must be");
            Refused(With(d => RouteEntry(d)["points"] = new JArray(new JArray(1.0, 1.0), new JArray(2.0))), "points must be");
            Refused(With(d => RouteEntry(d)["points"] = new JArray(new JArray(1.0, 1.0), new JArray("2", "3"))), "points must be");
            Refused(With(d => RouteEntry(d)["points"] = new JArray(new JArray(1.0, 1.0), new JArray(2.0, 1e9))), "points must be");
            Refused(With(d => RouteEntry(d)["points"] = "here"), "points must be");
            Refused(With(d => RouteEntry(d)["closed"] = "yes"), "closed must be");
            Refused(With(d => { RouteEntry(d)["closed"] = true; RouteEntry(d)["points"] = Points(0f, 0f, 0f, 3f, 0f, 0f); }), "3 or more points");
            Refused(With(d => ((JArray)d["lines"]).Add(RouteEntry(d).DeepClone())), "twice");
            Refused(With(d => GroundLineEntry(d)["closed"] = true), "not a ground line");
            Refused(With(d => GroundLineEntry(d)["id"] = "other"), "takes no id");
            // One id, two kinds, other points: the ruts and the prints of a route would drift apart.
            Refused(With(d =>
            {
                JObject other = (JObject)RouteEntry(d).DeepClone();
                other["kind"] = (string)other["kind"] == "ruts" ? "prints" : "ruts";
                other["points"] = Points(0f, 0f, 0f, 9f);
                ((JArray)d["lines"]).Add(other);
                foreach (JObject l in ((JArray)d["lines"]).OfType<JObject>().Where(x => x != other && (string)x["id"] == (string)other["id"] && (string)x["kind"] == (string)other["kind"]).ToList()) l.Remove();
            }), "one id is one route");
        }

        [Test]
        public void Parse_ANullFieldCountsAsAbsent()
        {
            Parse(With(d => { RouteEntry(d)["line"] = JValue.CreateNull(); RouteEntry(d)["closed"] = JValue.CreateNull(); }));
            Parse(With(d => { GroundLineEntry(d)["points"] = JValue.CreateNull(); GroundLineEntry(d)["id"] = JValue.CreateNull(); }));
        }

        [Test]
        public void Route_ExactReversal_ReachesHalfAMetreNotBackwards()
        {
            // Out and straight back: the turn is exactly 180°, where tan(half the turn) overflows to a negative number.
            List<Decals.Placement> open = Route(false, 0f, 0f, 0f, 3f, 0f, 1f);
            Assert.AreEqual(2, open.Count);
            Assert.AreEqual(3.5f, open[0].Size.y, 1e-4f);
            Assert.AreEqual(2.5f, open[1].Size.y, 1e-4f);
            // A closed route of points in a line turns back twice.
            foreach (Decals.Placement piece in Route(true, 0f, 0f, 0f, 3f, 0f, 6f))
                Assert.That(piece.Size.y, Is.InRange(3f, 7f), piece.Id);
        }

        [Test]
        public void Route_Closed_PointsCrowdingTheFirstAreAllDropped()
        {
            List<Decals.Placement> a = Route(true, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f);
            List<Decals.Placement> b = Route(true, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f, 0.04f, 0f, -0.012f, 0f);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void Route_OfItsOwn_NeedsNoGroundLine_WhereverItsPointsAre()
        {
            List<Decals.Placement> p = Route(false, -300f, -200f, -300f, -193f);   // far outside the camp ground zones
            Assert.AreEqual(2, p.Count);
            Assert.AreEqual("prints test-route 00", p[0].Id);
            Assert.That(Vector2.Distance(Start(p[0]), new Vector2(-300f, -200f)), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(End(p[p.Count - 1]), new Vector2(-300f, -193f)), Is.LessThan(1e-3f));
        }

        [Test]
        public void Route_Closed_JoinsItsLastPointToItsFirstWithABendAtEveryCorner()
        {
            // A 3 m square: four spans, each one piece (segment is longer), every corner a 90° bend.
            List<Decals.Placement> open = Route(false, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f);
            List<Decals.Placement> closed = Route(true, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f);
            Assert.AreEqual(3, open.Count);
            Assert.AreEqual(4, closed.Count);
            Assert.AreEqual(4, closed.Select(x => x.Id).Distinct().Count());
            // Half-width 0.5 × tan(45°) = 0.5 m of reach at both ends of every piece, the first and the last included.
            foreach (Decals.Placement piece in closed) Assert.AreEqual(4f, piece.Size.y, 1e-4f, piece.Id);
            Assert.AreEqual(3.5f, open[0].Size.y, 1e-4f);   // an open route's first piece starts on its first point
            // The closing piece runs from the last point back to the first.
            Decals.Placement last = closed[3];
            Assert.That(Vector2.Distance(Start(last), new Vector2(3.5f, 0f)), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(End(last), new Vector2(-0.5f, 0f)), Is.LessThan(1e-3f));
            // Its texture runs on from the third piece's.
            Assert.AreEqual((9f - 0.5f) / 2f, last.UvBias.y, 1e-4f);
        }

        [Test]
        public void Route_Closed_ARepeatedFirstPointAtTheEndIsDropped()
        {
            List<Decals.Placement> a = Route(true, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f);
            List<Decals.Placement> b = Route(true, 0f, 0f, 0f, 3f, 3f, 3f, 3f, 0f, 0f, 0.01f);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void Strip_ShortLine_IsOnePieceOverTheWholeLine()
        {
            List<Decals.Placement> p = Strip(new[] { new[] { 0f, 0f }, new[] { 0f, 1.2f } }, out _);
            Assert.AreEqual(1, p.Count);
            Assert.AreEqual(0f, p[0].Yaw, 1e-4f);
            Assert.AreEqual(1.2f, p[0].Size.y, 1e-4f);
            Assert.AreEqual(new Vector2(0f, 0.6f), p[0].Center);
            Assert.AreEqual(0f, p[0].UvBias.y, 1e-6f);
            Assert.AreEqual(0.6f, p[0].UvScale.y, 1e-4f);
        }

        [Test]
        public void Strip_StraightPieces_MeetEndToEndAndRunTheirTextureOn()
        {
            List<Decals.Placement> p = Strip(new[] { new[] { 0f, 0f }, new[] { 0f, 7f } }, out Decals.Data d);
            Assert.AreEqual(Mathf.CeilToInt(7f / d.Segment), p.Count);
            Assert.AreEqual(Vector2.zero, Start(p[0]));
            Assert.That(Vector2.Distance(new Vector2(0f, 7f), End(p[p.Count - 1])), Is.LessThan(1e-4f));
            for (int i = 1; i < p.Count; i++)
            {
                Assert.That(Vector2.Distance(End(p[i - 1]), Start(p[i])), Is.LessThan(1e-4f), p[i].Id);
                Assert.AreEqual(p[i - 1].UvBias.y + p[i - 1].UvScale.y, p[i].UvBias.y, 1e-5f, p[i].Id);   // no jump, no overlap
            }
        }

        [Test]
        public void Strip_RepeatedPoints_AreMerged()
        {
            List<Decals.Placement> p = Strip(new[] { new[] { 0f, 0f }, new[] { 0f, 3f }, new[] { 0f, 3.0001f }, new[] { 0.02f, 3f }, new[] { 3f, 3f } }, out _);
            // Two spans (north, then east), each cut into whole pieces; no piece points anywhere else.
            Assert.IsTrue(p.All(x => Mathf.Abs(x.Yaw) < 1e-3f || Mathf.Abs(x.Yaw - 90f) < 1e-3f), string.Join(", ", p.Select(x => x.Yaw)));
            Assert.IsTrue(p.Any(x => Mathf.Abs(x.Yaw - 90f) < 1e-3f));
        }

        [Test]
        public void Strip_SharpBend_ReachesPastTheCornerAtMostHalfAMetre()
        {
            // A near U-turn: tan(half the turn) is huge, so the reach is clamped.
            List<Decals.Placement> p = Strip(new[] { new[] { 0f, 0f }, new[] { 0f, 2f }, new[] { 0.3f, 0f } }, out _);
            Decals.Placement inLast = p.Last(x => Mathf.Abs(x.Yaw) < 1e-3f);
            Assert.AreEqual(2.5f, End(inLast).y, 1e-4f);
            Decals.Placement outFirst = p.First(x => Mathf.Abs(x.Yaw) > 90f);
            Assert.That(Vector2.Distance(Start(outFirst), new Vector2(0f, 2f)), Is.EqualTo(0.5f).Within(1e-4f));
            // Its texture starts that half metre earlier than the corner's distance along the line (2 m = 1 tile).
            Assert.AreEqual((2f - 0.5f) / 2f, outFirst.UvBias.y, 1e-4f);
        }

        [Test]
        public void LinePlacements_RunOnWithoutJumpsAndAreStable()
        {
            Decals.Data d = Parse(_json);
            List<Decals.Placement> a = Decals.LinePlacements(d);
            List<Decals.Placement> b = Decals.LinePlacements(d);
            CollectionAssert.AreEqual(a, b);   // field by field, exact floats

            foreach (Decals.LineDecal line in d.Lines)
            {
                string prefix = $"{Decals.KindNames[(int)line.Kind]} {line.Line} ";
                List<Decals.Placement> pieces = a.Where(p => p.Id.StartsWith(prefix)).ToList();
                Assert.Greater(pieces.Count, 1, line.Line);
                for (int i = 0; i < pieces.Count; i++)
                {
                    Decals.Placement p = pieces[i];
                    Assert.AreEqual(line.Width, p.Size.x, 1e-4f);
                    Assert.LessOrEqual(p.Size.y, d.Segment + 1f + 1e-4f, p.Id);          // a piece plus at most 0.5 m reach each end
                    Assert.AreEqual(p.Size.y / line.Tile, p.UvScale.y, 1e-4f, p.Id);    // the texture keeps its scale along the line
                    if (i == 0) continue;
                    Decals.Placement prev = pieces[i - 1];
                    // A piece's texture starts where the piece starts on the line: never past the previous piece's end (no
                    // jump), and at most the bend reach (0.5 m) before it.
                    Assert.LessOrEqual(p.UvBias.y, prev.UvBias.y + prev.UvScale.y + 1e-4f, p.Id);
                    Assert.GreaterOrEqual(p.UvBias.y, prev.UvBias.y + prev.UvScale.y - 1f / line.Tile - 1e-4f, p.Id);
                }
            }
        }

        [Test]
        public void SpotPlacements_OnePerSpotOfTheGround_Sized()
        {
            Decals.Data d = Parse(_json);
            List<Ground.Spot> wet = _ground.Spots.Where(s => s.Ground == d.SpotGround).ToList();
            List<Decals.Placement> spots = Decals.SpotPlacements(d, _ground);
            Assert.AreEqual(wet.Count, spots.Count);
            Assert.AreEqual(spots.Count, spots.Select(p => p.Id).Distinct().Count());
            for (int i = 0; i < wet.Count; i++)
            {
                float diameter = wet[i].Radius * 2f * d.SpotScale;
                Assert.AreEqual(wet[i].Center, spots[i].Center);
                Assert.That(spots[i].Size.x, Is.InRange(diameter * 0.9f - 1e-4f, diameter * 1.1f + 1e-4f));
                Assert.AreEqual(1f, Mathf.Abs(spots[i].UvScale.x));
            }
        }

        [Test]
        public void AnchorPlacements_SkipMissingAnchorsAndSizeToTheFootprint()
        {
            Decals.Data d = Parse(_json);
            List<Clutter.Anchor> anchors = _clutter.Anchors.Where(a => d.AnchorRecipes.Contains(a.Recipe)).ToList();
            Assert.Greater(anchors.Count, 1);
            var found = new Dictionary<string, Decals.AnchorSpot> { { anchors[0].Id, new Decals.AnchorSpot(new Vector2(3f, 4f), 0.5f) } };
            var missing = new List<string>();
            List<Decals.Placement> placed = Decals.AnchorPlacements(d, _clutter, found, missing);

            Assert.AreEqual(1, placed.Count);
            CollectionAssert.AreEquivalent(anchors.Skip(1).Select(a => a.Id), missing);
            Assert.AreEqual($"{Decals.KindNames[(int)d.AnchorKind]} {anchors[0].Id}", placed[0].Id);
            Assert.AreEqual(new Vector2(3f, 4f), placed[0].Center);
            float footprint = anchors[0].Footprint > 0f ? anchors[0].Footprint : 0.5f;
            float width = (footprint + anchors[0].Radius) * 2f * d.AnchorScale;
            Assert.That(placed[0].Size.x, Is.InRange(width * 0.9f - 1e-4f, width * 1.1f + 1e-4f));
            Assert.IsEmpty(Decals.AnchorPlacements(d, null, found, missing));
        }

        [Test]
        public void SpotsAndAnchors_AreStable()
        {
            Decals.Data d = Parse(_json);
            CollectionAssert.AreEqual(Decals.SpotPlacements(d, _ground), Decals.SpotPlacements(d, _ground));
            var found = _clutter.Anchors.ToDictionary(x => x.Id, x => new Decals.AnchorSpot(new Vector2(1f, 2f), 0.4f));
            CollectionAssert.AreEqual(Decals.AnchorPlacements(d, _clutter, found, null), Decals.AnchorPlacements(d, _clutter, found, null));
        }

        [Test]
        public void AnchorPlacements_WithoutAFootprintInTheData_UseTheMeasuredOne()
        {
            JObject root = JObject.Parse(_json);
            JObject fire = ((JArray)root["clutter"]["anchors"]).OfType<JObject>().First(x => (string)x["recipe"] == "fire");
            fire.Remove("footprint");
            string json = root.ToString();
            Assert.IsTrue(Clutter.TryParse(json, out Clutter.Data clutter, out string p1), p1);
            Assert.IsTrue(Decals.TryParse(json, _ground, clutter, out Decals.Data d, out string p2), p2);
            string id = (string)fire["id"];
            float radius = (float)fire["radius"];

            var small = new Dictionary<string, Decals.AnchorSpot> { { id, new Decals.AnchorSpot(Vector2.zero, 0.2f) } };
            var big = new Dictionary<string, Decals.AnchorSpot> { { id, new Decals.AnchorSpot(Vector2.zero, 1.2f) } };
            Decals.Placement a = Decals.AnchorPlacements(d, clutter, small, null).Single();
            Decals.Placement b = Decals.AnchorPlacements(d, clutter, big, null).Single();
            // Same id, so the same seeded jitter: the widths differ only by the measured footprints.
            Assert.AreEqual((0.2f + radius) / (1.2f + radius), a.Size.x / b.Size.x, 1e-4f);
        }
    }
}
