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
    /// The contract the game relies on in the six generated camp gate prefabs (Tools/World/Build Camp Gate Prefabs),
    /// with every piece where the model script put it: each opening is clear and high enough for its road, the
    /// guards' spots by the gates stay free, the lights are night lights, every piece is one movable object with its
    /// own meshes, colliders and volumes, the parts file is refused whole when malformed, and the layout still puts
    /// each gate where its model was fitted. Sizes come from the parts file.
    /// </summary>
    public class CampGatesPrefabTests
    {
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/camp gates/CampGates.json";
        private const string LAYOUT = "docs/World/Areas/area-001/layout.json";
        private const int BUDGET = 35000;                          // spec-area-1-camp-gates
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        // Each opening: half its clear width (between the posts, the leaves folded back) and the clear height over the road.
        private static readonly Dictionary<string, (float half, float clear)> Openings = new Dictionary<string, (float, float)>
        {
            ["ArrivalGate"] = (2.2f, 5.5f), ["CompoundGate"] = (2.0f, 4.0f), ["FortGate"] = (2.3f, 4.0f),
            ["FieldsGate"] = (2.2f, 3.5f), ["QuarryGate"] = (2.2f, 3.6f), ["WoodGate"] = (2.3f, 3.6f),
        };

        // Night lights per gate (GATES_CONCEPTS.md -> Build plan 8: one torch basket per arrival tower) + one lantern inside each.
        private static readonly Dictionary<string, int> Lights = new Dictionary<string, int>
        {
            ["ArrivalGate"] = 4, ["CompoundGate"] = 1, ["FortGate"] = 2, ["FieldsGate"] = 0, ["QuarryGate"] = 0, ["WoodGate"] = 0,
        };

        // Where NPCs stand by the gates (scene NpcRoutineSpots / waypoints, world x, z): nothing of a gate may stand on them.
        private static readonly (string gate, string spot, float x, float z)[] Spots =
        {
            ("ArrivalGate", "Spot_ArrivalGuard_Left", -38.83f, 34.15f), ("ArrivalGate", "Spot_ArrivalGuard_Right", -34.29f, 36.44f),
            ("QuarryGate", "Spot_RacketGuard_QuarryGate", 54.5f, -4.5f), ("FieldsGate", "Spot_BarnGuard_Gate", -18.8f, -50.2f),
            ("CompoundGate", "WP_Docks_GuardPost_Gate", -36.44f, 57.16f),
        };

        private readonly List<GameObject> _instances = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject instance in _instances)
                if (instance != null) Object.DestroyImmediate(instance);
            _instances.Clear();
        }

        // Unity.AI.Navigation is not referenced by this assembly: read the modifier's properties by name.
        private static T Read<T>(Component component, string property) => (T)component.GetType().GetProperty(property).GetValue(component);

        private static JObject Parts() => JObject.Parse(File.ReadAllText(PARTS));

        private GameObject Instance(string gate, int index)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CampGatesBuilder.PrefabPath(gate));
            Assert.IsNotNull(prefab, $"{gate} is missing: run Tools/World/Build Camp Gate Prefabs");
            GameObject instance = Object.Instantiate(prefab, Away + Vector3.right * (index * 100f), Quaternion.identity);
            instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            _instances.Add(instance);
            Physics.SyncTransforms();
            return instance;
        }

        private static IEnumerable<string> Gates()
        {
            foreach ((string name, string _) in CampGatesBuilder.Gates) yield return name;
        }

        private static IEnumerable<Collider> Solid(GameObject instance, Collider[] hits)
        {
            foreach (Collider hit in hits)
                if (hit.transform.IsChildOf(instance.transform) && !hit.isTrigger) yield return hit;
        }

        [Test]
        public void PartsFile_ReadsEveryGate_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            JObject parts = Parts();
            foreach (string gate in Gates())
                Assert.IsTrue(CampGatesBuilder.TryRead(parts, gate, out _, out _, out string problem), gate + ": " + problem);
            Assert.IsFalse(CampGatesBuilder.TryRead(null, "FortGate", out _, out _, out string none));
            Assert.IsNotNull(none);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("version", p => p["version"] = 99),
                ("no gates", p => p.Remove("gates")),
                ("no such gate", p => ((JArray)p["gates"]).RemoveAt(2)),
                ("centre", p => p["gates"][2]["centre"] = new JArray(1)),
                ("yaw", p => p["gates"][2]["yaw"] = "east"),
                ("groundY", p => ((JObject)p["gates"][2]).Remove("groundY")),
                ("no pieces", p => p["gates"][2]["pieces"] = new JArray()),
                ("piece position", p => p["gates"][2]["pieces"][0]["position"] = new JArray(1, 2)),
                ("mesh without nav", p => ((JObject)p["gates"][2]["pieces"][0]["meshes"][0]).Remove("nav")),
                ("collider without size", p => ((JObject)p["gates"][2]["pieces"][0]["colliders"][0]).Remove("size")),
                ("no ladders", p => ((JObject)p["gates"][2]["pieces"][0]).Remove("ladders")),
                ("ladder without height", p => p["gates"][2]["pieces"][0]["ladders"] = new JArray(new JObject { ["name"] = "Ladder", ["position"] = new JArray(0, 0, 0), ["yaw"] = 0, ["half"] = 0.3 })),
                ("light without position", p => p["gates"][2]["pieces"][1]["lights"] = new JArray(new JObject { ["name"] = "Torch" })),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject broken = Parts();
                change(broken);
                Assert.IsFalse(CampGatesBuilder.TryRead(broken, "FortGate", out _, out _, out string problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void TheLayout_StillPutsEveryGate_WhereItsModelWasFitted()
        {
            JToken layout = JToken.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "..", LAYOUT)));
            var features = new Dictionary<string, JObject>();
            foreach (JToken feature in layout["features"])
                if (feature is JObject entry && entry["id"] != null) features[(string)entry["id"]] = entry;
            string problem;
            JObject parts = Parts();
            foreach ((string gate, string feature) in CampGatesBuilder.Gates)
            {
                Assert.IsTrue(CampGatesBuilder.TryRead(parts, gate, out CampGatesBuilder.Facts facts, out _, out problem), problem);
                Assert.IsTrue(CampGatesBuilder.TryLayoutPose(features, feature, out Vector2 at, out float yaw, out problem), problem);
                Assert.Less(Vector2.Distance(at, facts.Centre), 0.05f, gate + ": rerun Capture Camp Gates Ground, the script and the prefabs");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, facts.Yaw)), 0.5f, gate + " yaw");
            }
        }

        [Test]
        public void EveryOpening_IsClearAndHighEnough_ForItsRoad()
        {
            int index = 0;
            foreach (string gate in Gates())
            {
                GameObject instance = Instance(gate, index++);
                (float half, float clear) = Openings[gate];
                float bottom = 0.6f, top = clear - 0.1f;      // above the road's crown (the arrival and wood roads fall through their gates)
                var centre = new Vector3(0f, (bottom + top) * 0.5f, 0f);
                var size = new Vector3(1.2f, (top - bottom) * 0.5f, half);
                foreach (Collider hit in Solid(instance, Physics.OverlapBox(instance.transform.TransformPoint(centre), size, instance.transform.rotation)))
                    Assert.Fail($"{gate}: '{hit.transform.parent?.parent?.name}/{hit.name}' stands in the opening");
            }
        }

        [Test]
        public void TheGuardsSpots_ByTheGates_StayFree()
        {
            JObject parts = Parts();
            var index = new Dictionary<string, int>();
            int next = 0;
            foreach (string gate in Gates()) index[gate] = next++;
            var made = new Dictionary<string, GameObject>();
            foreach ((string gate, string spot, float x, float z) in Spots)
            {
                if (!made.TryGetValue(gate, out GameObject instance)) made[gate] = instance = Instance(gate, index[gate]);
                Assert.IsTrue(CampGatesBuilder.TryRead(parts, gate, out CampGatesBuilder.Facts facts, out _, out string problem), problem);
                Vector3 local = Quaternion.Inverse(facts.Rotation) * (new Vector3(x, facts.GroundY, z) - facts.Origin);
                Vector3 at = instance.transform.TransformPoint(local);
                foreach (Collider hit in Solid(instance, Physics.OverlapCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.6f, 0.45f)))
                    Assert.Fail($"{gate}: '{hit.transform.parent?.parent?.name}/{hit.name}' stands on {spot}");
            }
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            int index = 0;
            foreach (string gate in Gates())
            {
                GameObject instance = Instance(gate, index++);
                Light[] lights = instance.GetComponentsInChildren<Light>(true);
                Assert.AreEqual(Lights[gate], lights.Length, gate + ": no other light (a kit prop's, always on)");
                foreach (Light light in lights)
                {
                    Assert.IsFalse(light.enabled, $"{gate}/{light.transform.parent.name}: ClockNightLight switches it on at dusk");
                    Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), $"{gate}/{light.transform.parent.name}");
                    Assert.IsTrue(light.transform.IsChildOf(instance.transform.Find(CampGatesBuilder.PIECES)), gate + ": a light belongs to a piece");
                }
            }
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            JObject parts = Parts();
            int index = 0;
            foreach (string gate in Gates())
            {
                Assert.IsTrue(CampGatesBuilder.TryRead(parts, gate, out _, out JObject entry, out string problem), problem);
                GameObject instance = Instance(gate, index++);
                Transform pieces = instance.transform.Find(CampGatesBuilder.PIECES);
                Assert.IsNotNull(pieces, gate);
                Assert.AreEqual(1, instance.transform.childCount, gate + ": everything is under Pieces");
                var listed = (JArray)entry["pieces"];
                Assert.AreEqual(listed.Count, pieces.childCount, gate);
                foreach (JToken token in listed)
                {
                    string name = gate + "/" + (string)token["name"];
                    Transform piece = pieces.Find((string)token["name"]);
                    Assert.IsNotNull(piece, name);
                    Assert.Less(Vector3.Distance(new Vector3((float)token["position"][0], (float)token["position"][1], (float)token["position"][2]), piece.localPosition), 0.001f, name + " position");
                    Assert.AreEqual(0f, Mathf.DeltaAngle((float)token["yaw"], piece.localEulerAngles.y), 0.01f, name + " yaw");
                    var seen = new HashSet<string>();
                    foreach (Transform child in piece) Assert.IsTrue(seen.Add(child.name), $"{name} has two children called '{child.name}'");
                    foreach (JToken mesh in token["meshes"])
                    {
                        string part = (string)mesh["part"];
                        Transform model = piece.Find(part);
                        Assert.IsNotNull(model, $"{name} has no mesh '{part}'");
                        Assert.AreEqual(Vector3.zero, model.localPosition, $"{name}/{part}: modelled round the piece's own origin");
                        Component modifier = model.GetComponent("NavMeshModifier");
                        if ((string)mesh["nav"] == "walk")
                        {
                            Assert.IsNull(modifier, $"{name}/{part} is walked on");
                            continue;
                        }
                        Assert.IsNotNull(modifier, $"{name}/{part}: every gate mesh meets the bake as Not Walkable or left out");
                        if ((string)mesh["nav"] == "ignore") Assert.IsTrue(Read<bool>(modifier, "ignoreFromBuild"), $"{name}/{part}");
                        else Assert.IsTrue(Read<bool>(modifier, "overrideArea") && Read<int>(modifier, "area") == 1, $"{name}/{part} is Not Walkable");
                    }
                    int colliders = ((JArray)token["colliders"]).Count;
                    Transform holder = piece.Find("Colliders");
                    Assert.AreEqual(colliders, holder == null ? 0 : holder.childCount, name + " colliders");
                    int volumes = ((JArray)token["notWalkable"]).Count;
                    Transform navmesh = piece.Find("NavMesh");
                    Assert.AreEqual(volumes, navmesh == null ? 0 : navmesh.childCount, name + " Not Walkable volumes");
                    foreach (JToken box in token["colliders"])
                        foreach (JToken side in box["size"]) Assert.Greater((float)side, 0.01f, name + "/" + box["name"] + " has a side of no thickness");
                }
            }
        }

        /// <summary>
        /// Each arrival tower's ladder: wired, dressed with a skin, floor to stand on at both ends, and
        /// nothing in the way of a climber, of the walk from the doorway to it, or of a stand on the deck.
        /// </summary>
        [Test]
        public void TheArrivalTowers_CanBeClimbed_FromTheDoorwayToTheDeck()
        {
            GameObject instance = Instance("ArrivalGate", 0);
            Ladder[] ladders = instance.GetComponentsInChildren<Ladder>(true);
            Assert.AreEqual(2, ladders.Length);
            foreach (Ladder ladder in ladders)
            {
                string name = ladder.transform.parent.name;
                Assert.IsNotNull(ladder.Config, name);
                Assert.IsNotNull(new SerializedObject(ladder).FindProperty("_onLadderRequested").objectReferenceValue, name);
                Assert.AreEqual(LayerMask.NameToLayer("Interactable"), ladder.gameObject.layer, name);
                Assert.IsNotNull(ladder.GetComponent<InteractionHighlight>(), name);
                Assert.IsNotNull(ladder.Skin, name + ": a skin puts the rungs where the climb clips look for them");
                Assert.IsFalse(ladder.transform.parent.Find("Ladder").gameObject.activeSelf, name + ": the model's own ladder is hidden");

                Vector3 up = Vector3.up;
                foreach (LadderEnd end in new[] { LadderEnd.Foot, LadderEnd.Top })
                {
                    Vector3 stand = ladder.StandAt(end);
                    Assert.IsTrue(Physics.Raycast(stand + up * 0.5f, Vector3.down, out RaycastHit floor, 1f, ~0, QueryTriggerInteraction.Ignore), $"{name} {end}: no floor");
                    Assert.AreEqual(stand.y, floor.point.y, 0.05f, $"{name} {end}");
                    AssertClear(instance, stand + up * 0.45f, stand + up * 1.6f, 0.3f, $"{name}: standing at the {end}");
                }
                // The climb, below and through the hatch, then the step over it.
                AssertClear(instance, ladder.PointAt(0f, 0f) + up * 0.4f, ladder.PointAt(ladder.TopHeight, 0f) + up * 1.7f, 0.2f, name + ": the climb");
                AssertClear(instance, ladder.PointAt(ladder.TopHeight, 1f) + up * 0.6f, ladder.PointAt(ladder.TopHeight, 0.6f) + up * 1.4f, 0.2f, name + ": the step onto the deck");
                // In through the doorway (camp side, +x of the gate) to the ladder's foot.
                Vector3 outside = ladder.FootStand;
                outside += instance.transform.right * (3f - instance.transform.InverseTransformPoint(outside).x);
                for (float t = 0f; t <= 1f; t += 0.1f)
                {
                    Vector3 at = Vector3.Lerp(outside, ladder.FootStand, t);
                    AssertClear(instance, at + up * 0.5f, at + up * 1.6f, 0.3f, $"{name}: the way in, {t:F1}");
                }
            }
        }

        private static void AssertClear(GameObject instance, Vector3 from, Vector3 to, float radius, string what)
        {
            foreach (Collider hit in Solid(instance, Physics.OverlapCapsule(from, to, radius)))
                Assert.Fail($"{what}: '{hit.transform.parent?.name}/{hit.name}' is in the way");
        }

        [Test]
        public void TheGates_StayInsideTheirTriangleBudget()
        {
            JObject parts = Parts();
            Assert.LessOrEqual((int)parts["total"], BUDGET);
            int sum = 0;
            foreach (JProperty gate in ((JObject)parts["perGate"]).Properties()) sum += (int)gate.Value;
            Assert.AreEqual((int)parts["total"], sum);
        }
    }
}
