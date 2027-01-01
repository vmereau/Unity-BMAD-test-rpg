using System;
using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Cover = Game.Editor.World.Area1WoodRules.Cover;
using Tree = Game.Editor.World.Area1WoodRules.Tree;

namespace Tests.EditMode
{
    /// <summary>
    /// The forest regions side by side (spec-area-1-design-felling-black-firs): borders, shares, caps and what a bad region
    /// leaves standing, on made-up ground; then the project's own regions. One region's own rules: WolfMeadowTests.
    /// </summary>
    public class Area1WoodRegionsTests
    {
        private const float FAR = 1000f;   // from any road

        // Two regions of 100 x 100 m that meet at x 100: firs in the west, beeches in the east.
        private const string TWO = @"{ ""regions"": [
            { ""id"": ""west"", ""outline"": [[0, 0], [100, 0], [100, 100], [0, 100]], ""edge"": 20, ""cap"": 900, ""seed"": 5, ""spacing"": 8, ""rock_slope"": [30, 40],
              ""stands"": [{ ""id"": ""firs"", ""centre"": [""Fir""], ""others"": [""Fir""], ""count"": [1, 3], ""reach"": 4, ""needles"": 1 }] },
            { ""id"": ""east"", ""outline"": [[100, 0], [200, 0], [200, 100], [100, 100]], ""edge"": 20, ""cap"": 900, ""seed"": 6, ""spacing"": 8, ""rock_slope"": [30, 40],
              ""stands"": [{ ""id"": ""beeches"", ""centre"": [""Beech""], ""others"": [""Beech""], ""count"": [1, 3], ""reach"": 4, ""litter"": 1 }] }] }";

        private static Area1WildsRules Read(JObject wood, List<string> warnings = null, Dictionary<string, JObject> features = null)
        {
            string json = new JObject { ["version"] = 1, ["wood"] = wood }.ToString();
            Assert.IsTrue(Area1WildsRules.TryRead(features ?? new Dictionary<string, JObject>(), json, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules;
        }

        private static JObject Two(Action<JObject, JObject> change = null)
        {
            JObject wood = JObject.Parse(TWO);
            change?.Invoke((JObject)wood["regions"][0], (JObject)wood["regions"][1]);
            return wood;
        }

        private static void Hard(JObject west, JObject east)
        {
            foreach (JObject r in new[] { west, east }) r["borders"] = JArray.Parse(@"[{ ""line"": [[100, 0], [100, 100]], ""edge"": 0 }]");
        }

        private static List<Vector2> Valley(float step = 6.5f)
        {
            var all = new List<Vector2>();
            for (float z = -60f; z < 160f; z += step)
                for (float x = -60f; x < 260f; x += step) all.Add(new Vector2(x + 0.37f * z % 3f, z));
            return all;
        }

        private static List<(Area1WoodRules region, List<Tree> trees)> Plan(IReadOnlyList<Area1WoodRules> woods, List<Vector2> valley = null, List<string> warnings = null) =>
            Area1WoodRegions.Plan(woods, _ => 5f, _ => 0f, _ => true, (_, __) => true, valley ?? new List<Vector2>(), warnings);

        [Test]
        public void Rerun_GivesTheSameTreesPaintAndPlants()
        {
            List<Area1WoodRules> a = Read(Two()).Woods, b = Read(Two()).Woods;
            List<Vector2> valley = Valley();
            CollectionAssert.AreEqual(Plan(a, valley).SelectMany(r => r.trees), Plan(b, valley).SelectMany(r => r.trees));
            for (float x = -20f; x < 220f; x += 7.3f)
                for (int r = 0; r < 2; r++)
                {
                    var p = new Vector2(x, 41f);
                    Assert.AreEqual(a[r].Paint(p, 10f, FAR), b[r].Paint(p, 10f, FAR));
                    for (int k = 0; k < (int)Cover.Count; k++) Assert.AreEqual(a[r].Undergrowth((Cover)k, p, 5f, 0f, FAR, 9), b[r].Undergrowth((Cover)k, p, 5f, 0f, FAR, 9));
                }
        }

        [Test]
        public void SoftBorder_TheTwoShareTheGround_AndNeverPassOne()
        {
            List<Area1WoodRules> woods = Read(Two()).Woods;
            float least = 1f;
            for (float z = 25f; z <= 75f; z += 2.5f)
                for (float x = 80f; x <= 120f; x += 1.3f)
                {
                    var p = new Vector2(x, z);
                    float west = Area1WoodRegions.Share(woods, woods[0], p), east = Area1WoodRegions.Share(woods, woods[1], p);
                    Assert.LessOrEqual(west + east, 1.0001f, $"{p}");
                    least = Mathf.Min(least, west + east);
                }
            Assert.Greater(least, 0.99f, "no bare strip between them either");
            Assert.AreEqual(1f, woods[0].Share(new Vector2(50f, 50f)), 1e-4f);
            Assert.AreEqual(0f, woods[0].Share(new Vector2(130f, 50f)), 0f);

            List<(Area1WoodRules region, List<Tree> trees)> plan = Plan(woods);
            Assert.That(plan[0].trees.Any(t => t.At.x > 100f), "firs stray east of the line");
            Assert.That(plan[1].trees.Any(t => t.At.x < 100f), "beeches west of it");
            List<Tree> all = plan.SelectMany(r => r.trees).ToList();
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++) Assert.GreaterOrEqual(Vector2.Distance(all[i].At, all[j].At), 2f, "two trunks in one place");
        }

        [Test]
        public void OverlappingOutlines_AreScaledDownToOne()
        {
            List<Area1WoodRules> woods = Read(Two((west, east) => east["outline"] = JArray.Parse("[[60, 0], [200, 0], [200, 100], [60, 100]]"))).Woods;
            var both = new Vector2(80f, 50f);
            Assert.AreEqual(0.5f, Area1WoodRegions.Share(woods, woods[0], both), 1e-3f);
            Assert.AreEqual(1f, Area1WoodRegions.Share(woods, woods[0], both) + Area1WoodRegions.Share(woods, woods[1], both), 1e-4f);
        }

        [Test]
        public void HardBorder_FirsOnOneSide_BeechesOnTheOther()
        {
            List<Area1WoodRules> woods = Read(Two(Hard)).Woods;
            for (float z = 5f; z <= 95f; z += 5f)
            {
                if (z >= 15f && z <= 85f) Assert.AreEqual(1f, woods[0].Share(new Vector2(99.7f, z)), 1e-3f, $"west, z {z}");   // past its ends the line eases into the soft border
                Assert.AreEqual(0f, woods[0].Share(new Vector2(100.3f, z)), 0f, $"east, z {z}");
                Assert.AreEqual(0f, woods[1].Share(new Vector2(99.7f, z)), 0f, $"z {z}");
            }
            List<(Area1WoodRules region, List<Tree> trees)> plan = Plan(woods);
            Assert.That(plan[0].trees.All(t => t.At.x <= 100f || t.At.y < 0f || t.At.y > 100f), "no fir past the line");
            Assert.That(plan[1].trees.All(t => t.At.x >= 100f || t.At.y < 0f || t.At.y > 100f), "no beech before it");
            Assert.That(plan[0].trees.Any(t => t.At.x > 96f), "and firs right up to it");
        }

        [Test]
        public void SoftBorder_BesideTheValley_ThinsItsTreesOut()
        {
            List<Area1WoodRules> woods = Read(Two()).Woods;
            List<Vector2> valley = Valley(2.1f), stay = valley.Where(p => Area1WoodRegions.KeepsValleyTree(woods, p)).ToList();
            Assert.That(stay.All(p => !(p.x > 16f && p.x < 184f && p.y > 16f && p.y < 84f)), "none inside a region");
            float Kept(float from, float to) => stay.Count(p => p.x >= from && p.x < to && p.y > 25f && p.y < 75f) / (float)valley.Count(p => p.x >= from && p.x < to && p.y > 25f && p.y < 75f);
            Assert.AreEqual(1f, Kept(-60f, -15f), 0f, "all of them past the border");
            Assert.That(Kept(-6f, 6f), Is.InRange(0.25f, 0.75f), "about half on the line");
        }

        [Test]
        public void FloorCover_StaysOffTheValleysGreen_AndCrossesABorderOfTwoRegions()
        {
            List<Area1WoodRules> woods = Read(Two()).Woods;
            Area1WoodRules west = woods[0], east = woods[1];
            int outer = 0;
            for (float z = 25f; z < 75f; z += 1f)
                for (float x = -14f; x < 12f; x += 0.5f)
                {
                    var p = new Vector2(x, z);
                    float share = Area1WoodRegions.Share(woods, west, p), floor = Area1WoodRegions.FloorShare(woods, west, p);
                    Assert.LessOrEqual(floor, share);
                    if (share > 0f && share < 0.5f) { outer++; Assert.AreEqual(0f, floor, $"{p}: mostly green ground"); }
                }
            Assert.Greater(outer, 0);
            for (float x = 92f; x < 108f; x += 1f)
            {
                var p = new Vector2(x, 50f);
                Assert.AreEqual(1f, Area1WoodRegions.FloorShare(woods, west, p) + Area1WoodRegions.FloorShare(woods, east, p), 1e-3f, $"{p}");
            }
            Assert.AreEqual(1f, Area1WoodRegions.FloorShare(woods, west, new Vector2(50f, 50f)), 1e-3f);
        }

        [Test]
        public void Paint_OnABorderOfTwoRegions_IsAsCoveredAsTheirMiddles()
        {
            List<Area1WoodRules> woods = Read(Two((west, east) => west["paint"] = east["paint"] = JObject.Parse(@"{ ""trodden"": [0.8, 0.8], ""mud"": 0 }"))).Woods;
            for (float x = 50f; x <= 150f; x += 2f)
                Assert.AreEqual(0.8f, Area1WoodRegions.Paint(woods, new Vector2(x, 50f), 0f, FAR).trodden, 1e-3f, $"x {x}: no green strip");
        }

        [Test]
        public void SoftBorder_TheValleysTrees_LeaveTheRegionsOpenGround()
        {
            List<Vector2> valley = Valley(1.1f);
            int Standing(List<Area1WoodRules> woods, Func<Vector2, bool> there) => valley.Count(p => there(p) && Area1WoodRegions.KeepsValleyTree(woods, p));
            bool Clearing(Vector2 p) => Vector2.Distance(p, new Vector2(4f, 30f)) < 6f && p.x > -5f;
            bool Lane(Vector2 p) => Mathf.Abs(p.y - 60f) < 3f && p.x > -5f && p.x < 20f;
            Assert.Greater(Standing(Read(Two()).Woods, Clearing), 3);
            Assert.Greater(Standing(Read(Two()).Woods, Lane), 3);
            List<Area1WoodRules> open = Read(Two((west, _) =>
            {
                west["clear"] = JArray.Parse(@"[{ ""id"": ""round"", ""at"": [4, 30], ""radius"": 6, ""bare"": 0 }]");
                west["lanes"] = JArray.Parse(@"[{ ""id"": ""view"", ""from"": [-20, 60], ""to"": [60, 60], ""half"": 3, ""low"": true }]");
            })).Woods;
            Assert.AreEqual(0, Standing(open, Clearing));
            Assert.AreEqual(0, Standing(open, Lane));
        }

        [Test]
        public void ABorder_CanBeWiderThanTheRegionsOwnEdge()
        {
            Area1WoodRules w = Read(Two((west, _) => west["borders"] = JArray.Parse(@"[{ ""line"": [[0, 0], [0, 100]], ""edge"": 40 }]"))).Woods[0];
            Assert.That(w.Share(new Vector2(12f, 50f)), Is.InRange(0.5f, 0.95f), "still thinning 12 m in");
            Assert.AreEqual(1f, w.Share(new Vector2(50f, 12f)), 1e-3f, "the other borders keep their 20 m");
        }

        [Test]
        public void TheWood_IsTheDensRegion_WhateverComesBefore()
        {
            Area1WildsRules rules = Read(Two((west, east) =>
            {
                west["trail"] = JObject.Parse(@"{ ""points"": [[10, 10], [40, 40]], ""half"": 1, ""bare"": 1 }");
                east["den"] = JObject.Parse(@"{ ""x"": [140, 146], ""z"": [40, 46], ""floor"": 2, ""ease"": 1 }");
            }));
            Assert.AreEqual("east", rules.TheWood.Id);
        }

        [Test]
        public void NoRegions_TheValleyAsItIs()
        {
            var warnings = new List<string>();
            Area1WildsRules none = Read(JObject.Parse(@"{ ""regions"": [] }"), warnings);
            Assert.IsEmpty(warnings);
            Assert.IsEmpty(none.Woods);
            Assert.IsNull(none.TheWood);
            Assert.That(Valley().All(p => Area1WoodRegions.KeepsValleyTree(none.Woods, p)));
            Assert.IsEmpty(Area1WoodRegions.Planted(null));
        }

        [TestCase("id", "3", "'id'")]
        [TestCase("outline", "[[0, 0], [100, 0]]", "'outline'")]
        [TestCase("outline", "[[0, 0], [100, 0], [900, 100]]", "'outline'")]
        [TestCase("outline", "[[0, 0], [100, 0], [100, 0], [0, 100]]", "'outline'")]
        [TestCase("outline", "[[0, 0], [100], [0, 100]]", "'outline'")]
        [TestCase("edge", "-1", "'edge'")]
        [TestCase("cap", "0", "'cap'")]
        [TestCase("borders", "[{ \"line\": [[0, 0]], \"edge\": 3 }]", "'borders[0].line'")]
        [TestCase("borders", "[{ \"line\": [[0, 0], [9, 0]], \"edge\": 3, \"fence\": 1 }]", "'borders[0].fence'")]
        [TestCase("accepted", "{ \"x\": [40, 10], \"z\": [0, 9] }", "'accepted'")]
        [TestCase("paint", "{ \"trodden\": [0.8, 0.2], \"mud\": 0.1 }", "'paint.trodden'")]
        [TestCase("path", "{ \"feature\": \"nowhere\", \"half\": 1, \"bare\": 1 }", "'path.feature'")]
        [TestCase("tracks", "[{ \"points\": [[0, 0], [9, 9]], \"half\": 0, \"bare\": 1 }]", "'tracks[0].half'")]
        [TestCase("stands", "[{ \"id\": \"a\", \"share\": 0.5, \"reach\": 4 }]", "'stands'")]
        public void ABadRegion_StaysOut_WithOneWarning_AndTheOthersStand(string field, string value, string named)
        {
            var warnings = new List<string>();
            List<Area1WoodRules> woods = Read(Two((west, _) => west[field] = JToken.Parse(value)), warnings).Woods;
            Assert.AreEqual("east", woods.Single().Id);
            Assert.AreEqual(1, warnings.Count, string.Join(" | ", warnings));
            StringAssert.Contains(named, warnings[0]);
            StringAssert.Contains(field == "id" ? "region 0" : "'west'", warnings[0]);
        }

        [Test]
        public void TwoRegionsOfOneName_OnlyTheFirstStands()
        {
            var warnings = new List<string>();
            Assert.AreEqual(1, Read(Two((_, east) => east["id"] = "west"), warnings).Woods.Count);
            StringAssert.Contains("'west'", warnings.Single());
        }

        [Test]
        public void ARegionWithoutItsModels_KeepsTheValleysTrees()
        {
            Area1WildsRules rules = Read(Two());
            Assert.IsFalse(Area1WoodPlanter.TryLoad(rules.Woods[0], out _, out string problem));
            StringAssert.Contains("Fir.prefab", problem);
            rules.Woods[0].Planted = false;   // as the terrain run marks it
            Area1WoodRules[] planted = Area1WoodRegions.Planted(rules);
            Assert.AreEqual("east", planted.Single().Id);
            Assert.IsTrue(Area1WoodRegions.KeepsValleyTree(planted, new Vector2(50f, 50f)));
            Assert.IsFalse(Area1WoodRegions.KeepsValleyTree(planted, new Vector2(150f, 50f)));
        }

        [Test]
        public void OverItsCap_ThinnedEvenly_InThatRegionOnly_WithOneWarning()
        {
            int full = Plan(Read(Two()).Woods)[0].trees.Count, other = Plan(Read(Two()).Woods)[1].trees.Count;
            int cap = full / 2;
            var warnings = new List<string>();
            List<(Area1WoodRules region, List<Tree> trees)> plan = Plan(Read(Two((west, _) => west["cap"] = cap)).Woods, null, warnings);
            Assert.AreEqual(cap, plan[0].trees.Count);
            StringAssert.Contains(full.ToString(), warnings.Single());
            StringAssert.Contains(cap.ToString(), warnings[0]);
            Assert.AreEqual(other, plan[1].trees.Count, other * 0.03f, "the other region is not thinned");
            int[] quarters = new int[4];
            foreach (Tree t in plan[0].trees) quarters[(t.At.x < 50f ? 0 : 1) + (t.At.y < 50f ? 0 : 2)]++;
            Assert.That(quarters.Min(), Is.GreaterThan(cap / 8), "every corner keeps its part: " + string.Join(", ", quarters));
        }

        [Test]
        public void AnAcceptedPatch_KeepsItsTrunks_WhenTheRegionGrows()
        {
            const string PATCH = @"{ ""x"": [30, 80], ""z"": [30, 80] }";
            // The patch alone, as it was accepted: hard edges, the valley's trees round it.
            List<Vector2> valley = Valley();
            JObject small = Two((west, east) =>
            {
                west["outline"] = JArray.Parse("[[30, 30], [80, 30], [80, 80], [30, 80]]"); west["edge"] = 0;
                east["outline"] = JArray.Parse("[[300, 0], [310, 0], [310, 10]]");
            });
            List<Tree> before = Plan(Read(small).Woods, valley)[0].trees;
            Assert.Greater(before.Count, 40);

            List<Tree> after = Plan(Read(Two((west, _) => west["accepted"] = JObject.Parse(PATCH))).Woods, valley)[0].trees;
            CollectionAssert.AreEquivalent(before, after.Where(t => t.At.x >= 30f && t.At.x <= 80f && t.At.y >= 30f && t.At.y <= 80f));
            Assert.Greater(after.Count, before.Count * 2, "and the rest is planted round it");

            // A line opened later only fells what stands in it.
            List<Tree> opened = Plan(Read(Two((west, _) =>
            {
                west["accepted"] = JObject.Parse(PATCH);
                west["lanes"] = JArray.Parse(@"[{ ""id"": ""new view"", ""from"": [30, 55], ""to"": [80, 55], ""half"": 4, ""cut"": true }]");
            })).Woods, valley)[0].trees;
            CollectionAssert.AreEquivalent(before.Where(t => Mathf.Abs(t.At.y - 55f) >= 4f), opened.Where(t => t.At.x >= 30f && t.At.x <= 80f && t.At.y >= 30f && t.At.y <= 80f));
        }

        [Test]
        public void ALowLane_FellsTheTrees_AndLeavesTheStumps()
        {
            JObject wood = Two((west, _) => { west["stands"][0]["centre"] = new JArray("Wood_Stump_Fresh"); west["stands"][0]["others"] = new JArray("Wood_Stump_Fresh", "Wood_Fir_L_01"); });
            List<Tree> before = Plan(Read(wood).Woods)[0].trees;
            wood["regions"][0]["lanes"] = JArray.Parse(@"[{ ""id"": ""view"", ""from"": [10, 50], ""to"": [80, 50], ""half"": 6, ""low"": true }]");
            List<Tree> after = Plan(Read(wood).Woods)[0].trees;
            bool InLane(Tree t) => t.At.x >= 10f && t.At.x <= 80f && Mathf.Abs(t.At.y - 50f) < 5.99f;
            Assert.Greater(before.Count(t => InLane(t) && t.Model == "Wood_Fir_L_01"), 2);
            Assert.AreEqual(0, after.Count(t => InLane(t) && t.Model == "Wood_Fir_L_01"));
            CollectionAssert.AreEqual(before.Where(t => InLane(t) && t.Model != "Wood_Fir_L_01"), after.Where(InLane), "the stumps stay");
            CollectionAssert.IsSubsetOf(after, before);
        }

        [Test]
        public void AStand_CanAskForTheAcceptedPatch_TheBorder_OrAShare()
        {
            Area1WoodRules w = Read(Two((west, east) =>
            {
                Hard(west, east);
                west["accepted"] = JObject.Parse(@"{ ""x"": [20, 40], ""z"": [20, 40] }");
                west["stands"] = JArray.Parse(@"[{ ""id"": ""old"", ""accepted"": true, ""reach"": 4 }, { ""id"": ""wall"", ""near"": 12, ""reach"": 4 },
                    { ""id"": ""some"", ""share"": 0.3, ""reach"": 4 }, { ""id"": ""rest"", ""reach"": 4 }]");
            })).Woods[0];
            Assert.AreEqual("old", w.StandAt(new Vector2(30f, 30f), 5f, 0f).Id);
            Assert.AreEqual("wall", w.StandAt(new Vector2(92f, 60f), 5f, 0f).Id);
            int some = 0, n = 0;
            for (float x = 42f; x < 86f; x += 0.9f)
                for (float z = 1f; z < 99f; z += 0.9f, n++)
                    if (w.StandAt(new Vector2(x, z), 5f, 0f).Id == "some") some++;
            Assert.That(some / (float)n, Is.InRange(0.12f, 0.5f), "about the share asked for");
        }

        [Test]
        public void ALedgeStand_AsksWithItsOwnSlope()
        {
            JObject wood = Two((west, _) => west["stands"][0]["ledge_slope"] = 50);
            List<Area1WoodRules> woods = Read(wood).Woods;
            var asked = new HashSet<float>();
            List<Tree> firs = Area1WoodRegions.Plan(woods, _ => 90f, _ => 45f, _ => false, (_, steepest) => { asked.Add(steepest); return true; }, new List<Vector2>(), null)[0].trees;
            Assert.Greater(firs.Count, 20, "it stands where the valley's own rule says no");
            CollectionAssert.AreEqual(new[] { 50f }, asked);
        }

        [Test]
        public void PathAndRuts_StayOpen_AndAreTrodden()
        {
            var features = new Dictionary<string, JObject> { ["way"] = JObject.Parse(@"{ ""id"": ""way"", ""points"": [[10, 50], [90, 50]] }") };
            Area1WoodRules w = Read(Two((west, _) =>
            {
                west["path"] = JObject.Parse(@"{ ""feature"": ""way"", ""half"": 1, ""bare"": 1.2, ""grade"": 29 }");
                west["tracks"] = JArray.Parse(@"[{ ""points"": [[50, 10], [50, 40]], ""half"": 1.4, ""bare"": 1.6 }]");
                west["paint"] = JObject.Parse(@"{ ""trodden"": [0.1, 0.2], ""mud"": 0.3 }");
            }), null, features).Woods[0];
            List<Tree> trees = w.Plan(_ => 5f, _ => 0f, _ => true, new List<Vector2>());
            Assert.That(trees.All(t => w.PathDistance(t.At) >= 2.5f), "no trunk on the path");
            Assert.That(trees.All(t => t.At.y > 42f || t.At.y < 8f || Mathf.Abs(t.At.x - 50f) >= 2.4f), "none in the ruts");
            Assert.Greater(w.Paint(new Vector2(40f, 50f), 0f, FAR).trodden, 0.85f);
            Assert.Less(w.Paint(new Vector2(40f, 60f), 0f, FAR).trodden, 0.25f);
            Assert.Greater(w.Paint(new Vector2(50f, 25f), 0f, FAR).wet, 0.6f);
            for (int i = 0; i < 30; i++) Assert.AreEqual(0, w.Undergrowth(Cover.Needles, new Vector2(40f, 50.5f), 5f, 0f, FAR, i));
            Assert.Greater(Enumerable.Range(0, 60).Sum(i => w.Undergrowth(Cover.Needles, new Vector2(30f + i % 10, 70f + i / 10), 5f, 0f, FAR, i)), 20, "needles beside it");
        }

        [Test]
        public void Wall_BreaksUpTheRock_OnlyHighUp_AndHoldsSoilOnTheLedges()
        {
            Area1WoodRules w = Read(Two((west, _) => west["wall"] = JObject.Parse(@"{ ""above"": 50, ""soil"": 0.8, ""stony"": 0.6 }"))).Woods[0];
            float ledge = 0f, face = 0f, stony = 0f;
            for (float x = 15f; x < 85f; x += 1.7f)
                for (float z = 15f; z < 85f; z += 1.7f)
                {
                    var p = new Vector2(x, z);
                    Assert.AreEqual((0f, 0f), w.Wall(p, 30f, 40f));
                    ledge += w.Wall(p, 90f, 40f).soil; face += w.Wall(p, 90f, 70f).soil; stony += w.Wall(p, 90f, 70f).stony;
                }
            Assert.Greater(ledge, 50f);
            Assert.AreEqual(0f, face, 0f, "none on a sheer face");
            Assert.Greater(stony, 20f);
        }

        // ------------------------------------------------------------------------------ the project's own regions

        private static Area1WildsRules Project()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.That(warnings.Where(w => w.StartsWith("wood")), Is.Empty);
            return rules;
        }

        [Test]
        public void Project_RegionsLoad_WithTheirModels_UnderTheValleysLimit()
        {
            Area1WildsRules rules = Project();
            CollectionAssert.IsSubsetOf(new[] { "autumn-wood", "felling", "black-firs", "old-beeches" }, rules.Woods.Select(w => w.Id));
            Assert.AreEqual("autumn-wood", rules.TheWood.Id, "the wolf meadow's region");
            foreach (Area1WoodRules w in rules.Woods) Assert.IsTrue(Area1WoodPlanter.TryLoad(w, out _, out string problem), $"{w.Id}: {problem}");
            Assert.IsTrue(Area1WoodPlanter.TryLoadCovers(out _, out string covers), covers);
            Assert.LessOrEqual(AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset").treeInstanceCount, 8000);
        }

        [Test]
        public void Project_TheFellingLine_IsHard_AndTheOtherBordersAreNot()
        {
            List<Area1WoodRules> woods = Project().Woods;
            Area1WoodRules felling = woods.Single(w => w.Id == "felling"), firs = woods.Single(w => w.Id == "black-firs");
            Vector2[] line = felling.Borders.Single(b => b.Edge == 0f).Line;
            CollectionAssert.AreEqual(line, firs.Borders.Single(b => b.Edge == 0f).Line, "one line for both");
            for (int i = 2; i < line.Length - 1; i++)   // its two ends ease into the soft borders
            {
                Vector2 middle = (line[i - 1] + line[i]) * 0.5f;
                Assert.AreEqual(1f, felling.Share(middle + Vector2.up), 1e-3f, $"{middle}");
                Assert.AreEqual(0f, felling.Share(middle + Vector2.down), 0f);
                Assert.AreEqual(1f, firs.Share(middle + Vector2.down), 1e-3f);
            }
            foreach (Area1WoodRules w in new[] { felling, firs }) Assert.That(w.Edge, Is.InRange(25f, 30f), w.Id);
        }

        [Test]
        public void Project_ClampAndGlade_AreOpenGround_OnTheFirPath()
        {
            Area1WoodRules firs = Project().Woods.Single(w => w.Id == "black-firs");
            foreach ((Vector2 at, float radius) in new[] { (new Vector2(-135f, -85f), 11f), (new Vector2(-20f, -222f), 14f) })
            {
                for (int i = 0; i < 24; i++) Assert.IsTrue(firs.TreeFree(at + new Vector2(Mathf.Cos(i), Mathf.Sin(i)) * (radius - 0.1f)), $"{at}");
                Assert.Less(firs.PathDistance(at), radius, "the path comes to it");
            }
        }

        [Test]
        public void Project_ThePathsSigns_KeepTheirPlace()
        {
            Area1WoodRules firs = Project().Woods.Single(w => w.Id == "black-firs");
            foreach ((string name, float along, float side, string _) in Area1BlackFirs.Signs)
            {
                Assert.IsTrue(Area1BlackFirs.TryBeside(firs.Path, along, side, out Vector2 at, out Vector2 toPath), name);
                for (int i = 0; i < 12; i++) Assert.IsTrue(firs.TreeFree(at + new Vector2(Mathf.Cos(i), Mathf.Sin(i)) * 2f), $"{name} at {at}: a planted fir could stand in it");
            }
        }

        [Test]
        public void Project_TheOldBeeches_LieOpen_WhereThingsStand()
        {
            Area1WoodRules beeches = Project().Woods.Single(w => w.Id == "old-beeches");
            Assert.AreEqual(1400, beeches.Cap);
            foreach ((Vector2 at, float radius) in new[] { (new Vector2(-334f, 218f), 24f), (new Vector2(-120f, 262f), 13f), (new Vector2(-296f, 304f), 15f) })
                for (int i = 0; i < 24; i++) Assert.IsTrue(beeches.TreeFree(at + new Vector2(Mathf.Cos(i), Mathf.Sin(i)) * (radius - 0.1f)), $"{at}");
            foreach ((string name, float along, float side, string prefab) in Area1OldBeeches.Snares)
            {
                Assert.IsTrue(Area1BlackFirs.TryBeside(beeches.Path, along, side, out Vector2 at, out _), name);
                for (int i = 0; i < 12; i++) Assert.IsTrue(beeches.TreeFree(at + new Vector2(Mathf.Cos(i), Mathf.Sin(i)) * 1.4f), $"{name} at {at}: a planted beech could stand in it");
                float camp = Vector2.Distance(at, new Vector2(32f, 222f)), split = Vector2.Distance(at, new Vector2(-120f, 262f));
                if (prefab == "Wood_Snare_Set") Assert.Less(camp, 60f, $"{name}: set only near the camp");
                else Assert.Greater(camp, 60f, name);
                if (prefab == "Wood_Snare_Gone") Assert.That(at.x < -120f, $"{name}: past the split beech ({split} m from it)");
            }
            foreach ((Vector2 at, float yaw) in Area1OldBeeches.Giants)
                for (float a = -9.5f; a <= 9.5f; a += 0.5f)
                {
                    Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    Vector2 p = at + new Vector2(way.x, way.z) * a;
                    Assert.IsTrue(beeches.TreeFree(p), $"the giant at {at}: a planted beech could stand in it");
                    Assert.Greater(beeches.PathDistance(p), beeches.PathHalf + 1f, $"the giant at {at} lies across the loop");
                }
        }

        [Test]
        public void FallenGiant_LiesAlongTheGround()
        {
            (Vector3 from, Quaternion turn) = Area1OldBeeches.Lying(new Vector2(10f, 20f), 30f, p => p.x * 0.05f + p.y * 0.1f);
            Vector3 way = turn * Vector3.right, top = from + way * 19f;
            Assert.AreEqual(from.x * 0.05f + from.z * 0.1f, from.y, 1e-3f, "its roots on the ground");
            Assert.AreEqual(top.x * 0.05f + top.z * 0.1f, top.y, 0.1f, "and its top");
            Assert.Greater((turn * Vector3.up).y, 0.98f, "never rolled over");
            Assert.AreEqual(30f, Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg, 1e-2f);
        }

        [Test]
        public void Project_TheBeechRun_FallsAllTheWay_ToTheRiver()
        {
            Area1WildsRules.Stream run = Project().Streams.Single(s => s.Id == "wild-stream-beeches");
            Assert.IsTrue(run.StepOver);
            for (float a = 0.5f; a <= run.Length; a += 0.5f)
            {
                Assert.LessOrEqual(run.SurfaceAt(a), run.SurfaceAt(a - 0.5f) + 1e-4f, $"the water rises at {a} m");
                Assert.LessOrEqual(run.SurfaceAt(a) - run.BedAt(a), 0.16f, "ankle deep");
            }
            Assert.Less(run.BedAt(run.Length), -2f, "it ends under the river");
        }

        [Test]
        public void Project_LiveTrees_StandWhereTheirRegionPutThem()
        {
            // The terrain as the last run left it.
            List<Area1WoodRules> woods = Project().Woods;
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
            string[] names = data.treePrototypes.Select(p => p.prefab.name).ToArray();
            Area1WoodRules felling = woods.Single(w => w.Id == "felling"), firs = woods.Single(w => w.Id == "black-firs"), beeches = woods.Single(w => w.Id == "old-beeches");
            int stumps = 0, tall = 0, old = 0;
            foreach (TreeInstance t in data.treeInstances)
            {
                var p = new Vector2(t.position.x * data.size.x - 500f, t.position.z * data.size.z - 500f);
                string name = names[t.prototypeIndex];
                if (name == "Wood_Stump_Fresh") { stumps++; Assert.Greater(felling.Share(p), 0f, $"a fresh stump at {p}"); }
                if (name == "Wood_Fir_L_01" && firs.Share(p) > 0f) tall++;
                if (name.StartsWith("Wood_OldBeech")) { old++; Assert.Greater(beeches.Share(p), 0f, $"an old beech at {p}"); }
                Assert.Greater(beeches.PathDistance(p), beeches.PathHalf + 0.5f, $"{name} on the high loop at {p}");
                Assert.Greater(firs.PathDistance(p), firs.PathHalf + 0.5f, $"{name} on the fir path at {p}, whichever region it runs through");
                if (!name.StartsWith("Wood_")) Assert.IsTrue(Area1WoodRegions.KeepsValleyTree(woods, p), $"a valley beech at {p}");
            }
            Assert.Greater(stumps, 100);
            Assert.Greater(tall, 500);
            Assert.Greater(old, 400);     // the north arm of the river took 144 of the 569
        }
    }
}
