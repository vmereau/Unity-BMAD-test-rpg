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
    /// The contract the game relies on in the generated forge and Company store prefab (Tools/World/Build Forge Store
    /// Prefab), with every piece where the model script put it: the doorways are high and wide enough and stand clear,
    /// the cart passage, the wood road and the timberworks lane are free, the anvil can be walked round, both ladders
    /// have room for a climber, the rooms hold their beds and chests, the seven lights follow the clock, and every piece
    /// is one movable object. Sizes come from the model's parts file.
    /// </summary>
    public class ForgeStorePrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/ForgeStore/ForgeStore.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/forge store/ForgeStore.json";
        private const string PIECES = "Pieces/", RANGE = "Range", STUMP = "AnvilStump";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const int BUDGET = 60000;                          // spec-area-1-forge-company-store
        // World x from, x to, y from, y to, z from, z to (FORGE_STORE_CONCEPTS.md -> Build brief).
        private static readonly (string name, float[] box)[] Lanes =
        {
            // 2.4 m straight through, between the ladder and the east posts (2.6 m beside the ladder, up to the store's wall).
            ("cart passage", new[] { -19.6f, -17.22f, 0.5f, 2.2f, -5.5f, 3f }),
            ("wood road", new[] { -30f, -3f, 0.5f, 2.4f, 2.6f, 6f }),
            ("timberworks lane", new[] { -30f, -3f, 0.5f, 2.4f, -12.25f, -8.76f }),
            ("west of the forge", new[] { -30.6f, -28.75f, 0.5f, 2.2f, -9f, 3f }),
        };
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 1300f);

        private GameObject _instance;
        private ForgeStoreBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Forge Store Prefab");
            JObject parts = Parts();
            Assert.IsTrue(ForgeStoreBuilder.TryRead(parts, out _facts, out string problem), problem);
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

        /// <summary>Nothing solid of the prefab but walk surfaces touches this box, given in the prefab's frame.</summary>
        private void AssertClear(Vector3 centre, Vector3 half, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(_instance.transform.TransformPoint(centre), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"{what}: '{hit.name}' is in the way");
        }

        private void AssertBodyFits(Vector3 feet, string what) =>
            AssertClear(feet + Vector3.up * (0.1f + (BODY_HEIGHT - 0.1f) * 0.5f), new Vector3(BODY, (BODY_HEIGHT - 0.1f) * 0.5f, BODY) * 0.98f, what);

        private static Vector3 Point(float[] anchor) => new Vector3(anchor[0], anchor[1], anchor[2]);

        private static bool Inside(Vector3 point, float[] room, float margin) =>
            point.x > room[0] + margin && point.x < room[1] - margin && point.z > room[4] + margin && point.z < room[5] - margin;

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(ForgeStoreBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][3]["name"] = p["pieces"][2]["name"]),
                ("no range", p => p["pieces"][0]["name"] = "Shed"),
                ("no stump", p => p["pieces"][1]["name"] = "Block"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a piece without ladders", p => ((JObject)p["pieces"][0]).Remove("ladders")),
                ("a ladder without a height", p => ((JObject)p["pieces"][0]["ladders"][0]).Remove("height")),
                ("a ladder without its mesh", p => ((JObject)p["pieces"][0]["ladders"][0]).Remove("mesh")),
                ("a ladder with a mesh the piece lacks", p => p["pieces"][0]["ladders"][0]["mesh"] = "Rungs"),
                ("a flat ladder", p => p["pieces"][0]["ladders"][0]["height"] = 0f),
                ("no hearth light", p => p["pieces"][0]["lights"][0]["name"] = "Fire"),
                ("a room inside out", p => p["anchors"]["roomBack"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)),
                ("a short anchor", p => p["anchors"]["roomBack"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(ForgeStoreBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void Doorways_AreHighAndWideEnough_AndStandClear()
        {
            foreach ((string anchor, bool alongX) in new[] { ("doorEdric", true), ("doorShop", false), ("doorBack", false) })
            {
                float[] door = _facts.Anchor(anchor);   // x, x, y, y, z, z
                float width = alongX ? door[1] - door[0] : door[5] - door[4];
                Assert.GreaterOrEqual(width, DOOR_WIDTH - 0.001f, anchor + " width");
                Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT - 0.001f, anchor + " height");
                var centre = new Vector3((door[0] + door[1]) * 0.5f, door[2] + 0.05f + DOOR_HEIGHT * 0.5f, (door[4] + door[5]) * 0.5f);
                float across = width * 0.5f - 0.1f, tall = DOOR_HEIGHT * 0.5f - 0.05f;
                AssertClear(centre, alongX ? new Vector3(across, tall, 0.7f) : new Vector3(0.7f, tall, across), anchor);
            }
        }

        [Test]
        public void Floors_AreUnderTheirRooms_AndNoStepIsTooHigh()
        {
            Transform range = Piece(RANGE);
            float Top(string walk)
            {
                Transform floor = range.Find(walk);
                Assert.IsNotNull(floor, $"walk surface '{walk}'");
                Assert.IsNotNull(floor.GetComponent<BoxCollider>(), walk);
                return floor.localPosition.y + floor.localScale.y * 0.5f;
            }
            Assert.AreEqual(_facts.Anchor("roomEdric")[2], Top("Room_Walk"), 0.01f);
            Assert.AreEqual(_facts.Anchor("roomBack")[2], Top("Store_Walk"), 0.01f);
            Assert.AreEqual(_facts.Anchor("roomLoft")[2], Top("Loft_South"), 0.01f);
            Assert.Less(Top("Room_Walk") - Top("Workshop_Walk"), STEP, "workshop to Edric's room");
            Assert.Less(Top("Store_Walk") - Top("Porch_Walk"), STEP, "porch to shop");
            Assert.Less(Top("Porch_Walk"), STEP, "ground (0) to porch");
            Assert.Less(Top("Workshop_Walk") - 0.25f, STEP, "the court's ground by the forge (0.25) to the cinder floor");
        }

        [Test]
        public void TheLayout_MustHaveBothBuildingsWhereTheModelWasBuilt()
        {
            Assert.IsTrue(ForgeStoreBuilder.CanSeat(_facts.Centre, _facts.Store, out _, out string problem), problem);
            Assert.IsFalse(ForgeStoreBuilder.CanSeat(_facts.Centre + Vector2.right, _facts.Store, out _, out problem));
            Assert.IsNotNull(problem);
            Assert.IsFalse(ForgeStoreBuilder.CanSeat(_facts.Centre, _facts.Store + Vector2.up, out _, out problem));
            Assert.IsNotNull(problem);
        }

        /// <summary>The places everyone may use lie in no restricted box; the loft's box meets the back room's at the opening.</summary>
        [Test]
        public void RestrictedBoxes_LeaveThePublicPlacesOut_AndHaveNoGapAtTheLoft()
        {
            Vector3 stump = Piece(STUMP).localPosition;
            var free = new (string what, Vector3 at)[]
            {
                ("the anvil", stump), ("Edric at the anvil", stump + Point(_facts.Anchor("edricDay"))),
                ("the passage", new Vector3(-18.5f - _facts.Centre.x, 0.4f, -1.5f - _facts.Centre.y)), ("the porch", new Vector3(-5f - _facts.Centre.x, 0.3f, -1f - _facts.Centre.y)),
                ("the court", new Vector3(-14f - _facts.Centre.x, 0.2f, -6f - _facts.Centre.y)),
            };
            foreach (string room in new[] { "roomEdric", "roomBack", "roomShop", "roomLoft", "doorLoft" })
            {
                float[] box = _facts.Anchor(room);
                foreach ((string what, Vector3 at) in free)
                    Assert.IsFalse(Inside(at, box, 0f) && at.y >= box[2] - 0.5f && at.y <= box[3], $"{what} is in {room}");
            }
            Assert.GreaterOrEqual(_facts.Anchor("doorLoft")[1], _facts.Anchor("roomBack")[0], "loft opening to back room");
            Assert.LessOrEqual(_facts.Anchor("doorLoft")[0], _facts.Anchor("roomLoft")[1], "loft to its opening");
        }

        /// <summary>Straight down from above, a roof answers everywhere over the rooms and the loft: nobody drops through the shingles.</summary>
        [Test]
        public void TheRoofs_HaveNoHole()
        {
            float left = -20.3f - _facts.Centre.x, right = -6.2f - _facts.Centre.x, near = -4f - _facts.Centre.y, far = 1.4f - _facts.Centre.y;
            for (float x = left; x <= right; x += 0.2f)
                for (float z = near; z <= far; z += 0.2f)
                {
                    Vector3 from = _instance.transform.TransformPoint(new Vector3(x, 9f, z));
                    Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit hit, 9f, ~0, QueryTriggerInteraction.Ignore), $"nothing under {x}, {z}");
                    Assert.IsTrue(hit.collider.name.StartsWith("Roof_") || hit.collider.name.StartsWith("Loft_E_"), $"'{hit.collider.name}' (a roof, or the loft wall's top) at x {x + _facts.Centre.x:F1}, z {z + _facts.Centre.y:F1}");
                }
        }

        [Test]
        public void TheLanes_AndThePassage_AreClear()
        {
            foreach ((string name, float[] b) in Lanes)
                AssertClear(new Vector3((b[0] + b[1]) * 0.5f - _facts.Centre.x, (b[2] + b[3]) * 0.5f, (b[4] + b[5]) * 0.5f - _facts.Centre.y),
                    new Vector3((b[1] - b[0]) * 0.5f, (b[3] - b[2]) * 0.5f, (b[5] - b[4]) * 0.5f), name);
        }

        [Test]
        public void EverySpot_HasRoomToStand_InTheRightRoom()
        {
            Transform stump = Piece(STUMP);
            float[] day = _facts.Anchor("edricDay");
            AssertBodyFits(stump.localPosition + Point(day), "Edric at the anvil");
            Vector3 anvil = stump.localPosition;
            for (int i = 0; i < 8; i++)   // the player's place at the anvil is any side of it
            {
                Vector3 round = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.95f;
                AssertBodyFits(anvil + round, $"round the anvil at {i * 45}°");
            }
            foreach ((string spot, string room) in new[] { ("edricNight", "roomEdric"), ("storekeeperDay", "roomShop"), ("shopFloor", "roomShop"), ("storekeeperNight", "roomBack") })
            {
                AssertBodyFits(Point(_facts.Anchor(spot)), spot);
                Assert.IsTrue(Inside(Point(_facts.Anchor(spot)), _facts.Anchor(room), BODY), $"{spot} is in {room}");
            }
        }

        [Test]
        public void BedsAndChests_StandFree_InsideTheirRooms()
        {
            // The pallet bed is 2 x 1.08 m along x, the chests about 0.8 x 1.3 m along z.
            foreach ((string anchor, string room, float halfX, float halfZ, float height) in new[]
            {
                ("edricBed", "roomEdric", 1f, 0.54f, 0.5f), ("storekeeperBed", "roomBack", 1f, 0.54f, 0.5f),
                ("chest", "roomBack", 0.4f, 0.65f, 0.6f), ("lockedChest", "roomBack", 0.4f, 0.65f, 0.6f),
            })
            {
                float[] at = _facts.Anchor(anchor), box = _facts.Anchor(room);
                Assert.IsTrue(at[0] - halfX > box[0] - 0.02f && at[0] + halfX < box[1] + 0.02f && at[2] - halfZ > box[4] - 0.02f && at[2] + halfZ < box[5] + 0.02f, $"{anchor} is inside {room}");
                AssertClear(Point(at) + Vector3.up * (0.06f + height * 0.5f), new Vector3(halfX - 0.05f, height * 0.5f, halfZ - 0.05f), anchor);
            }
        }

        [Test]
        public void Ladders_WearASkin_AndHaveRoomForAClimber()
        {
            var ladders = _instance.GetComponentsInChildren<Ladder>(true);
            Assert.AreEqual(2, ladders.Length);
            foreach (JToken entry in Parts()["pieces"][0]["ladders"])
            {
                string name = (string)entry["name"];
                Transform ladder = Piece(RANGE).Find(name + " (climb)");
                Assert.IsNotNull(ladder, name);
                float height = (float)entry["height"];
                Assert.IsNotNull(ladder.GetComponent<Ladder>().Skin, name + ": a skin puts the rungs where the climb clips look for them");
                Assert.IsFalse(Piece(RANGE).Find((string)entry["mesh"]).gameObject.activeSelf, name + ": the model's own ladder is hidden");
                Assert.AreEqual(_facts.Anchor("roomLoft")[2], ladder.localPosition.y + height, 0.011f, name + " ends on the loft's floor");
                Vector3 behind = _instance.transform.InverseTransformPoint(ladder.TransformPoint(new Vector3(0f, 0f, -0.42f)));
                AssertClear(behind + Vector3.up * ((height + BODY_HEIGHT) * 0.5f + 0.1f), new Vector3(0.24f, (height + BODY_HEIGHT) * 0.5f - 0.1f, 0.24f), name + ": the climber's shaft");
                Vector3 landing = _instance.transform.InverseTransformPoint(ladder.TransformPoint(new Vector3(0f, height, 0.83f)));
                AssertBodyFits(landing, name + ": where the climb ends");
                Vector3 foot = _instance.transform.InverseTransformPoint(ladder.TransformPoint(new Vector3(0f, 0f, -0.8f)));
                AssertBodyFits(foot + Vector3.up * 0.05f, name + ": its foot");
            }
        }

        [Test]
        public void Lights_FollowTheClock_OffByDefault_EachWithTheRange()
        {
            foreach (string name in new[] { "HearthEmbers", "PassageLantern", "PorchLantern", "ForgeLantern", "EdricCandle", "StoreCandle", "ShopCandle" })
            {
                Transform holder = Piece(RANGE).Find(name);
                Assert.IsNotNull(holder, name);
                bool hearth = name == "HearthEmbers";   // burns by day, banked at night
                Assert.AreEqual(!hearth, holder.GetComponent<ClockNightLight>() != null, name);
                Assert.AreEqual(hearth, holder.GetComponent<ClockHearth>() != null, name);
                Light light = holder.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(light, name);
                Assert.IsFalse(light.enabled, name + ": the clock switches it on");
            }
            Assert.AreEqual(7, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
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
                        bool stands = false;
                        foreach (BoxCollider collider in piece.GetComponentsInChildren<BoxCollider>(true))
                            stands |= collider.name == (string)box["name"] && Vector3.Distance(piece.InverseTransformPoint(collider.transform.TransformPoint(collider.center)), centre) < 0.01f
                                      && Vector3.Distance(Vector3.Scale(collider.size, collider.transform.localScale), size) < 0.01f;
                        Assert.IsTrue(stands, $"{name}: no box '{(string)box["name"]}' where the parts file says (rebuild the prefab)");
                    }
            }
            Assert.LessOrEqual((int)Parts()["total"], BUDGET, "the triangle budget (spec-area-1-forge-company-store)");
        }
    }
}
