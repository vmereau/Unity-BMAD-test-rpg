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
    /// The contract the game relies on in the generated fort side entrance prefab (Tools/World/Build Fort Side
    /// Entrance Prefab), with every piece where the model script put it: the crane stays under the fort's parapet
    /// and its load hangs over the yard, the foot path and the stage's west lane are free of the prefab's own
    /// colliders, the lights are night lights, every piece is one movable object and every kit rock is a child of
    /// its group. Sizes come from the model's parts file; a piece moved by hand in the scene is not what is tested.
    /// </summary>
    public class FortSideEntrancePrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/FortSideEntrance/FortSideEntrance.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Fort/models/fort side entrance/FortSideEntrance.json";
        private const int BUDGET = 100000;   // triangles, model and kit rocks together (agreed on 2026-12-15)
        private static readonly string[] Lights = { "Crane/Lantern_Jib", "RailLantern/Lantern", "BendLantern/Lantern", "Brazier/Fire" };
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 600f);

        private GameObject _instance;
        private FortSideEntranceBuilder.Facts _facts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Fort Side Entrance Prefab");
            Assert.IsTrue(FortSideEntranceBuilder.TryRead(Parts(), out _facts, out string problem), problem);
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

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(FortSideEntranceBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            foreach (string field in new[] { "version", "anchors", "pieces" })
            {
                JObject parts = Parts();
                parts.Remove(field);
                Assert.IsFalse(FortSideEntranceBuilder.TryRead(parts, out _, out problem), field);
                StringAssert.Contains(field, problem);
            }
            JObject broken = Parts();
            ((JObject)broken["anchors"])["jibTip"] = new JArray(1, "two", 3);
            Assert.IsFalse(FortSideEntranceBuilder.TryRead(broken, out _, out problem));
            broken = Parts();
            ((JObject)broken["pieces"][0]).Remove("rocks");
            Assert.IsFalse(FortSideEntranceBuilder.TryRead(broken, out _, out problem));
            broken = Parts();
            broken["pieces"][1]["name"] = broken["pieces"][0]["name"];
            Assert.IsFalse(FortSideEntranceBuilder.TryRead(broken, out _, out problem));
            StringAssert.Contains("two pieces", problem);
        }

        [Test]
        public void Budget_ModelAndKitRocksStayUnderTheAgreedTriangles()
        {
            JObject parts = Parts();
            Assert.LessOrEqual((int)parts["total"] + (int)parts["rockTriangles"], BUDGET);
            Assert.AreEqual((int)parts["rockCount"], _facts.Rocks);
        }

        [Test]
        public void Crane_StaysUnderTheParapet_AndItsLoadHangsOverTheYardNotTheRock()
        {
            float[] stage = _facts.Anchor("stage");   // min x, max x, min z, max z, deck top
            float[] tip = _facts.Anchor("jibTip");
            Assert.Less(_facts.Anchor("craneTop")[0], _facts.Anchor("parapetTop")[0], "the crane must not rise over the fort's merlons");
            Assert.Less(tip[1], _facts.Anchor("parapetTop")[0]);
            Assert.Greater(tip[2], stage[3] + 3f, "the jib reaches well past the stage's north edge, over the yard");
            Assert.IsTrue(tip[0] > stage[0] && tip[0] < stage[1]);
            float[] drop = _facts.Anchor("dropZone");
            Assert.Less(Vector2.Distance(new Vector2(tip[0], tip[2]), new Vector2(drop[0], drop[1])), 0.5f, "the drop zone lies under the jib's tip");
            Transform load = _instance.transform.Find("Pieces/Crane/Colliders/Load");
            Assert.IsNotNull(load, "the hanging block has a collider (it hangs at head height over the yard)");
        }

        [Test]
        public void FootPath_AndTheStagesWestLane_AreFreeOfThePrefabsOwnColliders()
        {
            // Sampled 3 m over the path's line: the path climbs 10 m of terrain the test has not got, so this checks
            // that no rail, post, rock or prop stands on the line itself (a capsule's reach, not pivots).
            for (int i = 1; i < _facts.Path.Length; i++)
            {
                Vector2 a = _facts.Path[i - 1], b = _facts.Path[i];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.5f);
                for (int k = 0; k <= steps; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / (float)steps);
                    foreach (Collider hit in Physics.OverlapCapsule(Away + new Vector3(p.x, -5f, p.y), Away + new Vector3(p.x, 20f, p.y), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.transform.IsChildOf(_instance.transform) && !IsRock(hit.transform) && !IsDeck(hit))
                            Assert.Fail($"'{Path(hit.transform)}' stands on the foot path at ({p.x:F1}, {p.y:F1})");
                }
            }
            float[] stage = _facts.Anchor("stage");
            var lane = new Vector3(stage[0] + 0.55f, stage[4] + 1f, 0f);
            for (float z = stage[2] + 0.4f; z < stage[2] + 3f; z += 0.4f)
                foreach (Collider hit in Physics.OverlapCapsule(Away + new Vector3(lane.x, stage[4] + 0.4f, z), Away + new Vector3(lane.x, stage[4] + 1.5f, z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform), $"'{Path(hit.transform)}' stands in the stage's west lane at z {z:F1}");
        }

        [Test]
        public void Lights_AreNightLights_EachWithItsPiece()
        {
            foreach (string path in Lights)
            {
                Transform holder = _instance.transform.Find("Pieces/" + path);
                Assert.IsNotNull(holder, path + " is not a child of its piece");
                Assert.IsNotNull(holder.GetComponentInChildren<ClockNightLight>(true), path);
                Assert.IsNotNull(holder.GetComponentInChildren<Light>(true), path);
            }
            Assert.AreEqual(Lights.Length, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndRocks()
        {
            // Each piece is one object, so that it can be moved or switched off by hand in the scene: its meshes,
            // colliders, lights and kit rocks are its children and go with it. The test assembly does not reference
            // Unity.AI.Navigation: the modifiers are read by name.
            Transform pieces = _instance.transform.Find("Pieces");
            Assert.IsNotNull(pieces);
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
                Assert.AreEqual(0f, Mathf.DeltaAngle((float)token["yaw"], piece.localEulerAngles.y), 0.01f, name + " yaw");
                foreach (JToken meshToken in token["meshes"])
                {
                    string part = (string)meshToken["part"];
                    Transform mesh = piece.Find(part);
                    Assert.IsNotNull(mesh, $"{name} has no mesh '{part}'");
                    Assert.AreEqual(Vector3.zero, mesh.localPosition, $"{name}/{part}: modelled round the piece's own origin");
                    foreach (Material material in mesh.GetComponent<MeshRenderer>().sharedMaterials)
                        Assert.IsTrue(material != null && (material.name.StartsWith("M_Camp_") || material.name.StartsWith("M_Fort_")), $"{name}/{part}: {material}");
                    if ((string)meshToken["nav"] != "walk") Assert.IsNotNull(mesh.GetComponent("NavMeshModifier"), $"{name}/{part}: {meshToken["nav"]}");
                }
                var rocks = (JArray)token["rocks"];
                Transform holder = piece.Find("Rocks");
                Assert.AreEqual(rocks.Count > 0, holder != null, name + ": a Rocks child only when the piece has rocks");
                if (holder == null) continue;
                Assert.AreEqual(rocks.Count, holder.childCount, name);
                Assert.IsNotNull(holder.GetComponent("NavMeshModifier"), name + "/Rocks: Not Walkable");
                for (int i = 0; i < rocks.Count; i++)
                {
                    Transform rock = holder.GetChild(i);
                    var where = new Vector3((float)rocks[i]["position"][0], (float)rocks[i]["position"][1], (float)rocks[i]["position"][2]);
                    Assert.Less(Vector3.Distance(where, rock.localPosition), 0.002f, $"{name}/{rock.name}");
                    Assert.IsNotNull(rock.GetComponentInChildren<Collider>(), $"{name}/{rock.name}: kit rocks collide");
                }
            }
        }

        private static bool IsRock(Transform part)
        {
            for (Transform t = part; t != null; t = t.parent)
                if (t.name == "Rocks") return true;   // the cladding's clearance is the plan's, checked in the scene
            return false;
        }

        // The path ends on the stage: its deck and lip are what the walker stands on there.
        private static bool IsDeck(Collider hit) => hit.name.EndsWith("_Walk");

        private static string Path(Transform part) => part.parent == null ? part.name : part.parent.name + "/" + part.name;
    }
}
