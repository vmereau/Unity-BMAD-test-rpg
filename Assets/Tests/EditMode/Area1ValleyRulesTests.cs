using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The valley's shapes on the real layout and valley.json, over a made-up ground at a quarter of the terrain's resolution.</summary>
    public class Area1ValleyRulesTests
    {
        private const int N = 257;
        private const float CELL = 1000f / (N - 1);

        private Dictionary<string, JObject> _features;
        private string _json;

        [OneTimeSetUp]
        public void Load()
        {
            _features = JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf("docs/World/Areas/area-001/layout.json")))["features"]
                .Cast<JObject>().ToDictionary(f => (string)f["id"]);
            _json = File.ReadAllText(Area1TerrainSculpt.PathOf(Area1ValleyRules.FILE));
        }

        private Area1ValleyRules Read()
        {
            var warnings = new List<string>();
            Area1ValleyRules rules = Area1ValleyRules.Read(_features, _json, warnings);
            Assert.IsEmpty(warnings);
            return rules;
        }

        /// <summary>A level floor inside a square wall, 100 m high from 350 m out.</summary>
        private static float[,] Square()
        {
            var h = new float[N, N];
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                    h[z, x] = 6f + 100f * Mathf.Clamp01((Mathf.Max(Mathf.Abs(At(x)), Mathf.Abs(At(z))) - 350f) / 40f);
            return h;
        }

        private static float At(int i) => -500f + i * CELL;
        private static int Cell(float v) => Mathf.RoundToInt((v + 500f) / CELL);
        private static float Height(float[,] h, float x, float z) => h[Cell(z), Cell(x)];

        private float[,] Shaped()
        {
            float[,] h = Square();
            Read().Apply(h);
            return h;
        }

        [Test]
        public void Noise_MatchesTheChecker()
        {
            // Values printed by valley_plan.py: the two must stay the same function.
            Assert.AreEqual(-1.0676183067392626, Area1ValleyRules.Noise(12.5, -340, 26, 3), 1e-9);
            Assert.AreEqual(0.979500650049226, Area1ValleyRules.Noise(-301.2, 77.7, 21, 31), 1e-9);
            Assert.AreEqual(0.2980733566622939, Area1ValleyRules.Noise(400, -400, 60, 21), 1e-9);
        }

        [Test]
        public void Apply_LeavesBuiltGroundAndTheGoatTrackAlone()
        {
            float[,] before = Square(), after = Shaped();
            foreach (JArray r in JObject.Parse(_json)["keep"]["rects"])
                for (int z = 0; z < N; z++)
                    for (int x = 0; x < N; x++)
                        if (Mathf.Abs(At(x) - (float)r[0]) <= (float)r[2] / 2f && Mathf.Abs(At(z) - (float)r[1]) <= (float)r[3] / 2f)
                            Assert.AreEqual(before[z, x], after[z, x], $"({At(x)}, {At(z)})");
            JToken keep = JObject.Parse(_json)["keep"];
            foreach (string id in keep["pads"].Select(p => (string)p))
                Same(before, after, id, p => Area1TerrainMath.InsideRect(p, new Vector2((float)_features[id]["x"], (float)_features[id]["z"]), new Vector2((float)_features[id]["w"], (float)_features[id]["d"])));
            foreach (JProperty line in ((JObject)keep["lines"]).Properties())
            {
                Vector2[] points = _features[line.Name]["points"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
                Same(before, after, line.Name, p => Area1TerrainMath.PolylineDistance(p, points, out _) < (float)line.Value);
            }
            foreach (JProperty point in ((JObject)keep["points"]).Properties())
                Same(before, after, point.Name, p => Vector2.Distance(p, new Vector2((float)_features[point.Name]["x"], (float)_features[point.Name]["z"])) < (float)point.Value);
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                    if (Area1TerrainMath.PolylineDistance(new Vector2(At(x), At(z)), Track(), out _) < 2f) Assert.AreEqual(before[z, x], after[z, x], $"goat track ({At(x)}, {At(z)})");
        }

        private static void Same(float[,] before, float[,] after, string what, System.Func<Vector2, bool> inside)
        {
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                    if (inside(new Vector2(At(x), At(z)))) Assert.AreEqual(before[z, x], after[z, x], $"{what} ({At(x)}, {At(z)})");
        }

        [Test]
        public void Apply_KeepsBuiltGroundUnderARidgeDrawnThroughIt()
        {
            JObject data = JObject.Parse(_json);
            ((JArray)data["ridges"]).Add(JObject.Parse("{\"id\": \"through the farm\", \"line\": [[-120, -99], [120, -99]], \"heights\": [40, 40], \"crest\": 6, \"reach\": 40}"));
            float[,] before = Square(), after = Square();
            var warnings = new List<string>();
            Area1ValleyRules.Read(_features, data.ToString(), warnings).Apply(after);
            Assert.IsEmpty(warnings);
            Same(before, after, "farm", p => Area1TerrainMath.InsideRect(p, new Vector2(-2f, -99f), new Vector2(100f, 110f)));
            Assert.Greater(Height(after, -100f, -99f), Height(Shaped(), -100f, -99f) + 3f, "the ridge beside the farm");
        }

        private Vector2[] Track() => _features["path-goat-track"]["points"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();

        [Test]
        public void Apply_RoundsTheSquareCorners()
        {
            float[,] before = Square(), after = Shaped();
            Assert.Less(Height(before, 320f, 320f), 10f);
            Assert.Greater(Height(after, 320f, 320f), 60f, "north-east corner");
            Assert.Greater(Height(after, -320f, -320f), 60f, "south-west corner");
        }

        [Test]
        public void Apply_JoinsTheQuarryToTheMountain()
        {
            float[,] after = Shaped();
            foreach (float z in new[] { -200f, -230f, -260f }) Assert.Greater(Height(after, 285f, z), 50f, $"behind Ruins 2 at z {z}");
        }

        [Test]
        public void Apply_RaisesTheTerracesRoundTheQuarry()
        {
            float[,] after = Shaped();
            Assert.AreEqual(15f, Height(after, 168f, -200f), 3f, "south 1");
            Assert.AreEqual(25f, Height(after, 164f, -256f), 3f, "south 2");
            Assert.AreEqual(34f, Height(after, 230f, -262f), 3f, "south 3");
            Assert.AreEqual(40f, Height(after, 208f, -196f), 3f, "south 4, clear of the trails");
            Assert.AreEqual(40f, Height(after, 282f, -78f), 3f, "east 4");
            Assert.AreEqual(21f, Height(after, 354f, -44f), 3f, "gully 2");
        }

        [Test]
        public void TreeFree_KeepsClearingsAndTrailsOpen()
        {
            Area1ValleyRules rules = Read();
            Assert.IsTrue(rules.TreeFree(new Vector2(168f, -200f)), "a clearing");
            Assert.IsTrue(rules.TreeFree(new Vector2(202f, -20f)), "on a trail");
            Assert.IsTrue(rules.OnTrail(new Vector2(202f, -20f)));
            Assert.IsFalse(rules.OnTrail(new Vector2(168f, -200f)), "a clearing is no trail");
            Assert.IsFalse(rules.TreeFree(new Vector2(150f, -270f)), "the wood on a terrace");
            Assert.AreEqual(4, rules.Trails.Count);
        }

        [Test]
        public void Apply_RaisesARidgeAndRollsTheFloor()
        {
            float[,] after = Shaped();
            Assert.Greater(Height(after, 78f, 300f), 18f, "hunting ridge");
            var floor = new List<float>();
            for (float x = -300f; x < -60f; x += 8f) floor.Add(Height(after, x, -190f));
            Assert.Greater(floor.Max() - floor.Min(), 3f, "the floor south of the wood camp");
        }

        [Test]
        public void Apply_GivesTheSameGroundTwice() => CollectionAssert.AreEqual(Shaped(), Shaped());

        [TestCase("steepest", "50", "paths")]
        [TestCase("reach", "1", "Halt ridge")]
        [TestCase("rise", "\"high\"", "floor")]
        [TestCase("seeds", "[3]", "outline")]
        [TestCase("seeds", "[3.5, 6]", "outline")]
        [TestCase("wobble", "[[26, 9], [11, 5], [4, 1]]", "outline")]
        [TestCase("scarp", "0", "plateaus")]
        [TestCase("clearings", "[[1, 2]]", "clearing '0'")]
        [TestCase("trails", "[\"no-such-line\"]", "no-such-line")]
        [TestCase("ridges", "[5]", "ridge '0'")]
        [TestCase("bench", "0", "quarry_shoulder")]
        [TestCase("spacing", "0", "folds")]
        public void Read_LeavesABrokenPartOutAndNamesIt(string key, string value, string part)
        {
            JObject data = JObject.Parse(_json);
            data.Descendants().OfType<JProperty>().First(p => p.Name == key).Value = JToken.Parse(value);
            var warnings = new List<string>();
            float[,] after = Square();
            Area1ValleyRules.Read(_features, data.ToString(), warnings).Apply(after);
            Assert.AreEqual(1, warnings.Count, string.Join("; ", warnings));
            StringAssert.Contains(part, warnings[0]);
            foreach (float h in after) Assert.IsFalse(float.IsNaN(h));
            if (key != "seeds" && key != "wobble") Assert.Greater(Height(after, 320f, 320f), 60f, "the wall's outline is still rounded");
        }

        [Test]
        public void Read_LeavesOneRidgeOut_TheOthersStayAsTheyWere()
        {
            JObject data = JObject.Parse(_json);
            data["ridges"][0]["heights"] = 3;
            float[,] whole = Shaped(), after = Square();
            var warnings = new List<string>();
            Area1ValleyRules.Read(_features, data.ToString(), warnings).Apply(after);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(Height(whole, 78f, 300f), Height(after, 78f, 300f), "hunting ridge");
            Assert.AreNotEqual(Height(whole, -4f, -324f), Height(after, -4f, -324f), "Halt ridge");
        }

        [Test]
        public void Read_RefusesAnOutlineClosedByHand()
        {
            JObject data = JObject.Parse(_json);
            var outline = (JArray)data["plateaus"]["steps"][0]["line"];
            outline.Add(outline[0].DeepClone());
            var warnings = new List<string>();
            Area1ValleyRules.Read(_features, data.ToString(), warnings);
            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains((string)data["plateaus"]["steps"][0]["id"], warnings[0]);
        }

        [TestCase("track", "\"no-such-line\"")]
        [TestCase("rects", "[[0, 0, -150, 170]]")]
        public void Read_WithoutTheKeptGround_ShapesNothing(string key, string value)
        {
            JObject data = JObject.Parse(_json);
            data["keep"][key] = JToken.Parse(value);
            AssertUntouched(w => Area1ValleyRules.Read(_features, data.ToString(), w));
        }

        [Test]
        public void Read_BrokenJson_ShapesNothing() => AssertUntouched(w => Area1ValleyRules.Read(_features, "{", w));

        [Test]
        public void Load_NoFile_ShapesNothing() => AssertUntouched(w => Area1ValleyRules.Load(_features, w, "docs/World/Areas/area-001/no-valley.json"));

        private static void AssertUntouched(System.Func<List<string>, Area1ValleyRules> read)
        {
            var warnings = new List<string>();
            float[,] after = Square();
            Area1ValleyRules rules = read(warnings);
            rules.Apply(after);
            Assert.AreEqual(1, warnings.Count, string.Join("; ", warnings));
            CollectionAssert.AreEqual(Square(), after);
            Assert.IsFalse(rules.TreeFree(new Vector2(168f, -200f)));
        }
    }
}
