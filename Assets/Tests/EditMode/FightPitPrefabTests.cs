using System.Collections.Generic;
using System.IO;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The contract the game relies on in the generated fight pit prefab (Tools/World/Build Fight Pit Prefab), with every
    /// piece where the model script put it (not a hand-moved layout): the gateway is high and wide enough, the way down and
    /// the pit's floor stay empty, the ledge is one walk surface round both halves, the walk round the pit is clear, the
    /// fires and the lantern are night lights, the dig only lowers the pit's own samples, and every piece is one object.
    /// </summary>
    public class FightPitPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/FightPit/FightPit.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/fight pit/FightPit.json";
        private const float CLEAR_FLOOR = 5.5f;   // the fight's floor: 11 m across
        private const float STEP = 0.3f;          // the player's stepOffset
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private FightPitBuilder.Facts _facts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Fight Pit Prefab");
            Assert.IsTrue(FightPitBuilder.TryRead(Parts(), out _facts, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(PARTS));

        /// <summary>A world point of the build brief, where the test's instance has it.</summary>
        private Vector3 At(float x, float y, float z) => _instance.transform.TransformPoint(new Vector3(x - _facts.Centre.x, y, z - _facts.Centre.y));

        private static string PathOf(Transform part) => part.parent == null ? part.name : $"{PathOf(part.parent)}/{part.name}";

        private void AssertClear(Vector3 from, Vector3 to, float radius, string what)
        {
            foreach (Collider hit in Physics.OverlapCapsule(from, to, radius, ~0, QueryTriggerInteraction.Ignore))
                if (hit.transform.IsChildOf(_instance.transform)) Assert.Fail($"'{PathOf(hit.transform)}' stands in {what}");
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(FightPitBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no version", p => p.Remove("version")),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a short anchor", p => p["anchors"]["floor"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FightPitBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void ScriptAndDig_AgreeOnThePitsPlaceAndFloor()
        {
            float[] floor = _facts.Anchor("floor");   // world x, z, y, the lining's radius
            Assert.AreEqual(FightPitBuilder.Centre, new Vector2(floor[0], floor[1]));
            Assert.AreEqual(FightPitBuilder.FLOOR_Y, floor[2], 0.001f);
            Assert.Greater(FightPitBuilder.DIG_RADIUS, floor[3] + 0.5f, "the floor is dug past the lining's face");
            Assert.Greater(_facts.Anchor("ledge")[2], FightPitBuilder.DIG_RADIUS, "the ledge covers the edge of the dig");
        }

        [TestCase(0f, 0f, 3f, FightPitBuilder.FLOOR_Y)]          // inside: lowered
        [TestCase(0f, 0f, -1.5f, -1.5f)]                         // never raised
        [TestCase(7.5f, 0f, 3f, 3f)]                             // outside the dig
        [TestCase(0f, 6.5f, 0.2f, 0.2f)]                         // the way in keeps its slope
        [TestCase(0f, -6f, 2f, 2f)]                              // the ground under the south rocks stays
        public void Dig_LowersOnlyThePitsOwnSamples(float dx, float dz, float height, float expected)
        {
            Assert.AreEqual(expected, FightPitBuilder.Dug(FightPitBuilder.Centre.x + dx, FightPitBuilder.Centre.y + dz, height), 0.0001f);
        }

        [Test]
        public void Gateway_IsHighAndWideEnough_AndTheWayDownIsClear()
        {
            float[] gate = _facts.Anchor("gate");   // post x, post x, z, the lintel's underside
            float middle = (gate[0] + gate[1]) * 0.5f;
            Assert.GreaterOrEqual(gate[1] - gate[0] - 0.4f, 2.3f, "between the posts");
            // a walker of 0.45 m radius from the crowd's ground down to the floor, over ground that falls from 0.55 to -0.83
            foreach ((float z, float ground) in new[] { (35f, 0.5f), (34f, 0.56f), (33f, 0.6f), (32f, 0.3f), (31f, -0.2f), (30f, -0.6f), (29f, -0.8f) })
                foreach (float x in new[] { -0.6f, 0f, 0.7f })   // the open leaf stands along the west side
                    AssertClear(At(middle + x, ground + 0.6f, z), At(middle + x, ground + 1.7f, z), 0.45f, $"the way in at ({middle + x}, {z})");
        }

        /// <summary>No invisible walls: what stops the player reaches no higher than what they see there.</summary>
        [Test]
        public void EveryCollider_StandsBehindSomethingVisible()
        {
            int checkedBoxes = 0;
            foreach (Transform piece in _instance.transform.Find("Pieces"))
            {
                var points = new List<Vector3>();
                foreach (MeshFilter mesh in piece.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 vertex in mesh.sharedMesh.vertices) points.Add(mesh.transform.TransformPoint(vertex));
                foreach (BoxCollider box in piece.GetComponentsInChildren<BoxCollider>())
                {
                    if (box.name.EndsWith("_Walk")) continue;   // floors, whose decks are visible
                    Vector3 half = box.size * 0.5f;
                    float seen = float.NegativeInfinity;
                    foreach (Vector3 point in points)
                    {
                        Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
                        if (Mathf.Abs(local.x) < half.x + 0.12f && Mathf.Abs(local.z) < half.z + 0.12f) seen = Mathf.Max(seen, local.y);
                    }
                    Assert.Less(half.y - seen, 0.2f, $"'{PathOf(box.transform)}' stands over anything visible");
                    checkedBoxes++;
                }
            }
            Assert.Greater(checkedBoxes, 30);
        }

        [Test]
        public void PitFloor_IsEmpty()
        {
            for (int ring = 0; ring <= 5; ring++)
                for (int a = 0; a < 360; a += 15)
                {
                    var flat = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * ring;
                    Vector3 low = At(_facts.Centre.x + flat.x, FightPitBuilder.FLOOR_Y + 0.55f, _facts.Centre.y + flat.y);
                    AssertClear(low, low + Vector3.up * 1.2f, CLEAR_FLOOR - 5f, $"the pit's floor ({flat})");
                }
        }

        [Test]
        public void Ledge_IsAWalkSurfaceRoundBothHalves_AndTheWalkRoundThePitIsClear()
        {
            float[] ledge = _facts.Anchor("ledge");   // its top, the lining's face, its outer edge
            foreach (string half in new[] { "Lining_E", "Lining_W" })
            {
                Transform piece = _instance.transform.Find("Pieces/" + half);
                int bays = 0;
                foreach (Transform box in piece)
                {
                    if (!box.name.EndsWith("_Walk")) continue;
                    bays++;
                    Assert.AreEqual(ledge[0], box.position.y + box.localScale.y * 0.5f - Away.y, 0.01f, $"{half}/{box.name}");
                }
                Assert.AreEqual(8, bays, half);
            }
            var walk = new[] { new Vector2(53f, 35.4f), new Vector2(55.6f, 35.2f), new Vector2(56.6f, 34.2f), new Vector2(59f, 32.6f), new Vector2(60.8f, 31f), new Vector2(61.9f, 29f), new Vector2(62.3f, 26f), new Vector2(62.8f, 22.5f), new Vector2(65f, 21.4f) };
            for (int i = 1; i < walk.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.1f)
                {
                    Vector2 p = Vector2.Lerp(walk[i - 1], walk[i], t);
                    AssertClear(At(p.x, 0f, p.y), At(p.x, 3f, p.y), 0.6f, $"the walk round the pit ({p})");
                }
        }

        [Test]
        public void WashingSteps_AreLowerThanAStep()
        {
            Transform steps = _instance.transform.Find("Pieces/WashSteps");
            var tops = new List<float>();
            foreach (Transform box in steps)
                if (box.name.EndsWith("_Walk")) tops.Add(box.position.y + box.localScale.y * 0.5f);
            Assert.AreEqual(8, tops.Count);
            for (int i = 1; i < tops.Count; i++) Assert.LessOrEqual(Mathf.Abs(tops[i] - tops[i - 1]), STEP, $"step {i}");
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            var lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(4, lights.Length, "three fires and the betting table's lantern");
            foreach (Light light in lights)
            {
                Assert.IsFalse(light.enabled, light.transform.parent.name + " is lit by day");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), light.transform.parent.name);
            }
            foreach (string piece in new[] { "FireBasket_W", "FireBasket_E", "CrowdFire" })
            {
                Transform flames = _instance.transform.Find($"Pieces/{piece}/Fire/Flames");
                Assert.IsNotNull(flames, piece);
                Assert.IsNotNull(flames.GetComponent<FireEffect>(), piece + "'s flames don't follow its light");
            }
            Assert.IsNotNull(_instance.transform.Find("Pieces/BettingTable/Lantern"));
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            // The test assembly does not reference Unity.AI.Navigation: the modifiers are read by name.
            Transform pieces = _instance.transform.Find("Pieces");
            Assert.AreEqual(1, _instance.transform.childCount, "everything is under Pieces");
            var listed = (JArray)Parts()["pieces"];
            Assert.AreEqual(listed.Count, pieces.childCount);
            foreach (JToken token in listed)
            {
                string name = (string)token["name"];
                Transform piece = pieces.Find(name);
                Assert.IsNotNull(piece, name);
                var at = new Vector3((float)token["position"][0], (float)token["position"][1], (float)token["position"][2]);
                Assert.Less(Vector3.Distance(at, piece.localPosition), 0.001f, name + " position");
                foreach (JToken meshToken in token["meshes"])
                {
                    string part = (string)meshToken["part"], nav = (string)meshToken["nav"];
                    Transform mesh = piece.Find(part);
                    Assert.IsNotNull(mesh, $"{name} has no mesh '{part}'");
                    Assert.AreEqual(Vector3.zero, mesh.localPosition, $"{name}/{part}: modelled round the piece's own origin");
                    Component modifier = mesh.GetComponent("NavMeshModifier");
                    if (nav == "walk")
                    {
                        Assert.IsNull(modifier, $"{name}/{part}");
                        continue;
                    }
                    Assert.IsNotNull(modifier, $"{name}/{part}");
                    var so = new SerializedObject(modifier);
                    if (nav == "notWalkable") Assert.AreEqual(1, so.FindProperty("m_Area").intValue, $"{name}/{part} is Not Walkable");
                    else Assert.IsTrue(so.FindProperty("m_IgnoreFromBuild").boolValue, $"{name}/{part} is left out of the bake");
                }
                Assert.GreaterOrEqual(piece.GetComponentsInChildren<BoxCollider>(true).Length, 1, name + " has no collider");
            }
        }
    }
}
