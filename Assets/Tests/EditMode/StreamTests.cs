using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The wilds stream (spec-area-1-wilds-stream): the dressing plan, the water and bed meshes and the footbridge's parts
    /// file, read from the project's own layout.json, wilds.json and Footbridge.json. They check the stream as the
    /// tool builds it, not pieces moved by hand in the scene.
    /// </summary>
    public class StreamTests
    {
        private const string FOOTBRIDGE = "Assets/_Game/Art/Environment/Wilds/models/footbridge/Footbridge";
        private const int BUDGET = 50000, FERN = 327, PLANT = 87;

        private static Area1WildsRules.Stream Stream()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.IsNotNull(rules);
            return rules.Streams.Single(st => st.Id == Area1WildsRules.Stream.CAVE);
        }

        [Test]
        public void Project_TheCaveStream_KeepsItsAcceptedWidths()
        {
            Area1WildsRules.Stream cave = Stream();
            Assert.IsFalse(cave.StepOver, "it has a ford, a footbridge and its dressing");
            Assert.AreEqual(4.5f, cave.WaterReach, 1e-4f);
            Assert.AreEqual(6f, cave.BedReach, 1e-4f);
            Assert.AreEqual("Stream", cave.GroupName);
        }

        private static (Vector2 a, Vector2 b) Bridge(FootbridgeParts parts) =>
            (new Vector2(94.5f + parts.DeckFrom - parts.RampLength, -16.3f), new Vector2(94.5f + parts.DeckTo, -16.3f));

        private static FootbridgeParts Parts()
        {
            Assert.IsTrue(FootbridgeParts.TryLoad(FOOTBRIDGE + ".json", out FootbridgeParts parts, out string problem), problem);
            return parts;
        }

        [Test]
        public void Stream_HasItsRelief_AndNeverGoesOverTheKnee()
        {
            Area1WildsRules.Stream st = Stream();
            Assert.IsNotNull(st.Relief, "wilds.json: relief block");
            for (float along = 0f; along <= st.Length; along += 0.5f)
                for (float side = -2.5f; side <= 2.5f; side += 0.25f)
                    Assert.LessOrEqual(st.SurfaceAt(along) - st.BedAt(along) - st.ReliefAt(side, along, 100f), 0.65f, $"water depth at {along} m, {side} m");
        }

        [Test]
        public void Plan_NamesThePieces_AndIsTheSameTwice()
        {
            Area1WildsRules.Stream st = Stream();
            CollectionAssert.AreEqual(new[] { "MouthApron", "Reach_1", "Falls", "Reach_2", "Reach_3", "Reach_4", "Reach_5", "Reach_6", "LakeMouth" },
                StreamLayout.Spans(st).Select(s => s.piece).ToArray());
            List<StreamLayout.Item> a = StreamLayout.Plan(st, Bridge(Parts()), 4117), b = StreamLayout.Plan(st, Bridge(Parts()), 4117);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Along, b[i].Along);
                Assert.AreEqual(a[i].Side, b[i].Side);
                Assert.AreEqual(a[i].Scale, b[i].Scale);
            }
            Assert.That(a.Select(i => i.Piece), Has.Some.EqualTo("Ford"));
        }

        [Test]
        public void Plan_KeepsTheLane_TheFordRoadAndTheBridgeClear()
        {
            Area1WildsRules.Stream st = Stream();
            (Vector2 a, Vector2 b) bridge = Bridge(Parts());
            foreach (StreamLayout.Item item in StreamLayout.Plan(st, bridge, 4117))
            {
                float radius = StreamLayout.Radius(item);
                Vector2 p = st.PointAt(item.Along, item.Side);
                string what = $"{item.Piece} {item.Kind} at {p}";
                if (item.Collides)
                    Assert.GreaterOrEqual(Mathf.Abs(item.Side) - radius, Mathf.Abs(st.ChannelAt(item.Along)) + StreamLayout.LANE * 0.5f, what + " reaches into the lane");
                else if (item.Kind == StreamLayout.Kind.Boulder || item.Kind == StreamLayout.Kind.Stone)
                    Assert.LessOrEqual(item.Kind == StreamLayout.Kind.Boulder ? StreamLayout.Boulders[item.Variant].Height * item.Scale * (1f - item.Sunk)
                        : StreamLayout.Stones[item.Variant].Height * item.Scale * (1f - item.Sunk), 0.45f, what + " stands too high for a rock without a collider");
                Assert.GreaterOrEqual(Area1TerrainMath.PolylineDistance(p, st.FordRoad, out _) - radius, st.FordRoadWidth * 0.5f + StreamLayout.ROAD_CLEAR - 1e-3f, what + " is on the ford road");
                Assert.GreaterOrEqual(StreamLayout.SegmentDistance(p, bridge.a, bridge.b) - radius, StreamLayout.BRIDGE_CLEAR - 1e-3f, what + " is on the footbridge");
            }
        }

        [Test]
        public void Plan_StaysInsideTheTriangleBudget()
        {
            Area1WildsRules.Stream st = Stream();
            FootbridgeParts parts = Parts();
            int rows = Mathf.CeilToInt(st.Length) + 1;
            int waterRows = StreamWaterMesh.Sections(st, 0f, st.Length, st.WaterReach, p => 100f, false, true).Count;   // more rows on the cascade
            int meshes = waterRows * StreamWaterMesh.COLUMNS * 2 + rows * StreamWaterMesh.BED_COLUMNS * 2;
            int total = StreamLayout.Triangles(StreamLayout.Plan(st, Bridge(parts), 4117), FERN, PLANT) + meshes + parts.Triangles;
            Assert.LessOrEqual(total, BUDGET, $"{total} triangles at full detail");
        }

        [Test]
        public void Water_FollowsTheSurface_FadesAtTheLake_AndIsWhiteOnlyOnTheCascade()
        {
            Area1WildsRules.Stream st = Stream();
            List<StreamWaterMesh.Section> sections = StreamWaterMesh.Sections(st, 0f, st.Length, 4.5f, p => 100f, false, true);
            Assert.Greater(sections.Count, 100);
            Assert.AreEqual(1f, sections[0].Alpha, "joined to the cave's water at the mouth");
            Assert.AreEqual(0f, sections[sections.Count - 1].Alpha, "faded out at the lake");
            Assert.Greater(sections[sections.Count - 1].Centre.y, -2f, "never under the lake's surface");
            for (int i = 1; i < sections.Count; i++)
                Assert.LessOrEqual(sections[i].Centre.y, sections[i - 1].Centre.y + 1e-3f, "the surface never rises downstream");
            Assert.That(sections.Where(s => s.White > 0.5f).Select(s => s.Along), Is.All.InRange(18f, 36f), "white water on the cascade only");
            Assert.That(sections.Count(s => s.White > 0.5f), Is.GreaterThan(5));
            Mesh mesh = StreamWaterMesh.Build(sections, "test");
            Assert.AreEqual(sections.Count * (StreamWaterMesh.COLUMNS + 1), mesh.vertexCount);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Water_FoamDriftsDownFromTheCascade_AndItsLedgesStayOffTheBanks()
        {
            Area1WildsRules.Stream st = Stream();
            List<StreamWaterMesh.Section> sections = StreamWaterMesh.Sections(st, 0f, st.Length, 4.5f, p => 100f, false, true);
            int first = sections.FindIndex(s => s.White > 0.7f), last = sections.FindLastIndex(s => s.White > 0.7f);
            Assert.Greater(first, 0);
            Assert.That(sections.Take(first).Where(s => s.White <= 0.25f).Select(s => s.Froth), Is.All.EqualTo(0f), "no foam above the cascade");
            Assert.That(sections.Skip(first).Take(last - first + 1).Select(s => s.Froth), Is.All.EqualTo(1f), "all foam on it");
            for (int i = last + 1; i < sections.Count; i++)
                Assert.LessOrEqual(sections[i].Froth, sections[i - 1].Froth, "it only thins out below");
            float end = sections[last].Along;
            Assert.Greater(sections.First(s => s.Along > end + 3f).Froth, 0.2f, "it reaches into the pool");
            Assert.That(sections.Where(s => s.Along > end + 8f).Select(s => s.Froth), Is.All.EqualTo(0f), "and is gone past it");
            for (int i = first + 1; i <= last; i++) Assert.LessOrEqual(sections[i].Along - sections[i - 1].Along, 0.3f, "rows close enough to carry a ledge");

            // A trough 3 m either side of the line: the ribbon runs on under its banks, the ledges must not.
            float Ground(Vector2 p) => st.Distance(p, out _, out _) > 3f ? 100f : -100f;
            Mesh mesh = StreamWaterMesh.Build(StreamWaterMesh.Sections(st, 0f, st.Length, 4.5f, Ground, false, true), "test");
            Color[] c = mesh.colors;
            Vector2[] uv = mesh.uv;
            int cols = StreamWaterMesh.COLUMNS + 1, row = first * cols;
            Assert.Greater(uv[row + cols - 1].x, 3f, "the ribbon ends under the bank");
            for (int i = 0; i < c.Length; i++)
                if (Mathf.Abs(uv[i].x) >= 3f) Assert.AreEqual(0f, c[i].b, 1e-3f, $"no lift under a bank, {uv[i]}");
            Assert.AreEqual(1f, c[row + cols / 2].b, 1e-3f, "full lift in the middle of the cascade");
            Assert.AreEqual(0f, c[cols / 2].b, 1e-3f, "none on calm water");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Bed_LiesOnTheGround_AndFadesAtItsEdges()
        {
            Area1WildsRules.Stream st = Stream();
            // A trough: flat under the water, banks rising 1 m per metre past 2.5 m from the line.
            float Ground(Vector2 p)
            {
                float d = st.Distance(p, out float along, out _);
                return st.BedAt(along) + Mathf.Max(0f, d - 2.5f);
            }
            Mesh mesh = StreamWaterMesh.BuildBed(st, 40f, 80f, 6f, Ground, "test");
            Assert.IsNotNull(mesh);
            Vector3[] v = mesh.vertices;
            Color[] c = mesh.colors;
            int cols = StreamWaterMesh.BED_COLUMNS + 1, rows = v.Length / cols;
            for (int i = 0; i < v.Length; i++)
                Assert.AreEqual(Ground(new Vector2(v[i].x, v[i].z)) + StreamWaterMesh.BED_LIFT, v[i].y, 1e-3f, "draped on the ground");
            int mid = rows / 2 * cols;
            Assert.AreEqual(0f, c[mid].a, 1e-3f, "no cover at the strip's edge");
            Assert.AreEqual(0f, c[mid + cols - 1].a, 1e-3f);
            Assert.AreEqual(1f, c[mid + cols / 2].a, 1e-3f, "full cover in the bed");
            Assert.AreEqual(1f, c[mid + cols / 2].r, 1e-3f, "wet under the water");
            Assert.AreEqual(0f, c[cols / 2].a, 1e-3f, "faded out at its start");
            Assert.Less(Mathf.Abs(v[mid].x - v[mid + cols - 1].x) + Mathf.Abs(v[mid].z - v[mid + cols - 1].z), 12.1f, "no wider than the banks allow");
            Object.DestroyImmediate(mesh);
            Assert.IsNull(StreamWaterMesh.BuildBed(st, 40f, 40.5f, 6f, Ground, "short"));
        }

        [Test]
        public void Footbridge_PartsFile_MatchesTheModel_AndCrossesTheWater()
        {
            FootbridgeParts parts = Parts();
            Assert.That(parts.OverWater, Is.InRange(0.5f, 1f), "the deck's top over the water");
            Assert.GreaterOrEqual(parts.DeckTo - parts.DeckFrom, 12f, "the level deck spans the stream");
            Assert.That(parts.Width, Is.InRange(1f, 1.6f));
            Assert.GreaterOrEqual(parts.Legs.Count, 8);
            foreach (FootbridgeParts.Leg leg in parts.Legs) Assert.Less(leg.Bottom, -1.2f, "legs reach the bed");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FOOTBRIDGE + ".fbx");
            Assert.IsNotNull(model, "footbridge model");
            int triangles = 0;
            foreach (string part in new[] { "Deck", "Ramp" })
            {
                Transform t = model.transform.Find(part);
                Assert.IsNotNull(t, part);
                triangles += t.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
                Assert.That(t.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name), Is.All.StartsWith("M_Camp_"));
            }
            Assert.LessOrEqual(triangles, parts.Triangles);   // the importer may drop degenerate triangles
            Bounds deck = model.transform.Find("Deck").GetComponent<MeshRenderer>().bounds;
            Assert.AreEqual(parts.DeckTo, deck.max.x, 0.2f);
            Assert.AreEqual(parts.DeckFrom, deck.min.x, 0.3f);
        }

        [Test]
        public void Footbridge_PartsFile_RefusesWhatItCannotRead_WithoutThrowing()
        {
            foreach (string bad in new[] { null, "", "{", "{ \"version\": 2 }", "{ \"version\": 1 }",
                "{ \"version\": 1, \"overWater\": 9, \"width\": 1.2, \"total\": 10, \"deck\": { \"from\": -7, \"to\": 5, \"thickness\": 0.2 }, \"ramp\": { \"hinge\": -7, \"length\": 4 }, \"legs\": [] }" })
            {
                Assert.IsFalse(FootbridgeParts.TryRead(bad, out FootbridgeParts parts, out string problem), bad);
                Assert.IsNull(parts);
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
