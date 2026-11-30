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
    /// The contract the game relies on in the generated dock guard post prefab (Tools/World/Build Guard Post Prefab),
    /// with every piece where the model script put it: the door and the gateway are high and wide enough and stand
    /// clear, the room has a floor and four walls, the walk from the gateway to the door is free, the script's
    /// restricted boxes cover the yard and the house and nothing north of the fence, the three lights are night
    /// lights, and every piece is one movable object. Sizes come from the model's parts file.
    /// </summary>
    public class GuardPostPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/GuardPost/GuardPost.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/guard post/GuardPost.json";
        private const string HOUSE = "Pieces/House";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float PALISADE_LINE = -74f;                  // the camp palisade runs on world x - z = -74 behind the post
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 600f);

        private GameObject _instance;
        private GuardPostBuilder.PostFacts _post;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Guard Post Prefab");
            JObject parts = Parts();
            Assert.IsTrue(GuardPostBuilder.TryReadPost(parts, out _post, out string problem), problem);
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

        /// <summary>A world point (x, y above the ground, z) in the prefab's frame.</summary>
        private Vector3 Local(float worldX, float aboveGround, float worldZ)
        {
            float ground = _post.FloorWorldY - (float)Parts()["floorAboveGround"];
            return Quaternion.Inverse(_post.Rotation) * (new Vector3(worldX, ground + aboveGround, worldZ) - _post.Origin);
        }

        private bool IsWalkSurface(Collider hit) => _walk.Contains(hit.name) && hit.transform.parent != null && hit.transform.parent.parent == _instance.transform.Find("Pieces");

        /// <summary>The instance's solid colliders (walk surfaces apart) that touch a box given in the prefab's frame.</summary>
        private List<string> Blockers(Vector3 localCentre, Vector3 halfExtents, Quaternion localRotation)
        {
            var names = new List<string>();
            foreach (Collider hit in Physics.OverlapBox(Away + localCentre, halfExtents, localRotation, ~0, QueryTriggerInteraction.Ignore))
                if (hit.transform.IsChildOf(_instance.transform) && !IsWalkSurface(hit)) names.Add(hit.name);
            return names;
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(GuardPostBuilder.TryReadPost(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without goods", p => ((JObject)p["pieces"][0]).Remove("goods")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("no house", p => p["pieces"][0]["name"] = "Shed"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a short anchor", p => p["anchors"]["bed"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("no restricted boxes", p => p["restricted"]["boxes"] = new JArray()),
                ("a restricted box inside out", p => p["restricted"]["boxes"][0] = new JArray(1f, 0f, 0f, 1f)),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(GuardPostBuilder.TryReadPost(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void Door_IsHighAndWideEnough_AndStandsClear()
        {
            float[] door = _post.Anchor("door");   // z from, z to, head, the wall's line (x)
            Assert.GreaterOrEqual(door[1] - door[0], DOOR_WIDTH);
            Assert.GreaterOrEqual(door[2], DOOR_HEIGHT);
            // A walker's box through the wall, from 0.8 m outside to 0.8 m inside.
            var centre = new Vector3(door[3], 0.05f + (DOOR_HEIGHT - 0.1f) * 0.5f, (door[0] + door[1]) * 0.5f);
            var half = new Vector3(0.8f, (DOOR_HEIGHT - 0.1f) * 0.5f, (door[1] - door[0]) * 0.5f - 0.1f);
            CollectionAssert.IsEmpty(Blockers(centre, half, Quaternion.identity), "the doorway");
        }

        [Test]
        public void Room_HasAFloorToWalkOn_AStepUnderThePlayersStepOffset_AndFourWalls()
        {
            Transform floor = _instance.transform.Find(HOUSE + "/Floor_Walk");
            Assert.IsNotNull(floor, "walk surface 'Floor_Walk'");
            Assert.IsNotNull(floor.GetComponent<BoxCollider>());
            Assert.AreEqual(0f, floor.localPosition.y + floor.localScale.y * 0.5f, 0.01f, "the floor's top is the house's y 0");
            Assert.IsNotNull(_instance.transform.Find(HOUSE + "/Step_Door"));
            Assert.Less((float)Parts()["floorAboveGround"], STEP);
            float[] room = _post.Anchor("room");   // min x, max x, min z, max z, wall height
            var middle = new Vector3((room[0] + room[1]) * 0.5f, 1.5f, (room[2] + room[3]) * 0.5f);
            float[] door = _post.Anchor("door");
            foreach ((Vector3 way, float reach) in new[] { (Vector3.right, room[1] - middle.x), (Vector3.forward, room[3] - middle.z), (Vector3.back, middle.z - room[2]) })
                Assert.IsTrue(Physics.Raycast(Away + middle, way, reach + 0.6f, ~0, QueryTriggerInteraction.Ignore), $"no wall toward {way}");
            // The front wall, at head height beside the door (the room is closed: no open side).
            var beside = new Vector3(middle.x, 1.5f, door[1] + 0.5f);
            Assert.IsTrue(Physics.Raycast(Away + beside, Vector3.left, middle.x - room[0] + 0.6f, ~0, QueryTriggerInteraction.Ignore), "no front wall");
        }

        [Test]
        public void Gateway_IsHighAndWideEnough_AndTheWalkToTheDoorIsClear()
        {
            float[] gateway = _post.Anchor("gateway");   // world: clear from x, to x, height, the fence's z
            Assert.GreaterOrEqual(gateway[1] - gateway[0], DOOR_WIDTH);
            Assert.GreaterOrEqual(gateway[2], DOOR_HEIGHT);
            float mid = (gateway[0] + gateway[1]) * 0.5f;
            float tall = (DOOR_HEIGHT - 0.1f) * 0.5f;
            Quaternion square = Quaternion.Inverse(_post.Rotation);   // a world-aligned box, in the prefab's frame
            Vector3 through = Local(mid, 0.05f + tall, gateway[3]);
            CollectionAssert.IsEmpty(Blockers(through, new Vector3((gateway[1] - gateway[0]) * 0.5f - 0.1f, tall, 1.5f), square), "the gateway");
            // From the gateway to the doorstep: a walker's capsule every half metre.
            float[] door = _post.Anchor("door");
            Vector3 from = Local(mid, 0f, gateway[3] - 1f);
            var to = new Vector3(door[3] - 0.9f, from.y, (door[0] + door[1]) * 0.5f);
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.5f);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 at = Away + Vector3.Lerp(from, to, i / (float)steps);
                foreach (Collider hit in Physics.OverlapCapsule(at + Vector3.up * 0.4f, at + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !IsWalkSurface(hit), $"'{hit.name}' stands in the walk from the gateway to the door (step {i} of {steps})");
            }
        }

        [Test]
        public void RestrictedBoxes_CoverTheYardAndTheHouse_AndNothingOutsideTheFenceOrThePalisade()
        {
            float[] fence = _post.Anchor("fence");   // world: from x, to x, z
            float[] cage = _post.Anchor("cage");
            float[] spot = _post.Anchor("sentrySpot");
            float[] bed = _post.Anchor("bed");
            Vector3 bedWorld = _post.World(new Vector3(bed[0], bed[1], bed[2]));
            float[] door = _post.Anchor("door");
            Vector3 doorWorld = _post.World(new Vector3(door[3] - 1f, 0f, (door[0] + door[1]) * 0.5f));
            float[] gateway = _post.Anchor("gateway");
            var inside = new (string what, float x, float z)[]
            {
                ("the house's centre", _post.Centre.x, _post.Centre.y), ("the Dock Guard's bed", bedWorld.x, bedWorld.z),
                ("the doorstep", doorWorld.x, doorWorld.z), ("the cage", cage[0], cage[1]),
                ("just inside the gateway", (gateway[0] + gateway[1]) * 0.5f, fence[2] - 0.5f),
            };
            foreach ((string what, float x, float z) in inside) Assert.IsTrue(Restricted(x, z), what + " is not restricted");
            Assert.IsFalse(Restricted(spot[0], spot[2]), "the Dock Guard's day spot stands outside");
            Assert.IsFalse(Restricted((gateway[0] + gateway[1]) * 0.5f, fence[2] + 1f), "the delivery road is free");
            float ground = _post.FloorWorldY - (float)Parts()["floorAboveGround"];
            Assert.Less(_post.RestrictedY.x, ground, "the boxes reach under the ground: trespass tests the player's feet");
            Assert.Greater(_post.RestrictedY.y, ground + 2f);
            foreach (Vector4 box in _post.RestrictedBoxes)   // min x, max x, min z, max z
            {
                Assert.LessOrEqual(box.w, fence[2], "a box reaches north of the fence");
                Assert.LessOrEqual(box.y, fence[1] + 0.2f, "a box reaches east of the fence's end");
                Assert.Less(box.y - box.z, PALISADE_LINE - 1f, "a box reaches the camp side of the palisade");
            }
        }

        private bool Restricted(float x, float z)
        {
            foreach (Vector4 box in _post.RestrictedBoxes)
                if (x >= box.x && x <= box.y && z >= box.z && z <= box.w) return true;
            return false;
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            foreach ((string piece, string name) in new[] { ("Gateway", "GateLantern"), ("House", "HearthFire"), ("Fire", "YardFire") })
            {
                Transform holder = _instance.transform.Find("Pieces/" + piece + "/" + name);
                Assert.IsNotNull(holder, name + " is not a child of the piece " + piece);
                Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), name);
                Light light = holder.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(light, name);
                Assert.IsFalse(light.enabled, name + ": ClockNightLight switches it on at dusk");
            }
            Assert.AreEqual(3, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void Roof_StaysUnderThePalisadesReach_AndTheSpotsStandFree()
        {
            Assert.LessOrEqual(_post.FloorWorldY + _post.Anchor("ridge")[0], 6.5f, "the ridge (GUARD_POST_CONCEPTS.md -> Build brief)");
            // The bed (a floor pallet, no solid collider of its own) and the chest lie on free floor inside the room.
            float[] room = _post.Anchor("room");
            foreach ((string name, Vector3 half) in new[] { ("bed", new Vector3(0.95f, 0.15f, 0.4f)), ("chest", new Vector3(0.4f, 0.2f, 0.25f)) })
            {
                float[] at = _post.Anchor(name);   // x, y, z, yaw
                Assert.IsTrue(at[0] > room[0] && at[0] < room[1] && at[2] > room[2] && at[2] < room[3], name + " is not in the room");
                CollectionAssert.IsEmpty(Blockers(new Vector3(at[0], at[1] + 0.1f + half.y, at[2]), half, Quaternion.Euler(0f, at[3], 0f)), name);
            }
            float[] spot = _post.Anchor("sentrySpot");   // world x, y, z, yaw
            Vector3 stand = Away + Local(spot[0], 0f, spot[2]);
            foreach (Collider hit in Physics.OverlapCapsule(stand + Vector3.up * 0.4f, stand + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform), $"'{hit.name}' stands on the Dock Guard's spot");
            // The same spot, given in the sentry shelter's own frame (what the place command uses once the shelter is moved).
            float[] local = _post.Anchor("sentrySpotLocal");
            Transform sentry = _instance.transform.Find("Pieces/Sentry");
            Assert.Less(Vector3.Distance(stand, sentry.TransformPoint(new Vector3(local[0], local[1], local[2]))), 0.01f, "sentrySpot and sentrySpotLocal disagree");
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            // Each piece is one object, so that it can be moved or switched off by hand in the scene (Hand Edits window):
            // its meshes, walk surfaces, colliders, Not Walkable volumes and lights are its children and go with it.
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
            foreach (string name in new[] { "House", "Store", "Fence_East", "Fence_West", "Gateway", "Sentry", "Cage", "Fire", "MessTable", "Privy", "RainBarrel", "LogBench", "ChoppingBlock", "DryingLine" })
                Assert.IsNotNull(pieces.Find(name), name);
            foreach (string part in new[] { "Frame", "Walls", "Floor", "Roof" }) Assert.IsNotNull(pieces.Find("House/" + part), "House/" + part);
        }
    }
}
