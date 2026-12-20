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
    /// The contract the game relies on in the generated Stoneworks yard prefab (Tools/World/Build Stoneworks Prefab),
    /// with every piece where the model script put it: every doorway (the five huts, the tally hut, the lodge's two)
    /// is high and wide enough and stands clear over a floor to walk on, each masons' hut holds a bed, the four
    /// lights are night lights, the quarry road's lane is clear, no hut ridge is a step over the palisade, and
    /// every piece is one movable object. Sizes come from the model's parts file.
    /// </summary>
    public class StoneworksPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/Stoneworks/Stoneworks.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/stoneworks/Stoneworks.json";
        private const string PIECES = "Pieces/", LODGE = "Lodge";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float RIDGE_LIMIT = 3.6f;                    // STONEWORKS_CONCEPTS.md -> Build brief: hut ridges, world y
        // The quarry road's lane past the yard (4 m): world x from, x to, z from, z to.
        private static readonly float[] RoadLane = { 21f, 44f, -2.7f, 1.3f };
        private const int BUDGET = 60000;                          // spec-area-1-stoneworks-yard
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private StoneworksBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Stoneworks Prefab");
            JObject parts = Parts();
            Assert.IsTrue(StoneworksBuilder.TryRead(parts, out _facts, out string problem), problem);
            _walk = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken box in piece["walk"]) _walk.Add((string)box["name"]);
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

        private Transform Piece(string name)
        {
            Transform piece = _instance.transform.Find(PIECES + name);
            Assert.IsNotNull(piece, "piece " + name);
            return piece;
        }

        /// <summary>A walker's box through a wall, 0.7 m each side of it: nothing of the prefab but walk surfaces may touch it.</summary>
        private void AssertClear(Transform piece, Vector3 centre, Vector3 half, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(piece.TransformPoint(centre), half, piece.rotation, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name) && !hit.isTrigger && hit.GetComponentInParent<Bed>() == null,
                    $"{what}: '{hit.name}' stands in the doorway");
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(StoneworksBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("no lodge", p => p["pieces"][0]["name"] = "Shed"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a piece without beds", p => ((JObject)p["pieces"][0]).Remove("beds")),
                ("a bed without a yaw", p => p["pieces"][0]["beds"] = new JArray(new JObject { ["position"] = new JArray(0f, 0f, 0f) })),
                ("a short anchor", p => p["anchors"]["lodgeRoom"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(StoneworksBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void HutDoorways_AreHighAndWideEnough_StandClear_OverAFloorAndAStepToWalkOn()
        {
            var doors = (JArray)Parts()["doors"];
            Assert.AreEqual(6, doors.Count, "five masons' huts and the tally hut");
            foreach (JToken door in doors)
            {
                string name = (string)door["piece"];
                Transform hut = Piece(name);
                float from = (float)door["from"], to = (float)door["to"], head = (float)door["head"], floor = (float)door["floor"], line = (float)door["z"];
                Assert.GreaterOrEqual(to - from, DOOR_WIDTH - 0.001f, name + " width");
                Assert.GreaterOrEqual(head - floor, DOOR_HEIGHT - 0.001f, name + " height");
                float tall = (DOOR_HEIGHT - 0.1f) * 0.5f;
                AssertClear(hut, new Vector3((from + to) * 0.5f, floor + 0.05f + tall, line), new Vector3((to - from) * 0.5f - 0.1f, tall, 0.7f), name);

                Transform boards = hut.Find("Floor_Walk");
                Assert.IsNotNull(boards, name + ": walk surface 'Floor_Walk'");
                Assert.IsNotNull(boards.GetComponent<BoxCollider>(), name);
                float top = boards.localPosition.y + boards.localScale.y * 0.5f;
                Assert.AreEqual(floor, top, 0.03f, name + ": the floor's top");
                Transform step = hut.Find("Step_Door");
                Assert.IsNotNull(step, name + ": walk surface 'Step_Door'");
                float stepTop = step.localPosition.y + step.localScale.y * 0.5f;
                Assert.Less(stepTop, STEP, name + ": ground to doorstep");
                Assert.Less(top - stepTop, STEP, name + ": doorstep to floor");
                Assert.Less((float)door["ridgeWorldY"], RIDGE_LIMIT, name + ": the ridge stays under the palisade's reach");
            }
        }

        [Test]
        public void LodgeDoorways_AreHighAndWideEnough_AndStandClear_IntoARoomWithAFloor()
        {
            Transform lodge = Piece(LODGE);
            foreach (string anchor in new[] { "lodgeDoorWest", "lodgeDoorBay" })
            {
                float[] door = _facts.Anchor(anchor);   // z from, z to, head, the wall's line (x), in the lodge's frame
                Assert.GreaterOrEqual(door[1] - door[0], DOOR_WIDTH, anchor);
                Assert.GreaterOrEqual(door[2], DOOR_HEIGHT, anchor);
                float tall = (DOOR_HEIGHT - 0.1f) * 0.5f;
                AssertClear(lodge, new Vector3(door[3], 0.05f + tall, (door[0] + door[1]) * 0.5f), new Vector3(0.9f, tall, (door[1] - door[0]) * 0.5f - 0.1f), anchor);
            }
            Transform floor = lodge.Find("Floor_Walk");
            Assert.IsNotNull(floor, "walk surface 'Floor_Walk'");
            Assert.Less(Mathf.Abs(floor.localPosition.y + floor.localScale.y * 0.5f), 0.05f, "the room's floor is the lodge's y 0");
            float[] room = _facts.Anchor("lodgeRoom");   // x from, x to, z from, z to, wall top
            Assert.AreEqual((room[0] + room[1]) * 0.5f, floor.localPosition.x, 0.01f);
            Assert.GreaterOrEqual(room[4], DOOR_HEIGHT + 0.5f, "head room");
        }

        [Test]
        public void EachMasonsHut_HoldsABed_InsideItsWalls_AndTheTallyHutNone()
        {
            for (int i = 0; i < 5; i++)
            {
                Transform hut = Piece("Hut_" + i);
                Transform bed = hut.Find("FloorBed");
                Assert.IsNotNull(bed, $"Hut_{i} has no bed: it moves with the hut as its child");
                Assert.IsNotNull(bed.GetComponent<Bed>(), $"Hut_{i}/FloorBed is the game's bed");
                Transform floor = hut.Find("Floor_Walk");
                Vector3 half = floor.localScale * 0.5f, at = bed.localPosition - floor.localPosition;
                Assert.Less(Mathf.Abs(at.x), half.x, $"Hut_{i}: the bed is over the floor");
                Assert.Less(Mathf.Abs(at.z), half.z, $"Hut_{i}: the bed is over the floor");
            }
            Assert.IsNull(Piece("TallyHut").Find("FloorBed"));
            Assert.AreEqual(5, _instance.GetComponentsInChildren<Bed>(true).Length);
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            foreach ((string piece, string name) in new[] { (LODGE, "RoomCandle"), (LODGE, "BayLantern"), ("FireCorner", "FireBasket"), ("TallyBoard", "TallyLantern") })
            {
                Transform holder = Piece(piece).Find(name);
                Assert.IsNotNull(holder, name + " is not a child of the piece " + piece);
                Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), name);
                Light light = holder.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(light, name);
                Assert.IsFalse(light.enabled, name + ": ClockNightLight switches it on at dusk");
            }
            Assert.AreEqual(4, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void EveryBox_HasAThickness_AndItsOwnNameInItsPiece()
        {
            // A box of no thickness stops nobody (the pen's west rail once), and two colliders of one name in a piece
            // are renumbered when the prefab is saved again.
            foreach (JToken piece in Parts()["pieces"])
            {
                var names = new HashSet<string>();
                foreach (string list in new[] { "colliders", "walk", "notWalkable" })
                    foreach (JToken box in piece[list])
                    {
                        string name = $"{(string)piece["name"]}/{(string)box["name"]}";
                        foreach (JToken size in box["size"]) Assert.Greater((float)size, 0.01f, name + " has a side of no thickness");
                        if (list == "colliders") Assert.IsTrue(names.Add((string)box["name"]), name + " is a second collider of that name");
                    }
            }
        }

        [Test]
        public void NothingSolid_StandsInTheQuarryRoadsLane()
        {
            var centre = new Vector3((RoadLane[0] + RoadLane[1]) * 0.5f - _facts.Centre.x, 1.5f, (RoadLane[2] + RoadLane[3]) * 0.5f - _facts.Centre.y);
            var half = new Vector3((RoadLane[1] - RoadLane[0]) * 0.5f, 1.2f, (RoadLane[3] - RoadLane[2]) * 0.5f);
            foreach (Collider hit in Physics.OverlapBox(_instance.transform.TransformPoint(centre), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform), $"'{hit.name}' stands in the quarry road's lane");
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            // Each piece is one object, so that it can be moved or switched off by hand in the scene (Hand Edits window).
            // The test assembly does not reference Unity.AI.Navigation: the modifiers are read by name.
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
                var seen = new HashSet<string>();
                foreach (Transform child in piece) Assert.IsTrue(seen.Add(child.name), $"{name} has two children called '{child.name}'");
                foreach (JToken meshToken in token["meshes"])
                {
                    string part = (string)meshToken["part"];
                    Transform mesh = piece.Find(part);
                    Assert.IsNotNull(mesh, $"{name} has no mesh '{part}'");
                    Assert.AreEqual(Vector3.zero, mesh.localPosition, $"{name}/{part}: modelled round the piece's own origin");
                    Component modifier = mesh.GetComponent("NavMeshModifier");
                    switch ((string)meshToken["nav"])
                    {
                        case "walk":
                            Assert.IsNull(modifier, $"{name}/{part}: a modifier here would cut the floor at every post");
                            break;
                        case "notWalkable":
                            Assert.IsNotNull(modifier, $"{name}/{part}");
                            Assert.AreEqual(1, new SerializedObject(modifier).FindProperty("m_Area").intValue, $"{name}/{part} is Not Walkable");
                            break;
                        default:
                            Assert.IsNotNull(modifier, $"{name}/{part}");
                            Assert.IsTrue(new SerializedObject(modifier).FindProperty("m_IgnoreFromBuild").boolValue, $"{name}/{part} is left out of the bake");
                            break;
                    }
                }
                Assert.GreaterOrEqual(piece.GetComponentsInChildren<BoxCollider>(true).Length, 1, name + " has no collider");
            }
            Assert.LessOrEqual((int)Parts()["total"], BUDGET, "the triangle budget (spec-area-1-stoneworks-yard)");
        }
    }
}
