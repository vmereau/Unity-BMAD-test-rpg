using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The Halt's hollow (spec-area-1-design-the-halt) as wilds.json and layout.json have it, cut into made-up rock.</summary>
    public class Area1HaltTests
    {
        private const float ROCK = 60f;   // the wall before the hollow, everywhere
        private const string HALT = "wild-halt", STREAM = "wild-halt-stream";

        private Dictionary<string, JObject> _features;
        private JObject _wilds;
        private readonly List<string> _warnings = new List<string>();

        [SetUp]
        public void Load()
        {
            _warnings.Clear();
            _features = JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf("docs/World/Areas/area-001/layout.json")))["features"]
                .Cast<JObject>().ToDictionary(f => (string)f["id"]);
            _wilds = JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf(Area1WildsRules.FILE)));
        }

        private JObject Numbers => (JObject)_wilds[Area1HollowRules.BLOCK][HALT];
        private List<Area1HollowRules> Read() => Area1HollowRules.ReadAll(_wilds, _features, _warnings);

        private Area1HollowRules Halt()
        {
            Area1HollowRules halt = Read().SingleOrDefault(h => h.Id == HALT);
            Assert.IsNotNull(halt, string.Join("; ", _warnings));
            return halt;
        }

        [Test]
        public void ProjectData_ReadsWithoutAWarning()
        {
            Area1HollowRules halt = Halt();
            Assert.IsEmpty(_warnings);
            Assert.IsNotNull(halt.Stream);
            Assert.AreEqual(halt.Stream.Line.Length, halt.Stream.Bed.Length);
        }

        [Test]
        public void Shapes_AreCutIntoTheRock()
        {
            Area1HollowRules halt = Halt();
            Assert.AreEqual(halt.Floor, halt.Height(new Vector2(-57f, -368f), ROCK), 0.01f, "the plateau");
            Assert.AreEqual(halt.Rim, halt.Height(new Vector2(-60f, -352f), 8f), 0.01f, "the rim, over low ground");
            Assert.AreEqual(ROCK, halt.Height(new Vector2(-60f, -352f), ROCK), "rock already higher than the rim stays");
            Assert.AreEqual(48f, halt.Height(new Vector2(-107f, -360f), ROCK), 0.05f, "the ledge");
        }

        [TestCase("steps", 2)]
        [TestCase("lookout-way", 3)]
        public void Walks_AreGradedBetweenTheirPoints(string id, int segment)
        {
            Area1HollowRules halt = Halt();
            Area1HollowRules.Walk walk = halt.Walks.Single(w => w.Id == id);
            Vector2 middle = (walk.Line[segment - 1] + walk.Line[segment]) * 0.5f;
            Assert.Greater(Area1HollowRules.Outside(middle, halt.Outline), halt.BackRun, "off the plateau, so the walk alone shapes it");
            Assert.AreEqual((walk.Heights[segment - 1] + walk.Heights[segment]) * 0.5f, halt.Height(middle, ROCK), 0.05f);
        }

        [Test]
        public void Stream_CutsDownToItsBedAndNoDeeperThanItsReach()
        {
            Area1HollowRules halt = Halt();
            Area1WildsRules.Stream st = halt.Stream;
            int last = st.Line.Length - 1;   // among the firs, far from every other shape
            Vector2 middle = (st.Line[last - 1] + st.Line[last]) * 0.5f;
            float bed = (st.Bed[last - 1] + st.Bed[last]) * 0.5f;
            Assert.AreEqual(bed, halt.Height(middle, bed + 1f), 0.01f, "cut to the bed");
            Assert.AreEqual(bed - 1f, halt.Height(middle, bed - 1f), 0.01f, "it never fills");
            Assert.AreEqual(ROCK, halt.Height(middle, ROCK), 0.01f, "rock far over the bed is left alone");
        }

        [Test]
        public void Huts_StandWhollyOnThePlateau()
        {
            Area1HollowRules halt = Halt();
            foreach ((string name, Vector2 at, Vector2 size, float yaw, int _) in Area1Halt.Huts)
                foreach (Vector2 corner in new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(1f, 1f) })
                {
                    Vector3 turned = Quaternion.Euler(0f, yaw, 0f) * new Vector3(corner.x * size.x * 0.5f, 0f, corner.y * size.y * 0.5f);
                    Assert.AreEqual(0f, Area1HollowRules.Outside(at + new Vector2(turned.x, turned.z), halt.Outline), $"{name}, corner {corner}");
                }
        }

        [Test]
        public void SameData_SameGroundTreesAndPaint()
        {
            Area1HollowRules one = Halt(), two = Halt();
            for (float x = -125f; x <= 15f; x += 3.5f)
                for (float z = -395f; z <= -225f; z += 3.5f)
                {
                    var p = new Vector2(x, z);
                    Assert.AreEqual(one.Height(p, 30f), two.Height(p, 30f), $"ground at {p}");
                    Assert.AreEqual(one.TreeFree(p), two.TreeFree(p), $"trees at {p}");
                    Assert.AreEqual(one.Paint(p), two.Paint(p), $"paint at {p}");
                }
        }

        [Test]
        public void Paint_TrodsTheFloorAndStonesTheStream()
        {
            Area1HollowRules halt = Halt();
            Assert.AreEqual(0.7f, halt.Paint(new Vector2(-57f, -368f)).trodden, 0.01f, "the plateau");
            Assert.AreEqual(1f, halt.Paint(halt.Stream.Line[halt.Stream.Line.Length - 2]).stony, 0.01f, "the stream's bed");
            Assert.AreEqual((0f, 0f, 0f), halt.Paint(new Vector2(20f, -330f)), "the firs");
            Assert.IsTrue(halt.Bare(new Vector2(-57f, -368f)));
            Assert.IsFalse(halt.Bare(new Vector2(20f, -330f)));
        }

        [Test]
        public void CanBuild_RefusesATerrainWithoutThePlateau()
        {
            var data = new TerrainData { heightmapResolution = 33, size = new Vector3(1000f, 100f, 1000f) };
            GameObject flat = Terrain.CreateTerrainGameObject(data);
            try
            {
                flat.transform.position = new Vector3(-500f, 0f, -500f);
                Assert.IsFalse(Area1Halt.CanBuild(Halt(), flat.GetComponent<Terrain>(), out string problem));
                StringAssert.Contains("Build Area 1 Terrain", problem);
                flat.transform.position = new Vector3(-500f, 22f, -500f);
                Assert.IsTrue(Area1Halt.CanBuild(Halt(), flat.GetComponent<Terrain>(), out problem), problem);
            }
            finally
            {
                Object.DestroyImmediate(flat);
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void GroundAwayFromTheHollow_IsUntouched()
        {
            Area1HollowRules halt = Halt();
            foreach (Vector2 p in new[] { new Vector2(0f, 0f), new Vector2(-57f, -310f), new Vector2(20f, -365f), new Vector2(-57f, -395f) })
                Assert.AreEqual(ROCK, halt.Height(p, ROCK), p.ToString());
        }

        [Test]
        public void Walks_StayUnderTheStepTheBodyCanClimb()
        {
            // The ground as it is cut, half a metre at a time: one walk's sides may not break the next one's line.
            Area1HollowRules halt = Halt();
            foreach (Area1HollowRules.Walk walk in halt.Walks)
                for (int i = 1; i < walk.Line.Length; i++)
                {
                    int steps = Mathf.CeilToInt(Vector2.Distance(walk.Line[i], walk.Line[i - 1]) * 2f);
                    for (int s = 1; s <= steps; s++)
                    {
                        Vector2 a = Vector2.Lerp(walk.Line[i - 1], walk.Line[i], (s - 1f) / steps), b = Vector2.Lerp(walk.Line[i - 1], walk.Line[i], s / (float)steps);
                        if (walk.Id == "lookout-way" && Vector2.Distance(b, walk.Line[walk.Line.Length - 1]) < 2f) continue;   // the ledge's face: the ladder's
                        float slope = Mathf.Atan(Mathf.Abs(halt.Height(b, 12f) - halt.Height(a, 12f)) / Vector2.Distance(a, b)) * Mathf.Rad2Deg;
                        Assert.Less(slope, 45f, $"{walk.Id}, segment {i}, at {b}");
                    }
                }
            foreach (Area1HollowRules.Walk walk in halt.Walks)
                for (int i = 1; i < walk.Line.Length; i++)
                    Assert.Less(Mathf.Abs(walk.Heights[i] - walk.Heights[i - 1]) / Vector2.Distance(walk.Line[i], walk.Line[i - 1]), Mathf.Tan(35f * Mathf.Deg2Rad), $"{walk.Id}, segment {i}");
        }

        [Test]
        public void Trees_KeepOffTheSiteAndTheLanes()
        {
            Area1HollowRules halt = Halt();
            Assert.IsTrue(halt.TreeFree(new Vector2(-57f, -365f)), "the fire");
            Vector2[] piles = Area1BlockoutBuilder.Points(_features["wild-halt-trail"]);
            for (int i = 1; i < piles.Length; i++) Assert.IsTrue(halt.TreeFree((piles[i] + piles[i - 1]) * 0.5f), $"between stone piles {i - 1} and {i}");
            foreach (JToken lane in Numbers["lanes"].Where(l => l["line"] != null))
            {
                Vector2[] line = lane["line"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
                Assert.IsTrue(halt.TreeFree((line[0] + line[1]) * 0.5f), (string)lane["id"]);
            }
            Assert.IsFalse(halt.TreeFree(new Vector2(0f, -330f)), "the firs around");
        }

        [Test]
        public void NoBlock_NoHollowNoWarning()
        {
            _wilds.Remove(Area1HollowRules.BLOCK);
            Assert.IsEmpty(Read());
            Assert.IsEmpty(_warnings);
        }

        [TestCase("floor")]
        [TestCase("rim")]
        [TestCase("outline")]
        [TestCase("apron")]
        [TestCase("lanes")]
        public void MissingField_LeavesTheHollowOutAndNamesIt(string field)
        {
            Numbers.Remove(field);
            Assert.IsEmpty(Read());
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains(HALT, _warnings[0]);
            StringAssert.Contains(field, _warnings[0]);
        }

        [Test]
        public void WalkWithOneHeightTooFew_LeavesTheHollowOut()
        {
            ((JArray)Numbers["paths"][1]["heights"]).RemoveAt(0);
            Assert.IsEmpty(Read());
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains("5 points and 4 heights", _warnings[0]);
        }

        [TestCase("lanes", "{}", "lanes")]
        [TestCase("rim", "NaN", "rim")]
        [TestCase("floor", "1e39", "floor")]
        [TestCase("outline", "[[-69,-366],[-61,-362],[-61,-362],[-50,-359]]", "twice")]
        [TestCase("outline", "[[-69,-366],[-61,-362],[-50,-359],[-69,-366]]", "twice")]
        public void ValueThatIsNoUse_LeavesTheHollowOutAndNamesIt(string field, string json, string named)
        {
            Numbers[field] = JToken.Parse(json);
            Assert.IsEmpty(Read());
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains(named, _warnings[0]);
        }

        [TestCase(null)]
        [TestCase("[]")]
        [TestCase("null")]
        public void StreamThatIsNoObject_IsLeftOutAloneWithOneWarning(string json)
        {
            if (json == null) Numbers.Remove("stream");
            else Numbers["stream"] = JToken.Parse(json);
            Assert.IsNull(Halt().Stream);
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains("stream", _warnings[0]);
        }

        [Test]
        public void BrokenHollow_LeavesTheOthersStanding()
        {
            ((JObject)_wilds[Area1HollowRules.BLOCK])["another"] = new JObject { ["rim"] = 3 };
            Assert.AreEqual(1, Read().Count);
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains("another", _warnings[0]);
        }

        [Test]
        public void StreamWithAPointTooMany_IsLeftOutAlone()
        {
            var points = (JArray)_features[STREAM]["points"];
            int beds = points.Count;
            points.Add(new JArray(-30f, -240f));
            Area1HollowRules halt = Halt();
            Assert.IsNull(halt.Stream);
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.Contains($"{beds + 1} points", _warnings[0]);
            StringAssert.Contains($"{beds} bed heights", _warnings[0]);
            Assert.AreEqual(halt.Floor, halt.Height(new Vector2(-57f, -368f), ROCK), 0.01f, "the plateau still stands");
        }
    }
}
