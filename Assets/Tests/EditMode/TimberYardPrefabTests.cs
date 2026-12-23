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
    /// The generated timber yard and sick house (<c>TimberYardBuilder</c>, spec-area-1-timber-yard), every piece where the
    /// model script put it: the doorways are high and wide enough and stand clear; the ways through the yard have room for a
    /// body; the steps are low enough; both restricted rooms are covered and the ward, the porch and the bay are free; the
    /// four lights follow the clock; no roof rises over the garrison's; every piece is one movable object. Sizes come from the
    /// model's parts file.
    /// </summary>
    public class TimberYardPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/TimberYard/TimberYard.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/timber yard/TimberYard.json";
        private const string GROUND = "Assets/_Game/Art/Environment/Camp/models/timber yard/Source~/timber_yard_ground.json";
        private const string GATES = "Assets/_Game/Art/Environment/Camp/models/camp gates/CampGates.json";
        private const string PIECES = "Pieces/", TREATMENT = "RA_SickHouseTreatment", TOOLS = "RA_CarpentersToolRoom";
        private const string SICK = "SickHouse", SHOP = "CarpentersShop", DEAD = "DeadHouse", STAGE = "SawStage";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const float ROOF = 6f;                             // world y: the garrison's roofs (its tower stands higher)
        private const int BUDGET = 60000;                          // spec-area-1-timber-yard, kit rocks included
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 1700f);

        /// <summary>The ways people walk, world x, z, on the ground: nothing of the yard stands in them.</summary>
        private static readonly (string name, Vector2[] points)[] Ways =
        {
            ("lane to the porch", new[] { new Vector2(-31f, -5.8f), new Vector2(-38f, -6f), new Vector2(-41.8f, -9.6f) }),
            ("porch to the stage's steps", new[] { new Vector2(-41.8f, -9.6f), new Vector2(-46.4f, -9.2f), new Vector2(-47.1f, -8.3f) }),
            ("yard to the shop's door", new[] { new Vector2(-38.6f, -6f), new Vector2(-37.8f, -4.7f) }),
            ("yard to the passage", new[] { new Vector2(-45f, -9.4f), new Vector2(-47.1f, -10.2f), new Vector2(-47.8f, -12f), new Vector2(-47.5f, -16.4f), new Vector2(-47.5f, -18.4f) }),
            ("road to the yard", new[] { new Vector2(-46f, 5.2f), new Vector2(-45.6f, 1.6f), new Vector2(-45.2f, -4.4f), new Vector2(-45.4f, -6.6f), new Vector2(-45.55f, -7.9f), new Vector2(-46.2f, -9.2f) }),
            ("the lane", new[] { new Vector2(-30.9f, 1f), new Vector2(-30.9f, -19f) }),
        };

        private GameObject _instance;
        private TimberYardBuilder.Facts _facts;
        private HashSet<string> _walk;
        private JObject _ground;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Timber Yard Prefab");
            JObject parts = Parts();
            Assert.IsTrue(TimberYardBuilder.TryRead(parts, out _facts, out string problem), problem);
            _walk = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken box in piece["walk"]) _walk.Add((string)box["name"]);
            _ground = JObject.Parse(File.ReadAllText(GROUND));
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

        /// <summary>The captured terrain's height at a world x, z (the nearest point of its grid).</summary>
        private float Height(float x, float z) =>
            (float)_ground["heights"][Mathf.RoundToInt((z - (float)_ground["minZ"]) / (float)_ground["step"])][Mathf.RoundToInt((x - (float)_ground["minX"]) / (float)_ground["step"])];

        /// <summary>Nothing solid of the prefab but walk surfaces touches this box, given in a frame of the prefab.</summary>
        private void AssertClear(Transform frame, Vector3 centre, Vector3 half, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(frame.TransformPoint(centre), half, frame.rotation, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"{what}: '{hit.transform.parent.parent.name}/{hit.name}' is in the way");
        }

        private void AssertBodyFits(Transform frame, Vector3 feet, string what) =>
            AssertClear(frame, feet + Vector3.up * (STEP + (BODY_HEIGHT - STEP) * 0.5f), new Vector3(BODY, (BODY_HEIGHT - STEP) * 0.5f, BODY) * 0.98f, what);

        private static Vector3 Point(float[] anchor) => new Vector3(anchor[0], anchor[1], anchor[2]);

        /// <summary>The middle of a room, a man's chest high.</summary>
        private Vector3 In(string piece, string anchor)
        {
            float[] a = _facts.Anchor(anchor);
            return Piece(piece).TransformPoint(a.Length == 6 ? new Vector3((a[0] + a[1]) * 0.5f, a[2] + 1f, (a[4] + a[5]) * 0.5f) : Point(a) + Vector3.up);
        }

        private bool Restricted(string area, Vector3 point)
        {
            foreach (GarrisonBuilder.AreaBox box in _facts.Restricted)
            {
                if (box.Area != area) continue;
                Vector3 local = Piece(box.Piece).InverseTransformPoint(point) - box.Centre;
                if (Mathf.Abs(local.x) <= box.Size.x * 0.5f && Mathf.Abs(local.y) <= box.Size.y * 0.5f && Mathf.Abs(local.z) <= box.Size.z * 0.5f) return true;
            }
            return false;
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(TimberYardBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            JToken With(JObject parts, string list)
            {
                foreach (JToken piece in parts["pieces"])
                    if (((JArray)piece[list]).Count > 0) return piece;
                Assert.Fail("no piece has " + list);
                return null;
            }
            JToken Named(JObject parts, string name)
            {
                foreach (JToken piece in parts["pieces"])
                    if ((string)piece["name"] == name) return piece;
                Assert.Fail("no piece " + name);
                return null;
            }
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][3]["name"] = p["pieces"][2]["name"]),
                ("no sick house", p => Named(p, SICK)["name"] = "Shed"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a piece without rocks", p => ((JObject)p["pieces"][0]).Remove("rocks")),
                ("a rock without its turn", p => ((JObject)With(p, "rocks")["rocks"][0]).Remove("rotation")),
                ("a piece without lamps", p => ((JObject)p["pieces"][0]).Remove("lamps")),
                ("a lamp without a side", p => ((JObject)With(p, "lamps")["lamps"][0]).Remove("out")),
                ("no brazier light", p => Named(p, "Brazier")["lights"][0]["name"] = "Fire"),
                ("a room inside out", p => p["anchors"]["roomWard"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)),
                ("a short anchor", p => p["anchors"]["workBeam"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
                ("no restricted ground", p => p.Remove("restricted")),
                ("one restricted room only", p => ((JArray)p["restricted"]).RemoveAt(1)),
                ("a restricted box inside out", p => p["restricted"][0]["box"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)),
                ("a restricted box in a piece that is not there", p => p["restricted"][0]["piece"] = "Kennels"),
                ("another restricted area", p => p["restricted"][0]["area"] = "RA_Other"),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(TimberYardBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void TheLayout_MustHaveTheYardWhereTheModelWasBuilt()
        {
            Assert.IsTrue(TimberYardBuilder.CanSeat(_facts.Centre, out _, out string problem), problem);
            Assert.IsFalse(TimberYardBuilder.CanSeat(_facts.Centre + Vector2.right, out _, out problem));
            Assert.IsNotNull(problem);
        }

        [Test]
        public void Doorways_AreHighAndWideEnough_AndStandClear()
        {
            foreach ((string piece, string anchor) in new[] { (SICK, "doorWard"), (SICK, "doorRoom"), (SICK, "doorBack"), (SHOP, "doorYard"), (SHOP, "doorTools"), (DEAD, "doorDead") })
            {
                float[] door = _facts.Anchor(anchor);   // x, x, y, y, z, z
                bool alongX = door[1] - door[0] > door[5] - door[4];
                float width = alongX ? door[1] - door[0] : door[5] - door[4];
                Assert.GreaterOrEqual(width, DOOR_WIDTH - 0.001f, anchor + " width");
                Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT - 0.001f, anchor + " height");
                var centre = new Vector3((door[0] + door[1]) * 0.5f, door[2] + 0.05f + DOOR_HEIGHT * 0.5f, (door[4] + door[5]) * 0.5f);
                float across = width * 0.5f - 0.1f, tall = DOOR_HEIGHT * 0.5f - 0.05f;
                AssertClear(Piece(piece), centre, alongX ? new Vector3(across, tall, 0.7f) : new Vector3(0.7f, tall, across), anchor);
            }
        }

        /// <summary>From the ground to each floor somebody walks onto, and up the saw stage's steps one by one.</summary>
        [Test]
        public void Steps_AreLowEnoughToWalkUp()
        {
            float Top(string piece, string box)
            {
                foreach (BoxCollider collider in Piece(piece).GetComponentsInChildren<BoxCollider>())
                    if (collider.name == box) return collider.bounds.max.y - Away.y;
                Assert.Fail($"'{piece}/{box}' has no box");
                return 0f;
            }
            Assert.That(Top(SICK, "PorchStep") - Height(-42f, -9.9f), Is.InRange(-0.05f, STEP), "the yard to the porch's step");
            Assert.That(Top(SICK, "Porch_Walk") - Top(SICK, "PorchStep"), Is.InRange(-0.05f, STEP), "the step to the porch");
            Assert.AreEqual(Top(SICK, "Porch_Walk"), Top(SICK, "Floor_Walk"), 0.02f, "the porch is level with the ward");
            Assert.That(Top(SICK, "Floor_Walk") - Height(-47f, -17.2f), Is.InRange(-0.05f, STEP), "the passage to the back door");
            Assert.That(Top(SHOP, "Floor_Walk") - Height(-37.8f, -4.5f), Is.InRange(-0.05f, STEP), "the yard to the shop's back door");
            Assert.That(Top(SHOP, "Floor_Walk") - Height(-37f, 2f), Is.InRange(-0.05f, STEP), "the road to the bay");
            Assert.That(Top(SHOP, "Tools_Walk") - Top(SHOP, "Floor_Walk"), Is.InRange(-0.05f, STEP), "the bay to the tool room");
            float below = _facts.Anchor("stageSteps")[1] + Piece(STAGE).position.y - Away.y, deck = Top(STAGE, "Deck_Walk_0");
            Assert.AreEqual(_facts.Anchor("deck")[1] + Piece(STAGE).position.y - Away.y, deck, 0.011f);
            for (int k = 7; k >= 1; k--)
            {
                float top = Top(STAGE, "Step_" + k);
                Assert.That(top - below, Is.InRange(0.1f, STEP), "the stage's step " + k);
                below = top;
            }
            Assert.That(deck - below, Is.InRange(0.1f, STEP), "the last step to the deck");
            float[] foot = _facts.Anchor("stageSteps");   // the way up is 1 m wide where it meets the deck: no post in it
            AssertClear(Piece(STAGE), new Vector3(foot[0], _facts.Anchor("deck")[1] + 1.1f, -2.75f), new Vector3(0.5f, 0.75f, 0.45f), "the top of the steps");
        }

        [Test]
        public void TheWaysThroughTheYard_HaveRoomForABody()
        {
            foreach ((string name, Vector2[] points) in Ways)
                for (int i = 0; i < points.Length - 1; i++)
                    for (float t = 0f; t <= 1f; t += 0.25f / Vector2.Distance(points[i], points[i + 1]))
                    {
                        Vector2 at = Vector2.Lerp(points[i], points[i + 1], t);
                        AssertBodyFits(_instance.transform, new Vector3(at.x - _facts.Centre.x, Height(at.x, at.y), at.y - _facts.Centre.y), $"{name} at {at}");
                    }
        }

        /// <summary>The wood gate is another prefab: its chopping block must stay out of the way in, too.</summary>
        [Test]
        public void TheWoodGatesBlock_StandsClearOfTheWayIn()
        {
            foreach (JToken gate in JObject.Parse(File.ReadAllText(GATES))["gates"])
            {
                if ((string)gate["name"] != "WoodGate") continue;
                foreach (JToken piece in gate["pieces"])
                {
                    if ((string)piece["name"] != "Block") continue;
                    Vector3 local = Quaternion.Euler(0f, (float)gate["yaw"], 0f) * new Vector3((float)piece["position"][0], 0f, (float)piece["position"][2]);
                    var at = new Vector2((float)gate["centre"][0] + local.x, (float)gate["centre"][1] + local.z);
                    foreach ((string name, Vector2[] points) in Ways)
                        for (int i = 0; i < points.Length - 1; i++)
                        {
                            Vector2 along = points[i + 1] - points[i];
                            Vector2 nearest = points[i] + along * Mathf.Clamp01(Vector2.Dot(at - points[i], along) / along.sqrMagnitude);
                            Assert.Greater(Vector2.Distance(at, nearest), 0.45f + 2f * BODY, $"{name}: the block at {at}");
                        }
                    return;
                }
            }
            Assert.Fail("no block at the wood gate");
        }

        /// <summary>Through the sick house, from the porch by the ward and round the table to the back door.</summary>
        [Test]
        public void TheSickHouse_IsWalkedThroughToItsBackDoor()
        {
            float[] ward = _facts.Anchor("doorWard"), room = _facts.Anchor("doorRoom"), back = _facts.Anchor("doorBack");
            float wardX = (ward[0] + ward[1]) * 0.5f, roomZ = (room[4] + room[5]) * 0.5f, backZ = (back[4] + back[5]) * 0.5f;
            var points = new[] { new Vector3(wardX, 0f, ward[5] + 0.4f), new Vector3(wardX, 0f, 1.9f), new Vector3(0f, 0f, roomZ), new Vector3(-1.55f, 0f, roomZ), new Vector3(-1.55f, 0f, backZ), new Vector3(back[0] - 0.1f, 0f, backZ) };
            for (int i = 0; i < points.Length - 1; i++)
                for (float t = 0f; t <= 1f; t += 0.1f / Vector3.Distance(points[i], points[i + 1])) AssertBodyFits(Piece(SICK), Vector3.Lerp(points[i], points[i + 1], t), "the way through");
        }

        [Test]
        public void EverySpot_HasRoomToStand()
        {
            foreach ((string piece, string spot) in new[] { ("HewingBlock", "workBlock"), ("HewingBeam", "workBeam"), (STAGE, "deck"), (SICK, "ward"), (DEAD, "deadRoom") })
                AssertBodyFits(Piece(piece), Point(_facts.Anchor(spot)), spot);
            // The scene's log seat: 1.8 m along its own length, off the wall and out of the way to the shop's door.
            float[] log = _facts.Anchor("seatLog");
            Vector3 end = Quaternion.Euler(0f, log[3], 0f) * Vector3.forward;
            AssertClear(Piece("HewingBlock"), Point(log) + end * 0.8f + Vector3.up * 0.4f, new Vector3(0.9f, 0.3f, 0.3f), "the log seat");
        }

        /// <summary>The player's body is taller than the bake's: 1.75 m and his skin.</summary>
        [Test]
        public void ThePlayer_PassesUnderTheSawStage()
        {
            Transform stage = Piece(STAGE);
            foreach (float x in new[] { 3.4f, 2.6f, 1.9f })
            {
                Vector3 at = stage.TransformPoint(new Vector3(x, 0f, -1.4f));
                float ground = Height(at.x - Away.x + _facts.Centre.x, at.z - Away.z + _facts.Centre.y);
                foreach (Collider hit in Physics.OverlapBox(new Vector3(at.x, Away.y + ground + 1.1f, at.z), new Vector3(0.3f, 0.73f, 0.3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform), $"{x}: '{hit.name}' is in the way");
            }
        }

        [Test]
        public void TheTwoRooms_AreRestricted_AndTheRestIsFree()
        {
            Assert.IsTrue(Restricted(TREATMENT, In(SICK, "roomTreatment")), "the treatment room");
            Assert.IsTrue(Restricted(TOOLS, In(SHOP, "roomTools")), "the tool room");
            foreach ((string piece, string anchor) in new[] { (SICK, "roomWard"), (SICK, "ward"), (SICK, "porch"), (SHOP, "bay"), (STAGE, "deck"), (DEAD, "deadRoom") })
                Assert.IsFalse(Restricted(TREATMENT, In(piece, anchor)) || Restricted(TOOLS, In(piece, anchor)), anchor + " is free");
            foreach (GarrisonBuilder.AreaBox box in _facts.Restricted)
            {
                float[] room = _facts.Anchor(box.Area == TREATMENT ? "roomTreatment" : "roomTools");
                Assert.IsTrue(box.Box[0] >= room[0] - 0.05f && box.Box[1] <= room[1] + 0.05f && box.Box[4] >= room[4] - 0.05f && box.Box[5] <= room[5] + 0.05f, box.Area + " stays inside its room");
                Assert.IsTrue(box.Box[0] <= room[0] + 0.15f && box.Box[1] >= room[1] - 0.15f && box.Box[4] <= room[4] + 0.15f && box.Box[5] >= room[5] - 0.15f, box.Area + " fills its room");
            }
        }

        [Test]
        public void Lights_FollowTheClock_OffByDefault()
        {
            // The sick house's hearth holds a cooking station of the scene (the brazier): the prefab keeps its chimney smoke only.
            var names = new List<string> { "PorchLantern", "WardCandle", "BrazierFire", "ShopLantern", "TreatmentCandle" };
            foreach (Light light in _instance.GetComponentsInChildren<Light>(true))
            {
                Transform holder = light.transform.parent;
                Assert.IsTrue(names.Remove(holder.name), $"no other light than the five ('{holder.name}')");
                Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), holder.name);
                Assert.IsFalse(light.enabled, holder.name + ": the clock switches it on");
            }
            Assert.IsEmpty(names);
        }

        [Test]
        public void NoRoof_RisesOverTheGarrisons()
        {
            int roofs = 0;
            foreach (MeshRenderer renderer in _instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name != "Roof") continue;
                roofs++;
                Assert.Less(renderer.bounds.max.y - Away.y, ROOF, renderer.transform.parent.name);
            }
            Assert.AreEqual(5, roofs, "stage, shop, drying shed, sick house, dead-house");
        }

        [Test]
        public void EveryBox_HasAThickness_AndItsOwnNameInItsPiece()
        {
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
                // A set table, a bed or a stool is a piece of goods alone: an empty holder here, furnished in the scene by SiteInteriors.
                if (!token["meshes"].HasValues) Assert.IsTrue(token["goods"].HasValues, name + " has neither meshes nor goods");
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
                foreach (string list in new[] { "colliders", "walk" })
                    foreach (JToken box in token[list])
                    {
                        var centre = new Vector3((float)box["centre"][0], (float)box["centre"][1], (float)box["centre"][2]);
                        var size = new Vector3((float)box["size"][0], (float)box["size"][1], (float)box["size"][2]);
                        var turn = Quaternion.Euler((float)box["euler"][0], (float)box["euler"][1], (float)box["euler"][2]);
                        bool stands = false;
                        foreach (BoxCollider collider in piece.GetComponentsInChildren<BoxCollider>(true))
                            stands |= collider.name == (string)box["name"] && Vector3.Distance(piece.InverseTransformPoint(collider.transform.TransformPoint(collider.center)), centre) < 0.01f
                                      && Vector3.Distance(Vector3.Scale(collider.size, collider.transform.localScale), size) < 0.01f
                                      && Quaternion.Angle(Quaternion.Inverse(piece.rotation) * collider.transform.rotation, turn) < 0.1f;
                        Assert.IsTrue(stands, $"{name}: no box '{(string)box["name"]}' where the parts file says (rebuild the prefab)");
                    }
            }
            int triangles = 0;   // the model and its kit rocks
            foreach (MeshFilter filter in _instance.GetComponentsInChildren<MeshFilter>(true))
                for (int s = 0; filter.name != "Glow" && filter.name != "Embers" && s < filter.sharedMesh.subMeshCount; s++) triangles += (int)(filter.sharedMesh.GetIndexCount(s) / 3);
            Assert.LessOrEqual(triangles, BUDGET, "the triangle budget (spec-area-1-timber-yard)");
        }
    }
}
