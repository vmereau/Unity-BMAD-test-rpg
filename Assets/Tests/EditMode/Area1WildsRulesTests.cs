using System.Collections.Generic;
using System.Linq;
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
            ""stream"": { ""wild-stream"": { ""bed"": [3, 2, 1], ""depth"": [0.2, 0.2, 0.2], ""width"": 4, ""bank"": 3, ""tree_free"": 5,
                                            ""water_width"": 2, ""max_cut"": 3, ""ford"": { ""road"": ""ford-road"", ""grade"": 0.1 } } },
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
            ["wild-stream"] = JObject.Parse(@"{ ""points"": [[0, 200], [40, 200], [80, 200]] }"),
            ["ford-road"] = JObject.Parse(@"{ ""points"": [[60, 100], [60, 300]] }"),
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
        public void Stream_SetsItsBed_AndEasesItsBanks()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(2f, rules.Height(new Vector2(40f, 200f), 4f, FAR), 1e-3f, "cut down to the bed");
            Assert.AreEqual(2.5f, rules.Height(new Vector2(20f, 201f), 4f, FAR), 1e-3f, "bed lerped between points");
            Assert.AreEqual(2f, rules.Height(new Vector2(40f, 200f), 1.5f, FAR), 1e-3f, "a dip inside the bed is filled to it");
            float bank = rules.Height(new Vector2(40f, 203.5f), 4f, FAR);
            Assert.That(bank, Is.GreaterThan(2f).And.LessThan(4f), "the bank");
            Assert.AreEqual(4f, rules.Height(new Vector2(40f, 205.1f), 4f, FAR), 1e-3f, "past the bank the ground is untouched");
        }

        [Test]
        public void Stream_LeavesAFaceAlone_StopsBehindItsStart_AndRunsOutPastItsEnd()
        {
            Area1WildsRules rules = Read();
            Assert.AreEqual(12f, rules.Height(new Vector2(40f, 200f), 12f, FAR), 1e-3f, "ground far above the bed is a face");
            Assert.AreEqual(4f, rules.Height(new Vector2(-1f, 200f), 4f, FAR), 1e-3f, "behind the first point");
            Assert.AreEqual(1f, rules.Height(new Vector2(81f, 200f), 4f, FAR), 1e-3f, "just past the last point the bed runs on: no sill");
            float cap = rules.Height(new Vector2(83.5f, 200f), 4f, FAR);
            Assert.That(cap, Is.GreaterThan(1f).And.LessThan(4f), "and eases out round its end");
            Assert.AreEqual(4f, rules.Height(new Vector2(86f, 200f), 4f, FAR), 1e-3f, "past the bank the ground is untouched");
            Assert.AreEqual(-3f, rules.Height(new Vector2(81f, 200f), -3f, FAR), 1e-3f, "past the end it never fills (a lake bottom)");
        }

        [Test]
        public void Read_WarnsWhenTheShellMouthFloorMissesTheStreamBed()
        {
            var warnings = new List<string>();
            JObject file = JObject.Parse(WILDS);
            file["cave"]["shell"] = JObject.Parse(@"{ ""fbx"": ""x.fbx"", ""half_width"": 2, ""mouth_floor"": 7 }");
            file["cave"]["block"] = JObject.Parse(@"{ ""width"": 6, ""front"": 2 }");
            Dictionary<string, JObject> features = Features();
            features["wild-stream"] = JObject.Parse(@"{ ""points"": [[98, 0], [90, 10], [80, 20]] }");
            Assert.IsTrue(Area1WildsRules.TryRead(features, file.ToString(), out _, out string problem, warnings), problem);
            Assert.That(warnings, Has.Some.Contains("mouth_floor"));
        }

        [Test]
        public void Read_TakesTheShellsPartsFile_AndNoneWithoutAShell()
        {
            JObject file = JObject.Parse(WILDS);
            Assert.IsTrue(Area1WildsRules.TryRead(Features(), file.ToString(), out Area1WildsRules bare, out string problem, null), problem);
            Assert.IsNull(bare.TheCave.PartsFile, "no shell, no parts file");
            file["cave"]["shell"] = JObject.Parse(@"{ ""fbx"": ""x.fbx"", ""half_width"": 2, ""mouth_floor"": 7, ""parts"": ""x.json"" }");
            file["cave"]["block"] = JObject.Parse(@"{ ""width"": 6, ""front"": 2 }");
            Assert.IsTrue(Area1WildsRules.TryRead(Features(), file.ToString(), out Area1WildsRules rules, out problem, null), problem);
            Assert.AreEqual("x.json", rules.TheCave.PartsFile);
        }

        [Test]
        public void Stream_FordRoad_EasesDownToTheBed_NoSteeperThanItsGrade()
        {
            Area1WildsRules rules = Read();
            float bed = 1.5f;   // bed at x 60
            Assert.AreEqual(bed, rules.Height(new Vector2(60f, 200f), 2.5f, 0f), 1e-3f, "the road meets the bed");
            Assert.Less(rules.Height(new Vector2(60f, 208f), 2.5f, 0f), 2.5f, "the ramp reaches past the stream's own banks");
            Assert.AreEqual(2.5f, rules.Height(new Vector2(70f, 208f), 2.5f, FAR), 1e-3f, "but only near the road");
            float steepest = 0f, last = rules.Height(new Vector2(60f, 200f), 2.5f, 0f);
            for (float z = 200.5f; z < 230f; z += 0.5f)
            {
                float h = rules.Height(new Vector2(60f, z), 2.5f, 0f);
                steepest = Mathf.Max(steepest, Mathf.Abs(h - last) / 0.5f);
                last = h;
            }
            Assert.LessOrEqual(steepest, 0.1f + 1e-3f);
        }

        [Test]
        public void Stream_KeepsTreesOffItsBand_AndPaintsItsBed()
        {
            Area1WildsRules rules = Read();
            Assert.IsTrue(rules.TreeFree(new Vector2(20f, 209f)), "inside bed + bank + tree_free");
            Assert.IsFalse(rules.TreeFree(new Vector2(20f, 211f)));
            Assert.AreEqual(1f, rules.StreamPaint(new Vector2(40f, 200f)).bed, 1e-3f);
            Assert.AreEqual(0f, rules.StreamPaint(new Vector2(40f, 210f)).bank, 1e-3f);
        }

        [Test]
        public void Stream_NeverCutsTheRockRoundTheCavePassage()
        {
            // The stream leaves the mouth (98, 0) heading west; the passage runs east into the scarp from there.
            Dictionary<string, JObject> features = Features();
            features["wild-stream"] = JObject.Parse(@"{ ""points"": [[98, 0], [90, 10], [80, 20]] }");
            string json = WILDS.Replace(@"""bed"": [3, 2, 1]", @"""bed"": [7, 6, 5]");
            Assert.IsTrue(Area1WildsRules.TryRead(features, json, out Area1WildsRules rules, out string problem, null), problem);
            features.Remove("wild-stream");
            Assert.IsTrue(Area1WildsRules.TryRead(features, json, out Area1WildsRules bare, out problem, null), problem);

            Assert.Less(rules.Height(new Vector2(97f, 1f), 1f, FAR), bare.Height(new Vector2(97f, 1f), 1f, FAR), "in front of the mouth it cuts");
            Assert.AreEqual(bare.Height(new Vector2(99f, 2f), 1f, FAR), rules.Height(new Vector2(99f, 2f), 1f, FAR), 1e-4f, "beside the passage it does not");
        }

        [Test]
        public void Read_SkipsAStreamWithTheWrongNumberOfBeds_AndSaysSo()
        {
            var warnings = new List<string>();
            string json = WILDS.Replace(@"""bed"": [3, 2, 1]", @"""bed"": [3, 1]");
            Assert.IsTrue(Area1WildsRules.TryRead(Features(), json, out Area1WildsRules rules, out _, warnings));
            Assert.AreEqual(0, rules.Streams.Count);
            Assert.That(warnings, Has.Some.Contains("wild-stream"));
        }

        private const string RUN = @"""wild-stream-run"": { ""bed"": [3, 2], ""depth"": [0.08, 0.08], ""width"": 1.2, ""bank"": 1.4, ""tree_free"": 0.5, ""water_width"": 1, ""max_cut"": 1 }, ";

        private static Area1WildsRules ReadTwoStreams(System.Func<string, string> change, List<string> warnings)
        {
            Dictionary<string, JObject> features = Features();
            features["wild-stream-run"] = JObject.Parse(@"{ ""points"": [[0, 250], [40, 250]] }");
            string json = change(WILDS.Replace(@"""wild-stream"": {", RUN + @"""wild-stream"": {"));
            Assert.IsTrue(Area1WildsRules.TryRead(features, json, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules;
        }

        [Test]
        public void Stream_NarrowAndCrossedByNoRoad_IsARunToStepOver()
        {
            var warnings = new List<string>();
            Area1WildsRules rules = ReadTwoStreams(json => json, warnings);
            Assert.That(warnings, Is.Empty);
            Area1WildsRules.Stream run = rules.Streams.Single(s => s.Id == "wild-stream-run"), cave = rules.Streams.Single(s => s.Id == "wild-stream");
            Assert.IsTrue(run.StepOver, "water and bed only");
            Assert.IsFalse(cave.StepOver);
            Assert.Less(run.WaterReach, cave.WaterReach);
            Assert.IsFalse(ReadTwoStreams(json => json.Replace(@"""width"": 1.2", @"""width"": 1.2, ""ford"": { ""road"": ""ford-road"", ""grade"": 0.1 }"), warnings)
                .Streams.Single(s => s.Id == "wild-stream-run").StepOver, "a road across it makes it a ford");
            Assert.AreEqual("Stream", cave.GroupName);
            Assert.AreEqual("Stream_run", run.GroupName);
        }

        [Test]
        public void Stream_Malformed_IsNamedOnce_AndTheOtherStands()
        {
            var warnings = new List<string>();
            Area1WildsRules rules = ReadTwoStreams(json => json.Replace(@"""bed"": [3, 2],", @"""bed"": [3, 2, 1],"), warnings);
            Assert.AreEqual("wild-stream", rules.Streams.Single().Id);
            Assert.AreEqual(1, warnings.Count, string.Join("; ", warnings));
            Assert.That(warnings[0], Does.Contain("wild-stream-run"));

            warnings.Clear();
            rules = ReadTwoStreams(json => json.Replace(@"""width"": 1.2", @"""width"": ""wide"""), warnings);
            Assert.AreEqual("wild-stream", rules.Streams.Single().Id, "a word for a number costs that stream only");
            Assert.AreEqual(1, warnings.Count, string.Join("; ", warnings));
        }

        [Test]
        public void Stream_ARunToStepOver_KeepsInsideItsBanks_NeverFoams_AndComesOutTheSameTwice()
        {
            Area1WildsRules.Stream run = ReadTwoStreams(json => json, new List<string>()).Streams.Single(s => s.Id == "wild-stream-run");
            run.Bed = new[] { 20f, 2f };   // as steep as the river bank
            List<StreamWaterMesh.Section> Lay() => StreamWaterMesh.Sections(run, 0f, run.Length, run.WaterReach, _ => -50f, true, true);
            List<StreamWaterMesh.Section> once = Lay(), again = Lay();
            Assert.That(once, Is.Not.Empty);
            Assert.That(once.Max(s => Mathf.Max(s.Left, s.Right)), Is.LessThanOrEqualTo(run.Width * 0.5f + 0.3f + 1e-4f), "with no bank to stop it, the water ends by its bed");
            Assert.That(once.Max(s => s.White), Is.LessThanOrEqualTo(0.121f), "a run only glints, it never breaks into ledges");
            Assert.That(once.Max(s => s.Froth), Is.EqualTo(0f), "and leaves no foam");
            CollectionAssert.AreEqual(once.Select(s => (s.Centre, s.Left, s.Right, s.White, s.Froth, s.Alpha)), again.Select(s => (s.Centre, s.Left, s.Right, s.White, s.Froth, s.Alpha)));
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

        private const string RELIEF = @"""relief"": { ""meander"": 0.9, ""wavelength"": 22, ""channel"": 0.12, ""bar"": 0.27, ""bar_at"": 1.5, ""clear_road"": 3.6 }, ";

        private static Area1WildsRules ReadWith(string relief, List<string> warnings = null)
        {
            string json = WILDS.Replace(@"""water_width"": 2,", relief + @"""water_width"": 2,");
            Assert.AreNotEqual(WILDS, json);
            Assert.IsTrue(Area1WildsRules.TryRead(Features(), json, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules;
        }

        [Test]
        public void Relief_CutsAChannel_RaisesABarInsideTheBend_AndKeepsTheFordFlat()
        {
            Area1WildsRules flat = Read(), rules = ReadWith(RELIEF);
            Area1WildsRules.Stream st = rules.Streams[0];
            Assert.IsNotNull(st.Relief);
            // The stream runs east, so its left is north. A quarter wavelength down, the channel is at its furthest left.
            Assert.AreEqual(0.9f, st.ChannelAt(5.5f), 1e-3f);
            var channel = new Vector2(5.5f, 200.9f); var bar = new Vector2(5.5f, 198.5f);
            Assert.AreEqual(-0.12f, rules.Height(channel, 4f, FAR) - flat.Height(channel, 4f, FAR), 0.01f, "the channel");
            Assert.AreEqual(0.27f, rules.Height(bar, 4f, FAR) - flat.Height(bar, 4f, FAR), 0.01f, "the bar, on the other side");
            var ford = new Vector2(60f, 200.9f);
            Assert.AreEqual(flat.Height(ford, 4f, FAR), rules.Height(ford, 4f, FAR), 1e-4f, "nothing on the ford road");
            var bank = new Vector2(5.5f, 203f);
            Assert.AreEqual(flat.Height(bank, 4f, FAR), rules.Height(bank, 4f, FAR), 1e-4f, "nothing on the banks");
            Assert.AreEqual(0f, st.ReliefAt(0.9f, 0f, FAR), 1e-4f, "eased out at the stream's start");
        }

        [Test]
        public void Relief_StaysInsideItsNumbers_AndNeverCutsAPoolDeeper()
        {
            Area1WildsRules.Stream st = ReadWith(RELIEF).Streams[0];
            for (float along = 0f; along <= st.Length; along += 0.5f)
                for (float side = -2.5f; side <= 2.5f; side += 0.25f)
                    Assert.That(st.ReliefAt(side, along, FAR), Is.InRange(-0.12f - 1e-4f, 0.27f + 1e-4f));
            st.Depth = new[] { 0.6f, 0.6f, 0.6f };
            for (float side = -2.5f; side <= 2.5f; side += 0.25f)
                Assert.GreaterOrEqual(st.ReliefAt(side, 16.5f, FAR), 0f, "a pool is not cut deeper");
        }

        [Test]
        public void Relief_Absent_IsAFlatBed_AndOutOfRangeWarns()
        {
            Assert.IsNull(Read().Streams[0].Relief);
            Assert.AreEqual(0f, Read().Streams[0].ReliefAt(0f, 20f, FAR));
            foreach (string bad in new[] { RELIEF.Replace(@"""channel"": 0.12", @"""channel"": 0.9"), RELIEF.Replace(@"""bar"": 0.27", @"""bar"": -1"),
                                           RELIEF.Replace(@"""wavelength"": 22", @"""wavelength"": ""long""") })
            {
                var warnings = new List<string>();
                Area1WildsRules rules = ReadWith(bad, warnings);
                Assert.IsNull(rules.Streams[0].Relief, bad);
                Assert.That(warnings, Has.Some.Contains("relief"));
                Assert.AreEqual(2f, rules.Height(new Vector2(40f, 200f), 4f, FAR), 1e-3f, "the stream is still cut, flat");
            }
        }

        [Test]
        public void Stream_SideAndPointAt_Agree()
        {
            Area1WildsRules.Stream st = Read().Streams[0];
            Assert.AreEqual(1.2f, st.Side(st.PointAt(10f, 1.2f), out float along, out _), 1e-3f);
            Assert.AreEqual(10f, along, 1e-3f);
            Assert.AreEqual(-0.7f, st.Side(st.PointAt(55f, -0.7f), out _, out _), 1e-3f);
            Assert.AreEqual(80f, st.Length, 1e-3f);
        }
    }
}
