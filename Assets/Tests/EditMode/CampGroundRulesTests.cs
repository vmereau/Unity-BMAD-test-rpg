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
        public void AZone_TakesClutter_UnlessItSaysNo()
        {
            Assert.IsTrue(Data().Zones[0].Clutter);
            Assert.IsTrue(Rules.TryParse(Json.Replace("\"edge\": 3 }", "\"edge\": 3, \"clutter\": false }"), out Rules.Data data, out string problem), problem);
            Assert.IsFalse(data.Zones[0].Clutter);
            Assert.IsFalse(Rules.TryParse(Json.Replace("\"edge\": 3 }", "\"edge\": 3, \"clutter\": [] }"), out _, out _));
        }

        [Test]
        public void AFloor_KeepsGrassOffItselfAndTheCellsRoundIt()
        {
            string floors = "\"floors\": [ { \"object\": \"worker-hut-\", \"half\": [1.5, 1] } ], \"grass\"";
            Assert.IsTrue(Rules.TryParse(Json.Replace("\"grass\"", floors), out Rules.Data data, out string problem), problem);
            Rules.Floor floor = data.Floors.Single();
            Assert.AreEqual("worker-hut-", floor.ObjectPrefix);
            Assert.IsTrue(Rules.ReachesFloor(floor, Vector2.zero));
            Assert.IsTrue(Rules.ReachesFloor(floor, new Vector2(-1.5f - Rules.FLOOR_SPILL + 0.01f, 0f)), "a clump of this cell can lean in through the wall");
            Assert.IsFalse(Rules.ReachesFloor(floor, new Vector2(0f, 1f + Rules.FLOOR_SPILL + 0.01f)));
        }

        [Test]
        public void Floors_AreOptional_ButNotNamelessOrEmpty()
        {
            Assert.IsEmpty(Data().Floors);
            Assert.IsFalse(Rules.TryParse(Json.Replace("\"grass\"", "\"floors\": [ { \"half\": [1, 1] } ], \"grass\""), out _, out _));
            Assert.IsFalse(Rules.TryParse(Json.Replace("\"grass\"", "\"floors\": [ { \"object\": \"hut\", \"half\": [0, 1] } ], \"grass\""), out _, out _));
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
        public void AZone_KeepsExistingCobble_OnlyWhenItSaysSo()
        {
            float[] existing = Existing();
            existing[Rules.GRASS] = 0.3f;
            existing[Rules.COBBLE] = 0.7f;
            Assert.AreEqual(0f, Rules.Weights(Data(), Data().Zones[0], Cell(10f, 10f), existing, 0.5f)[Rules.COBBLE], 1e-4f, "painted over by default");
            Assert.IsTrue(Rules.TryParse(Json.Replace("\"edge\": 3 }", "\"edge\": 3, \"keepCobble\": true }"), out Rules.Data data, out string problem), problem);
            float[] w = Rules.Weights(data, data.Zones[0], Cell(10f, 10f), existing, 0.5f);
            Assert.AreEqual(0.7f, w[Rules.COBBLE], 1e-4f, "under a worn line too");
            Rules.Cell atWall = Cell(10f, 10f, wall: 0.3f);
            float[] walked = Rules.Weights(data, data.Zones[0], atWall, existing, 0.5f, keepCobble: false);
            Assert.AreEqual(0, Rules.GrassCounts(data, atWall, walked, 1f, 0.5f, 0.9f).Sum(), "a worn line clears grass from kept cobbles");
            Assert.AreEqual(1f, w.Sum(), 1e-4f);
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
            // A cell in a full tuft (Tuft at its gain), so the meadow term is at its largest. Searched on z = 16, clear of the
            // fixture's path (z = 10) and wet spot (5, 5), so only the tuft decides which cell it is.
            Rules.Cell c = Cell(0.5f, 16f);
            for (float x = 0.5f; x < 40f && Rules.Tuft(c.Position) < Rules.TUFT_GAIN; x += 0.5f) c = Cell(x, 16f);
            Assert.AreEqual(Rules.TUFT_GAIN, Rules.Tuft(c.Position), 1e-4f, "no full tuft found along z = 16");
            float[] w = Rules.Weights(data, zone, c, Existing(), 0.7f);
            int[] a = Rules.GrassCounts(data, c, w, 1f, 0.7f, Rules.Hash(3, 4));
            int[] b = Rules.GrassCounts(data, c, w, 1f, 0.7f, Rules.Hash(3, 4));
            CollectionAssert.AreEqual(a, b);
            Assert.That(a.Sum(), Is.GreaterThan(0).And.LessThanOrEqualTo(Mathf.CeilToInt(data.Grass.OutsideMax * Rules.TUFT_GAIN) + 1));
        }

        [Test]
        public void Grass_MeadowGathersInTuftsWithGaps()
        {
            Rules.Data data = Data();
            // z from 13: clear of the fixture's path (z = 10) and wet spot (5, 5), so every cell is open meadow.
            var zone = new Rules.Zone { Id = "bank", Min = new Vector2(0f, 13f), Max = new Vector2(40f, 53f), Ground = Rules.GRASS, Edge = 3f };
            int cells = 0, empty = 0, emptyUntufted = 0, aboveOldMax = 0, tufted = 0, untufted = 0;
            for (int x = 0; x < 40; x++)
                for (int z = 13; z < 53; z++)
                {
                    Rules.Cell c = Cell(x + 0.5f, z + 0.5f);
                    float noise = Rules.Noise(c.Position);
                    float[] w = Rules.Weights(data, zone, c, Existing(), noise);
                    int n = Rules.GrassCounts(data, c, w, 1f, noise, Rules.Hash(x, z)).Sum();
                    int plain = Rules.GrassCounts(data, c, w, 1f, noise, Rules.Hash(x, z), tufts: false).Sum();
                    cells++;
                    tufted += n;
                    untufted += plain;
                    if (n == 0) empty++;
                    if (plain == 0) emptyUntufted++;
                    if (n > data.Grass.OutsideMax + 1) aboveOldMax++; // only a tuft goes past the untufted maximum
                }
            Assert.That((float)tufted / untufted, Is.InRange(0.9f, 1.1f), "tufts move clumps around, they don't thin the meadow");
            Assert.Greater(empty, cells / 5, "bare gaps between tufts");
            Assert.Greater(empty, emptyUntufted * 2, "the gaps come from the tufts");
            Assert.Greater(aboveOldMax, cells / 20, "dense tufts");
        }

        [Test]
        public void Grass_CountStaysUnderTheDetailCap()
        {
            string json = Json.Replace("\"outsideMax\": 6", "\"outsideMax\": 16").Replace("[0.45, 0.35, 0.2]", "[1, 0, 0]");
            Assert.IsTrue(Rules.TryParse(json, out Rules.Data data, out string problem), problem);
            var zone = new Rules.Zone { Id = "bank", Min = new Vector2(0f, 13f), Max = new Vector2(40f, 53f), Ground = Rules.GRASS, Edge = 3f };
            int max = 0;
            for (int x = 0; x < 40; x++)
                for (int z = 13; z < 53; z++)
                {
                    Rules.Cell c = Cell(x + 0.5f, z + 0.5f);
                    max = Mathf.Max(max, Rules.GrassCounts(data, c, Rules.Weights(data, zone, c, Existing(), 1f), 1f, 1f, 0.5f).Sum());
                }
            Assert.AreEqual(Rules.MAX_PER_CELL, max, "full tufts reach the cap and stop there");
        }

        [Test]
        public void Grass_WallStripIgnoresTufts()
        {
            Rules.Data data = Data();
            Rules.Zone zone = data.Zones[0];
            for (float x = 8.5f; x < 20f; x += 0.5f) // clear of the wet spot at (5, 5)
            {
                Rules.Cell foot = Cell(x, 3f, wall: 0.3f);
                int n = Rules.GrassCounts(data, foot, Rules.Weights(data, zone, foot, Existing(), 0f), 1f, 0f, 0.5f).Sum();
                Assert.Greater(n, 0, $"wall foot at x = {x} (tuft {Rules.Tuft(foot.Position)})");
            }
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
