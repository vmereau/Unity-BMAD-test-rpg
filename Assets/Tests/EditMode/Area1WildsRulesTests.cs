using System.Collections.Generic;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class Area1WildsRulesTests
    {
        private const string WILDS = @"{
            ""version"": 1,
            ""scarp"": { ""wild-scarp"": { ""foot"": 8, ""top"": 20, ""face"": ""west"", ""crest"": 22, ""blend"": 30 } },
            ""crag"": { ""wild-tooth"": { ""height"": 12, ""radius"": 7 } },
            ""wash"": { ""wild-wash"": { ""depth"": 2.5, ""width"": 8, ""road_blend"": 10 } },
            ""knoll"": { ""wild-knoll-1"": { ""height"": 6, ""radius"": 16 } },
            ""forest"": { ""wild-forest"": { ""share"": 0.8 } },
            ""verge"": { ""road"": ""road"", ""bare"": 12, ""thin"": 25 },
            ""noise"": { ""zone"": ""wilds"", ""amplitude"": 0, ""wavelength"": 25 },
            ""clearings"": { ""wild-hollow"": 8 },
            ""corridors"": { ""S11"": { ""from"": [0, 300], ""to"": ""wild-tooth"", ""half_width"": 4 } },
            ""cave"": { ""mouth"": { ""width"": 3, ""height"": 2.2 }, ""tunnel"": [[98, 0], [104, 0]], ""tunnel_height"": 2.5,
                        ""chamber"": { ""x"": 115, ""z"": 0, ""w"": 12, ""d"": 10, ""h"": 7, ""floor"": 9 },
                        ""ledge"": { ""x"": 115, ""z"": 7, ""w"": 5, ""d"": 4, ""h"": 3, ""floor"": 13 },
                        ""chimney"": { ""path"": [[115, 9], [115, 11], [115, 18]], ""width"": 2 } }
        }";

        private static Dictionary<string, JObject> Features() => new Dictionary<string, JObject>
        {
            ["wild-scarp"] = JObject.Parse(@"{ ""points"": [[100, -100], [100, 100]] }"),
            ["wild-tooth"] = JObject.Parse(@"{ ""x"": 110, ""z"": 50 }"),
            ["wild-wash"] = JObject.Parse(@"{ ""points"": [[0, 200], [80, 200]] }"),
            ["wild-knoll-1"] = JObject.Parse(@"{ ""x"": 0, ""z"": -200 }"),
            ["wild-forest"] = JObject.Parse(@"{ ""x"": -100, ""z"": 0, ""w"": 50, ""d"": 50 }"),
            ["wild-hollow"] = JObject.Parse(@"{ ""x"": -100, ""z"": 10 }"),
            ["wilds"] = JObject.Parse(@"{ ""x"": 0, ""z"": 0, ""w"": 1000, ""d"": 1000 }"),
            ["road"] = JObject.Parse(@"{ ""points"": [[-300, 400], [300, 400]] }"),
        };

        private static Area1WildsRules Read(List<string> warnings = null)
        {
            Assert.IsTrue(Area1WildsRules.TryRead(Features(), WILDS, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules;
        }

        private const float FAR = 1000f; // far from any road

        [Test]
        public void Scarp_TopIsFlat_FootIsLevel_FaceIsSteep()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(20f, rules.Height(new Vector2(105f, 0f), 1f, FAR), 1e-3f, "top, inside the crest");
            Assert.AreEqual(20f, rules.Height(new Vector2(100f, 0f), 1f, FAR), 1e-3f, "the brink");
            Assert.AreEqual(8f, rules.Height(new Vector2(96f, 0f), 1f, FAR), 1e-3f, "the foot shelf");
            float mid = rules.Height(new Vector2(98.5f, 0f), 1f, FAR);
            Assert.That(mid, Is.GreaterThan(8f).And.LessThan(20f), "the face");
            Assert.AreEqual(1f, rules.Height(new Vector2(60f, 0f), 1f, FAR), 1e-3f, "past the apron the ground is untouched");
            Assert.AreEqual(1f, rules.Height(new Vector2(160f, 0f), 1f, FAR), 1e-3f, "past the back slope too");
        }

        [Test]
        public void Scarp_NeverLowersHigherGroundBehindIt()
        {
            Assert.AreEqual(30f, Read().Height(new Vector2(110f, 0f), 30f, FAR), 1e-3f);
        }

        [Test]
        public void Scarp_SinksBackAtItsEnds()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(1f, rules.Height(new Vector2(105f, -100f), 1f, FAR), 1e-3f);
            Assert.AreEqual(1f, rules.Height(new Vector2(105f, 100f), 1f, FAR), 1e-3f);
        }

        [Test]
        public void Crag_AddsItsHeightOnTheScarpTop()
        {
            Assert.AreEqual(32f, Read().Height(new Vector2(110f, 50f), 1f, FAR), 1e-3f);
        }

        [Test]
        public void Wash_CutsItsDepth_ButNotAcrossARoad()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(5f - 2.5f, rules.Height(new Vector2(40f, 200f), 5f, FAR), 1e-3f);
            Assert.AreEqual(5f, rules.Height(new Vector2(40f, 200f), 5f, 2f), 1e-3f, "level where a road crosses");
            Assert.AreEqual(5f, rules.Height(new Vector2(40f, 210f), 5f, FAR), 1e-3f, "outside its width");
        }

        [Test]
        public void Knoll_RisesOffRoad_AndStaysOffTheRoad()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(7f, rules.Height(new Vector2(0f, -200f), 1f, FAR), 1e-3f);
            Assert.AreEqual(1f, rules.Height(new Vector2(0f, -200f), 1f, 0f), 1e-3f);
        }

        [Test]
        public void Trees_VergeIsBare_ForestIsDense_ClearingsAndCorridorsAreOpen()
        {
            Area1WildsRules rules = Read();
            Assert.IsTrue(rules.TreeFree(new Vector2(0f, 390f)), "inside the bare verge");
            Assert.IsFalse(rules.TreeFree(new Vector2(0f, 360f)));
            Assert.AreEqual(0f, rules.TreeChance(new Vector2(0f, 388f), 0.9f), 1e-3f);
            Assert.AreEqual(0.9f, rules.TreeChance(new Vector2(0f, 370f), 0.9f), 1e-3f, "past the thin band");
            Assert.AreEqual(0.8f, rules.TreeChance(new Vector2(-100f, -10f), 0.14f), 1e-3f, "forest zone raises a sparse cell");
            Assert.AreEqual(0.92f, rules.TreeChance(new Vector2(-100f, -10f), 0.92f), 1e-3f, "and never thins a dense one");
            Assert.IsTrue(rules.TreeFree(new Vector2(-100f, 14f)), "clearing");
            Assert.IsTrue(rules.TreeFree(new Vector2(55f, 175f)), "sight corridor");
            Assert.IsTrue(rules.TreeFree(new Vector2(112f, 52f)), "the crag itself");
        }

        [Test]
        public void Holes_OpenTheMouthAndTheChimneyTop_Only()
        {
            Area1WildsRules rules = Read();
            var holes = new bool[1000, 1000];
            for (int z = 0; z < 1000; z++) for (int x = 0; x < 1000; x++) holes[z, x] = true;
            int cut = rules.CutHoles(holes, new Vector2(-500f, -500f), 1000f);
            Assert.That(cut, Is.GreaterThan(0).And.LessThan(40));
            Assert.IsFalse(holes[500, 598], "mouth");
            Assert.IsFalse(holes[516, 615], "chimney top");
            Assert.IsTrue(holes[500, 615], "the chamber stays under solid ground");
            Assert.IsTrue(holes[500, 603], "and so does the tunnel");
        }

        [Test]
        public void Read_SkipsAShapeWithoutItsFeature_AndSaysSo()
        {
            Dictionary<string, JObject> features = Features();
            features.Remove("wild-knoll-1");
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryRead(features, WILDS, out Area1WildsRules rules, out _, warnings));
            Assert.AreEqual(0, rules.Knolls.Count);
            Assert.That(warnings, Has.Some.Contains("wild-knoll-1"));
        }

        [Test]
        public void Read_WarnsAboutAFeatureWithoutNumbers()
        {
            Dictionary<string, JObject> features = Features();
            features["wild-knoll-9"] = JObject.Parse(@"{ ""x"": 5, ""z"": 5 }");
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryRead(features, WILDS, out _, out _, warnings));
            Assert.That(warnings, Has.Some.Contains("wild-knoll-9"));
        }

        [TestCase("not json")]
        [TestCase(@"{ ""version"": 2 }")]
        [TestCase(@"{ ""version"": 1, ""knoll"": { ""wild-knoll-1"": { ""height"": ""tall"", ""radius"": 3 } } }")]
        public void Read_RefusesABrokenFile(string json)
        {
            Assert.IsFalse(Area1WildsRules.TryRead(Features(), json, out Area1WildsRules rules, out string problem, null));
            Assert.IsNull(rules);
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void Height_IsTheSameOnEveryCall()
        {
            Area1WildsRules a = Read(), b = Read();
            var p = new Vector2(97.3f, 12.1f);
            Assert.AreEqual(a.Height(p, 2f, 50f), b.Height(p, 2f, 50f));
        }
    }
}
