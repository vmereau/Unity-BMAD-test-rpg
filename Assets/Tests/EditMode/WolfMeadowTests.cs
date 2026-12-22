using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Cover = Game.Editor.World.Area1WoodRules.Cover;

namespace Tests.EditMode
{
    /// <summary>
    /// The wolf meadow and its patch of designed forest (spec-area-1-wolf-meadow): the wood rules on made-up ground, then the
    /// project's own wilds.json, WolfMeadow.json and models. They check the site as the tools build it, not pieces moved by
    /// hand in the scene.
    /// </summary>
    public class WolfMeadowTests
    {
        private const int BUDGET = 60000;
        private const float FAR = 1000f;   // from any road
        private const string SMALL = @"{ ""id"": ""small"", ""outline"": [[0, 0], [60, 0], [60, 60], [0, 60]], ""edge"": 5, ""cap"": 500, ""seed"": 7, ""spacing"": 8, ""rock_slope"": [30, 42],
            ""bowl"": { ""at"": [30, 30], ""radius"": 12, ""thin"": 4, ""ragged"": 0, ""density"": 5 },
            ""den"": { ""x"": [48, 52], ""z"": [28, 32], ""floor"": 3, ""ease"": 2 },
            ""trail"": { ""points"": [[6, 30], [48, 30]], ""half"": 0.5, ""bare"": 0.8 },
            ""clear"": [{ ""id"": ""bowl"", ""at"": [30, 30], ""radius"": 12 }, { ""id"": ""shelf"", ""at"": [46, 30], ""radius"": 5, ""bare"": 3 }],
            ""lanes"": [{ ""id"": ""view"", ""from"": [30, 60], ""to"": [30, 40], ""half"": 3, ""under"": 1 }],
            ""stands"": [{ ""id"": ""high"", ""above"": 10, ""centre"": [""Fir""], ""others"": [""Fir""], ""count"": [2, 4], ""reach"": 4, ""litter"": 0.5 },
                         { ""id"": ""low"", ""centre"": [""Beech""], ""others"": [""Birch""], ""count"": [1, 2], ""reach"": 4, ""litter"": 1, ""fern"": 1 }] }";

        private static Area1WoodRules Read(JObject wood, List<string> warnings = null)
        {
            string json = new JObject { ["version"] = 1, ["wood"] = new JObject { ["regions"] = new JArray(wood) } }.ToString();
            Assert.IsTrue(Area1WildsRules.TryRead(new Dictionary<string, JObject>(), json, out Area1WildsRules rules, out string problem, warnings), problem);
            return rules.Woods.SingleOrDefault();
        }

        private static Area1WoodRules Project()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.That(warnings.Where(w => w.StartsWith("wood")), Is.Empty);
            Assert.IsNotNull(rules.TheWood);
            return rules.TheWood;
        }

        private static WolfMeadowParts Parts()
        {
            Assert.IsTrue(WolfMeadowParts.TryLoad(out WolfMeadowParts parts, out string problem), problem);
            return parts;
        }

        private static List<Area1WoodRules.Tree> Plan(Area1WoodRules w, float height = 5f) => w.Plan(_ => height, _ => 0f, _ => true, Enumerable.Empty<Vector2>());

        [Test]
        public void OutsideThePatch_NothingChanges()
        {
            Area1WoodRules w = Read(JObject.Parse(SMALL));
            for (float x = -20f; x <= 80f; x += 1.7f)
                for (float z = -20f; z <= 80f; z += 1.7f)
                {
                    var p = new Vector2(x, z);
                    if (w.InPatch(p)) continue;
                    Assert.AreEqual(12.3f, w.Height(p, 12.3f), 0f, $"height {p}");
                    Assert.AreEqual((0f, 0f, 0f, 0f), w.Paint(p, 60f, FAR), $"paint {p}");
                    for (int k = 0; k < (int)Cover.Count; k++) Assert.AreEqual(0, w.Undergrowth((Cover)k, p, 5f, 0f, FAR, 3), $"{(Cover)k} {p}");
                }
            Assert.That(Plan(w).All(t => w.InPatch(t.At)));
        }

        [Test]
        public void Trees_AreTheSameEveryRun_AndKeepOffWhatMustStayOpen()
        {
            Area1WoodRules w = Read(JObject.Parse(SMALL));
            List<Area1WoodRules.Tree> a = Plan(w), b = Plan(w);
            Assert.Greater(a.Count, 15);
            CollectionAssert.AreEqual(a, b);
            foreach (Area1WoodRules.Tree t in a)
            {
                Assert.GreaterOrEqual(Vector2.Distance(t.At, new Vector2(30f, 30f)), 12f, "the bowl");
                Assert.GreaterOrEqual(Vector2.Distance(t.At, new Vector2(46f, 30f)), 5f, "the shelf");
                Assert.IsFalse(Mathf.Abs(t.At.x - 30f) < 3f && t.At.y > 40f, $"the view lane, {t.At}");
            }
            Assert.That(a.All(t => t.Model != "Fir"), "low ground takes the low stand");
            Assert.That(Plan(w, 20f).All(t => t.Model == "Fir"), "high ground the high one");
            Assert.IsEmpty(w.Plan(_ => 5f, _ => 0f, _ => false, Enumerable.Empty<Vector2>()), "nowhere allowed, nothing planted");
        }

        [Test]
        public void Den_OnlyCuts_AndTheGroundIsUntouchedPastItsEase()
        {
            Area1WoodRules w = Read(JObject.Parse(SMALL));
            Assert.AreEqual(3f, w.Height(new Vector2(50f, 30f), 6f), 1e-3f, "the floor");
            Assert.AreEqual(2f, w.Height(new Vector2(50f, 30f), 2f), 1e-3f, "lower ground is not filled");
            Assert.That(w.Height(new Vector2(53f, 30f), 6f), Is.GreaterThan(3f).And.LessThan(6f), "eased");
            Assert.AreEqual(6f, w.Height(new Vector2(54.5f, 30f), 6f), 1e-3f);
        }

        [Test]
        public void Undergrowth_StrawInTheBowl_LeavesUnderTrees_NothingOnTheTrailTheShelfOrTheRoad()
        {
            Area1WoodRules w = Read(JObject.Parse(SMALL));
            int Sum(Cover k, Vector2 at, float road = FAR) => Enumerable.Range(0, 100).Sum(i => w.Undergrowth(k, at + new Vector2(i % 10, i / 10) * 0.2f, 5f, 0f, road, i));
            var bowl = new Vector2(30f, 24f);
            Assert.Greater(Sum(Cover.Straw, bowl), 150, "thick straw");
            Assert.AreEqual(0, Sum(Cover.FernGreen, bowl), "no fern in it");
            Assert.Greater(Sum(Cover.Litter, new Vector2(8f, 8f)), 40, "leaves in the wood");
            Assert.AreEqual(0, Sum(Cover.Litter, new Vector2(8f, 8f), 1f), "none on a road");
            for (int k = 0; k < (int)Cover.Count; k++)
                for (int i = 0; i < 20; i++)
                {
                    Assert.AreEqual(0, w.Undergrowth((Cover)k, new Vector2(20f, 30f), 5f, 0f, FAR, i), "the drag mark");
                    Assert.AreEqual(0, w.Undergrowth((Cover)k, new Vector2(46f, 31f), 5f, 0f, FAR, i), "the trodden shelf");
                    Assert.AreEqual(0, w.Undergrowth((Cover)k, new Vector2(8f, 8f), 5f, 70f, FAR, i), "a cliff");
                }
        }

        [Test]
        public void Paint_WetMudOnTheTrail_RockOnSteepGround()
        {
            Area1WoodRules w = Read(JObject.Parse(SMALL));
            Assert.Greater(w.Paint(new Vector2(20f, 30f), 0f, FAR).wet, 0.9f);
            Assert.AreEqual(0f, w.Paint(new Vector2(20f, 34f), 0f, FAR).wet, 1e-3f);
            Assert.AreEqual(1f, w.Paint(new Vector2(20f, 20f), 45f, FAR).rock, 1e-3f);
            Assert.AreEqual(0f, w.Paint(new Vector2(20f, 20f), 20f, FAR).rock, 1e-3f);
            Assert.AreEqual((0f, 0f, 0f, 0f), w.Paint(new Vector2(20f, 20f), 45f, 1f), "the road keeps its own paint");
        }

        [TestCase("outline[1]", "[Infinity, 0]", "'outline'")]
        [TestCase("outline[1]", "[90000, 0]", "'outline'")]
        [TestCase("edge", "\"wide\"", "'edge'")]
        [TestCase("spacing", "0.5", "'spacing'")]
        [TestCase("rock_slope", "[40, 30]", "'rock_slope'")]
        [TestCase("bowl.density", "400", "'bowl.density'")]
        [TestCase("bowl.at", "[30]", "'bowl.at'")]
        [TestCase("trail.points", "[[6, 30]]", "'trail.points'")]
        [TestCase("trail.points", "[6, 30, 48, 30]", "'trail.points'")]
        [TestCase("trail.points", "[[6, 30], null]", "'trail.points'")]
        [TestCase("trail.points", "[[6, 30], [6, 30]]", "'trail.points'")]
        [TestCase("trail", "[]", "'trail'")]
        [TestCase("den.x", "[48, 66]", "'den'")]
        [TestCase("den", "\"no\"", "'den'")]
        [TestCase("clear", "{}", "'clear'")]
        [TestCase("clear[1].radius", "-2", "'clear[1].radius'")]
        [TestCase("clear[1].at", "[NaN, 30]", "'clear[1].at'")]
        [TestCase("lanes[0].to", "[30, 60]", "'lanes[0].to'")]
        [TestCase("stands", "[]", "'stands'")]
        [TestCase("stands[0].centre", "\"Fir\"", "'stands[0].centre'")]
        [TestCase("stands[0].litter", "60", "'stands[0].litter'")]
        [TestCase("stands", "[{ \"id\": \"odd\", \"centre\": [\"A\"], \"count\": [3, 1], \"reach\": 4 }]", "odd")]
        public void MalformedBlock_LeavesTheValleysForest_WithOneWarningNamingTheField(string field, string value, string named)
        {
            JObject wood = JObject.Parse(SMALL);
            wood.SelectToken(field).Replace(JToken.Parse(value));
            var warnings = new List<string>();
            Assert.IsNull(Read(wood, warnings));
            Assert.AreEqual(1, warnings.Count, string.Join(" | ", warnings));
            StringAssert.Contains(named, warnings[0]);
        }

        [Test]
        public void ABlockOfTheWrongKind_LeavesTheRestOfTheWildsStanding()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryRead(new Dictionary<string, JObject>(), @"{ ""version"": 1, ""wood"": [] }", out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.IsEmpty(rules.Woods);
            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("'wood'", warnings[0]);
        }

        [Test]
        public void Clears_AreTrodden_WithoutADenToo()
        {
            JObject json = JObject.Parse(SMALL);
            json.Remove("den");
            Area1WoodRules w = Read(json);
            Assert.AreEqual(0.95f, w.Paint(new Vector2(46f, 32f), 0f, FAR).trodden, 1e-3f);
        }

        [Test]
        public void EveryNthGroupOfAStand_GetsItsLogOrBoulder()
        {
            JObject json = JObject.Parse(SMALL);
            json["stands"][1]["extra"] = new JArray("Wood_Boulder_A");
            json["stands"][1]["extra_every"] = 1;
            int each = Plan(Read(json)).Count(t => t.Model == "Wood_Boulder_A");
            json["stands"][1]["extra_every"] = 3;
            int third = Plan(Read(json)).Count(t => t.Model == "Wood_Boulder_A");
            Assert.Greater(each, 10);
            Assert.That(third, Is.InRange(each / 5, each / 2));
        }

        [Test]
        public void Planter_KnowsItsOwnUndergrowth_FromSomeoneElsesDetails()
        {
            DetailPrototype Of(string path) => new DetailPrototype { prototype = AssetDatabase.LoadAssetAtPath<GameObject>(path) };
            Assert.IsTrue(Area1WoodPlanter.Owns(new DetailPrototype[0]));
            Assert.IsTrue(Area1WoodPlanter.Owns(new[] { Of(Area1WoodPlanter.DETAILS + "Under_Moss.prefab") }));
            Assert.IsFalse(Area1WoodPlanter.Owns(new[] { Of(Area1WoodPlanter.TREES + "Wood_Log_01.prefab") }));
            Assert.IsFalse(Area1WoodPlanter.Owns(new[] { new DetailPrototype() }));
        }

        [Test]
        public void Planter_NamesAMissingModel()
        {
            JObject json = JObject.Parse(SMALL);   // "Fir", "Beech" and "Birch" are no models of the project
            Assert.IsFalse(Area1WoodPlanter.TryLoad(Read(json), out _, out string problem));
            StringAssert.Contains("Birch.prefab", problem);
            Assert.IsTrue(Area1WoodPlanter.TryLoad(Project(), out _, out problem), problem);
        }

        [Test]
        public void Project_TheLiveForest_HoldsWhatEachGroundAsksFor()
        {
            // The terrain as the last run left it: every kind of tree the stands name for low, middle and high ground stands somewhere.
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
            string[] names = data.treePrototypes.Select(p => p.prefab.name).ToArray();
            Dictionary<string, int> kinds = data.treeInstances.GroupBy(t => names[t.prototypeIndex].Split('_') is string[] s && s[0] == "Wood" ? s[1] : "").ToDictionary(g => g.Key, g => g.Count());
            foreach ((string kind, int least) in new[] { ("Fir", 30), ("Beech", 40), ("Dead", 4), ("Stump", 2), ("Log", 4), ("Boulder", 4) })
                Assert.GreaterOrEqual(kinds.TryGetValue(kind, out int n) ? n : 0, least, kind);
        }

        [Test]
        public void NoBlock_NoForest_NoWarning()
        {
            var warnings = new List<string>();
            Assert.IsTrue(Area1WildsRules.TryRead(new Dictionary<string, JObject>(), @"{ ""version"": 1 }", out Area1WildsRules rules, out string problem, warnings), problem);
            Assert.IsEmpty(rules.Woods);
            Assert.IsEmpty(warnings);
        }

        [Test]
        public void Project_PatchHoldsTheAgreedOpenGround()
        {
            Area1WoodRules w = Project();
            List<Area1WoodRules.Tree> trees = Plan(w, 2f).Concat(Plan(w, 8f)).ToList();
            Assert.That(trees.All(t => Vector2.Distance(t.At, new Vector2(63f, -126f)) >= 14f), "the bowl, 14 m round");
            foreach (Vector2 seen in new[] { new Vector2(73f, -134f), new Vector2(67f, -115f) })   // the old beech and the bowl, from where the player leaves the road
                Assert.That(trees.All(t => Off(t.At, new Vector2(80f, -98f), seen) >= 2.5f), $"the view to {seen}");
            Assert.AreEqual(5f, w.Height(new Vector2(87f, -131.5f), 7f), 1e-3f, "the den's floor");
            Assert.Less(w.TrailDistance(new Vector2(43f, -126f)), 0.5f, "the trail starts at the broken fence");
            Assert.Greater(w.Paint(new Vector2(47f, -125.4f), 0f, FAR).wet, 0.9f, "churned mud right from the farm's side");
            Assert.Less(w.TrailDistance(new Vector2(85f, -130.6f)), 1f, "and ends at the den");
            Vector2[] plants = w.Clears.Where(c => c.Id.StartsWith("healing plant")).Select(c => c.At).ToArray();
            Assert.AreEqual(4, plants.Length);
            foreach (Vector2 plant in plants)
                for (int i = 0; i < 20; i++) Assert.AreEqual(0, w.Undergrowth(Cover.Straw, plant, 1f, 0f, FAR, i), "a healing plant can be seen in the straw");
            string[] missing = w.Models().Where(m => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Environment/Wilds/Trees/{m}.prefab") == null).ToArray();
            Assert.IsEmpty(missing);
        }

        [Test]
        public void Project_Undergrowth_HasNoCollider_AndAMeshOnItsRoot()
        {
            foreach (string name in new[] { "LeafLitter", "Moss", "Straw", "FernGreen", "FernBrown", "Needles" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Environment/Wilds/Undergrowth/Under_{name}.prefab");
                Assert.IsNotNull(prefab, name);
                Assert.IsNotNull(prefab.GetComponent<MeshFilter>().sharedMesh, name);
                Assert.AreEqual("Game/Undergrowth", prefab.GetComponent<MeshRenderer>().sharedMaterial.shader.name, name);
                Assert.IsTrue(prefab.GetComponent<MeshRenderer>().sharedMaterial.enableInstancing, name);
                Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true), name);
                // What keeps the undergrowth under 2 ms a frame: no depth pass; standing plants cast no shadow and are lit per vertex.
                Material material = prefab.GetComponent<MeshRenderer>().sharedMaterial;
                bool flat = name == "LeafLitter" || name == "Moss" || name == "Needles";
                Assert.IsFalse(material.GetShaderPassEnabled("DepthNormals"), name);
                Assert.AreEqual(!flat, material.IsKeywordEnabled("_VERTEX_LIGHT"), name);
                Assert.IsTrue(flat ? prefab.GetComponent<MeshRenderer>().shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off : !material.GetShaderPassEnabled("ShadowCaster"), name);
            }
        }

        [Test]
        public void Project_Pieces_FollowTheTrail_FromThePackToTheDen()
        {
            WolfMeadowParts parts = Parts();
            Area1WoodRules w = Project();
            WolfMeadowParts.Piece Piece(string name) => parts.Pieces.Single(p => p.Name == name);
            Assert.AreEqual(w.DenFloor, Piece("Den").Y, 1e-3f, "the den stands on the floor cut for it");
            Assert.Less(Vector2.Distance(Piece("OldBeech").At, w.Clears.Single(c => c.Id == "old beech").At), 0.1f);
            Assert.Less(Vector2.Distance(Piece("Cairn").At, w.Clears.Single(c => c.Id == "cairn").At), 0.1f);
            Assert.Less(Piece("Pack").At.x, Piece("Body").At.x, "the pack comes first");
            Assert.Less(Piece("Body").At.x, Piece("Den").At.x);
            foreach (string name in new[] { "Pack", "Body", "Den" }) Assert.Less(w.TrailDistance(Piece(name).At), 2.5f, name);
            foreach (WolfMeadowParts.Piece p in parts.Pieces.Where(p => p.Name.StartsWith("Hair_"))) Assert.Less(w.TrailDistance(p.At), 1.5f, p.Name);
            foreach (WolfMeadowParts.Piece p in parts.Pieces.Where(p => p.Name.StartsWith("Bones_"))) Assert.Less(Vector2.Distance(p.At, new Vector2(83.5f, -129f)), 5f, p.Name);
            foreach (WolfMeadowParts.Piece p in parts.Pieces.Where(p => p.Name != "Den")) Assert.IsTrue(w.InPatch(p.At) || p.Name == "Hair_0", p.Name);
            // The way into the shelf stays free: nothing that collides stands on the trail before the den's mouth.
            foreach (WolfMeadowParts.Piece p in parts.Pieces.Where(p => p.Name != "Den" && (p.Props.Count > 0 || p.Meshes.Any(m => m.Collider != "none"))))
                Assert.Greater(w.TrailDistance(p.At), 2f, p.Name);
        }

        [Test]
        public void Project_PartsFile_MatchesTheModels_AndTheBudget()
        {
            WolfMeadowParts parts = Parts();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(WolfMeadowParts.MODEL);
            Assert.IsNotNull(model);
            foreach (KeyValuePair<string, int> t in parts.MeshTriangles)
            {
                MeshFilter filter = WolfMeadowParts.OWN_MODELS.TryGetValue(t.Key, out string own)
                    ? AssetDatabase.LoadAssetAtPath<GameObject>(own)?.GetComponentInChildren<MeshFilter>() : model.transform.Find(t.Key)?.GetComponent<MeshFilter>();
                Assert.IsNotNull(filter, t.Key);
                Assert.AreEqual(t.Value, Triangles(filter.sharedMesh), t.Key);
            }
            int total = 0;
            foreach (WolfMeadowParts.Piece p in parts.Pieces)
            {
                total += p.Meshes.Sum(m => parts.MeshTriangles[m.Name]);
                foreach (WolfMeadowParts.Prop prop in p.Props)
                {
                    GameObject prefab = Prefab(prop.Prefab);
                    Assert.IsNotNull(prefab, prop.Prefab);
                    total += prefab.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers.Where(r => r != null).Sum(r => Triangles(r.GetComponent<MeshFilter>().sharedMesh));
                }
            }
            Assert.LessOrEqual(total, BUDGET);
        }

        [Test]
        public void Project_Calf_LiesBetweenTheWolves_InNobodysWay()
        {
            WolfMeadowParts parts = Parts();
            WolfMeadowParts.Piece calf = parts.Pieces.Single(p => p.Name == "Calf");
            Assert.IsEmpty(calf.Props);
            WolfMeadowParts.MeshRef mesh = calf.Meshes.Single();
            Assert.AreEqual(WolfMeadowParts.CALF, mesh.Name);
            Assert.AreEqual("none", mesh.Collider, "nobody is stopped by it");
            Assert.AreEqual("ignore", mesh.Bake, "nor walks round it");
            Assert.LessOrEqual(parts.MeshTriangles[mesh.Name], 3000);
            // MeadowWolves in StartingTown: where the two rest. A wolf lying down reaches 1.2 m, the calf 0.65 m.
            foreach (Vector2 wolf in new[] { new Vector2(81.8f, -126.6f), new Vector2(83.4f, -130.6f) }) Assert.Greater(Vector2.Distance(calf.At, wolf), 2f, $"{wolf}");
            Assert.Less(Vector2.Distance(calf.At, new Vector2(82.6f, -128.6f)), 1.5f, "between them, on the shelf");
            Assert.Greater(Project().TrailDistance(calf.At), 1f, "its middle is off the drag mark");
            foreach (WolfMeadowParts.Piece bones in parts.Pieces.Where(p => p.Name.StartsWith("Bones_"))) Assert.Greater(Vector2.Distance(calf.At, bones.At), 1.5f, bones.Name);
            // The den's left boulder reaches 1.3 m from its middle.
            WolfMeadowParts.Piece den = parts.Pieces.Single(p => p.Name == "Den");
            Vector3 boulder = den.Props.Single(p => p.Prefab == "SM_bigRockB_a1").At;
            Assert.Greater(Vector2.Distance(calf.At, den.At + new Vector2(boulder.x, boulder.z)), 1.95f, "not inside the boulder");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(WolfMeadowParts.OWN_MODELS[WolfMeadowParts.CALF]);
            Assert.IsNotNull(model, WolfMeadowParts.OWN_MODELS[WolfMeadowParts.CALF]);
            Vector3 size = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
            Assert.That(size.z, Is.InRange(0.9f, 1.3f), "a small calf, muzzle to rump");
            Assert.Less(size.y, 0.4f, "lying flat");
        }

        [Test]
        public void AMissingOwnModel_LeavesOutItsPieceOnly_AMissingSharedModelStopsTheMeadow()
        {
            WolfMeadowParts parts = Parts();
            foreach (KeyValuePair<string, string> own in WolfMeadowParts.OWN_MODELS)
            {
                var meshes = new Dictionary<string, (Mesh mesh, Material[] materials)>();
                var missing = new List<string>();
                Assert.IsTrue(Area1WolfMeadow.Models(parts, meshes, missing, out string problem, p => p == own.Value ? null : AssetDatabase.LoadAssetAtPath<GameObject>(p)), problem);
                CollectionAssert.AreEqual(new[] { own.Value }, missing);
                Assert.IsFalse(meshes.ContainsKey(own.Key));
                Assert.AreEqual(parts.Pieces.SelectMany(p => p.Meshes).Select(m => m.Name).Distinct().Count() - 1, meshes.Count, "everything else stands");
            }
            Assert.IsFalse(Area1WolfMeadow.Models(parts, new Dictionary<string, (Mesh mesh, Material[] materials)>(), new List<string>(), out string shared,
                p => p == WolfMeadowParts.MODEL ? null : AssetDatabase.LoadAssetAtPath<GameObject>(p)));
            Assert.AreEqual(WolfMeadowParts.MODEL, shared);
        }

        [Test]
        public void AnOwnModelWithoutItsProjectMaterial_LeavesOutItsPieceOnly()
        {
            string path = WolfMeadowParts.OWN_MODELS[WolfMeadowParts.CALF];
            GameObject odd = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Nobody_Knows" };
            try
            {
                odd.GetComponent<MeshRenderer>().sharedMaterial = material;
                var meshes = new Dictionary<string, (Mesh mesh, Material[] materials)>();
                var missing = new List<string>();
                Assert.IsTrue(Area1WolfMeadow.Models(Parts(), meshes, missing, out string problem, p => p == path ? odd : AssetDatabase.LoadAssetAtPath<GameObject>(p)), problem);
                Assert.IsFalse(meshes.ContainsKey(WolfMeadowParts.CALF));
                StringAssert.Contains("Nobody_Knows", missing.Single());
                StringAssert.Contains(path, missing.Single());
            }
            finally
            {
                Object.DestroyImmediate(odd);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void PartsFile_RefusesWhatItCannotRead_WithoutThrowing()
        {
            const string GOOD = @"{ ""version"": 1, ""triangles"": { ""A"": 1 }, ""boxes"": {}, ""pieces"": [{ ""name"": ""P"", ""x"": 0, ""z"": 0, ""yaw"": 0, ""y"": 0, ""seat"": ""ground"",
                ""meshes"": [{ ""name"": ""A"", ""bake"": ""ignore"", ""collider"": ""none"" }] }] }";
            Assert.IsTrue(WolfMeadowParts.TryRead(GOOD, out _, out string problem), problem);
            foreach ((string from, string to) in new[]
            {
                ("\"version\": 1", "\"version\": 2"), ("\"ground\"", "\"air\""), ("\"name\": \"A\"", "\"name\": \"B\""), ("\"ignore\"", "\"walk\""),
                ("\"none\"", "\"box\""), ("\"name\": \"P\"", "\"name\": \"\""), ("\"x\": 0", "\"x\": \"west\""), (GOOD, ""), (GOOD, "[]"), ("\"meshes\"", "\"others\""),
            })
            {
                Assert.IsFalse(WolfMeadowParts.TryRead(GOOD.Replace(from, to), out WolfMeadowParts parts, out problem), to);
                Assert.IsNull(parts);
                Assert.IsNotEmpty(problem);
            }
            Assert.IsFalse(WolfMeadowParts.TryRead(null, out _, out _));
        }

        private static float Off(Vector2 p, Vector2 a, Vector2 b) => Vector2.Distance(p, a + (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude));

        private static GameObject Prefab(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/Hivemind", "Assets/_Game/Art/Environment/Wilds/Trees" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        private static int Triangles(Mesh mesh)
        {
            long n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i);
            return (int)(n / 3);
        }
    }
}
