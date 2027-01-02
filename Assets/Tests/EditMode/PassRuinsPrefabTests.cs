using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The pass ruins' prefab against its parts file: pieces where the script put them, what a bake may walk on, clear doors, no gap in the
    /// windows, plants and trees as agreed, and parts files that are refused when malformed. The layout is the script's, not one moved by hand.
    /// </summary>
    public class PassRuinsPrefabTests
    {
        private JObject _parts;
        private GameObject _ruins;

        [OneTimeSetUp]
        public void Load()
        {
            _parts = JObject.Parse(File.ReadAllText(PassRuinsBuilder.PARTS_PATH));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PassRuinsBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, "the prefab is built");
            _ruins = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void Clear() => Object.DestroyImmediate(_ruins);

        private static Vector3 Vector(JToken v) => new Vector3((float)v[0], (float)v[1], (float)v[2]);

        private Transform Piece(string name) => _ruins.transform.Find("Pieces/" + name);

        [Test]
        public void PartsFile_IsRead() => Assert.IsTrue(PassRuinsBuilder.TryRead(_parts, out string problem), problem);

        [TestCase("pieces")]
        [TestCase("trees")]
        [TestCase("plants")]
        [TestCase("lights")]
        [TestCase("rooms")]
        [TestCase("spots")]
        [TestCase("ways")]
        [TestCase("rock")]
        [TestCase("version")]
        public void PartsFile_WithoutAList_IsRefused(string list)
        {
            var broken = (JObject)_parts.DeepClone();
            broken.Remove(list);
            Assert.IsFalse(PassRuinsBuilder.TryRead(broken, out string problem));
            StringAssert.Contains(list == "spots" ? "spot" : list, problem);
        }

        [Test]
        public void Rooms_HaveNoGrassOfTheTerrainInThem()
        {
            var ground = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/MountainPassTerrain.asset");
            float cell = ground.size.x / ground.detailResolution;
            for (int layer = 0; layer < ground.detailPrototypes.Length; layer++)
                foreach (JProperty room in ((JObject)_parts["rooms"]).Properties())
                {
                    JToken r = room.Value;      // the pass's terrain starts at x -1500, z -500
                    int x0 = Mathf.FloorToInt(((float)r[0] + 1500f) / cell), x1 = Mathf.FloorToInt(((float)r[1] + 1500f) / cell), z0 = Mathf.FloorToInt(((float)r[2] + 500f) / cell), z1 = Mathf.FloorToInt(((float)r[3] + 500f) / cell);
                    int sum = ground.GetDetailLayer(x0, z0, x1 - x0 + 1, z1 - z0 + 1, layer).Cast<int>().Sum();
                    Assert.AreEqual(0, sum, $"{room.Name}, {ground.detailPrototypes[layer].prototype?.name}");
                }
        }

        [Test]
        public void PartsFile_Malformed_IsRefusedWithoutAThrow()
        {
            Assert.IsFalse(PassRuinsBuilder.TryRead(null, out _));
            foreach (System.Action<JObject> harm in new System.Action<JObject>[]
                     {
                         p => p["plants"][0]["position"] = "here", p => p["plants"][0] = 3, p => p["trees"][0]["piece"] = "Nobody", p => p["trees"][0]["scale"] = null,
                         p => p["rooms"]["Hall"] = new JArray(1, 2), p => p["lights"][0]["room"] = "Attic", p => p["spots"]["Den"] = new JArray(1, 2, 3), p => p["ways"]["in"] = new JArray(1, 2, 3), p => p["rock"] = new JArray(1, 2, 3), p => p["trees"][0]["scale"] = 0,
                         p => p["rooms"]["Hall"] = new JArray(-668, -678, 57, 68, 64), p => p["pieces"][0]["goods"] = new JArray(1),
                     })
            {
                var broken = (JObject)_parts.DeepClone();
                harm(broken);
                Assert.IsFalse(PassRuinsBuilder.TryRead(broken, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }

        [Test]
        public void Pieces_StandWhereTheScriptPutThem_WithTheirOwnMeshes()
        {
            Assert.AreEqual(_parts["pieces"].Count(), _ruins.transform.Find("Pieces").childCount);
            foreach (JToken piece in _parts["pieces"])
            {
                Transform built = Piece((string)piece["name"]);
                Assert.IsNotNull(built, (string)piece["name"]);
                Assert.Less(Vector3.Distance(Vector(piece["position"]), built.position), 0.001f, built.name);
                foreach (JToken mesh in piece["meshes"])
                {
                    var part = (string)mesh["part"];
                    Transform child = built.Find(part);
                    Assert.IsNotNull(child, $"{built.name}/{part}");
                    if (part == "Solid")
                    {
                        Assert.IsNotNull(child.GetComponent<MeshCollider>(), $"{built.name}: body");
                        Assert.IsNull(child.GetComponent<MeshRenderer>(), $"{built.name}: a body is never drawn");
                        continue;
                    }
                    Assert.IsTrue(child.GetComponent<MeshRenderer>().sharedMaterials.All(m => m != null), $"{built.name}/{part}: materials");
                    var nav = child.GetComponent<NavMeshModifier>();
                    if (part.EndsWith("Far")) Assert.IsTrue(nav != null && nav.ignoreFromBuild, $"{built.name}/{part}: no bake sees a far copy");
                    else if ((string)mesh["nav"] == "notWalkable") Assert.IsTrue(nav != null && nav.overrideArea && nav.area == 1, $"{built.name}/{part}: not walkable");
                }
            }
        }

        [Test]
        public void Budget_TrianglesAndTrees()
        {
            Assert.LessOrEqual((int)_parts["total"], 75000);
            bool Woody(string plant) => plant.StartsWith("Wood_") || plant.StartsWith("Mountain_Larch") || plant == "Mountain_Shrub";
            Assert.LessOrEqual(_parts["plants"].Count(p => Woody((string)p["prefab"])) + _parts["trees"].Count(), 60, "trees and shrubs");
        }

        /// <summary>Every doorway is as wide and high as agreed, 1.8 by 2.4 m at the least, with nothing standing in it over a step's height.</summary>
        [Test]
        public void Doorways_AreWideAndHighEnough()
        {
            Assert.AreEqual(5, _parts["doorways"].Count());
            foreach (JToken door in _parts["doorways"])
            {
                float width = (float)door["width"], height = (float)door["height"];
                Assert.GreaterOrEqual(width, 1.8f, (string)door["name"]);
                Assert.GreaterOrEqual(height, 2.4f, (string)door["name"]);
                bool alongX = (string)door["along"] == "x";
                const float STEP = 0.3f, SLACK = 0.06f;
                Vector3 middle = Vector(door["position"]) + Vector3.up * ((height + STEP) * 0.5f);
                float across = width * 0.5f - SLACK, up = (height - STEP) * 0.5f - SLACK;
                Collider hit = Physics.OverlapBox(middle, alongX ? new Vector3(0.3f, up, across) : new Vector3(across, up, 0.3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(c => c.transform.IsChildOf(_ruins.transform));
                Assert.IsNull(hit, $"{door["name"]}: {(hit == null ? "" : hit.transform.parent.name)}");
            }
        }

        /// <summary>A body of the player's size goes along the whole way in, a step's height over the floor: what is lower he walks up.</summary>
        [TestCase("in")]
        [TestCase("west")]
        public void Ways_AreClear(string way)
        {
            Vector3[] points = _parts["ways"][way].Select(Vector).ToArray();
            for (int i = way == "in" ? 2 : 1; i < points.Length; i++)
                for (float d = 0f; d < (points[i] - points[i - 1]).magnitude; d += 0.25f)
                {
                    Vector3 at = Vector3.MoveTowards(points[i - 1], points[i], d);
                    Collider hit = Physics.OverlapCapsule(at + Vector3.up * 0.66f, at + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(c => c.transform.IsChildOf(_ruins.transform));
                    Assert.IsNull(hit, $"{way} at {at}: {(hit == null ? "" : hit.transform.parent.name)}");
                }
        }

        [Test]
        public void Windows_LetNobodyThrough()
        {
            foreach (JProperty window in ((JObject)_parts["windows"]).Properties())
            {
                float[] w = window.Value.Select(v => (float)v).ToArray();
                float z = (float)_parts["rooms"][window.Name][3] + 2.6f;      // through the wall and the front, not on to what hangs outside
                Transform front = Piece("Front"), room = Piece(window.Name);
                for (float x = w[0]; x <= w[1]; x += 0.05f)
                {
                    var from = new Vector3(x, (w[2] + w[3]) * 0.5f, (float)_parts["rooms"][window.Name][3] - 0.6f);
                    bool stopped = Physics.SphereCastAll(from, 0.22f, Vector3.forward, z - from.z, ~0, QueryTriggerInteraction.Ignore).Any(h => h.transform.IsChildOf(front) || h.transform.IsChildOf(room));
                    Assert.IsTrue(stopped, $"{window.Name}: a gap of 0.44 m at x {x:F2}");
                }
            }
        }

        [Test]
        public void Rooms_HaveAFloorAndTheirLook()
        {
            foreach (JProperty room in ((JObject)_parts["rooms"]).Properties())
            {
                float[] r = room.Value.Select(v => (float)v).ToArray();
                Transform look = _ruins.transform.Find("Daylight/" + room.Name);
                Assert.IsNotNull(look, room.Name);
                Assert.IsNotNull(look.GetComponent<InteriorDaylight>());
                Component volume = look.GetComponent("Volume");        // its assembly is not one the tests know
                Assert.IsNotNull(volume, room.Name);
                Assert.IsNotNull(new SerializedObject(volume).FindProperty("sharedProfile").objectReferenceValue, room.Name);
                Assert.IsTrue(look.GetComponentsInChildren<Light>(true).All(l => !l.enabled), "a light waits for the clock");
                int floor = 0, asked = 0;
                for (float x = Mathf.Max(r[0], -684f) + 0.6f; x < r[1] - 0.4f; x += 0.7f)
                    for (float z = r[2] + 0.5f; z < r[3] - 0.4f; z += 0.7f)
                    {
                        asked++;
                        if (Physics.RaycastAll(new Vector3(x, 61.9f, z), Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.transform.IsChildOf(_ruins.transform) && h.point.y > 59.9f)) floor++;
                    }
                Assert.AreEqual(asked, floor, room.Name + ": a floor everywhere");
            }
        }

        [Test]
        public void Beeches_StandInTheirRoots_AndNoBakeSeesThePlants()
        {
            foreach (JToken tree in _parts["trees"])
            {
                Transform stood = Piece((string)tree["piece"]).Find("Tree");
                Assert.IsNotNull(stood, (string)tree["piece"]);
                Assert.Less(Vector3.Distance(Vector(tree["position"]), stood.position), 0.001f);
                Assert.IsTrue(stood.GetComponent<NavMeshModifier>().ignoreFromBuild);
                Assert.IsTrue(stood.GetComponentInChildren<LODGroup>().GetLODs().SelectMany(l => l.renderers).All(r => r != null && r.gameObject.activeInHierarchy), "every copy it shows is there");
            }
            Transform plants = _ruins.transform.Find("Plants");
            Assert.AreEqual(_parts["plants"].Count(), plants.childCount);
            Assert.IsTrue(plants.GetComponent<NavMeshModifier>().ignoreFromBuild);
            Assert.IsTrue(plants.Cast<Transform>().All(p => p.GetComponentInChildren<LODGroup>() != null), "every plant goes with distance");
        }

        [Test]
        public void Chest_AndSleeper_AreFarFromTheOneOutside()
        {
            var at = new Dictionary<string, Vector3>();
            foreach (string spot in new[] { "Terrace", "Den", "Chest" }) at[spot] = Vector(_parts["spots"][spot]);
            Assert.Greater(Vector3.Distance(at["Terrace"], at["Den"]), 12f);
            Assert.Less(Vector3.Distance(at["Den"], at["Chest"]), 6f);
        }
    }
}
