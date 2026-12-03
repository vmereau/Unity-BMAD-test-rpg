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
    /// The contract the game relies on in the generated docks fishery prefab (Tools/World/Build Fishery Prefab), with
    /// every piece where the model script put it: the smokehouse door is high and wide enough and stands clear, the
    /// room has a floor, the pier's decks are walk surfaces at the quay's height and meet the quay, the two lights
    /// are night lights, nothing tall stands in the sight lane east of the net yard, and every piece is one movable
    /// object. Sizes come from the model's parts file.
    /// </summary>
    public class FisheryPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/Fishery/Fishery.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/fishery/Fishery.json";
        private const string PIECES = "Pieces/", SMOKEHOUSE = "Smokehouse", PIER = "Pier";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float QUAY_WEST_END = 6.5f;                  // the warehouse quay's deck ends at world x 6.5, top y 0
        private const float LANE_FROM_X = -12f, LANE_HEIGHT = 2f;  // FISHERY_CONCEPTS.md -> Build brief: the pier guard's sight lane
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 600f);

        private GameObject _instance;
        private FisheryBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Fishery Prefab");
            JObject parts = Parts();
            Assert.IsTrue(FisheryBuilder.TryRead(parts, out _facts, out string problem), problem);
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

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(FisheryBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("no smokehouse", p => p["pieces"][0]["name"] = "Shed"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a short anchor", p => p["anchors"]["pierArea"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FisheryBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void SmokehouseDoor_IsHighAndWideEnough_AndStandsClear_OverAFloorToWalkOn()
        {
            Transform house = Piece(SMOKEHOUSE);
            float[] door = _facts.Anchor("smokeDoor");   // x from, x to, head, the wall's line (z), in the smokehouse's frame
            Assert.GreaterOrEqual(door[1] - door[0], DOOR_WIDTH);
            Assert.GreaterOrEqual(door[2], DOOR_HEIGHT);
            // A walker's box through the wall, from 0.7 m outside to 0.7 m inside.
            float tall = (DOOR_HEIGHT - 0.1f) * 0.5f;
            Vector3 centre = house.TransformPoint(new Vector3((door[0] + door[1]) * 0.5f, 0.05f + tall, door[3]));
            var half = new Vector3((door[1] - door[0]) * 0.5f - 0.1f, tall, 0.7f);
            foreach (Collider hit in Physics.OverlapBox(centre, half, house.rotation, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"'{hit.name}' stands in the doorway");

            Transform floor = house.Find("Floor_Walk");
            Assert.IsNotNull(floor, "walk surface 'Floor_Walk'");
            Assert.IsNotNull(floor.GetComponent<BoxCollider>());
            Assert.AreEqual(0f, floor.localPosition.y + floor.localScale.y * 0.5f, 0.01f, "the floor's top is the smokehouse's y 0");
            Transform step = house.Find("Step_Door");
            Assert.IsNotNull(step, "walk surface 'Step_Door'");
            Assert.Less(Mathf.Abs(step.localPosition.y + step.localScale.y * 0.5f), STEP, "the doorstep");
            Assert.AreEqual(_facts.Anchor("smokeFloorWorldY")[0], _facts.Origin.y + house.localPosition.y, 0.01f, "the floor's world height");
        }

        [Test]
        public void Pier_IsWalkableAtTheQuaysHeight_AndMeetsTheQuay()
        {
            Transform pier = Piece(PIER);
            Assert.AreEqual(0f, _facts.Origin.y + pier.localPosition.y, 0.001f, "the pier's y 0 is the quay's deck");
            float east = float.MinValue;
            foreach (string name in new[] { "Stage_Walk", "Finger_Walk", "Head_Walk" })
            {
                Transform deck = pier.Find(name);
                Assert.IsNotNull(deck, name);
                Assert.IsNotNull(deck.GetComponent<BoxCollider>(), name);
                Assert.AreEqual(0f, deck.localPosition.y + deck.localScale.y * 0.5f, 0.01f, name + ": top at the quay's height");
                east = Mathf.Max(east, _facts.Origin.x + pier.localPosition.x + deck.localPosition.x + deck.localScale.x * 0.5f);
            }
            Assert.AreEqual(QUAY_WEST_END, east, 0.02f, "the landing stage ends where the quay's deck starts");
            foreach (string name in new[] { "BeachRamp_Walk", "Stair_Walk" }) Assert.IsNotNull(pier.Find(name), name);
            Assert.IsNotNull(Piece("Float").Find("Float_Walk"), "Float_Walk");
            // The Dock Guard's three pier waypoints stand on a deck.
            for (int i = 0; i < 3; i++)
            {
                float[] at = _facts.Anchor($"waypoint{i}");
                Vector3 above = pier.TransformPoint(new Vector3(at[0], at[1] + 1f, at[2]));
                Assert.IsTrue(Physics.Raycast(above, Vector3.down, out RaycastHit hit, 1.2f, ~0, QueryTriggerInteraction.Ignore), $"waypoint{i} is over no deck");
                Assert.IsTrue(_walk.Contains(hit.collider.name), $"waypoint{i} stands on '{hit.collider.name}'");
            }
            float[] area = _facts.Anchor("pierArea");   // min x, max x, min z, max z, bottom, top
            Assert.AreEqual(QUAY_WEST_END, area[1], 0.01f, "the pier's restricted box ends where the quay's own box starts");
            Assert.Less(area[4], _facts.Anchor("float")[4], "the box reaches under the float: trespass tests the player's feet");
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            foreach ((string piece, string name) in new[] { (SMOKEHOUSE, "SmokeFire"), ("CartShed", "ShedLantern") })
            {
                Transform holder = Piece(piece).Find(name);
                Assert.IsNotNull(holder, name + " is not a child of the piece " + piece);
                Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), name);
                Light light = holder.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(light, name);
                Assert.IsFalse(light.enabled, name + ": ClockNightLight switches it on at dusk");
            }
            Assert.AreEqual(2, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void NothingTall_StandsInTheSightLaneEastOfTheNetYard()
        {
            foreach (Transform piece in _instance.transform.Find("Pieces"))
            {
                if (_facts.Origin.x + piece.localPosition.x < LANE_FROM_X) continue;
                float baseY = Mathf.Max(piece.position.y, Away.y);   // the float hangs under the deck: measured from the deck
                foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>(true))
                    Assert.LessOrEqual(renderer.bounds.max.y - baseY, LANE_HEIGHT, $"{piece.name}/{renderer.name} stands in the pier guard's sight lane");
            }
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
            Assert.LessOrEqual((int)Parts()["total"], 50000, "the triangle budget (spec-area-1-docks-fishery)");
        }
    }
}
