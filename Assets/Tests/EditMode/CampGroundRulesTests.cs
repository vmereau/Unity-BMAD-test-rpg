using System.IO;
using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEngine;
using Rules = Game.Editor.World.CampGroundRules;

namespace Tests.EditMode
{
    public class CampGroundRulesTests
    {
        private const string Json = @"{
          ""version"": 1,
          ""zones"": [ { ""id"": ""yard"", ""min"": [0, 0], ""max"": [20, 20], ""ground"": ""packed"", ""edge"": 3 } ],
          ""lines"": [ { ""id"": ""path"", ""ground"": ""trodden"", ""width"": 2, ""points"": [[0, 10], [20, 10]] } ],
          ""spots"": [ { ""at"": [5, 5], ""radius"": 1.5, ""ground"": ""wet"" } ],
          ""waterlineTop"": -1.0,
          ""grass"": { ""outsideMax"": 6, ""wallMax"": 4, ""wallReach"": 1.3, ""kindShare"": [0.45, 0.35, 0.2] }
        }";

        private static Rules.Data Data()
        {
            Assert.IsTrue(Rules.TryParse(Json, out Rules.Data data, out string problem), problem);
            return data;
        }

        private static Rules.Cell Cell(float x, float z, float wall = float.MaxValue, float height = 0.5f) =>
            new Rules.Cell { Position = new Vector2(x, z), Height = height, WallDistance = wall };

        private static float[] Existing()
        {
            var w = new float[Rules.LAYER_COUNT];
            w[Rules.GRASS] = 1f;
            return w;
        }

        [Test]
        public void Weights_AlwaysSumToOne()
        {
            Rules.Data data = Data();
            Rules.Zone zone = data.Zones[0];
            for (float x = 0f; x <= 20f; x += 1.7f)
                for (float z = 0f; z <= 20f; z += 1.3f)
                {
                    float[] w = Rules.Weights(data, zone, Cell(x, z, wall: x % 3f), Existing(), Rules.Noise(new Vector2(x, z)));
                    Assert.AreEqual(1f, w.Sum(), 1e-4f, $"at {x}, {z}");
                    Assert.IsTrue(w.All(v => v >= 0f));
                }
        }

        [Test]
        public void Weights_PaintLinesSpotsAndZoneGround()
        {
            Rules.Data data = Data();
            Rules.Zone zone = data.Zones[0];
            Assert.Greater(Rules.Weights(data, zone, Cell(10f, 10f), Existing(), 0.5f)[Rules.TRODDEN], 0.7f, "on the line");
            Assert.Greater(Rules.Weights(data, zone, Cell(5f, 5f), Existing(), 0.5f)[Rules.WET_MUD], 0.9f, "in the spot");
            Assert.Greater(Rules.Weights(data, zone, Cell(15f, 3f), Existing(), 0.5f)[Rules.ROAD], 0.9f, "open yard");
        }

        [Test]
        public void Weights_KeepExistingRock()
        {
            Rules.Data data = Data();
            float[] existing = Existing();
            existing[Rules.GRASS] = 0.4f;
            existing[Rules.ROCK] = 0.6f;
            Assert.AreEqual(0.6f, Rules.Weights(data, data.Zones[0], Cell(15f, 3f), existing, 0.5f)[Rules.ROCK], 1e-4f);
        }

        [Test]
        public void Waterline_IsWetMud()
        {
            Rules.Data data = Data();
            float[] w = Rules.Weights(data, data.Zones[0], Cell(15f, 3f, height: -1.8f), Existing(), 0.2f);
            Assert.Greater(w[Rules.WET_MUD], 0.9f);
        }

        [Test]
        public void OutsideZones_NothingChanges()
        {
            Rules.Data data = Data();
            Assert.AreEqual(0f, Rules.ZoneShare(data, new Vector2(40f, 40f), out _));
            float[] existing = Existing();
            float[] target = Rules.Weights(data, data.Zones[0], Cell(10f, 10f), existing, 0.5f);
            CollectionAssert.AreEqual(existing, Rules.Blend(existing, target, 0f));
        }

        [Test]
        public void ZoneEdge_FadesOut()
        {
            Rules.Data data = Data();
            Assert.AreEqual(1f, Rules.ZoneShare(data, new Vector2(10f, 10f), out _));
            float mid = Rules.ZoneShare(data, new Vector2(20.3f, 10f), out _);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.AreEqual(0f, Rules.ZoneShare(data, new Vector2(25f, 10f), out _));
        }

        [Test]
        public void ZoneEdge_IsRagged()
        {
            Rules.Data data = Data();
            float min = 1f, max = 0f;
            for (float z = 1f; z < 19f; z += 0.5f)
            {
                float share = Rules.ZoneShare(data, new Vector2(20.3f, z), out _);
                min = Mathf.Min(min, share);
                max = Mathf.Max(max, share);
            }
            Assert.Greater(max - min, 0.1f, "the same distance from the edge gives different shares along it");
        }

        [Test]
        public void Grass_NoneOnPathsWetGroundOrIndoors()
        {
            Rules.Data data = Data();
            Rules.Zone zone = data.Zones[0];
            Rules.Cell onPath = Cell(10f, 10f, wall: 0.3f);
            Assert.AreEqual(0, Rules.GrassCounts(data, onPath, Rules.Weights(data, zone, onPath, Existing(), 1f), 1f, 1f, 0.99f).Sum());
            Rules.Cell wet = Cell(5f, 5f, wall: 0.3f);
            Assert.AreEqual(0, Rules.GrassCounts(data, wet, Rules.Weights(data, zone, wet, Existing(), 1f), 1f, 1f, 0.99f).Sum());

            Rules.Cell inside = Cell(15f, 3f, wall: 0.3f);
            inside.Enclosed = true;
            Assert.AreEqual(0, Rules.GrassCounts(data, inside, Rules.Weights(data, zone, inside, Existing(), 1f), 1f, 1f, 0.99f).Sum());
            Rules.Cell under = Cell(15f, 3f, wall: 0.3f);
            under.Covered = true;
            Assert.AreEqual(0, Rules.GrassCounts(data, under, Rules.Weights(data, zone, under, Existing(), 1f), 1f, 1f, 0.99f).Sum());
        }

        [Test]
        public void Grass_StripAtWallFootOnly()
        {
            Rules.Data data = Data();
            Rules.Zone zone = data.Zones[0];
            Rules.Cell foot = Cell(15f, 3f, wall: 0.3f);
            Rules.Cell open = Cell(15f, 3f);
            Assert.Greater(Rules.GrassCounts(data, foot, Rules.Weights(data, zone, foot, Existing(), 1f), 1f, 1f, 0.5f).Sum(), 0);
            Assert.AreEqual(0, Rules.GrassCounts(data, open, Rules.Weights(data, zone, open, Existing(), 1f), 1f, 1f, 0.5f).Sum());
        }

        [Test]
        public void Grass_CountsAreDeterministicAndBounded()
        {
            Rules.Data data = Data();
            var zone = new Rules.Zone { Id = "bank", Min = Vector2.zero, Max = Vector2.one * 20f, Ground = Rules.GRASS, Edge = 3f };
            Rules.Cell c = Cell(15f, 3f);
            float[] w = Rules.Weights(data, zone, c, Existing(), 0.7f);
            int[] a = Rules.GrassCounts(data, c, w, 1f, 0.7f, Rules.Hash(3, 4));
            int[] b = Rules.GrassCounts(data, c, w, 1f, 0.7f, Rules.Hash(3, 4));
            CollectionAssert.AreEqual(a, b);
            Assert.That(a.Sum(), Is.GreaterThan(0).And.LessThanOrEqualTo(data.Grass.OutsideMax + 1));
        }

        [TestCase(@"not json")]
        [TestCase(@"{ ""version"": 2 }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [] , ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [1, 0, 0] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""lava"" } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [1, 0, 0] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"" } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [0.5, 0.2] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"" } ], ""lines"": [ { ""id"": ""l"", ""ground"": ""trodden"", ""width"": 1, ""points"": [[0, 0]] } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [1, 0, 0] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"" } ], ""waterlineTop"": 0 }")]
        [TestCase(@"{ ""version"": ""1a"" }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"", ""edge"": 0 } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [1, 0, 0] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"" } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1e20, ""wallMax"": 1, ""wallReach"": 1, ""kindShare"": [1, 0, 0] } }")]
        [TestCase(@"{ ""version"": 1, ""zones"": [ { ""id"": ""z"", ""min"": [0, 0], ""max"": [1, 1], ""ground"": ""grass"" } ], ""waterlineTop"": 0, ""grass"": { ""outsideMax"": 1, ""wallMax"": 1, ""wallReach"": 0.3, ""kindShare"": [1, 0, 0] } }")]
        public void TryParse_RefusesMalformedFiles(string json)
        {
            Assert.IsFalse(Rules.TryParse(json, out Rules.Data data, out string problem));
            Assert.IsNull(data);
            Assert.IsFalse(string.IsNullOrEmpty(problem));
        }

        [Test]
        public void ProjectFile_Parses()
        {
            Assert.IsTrue(File.Exists(CampGroundPainter.DATA_FILE));
            Assert.IsTrue(Rules.TryParse(File.ReadAllText(CampGroundPainter.DATA_FILE), out _, out string problem), problem);
        }
    }
}
