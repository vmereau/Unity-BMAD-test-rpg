using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The wilds lake shore (spec-area-1-wilds-lake-shore): the shore rule on a made-up bank, then the project's own
    /// wilds.json, layout.json, LakeShore.json and model. They check the shore as the tools build it, not pieces moved
    /// by hand in the scene.
    /// </summary>
    public class LakeShoreTests
    {
        private const int BUDGET = 40000, FERN = 327, PLANT = 87;
        private const float PLAIN = 0.6f;

        private const string SHORE = @"{ ""version"": 1, ""shore"": {
            ""water"": -2, ""zone"": { ""x"": [84, 140], ""z"": [-4, 24] },
            ""bank"": { ""waves"": [[2, 30, 1.0]], ""keep"": [[100, 6, 12]], ""from_z"": [4, 8], ""to_z"": [20, 24], ""edge"": 6 },
            ""beaches"": [{ ""x"": 89.5, ""z"": 13.5, ""radius"": 4.5, ""level"": -1.55, ""fall"": 0.05 }],
            ""shelves"": [{ ""id"": ""fishing"", ""x"": 109.6, ""z"": 11.4, ""half"": [3.4, 2.2], ""level"": -1.5, ""bank"": 1.1, ""ease"": 2.2 }],
            ""headlands"": [{ ""id"": ""stele"", ""x"": 120.5, ""z"": 10.2, ""height"": 3, ""west"": 5.2, ""east"": 6.5, ""north"": 3.6, ""south"": 8, ""plateau"": 0.3 }],
            ""rises"": [{ ""x"": 91.5, ""z"": 4, ""height"": 1.1, ""radius"": 7 }],
            ""inlet"": { ""from"": [98.4, 2], ""to"": [100.8, 14], ""half"": [2.5, 5], ""bed"": [-2.25, -2.6], ""bank"": 2.2 } } }";

        /// <summary>A level plain that falls into the lake north of z 13, one metre down per metre.</summary>
        private static float Bank(Vector2 p) => p.y < 13f ? PLAIN : PLAIN - (p.y - 13f);

        private static Area1WildsRules.Shore Read(string json, List<string> warnings = null)
        {
            Assert.IsTrue(Area1WildsRules.TryRead(new Dictionary<string, JObject>(), json, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules.TheShore;
        }

        private static Area1WildsRules Project()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.IsNotNull(rules);
            Assert.That(warnings.Where(w => w.StartsWith("shore")), Is.Empty);
            return rules;
        }

        private static LakeShoreParts Parts()
        {
            Assert.IsTrue(LakeShoreParts.TryLoad(LakeShoreParts.FILE, out LakeShoreParts parts, out string problem), problem);
            return parts;
        }

        [Test]
        public void Shore_ShapesTheBank_AndLeavesTheRestAlone()
        {
            Area1WildsRules.Shore shore = Read(SHORE);
            Assert.IsNotNull(shore);
            Assert.AreEqual(-1.5f, shore.Height(new Vector2(109.6f, 11.4f), Bank), 1e-3f, "the shelf is level");
            Assert.AreEqual(-1.5f, shore.Height(new Vector2(112f, 13f), Bank), 1e-3f, "to its corners");
            Assert.AreEqual(PLAIN, shore.Height(new Vector2(109.6f, 7.9f), Bank), 1e-3f, "the plain behind the cut bank");
            Assert.AreEqual(PLAIN + 3f, shore.Height(new Vector2(120.5f, 10.2f), Bank), 1e-3f, "the headland's top");
            Assert.AreEqual(PLAIN + 3f, shore.Height(new Vector2(121.5f, 9.6f), Bank), 1e-3f, "level on its plateau");
            // Past the headland's foot the ground is the shore's without it (the bank line's swing still moves it there).
            Area1WildsRules.Shore bare = Read(SHORE);
            bare.Headlands.Clear();
            Assert.AreEqual(bare.Height(new Vector2(120.5f, 14f), Bank), shore.Height(new Vector2(120.5f, 14f), Bank), 1e-3f, "nothing past its foot");
            Assert.AreEqual(PLAIN + 1.1f, shore.Height(new Vector2(91.5f, 4f), Bank), 1e-3f, "the rise");
            Assert.AreEqual(-1.55f, shore.Height(new Vector2(89.5f, 13.5f), Bank), 0.25f, "the beach is cut to just over the water");
            Assert.Less(shore.Height(new Vector2(89.5f, 13.5f), Bank), PLAIN - 1f);
            // Outside the zone, and far from every shape inside it.
            foreach (var p in new[] { new Vector2(83f, 10f), new Vector2(141f, 10f), new Vector2(110f, -5f), new Vector2(110f, 25f), new Vector2(130f, 0f) })
                Assert.AreEqual(Bank(p), shore.Height(p, Bank), 1e-4f, p.ToString());
        }

        [Test]
        public void Inlet_OnlyCuts_WidensAndDeepensTowardTheLake()
        {
            Area1WildsRules.Shore shore = Read(SHORE);
            Assert.AreEqual(-2.6f, shore.Height(new Vector2(100.8f, 14f), Bank), 1e-3f, "the bed at the lake");
            Assert.AreEqual(-2.6f, shore.Height(new Vector2(104.8f, 13.2f), Bank), 0.05f, "5 m wide at its end");
            Assert.Less(shore.Height(new Vector2(99.6f, 8f), Bank), -2f, "under the lake's level along its line");
            Assert.AreEqual(PLAIN, shore.Height(new Vector2(98f, 0f), Bank), 1e-4f, "nothing behind its start (the stream's own bed)");
            // (92, 11) is also on the west beach: past the banks the ground is the shore's without the inlet.
            Area1WildsRules.Shore bare = Read(SHORE);
            bare.HasInlet = false;
            Assert.AreEqual(bare.Height(new Vector2(92f, 11f), Bank), shore.Height(new Vector2(92f, 11f), Bank), 1e-4f, "nor past its banks");
            for (float x = 84f; x <= 140f; x += 0.5f)
                for (float z = -4f; z <= 24f; z += 0.5f)
                {
                    var p = new Vector2(x, z);
                    if (!shore.Inlet(p, out float away, out float half, out _) || away >= half + shore.InletBank) continue;
                    // Against the shore without the inlet: the rise, the beach and the shelf it crosses stay theirs.
                    Assert.LessOrEqual(shore.Height(p, Bank), bare.Height(p, Bank) + 1e-3f, $"the inlet never fills at {p}");
                }
        }

        [Test]
        public void BankLine_Swings_ButNotAtTheMouthNorOutsideTheZone()
        {
            Area1WildsRules.Shore shore = Read(SHORE);
            Assert.AreEqual(0f, shore.WaveOffset(new Vector2(100f, 13f)), 1e-5f, "the mouth");
            Assert.AreEqual(0f, shore.WaveOffset(new Vector2(104f, 13f)), 1e-5f);
            Assert.AreEqual(0f, shore.WaveOffset(new Vector2(130f, 3f)), 1e-5f, "south of the bank");
            Assert.AreEqual(0f, shore.WaveOffset(new Vector2(130f, 24.5f)), 1e-5f, "north of the zone");
            Assert.AreEqual(0f, shore.WaveOffset(new Vector2(84f, 13f)), 1e-5f, "the zone's west end");
            float most = 0f;
            for (float x = 112f; x <= 134f; x += 0.5f) most = Mathf.Max(most, Mathf.Abs(shore.WaveOffset(new Vector2(x, 13f))));
            Assert.That(most, Is.InRange(1.5f, 2f), "the line moves by up to the wave's height");
        }

        [Test]
        public void Paint_GravelAtTheWater_WetEarthOverIt_RockOnTheHeadland_NoTreeOnTheShapes()
        {
            Area1WildsRules.Shore shore = Read(SHORE);
            Assert.AreEqual(0.75f, shore.Paint(new Vector2(89.5f, 13.5f), -1.55f, 3f).stony, 1e-3f, "a beach: gravel in wet earth");
            Assert.Greater(shore.Paint(new Vector2(109.6f, 11.4f), -1.5f, 0f).stony, 0.5f, "the shelf");
            Assert.AreEqual(0.85f, shore.Paint(new Vector2(130f, 15f), -2.2f, 30f).stony, 1e-3f, "under the water");
            Assert.Greater(shore.Paint(new Vector2(130f, 13f), -1f, 30f).wet, 0.8f, "the bank just over the water");
            (float stony, float wet, float rock) top = shore.Paint(new Vector2(130f, 8f), PLAIN, 2f);
            Assert.AreEqual(0f, top.stony + top.wet + top.rock, 1e-4f, "the meadow keeps its paint");
            Assert.Greater(shore.Paint(new Vector2(120.5f, 12.5f), 2f, 45f).rock, 0.9f, "the headland's face");
            Assert.AreEqual(0f, shore.Paint(new Vector2(120.5f, 10.2f), 3.6f, 3f).rock, 1e-4f, "its top keeps grass");
            Assert.AreEqual((0f, 0f, 0f), shore.Paint(new Vector2(150f, 15f), -2f, 40f), "outside the zone");

            Assert.IsTrue(shore.TreeFree(new Vector2(120.5f, 10.2f)), "headland top");
            Assert.IsTrue(shore.TreeFree(new Vector2(109.6f, 11.4f)), "shelf");
            Assert.IsTrue(shore.TreeFree(new Vector2(89.5f, 13.5f)), "beach");
            Assert.IsFalse(shore.TreeFree(new Vector2(122f, 3.5f)), "the headland's back keeps its trees");
            Assert.IsFalse(shore.TreeFree(new Vector2(130f, 8f)));
        }

        [Test]
        public void Shore_OutOfRange_WarnsAndIsLeftOut()
        {
            foreach ((string from, string to) in new[]
            {
                (@"""x"": 89.5, ""z"": 13.5, ""radius"": 4.5", @"""x"": 85, ""z"": 13.5, ""radius"": 4.5"),   // a beach past the zone's edge
                (@"""level"": -1.5,", @"""level"": -2.5,"),                                                    // a shelf under the water
                (@"""height"": 3,", @"""height"": 9,"),                                                        // a headland too high
                (@"""bed"": [-2.25, -2.6]", @"""bed"": [-1, -2.6]"),                                            // an inlet over the water
                (@"""water"": -2,", ""),                                                                         // a missing number
            })
            {
                Assert.IsTrue(SHORE.Contains(from), from);
                var warnings = new List<string>();
                Assert.IsNull(Read(SHORE.Replace(from, to), warnings), to);
                Assert.That(warnings, Has.Some.StartsWith("shore"), to);
            }
            Assert.IsNull(Read(@"{ ""version"": 1 }"), "no shore block, no shore");
        }

        [Test]
        public void Project_Stream_MeetsTheLakeAtTheInlet()
        {
            Area1WildsRules rules = Project();
            Area1WildsRules.Shore shore = rules.TheShore;
            Assert.IsNotNull(shore, "wilds.json has a shore block");
            Area1WildsRules.Stream st = rules.Streams.Single(w => w.Id == Area1WildsRules.Stream.CAVE);
            Assert.Less(Vector2.Distance(st.Line[st.Line.Length - 2], shore.InletFrom), 0.05f, "the inlet starts on a stream point");
            float along = st.Length - Vector2.Distance(st.Line[st.Line.Length - 2], st.Line[st.Line.Length - 1]);
            for (float a = along; a <= st.Length; a += 0.5f)
            {
                Assert.That(st.SurfaceAt(a), Is.InRange(shore.Water + 0.01f, shore.Water + 0.06f), $"the water stands just over the lake's level at {a}");
                Assert.Less(st.BedAt(a) , shore.Water, "the bed is under the lake");
                Assert.LessOrEqual(shore.Water - st.BedAt(a), 0.7f, "wading depth (swimming starts at 1.3 m)");
            }
            Assert.AreEqual(st.BedAt(along), shore.InletBedFrom, 0.01f, "no step where the inlet takes over");
            Assert.AreEqual(st.BedAt(st.Length), shore.InletBedTo, 0.01f);
            Assert.AreEqual(st.Width * 0.5f, shore.InletHalfFrom, 0.01f);
            // No new cascade: the plan's stretches stay as they were.
            for (float a = along - 14f; a <= st.Length; a += 1f)
                Assert.LessOrEqual(Mathf.Abs(st.BedAt(a - 1f) - st.BedAt(a + 1f)) * 0.5f, 0.15f, $"bed slope at {a}");
        }

        [Test]
        public void Project_Pieces_StandOnTheShoreTheRuleBuilds()
        {
            Area1WildsRules.Shore shore = Project().TheShore;
            LakeShoreParts parts = Parts();
            Assert.AreEqual(shore.Water, parts.Water, 1e-3f);
            Area1WildsRules.Shore.Shelf shelf = shore.Shelves.Single(s => s.Id == "fishing");
            foreach (LakeShoreParts.Piece p in parts.Pieces.Where(p => p.Site == "FishingSpot" && p.Name != "FishTrap"))
                Assert.Less(Area1WildsRules.Shore.ShelfDistance(shelf, p.At, out _), 0.01f, $"{p.Name} stands on the shelf");
            LakeShoreParts.Piece trap = parts.Pieces.Single(p => p.Name == "FishTrap");
            Assert.IsTrue(trap.Level && trap.Y < parts.Water, "the trap lies in the water");
            Assert.IsTrue(shore.Inlet(trap.At, out float away, out float half, out _) && away < half + shore.InletBank, "in the inlet");

            // The row: five stones on the bearing of the ruins, each lower, the stele's top well over the headland.
            LakeShoreParts.Piece[] stones = parts.Pieces.Where(p => p.Site == "Stele").ToArray();
            Assert.AreEqual(5, stones.Length);
            Assert.AreEqual("Stele", stones[0].Name);
            Vector2 bearing = (parts.RowToward - parts.RowFrom).normalized;
            for (int i = 0; i < stones.Length; i++)
            {
                Vector2 off = stones[i].At - parts.RowFrom;
                Assert.Less(Mathf.Abs(off.x * bearing.y - off.y * bearing.x), 0.05f, $"{stones[i].Name} on the line");
                Assert.AreEqual(parts.RowStep * i, Vector2.Dot(off, bearing), 0.05f);
                Assert.IsTrue(stones[i].Level);
                if (i > 0) Assert.Less(stones[i].Y, stones[i - 1].Y - 0.5f, "each lower than the last");
                Assert.AreEqual("box", stones[i].Meshes.Single().Collider);
                Assert.AreEqual("notWalkable", stones[i].Meshes.Single().Bake);
            }
            Area1WildsRules.Shore.Headland head = shore.Headlands.Single(h => h.Id == "stele");
            Assert.Greater(Area1WildsRules.Shore.HeadlandRadius(head, stones[0].At), 1f, "the stele stands off the headland, in the water");
            Assert.Less(Vector2.Distance(stones[0].At, head.At), 9f, "at its foot");

            // No boulder that collides stands on the shelf or in the inlet's middle (the walk).
            foreach (LakeShoreParts.Piece p in parts.Pieces)
                foreach (LakeShoreParts.Rock r in p.Rocks.Where(r => r.Collides))
                {
                    Vector2 at = p.At + r.Offset;   // groups are not turned
                    Assert.AreEqual(0f, p.Yaw);
                    Assert.Greater(Area1WildsRules.Shore.ShelfDistance(shelf, at, out _), 0.5f, $"{p.Name} off the shelf");
                    if (shore.Inlet(at, out float d, out float h, out _)) Assert.Greater(d, h * 0.6f, $"{p.Name} off the inlet's middle");
                }
        }

        [Test]
        public void Project_PartsFile_MatchesTheModel_AndTheBudget()
        {
            LakeShoreParts parts = Parts();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(LakeShoreParts.MODEL);
            Assert.IsNotNull(model, "lake shore model");
            foreach (string name in parts.Pieces.SelectMany(p => p.Meshes).Select(m => m.Name).Distinct())
            {
                Transform t = model.transform.Find(name);
                Assert.IsNotNull(t, name);
                Assert.LessOrEqual(t.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3, parts.MeshTriangles[name], name);   // the importer may drop degenerate triangles
                Assert.That(t.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name), Is.All.Matches<string>(n => n.StartsWith("Wh_") || n.StartsWith("Ls_")), name);
            }
            Bounds slab = model.transform.Find("Slab").GetComponent<MeshRenderer>().bounds;
            Assert.AreEqual(parts.Boxes["Slab"].size.x, slab.size.x, 0.02f);
            Assert.AreEqual(parts.Boxes["Slab"].size.y, slab.size.y, 0.02f);
            Assert.AreEqual(parts.Boxes["Slab"].size.z, slab.size.z, 0.02f);
            Assert.AreEqual(2f, slab.size.x / slab.size.z, 0.01f, "twice as wide as thick (module 1.2 m)");

            int total = parts.Triangles;
            foreach (LakeShoreParts.Piece p in parts.Pieces)
            {
                foreach (LakeShoreParts.Rock r in p.Rocks)
                {
                    StreamLayout.Rock rock = StreamLayout.Boulders.Concat(StreamLayout.Stones).FirstOrDefault(k => k.Prefab == r.Prefab);
                    Assert.IsNotNull(rock.Prefab, $"{r.Prefab} is a rock the stream already uses");
                    total += rock.Triangles;
                }
                foreach (LakeShoreParts.Plant g in p.Plants)
                {
                    Assert.That(g.Prefab, Is.EqualTo(StreamLayout.FERN).Or.EqualTo(StreamLayout.PLANT));
                    total += g.Prefab == StreamLayout.FERN ? FERN : PLANT;
                }
            }
            Assert.LessOrEqual(total, BUDGET, "triangles at full detail");
            Assert.AreEqual(25, parts.Pieces.Count);
        }

        [Test]
        public void PartsFile_RefusesWhatItCannotRead_WithoutThrowing()
        {
            const string HEAD = @"{ ""version"": 1, ""water"": -2, ""total"": 10, ""triangles"": { ""Slab"": 10 }, ""boxes"": {}, ""row"": { ""from"": [0, 0], ""toward"": [0, 9], ""step"": 7 }, ""pieces"": [";
            foreach (string bad in new[]
            {
                null, "", "{", @"{ ""version"": 2 }", @"{ ""version"": 1 }", HEAD + "] }",
                HEAD + @"{ ""site"": ""Nowhere"", ""name"": ""A"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""seat"": ""ground"", ""y"": 0, ""meshes"": [{ ""name"": ""Slab"", ""bake"": ""ignore"", ""collider"": ""none"" }] }] }",
                HEAD + @"{ ""site"": ""Shore"", ""name"": ""A"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""seat"": ""afloat"", ""y"": 0, ""meshes"": [{ ""name"": ""Slab"", ""bake"": ""ignore"", ""collider"": ""none"" }] }] }",
                HEAD + @"{ ""site"": ""Shore"", ""name"": ""A"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""seat"": ""ground"", ""y"": 0, ""meshes"": [{ ""name"": ""Punt"", ""bake"": ""ignore"", ""collider"": ""none"" }] }] }",
                HEAD + @"{ ""site"": ""Shore"", ""name"": ""A"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""seat"": ""ground"", ""y"": 0, ""meshes"": [{ ""name"": ""Slab"", ""bake"": ""ignore"", ""collider"": ""box"" }] }] }",
                HEAD + @"{ ""site"": ""Shore"", ""name"": ""A"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""seat"": ""ground"", ""y"": 0 }] }",
            })
            {
                Assert.IsFalse(LakeShoreParts.TryRead(bad, out LakeShoreParts parts, out string problem), bad);
                Assert.IsNull(parts);
                Assert.IsNotEmpty(problem);
            }
            Assert.IsTrue(LakeShoreParts.TryRead(
                HEAD + @"{ ""site"": ""Shore"", ""name"": ""A"", ""x"": 1, ""z"": 2, ""yaw"": 0, ""seat"": ""ground"", ""y"": 0, ""meshes"": [{ ""name"": ""Slab"", ""bake"": ""ignore"", ""collider"": ""none"" }] }] }",
                out LakeShoreParts good, out string none), none);
            Assert.AreEqual(1, good.Pieces.Count);
        }
    }
}
