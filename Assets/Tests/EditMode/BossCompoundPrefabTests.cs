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
    /// The contract the game relies on in the generated boss compound prefab (Tools/World/Build Boss Compound Prefab),
    /// with every piece where the model script put it: the doorways and the gate are high and wide enough and stand
    /// clear, the floors and decks are walk surfaces at the brief's heights joined by stairs a walker can climb, the
    /// roof stays under the inner palisade, the five lights are night lights, nothing stands on the fight pit's
    /// floor, the restricted boxes cover the house, the box and the garden and leave the public parts free, the herbs
    /// stand in their beds, and every piece is one movable object. Sizes come from the model's parts file.
    /// </summary>
    public class BossCompoundPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/BossCompound/BossCompound.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/boss compound/BossCompound.json";
        private const string PIECES = "Pieces/";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 0.9f;
        private const float STEP = 0.3f;                 // the player's stepOffset
        private const float SLOPE = 44f;                 // under the CharacterController's 45 degree limit
        private const float DOOR_LEAF_HEIGHT = 2.01f, DOOR_LEAF_WIDTH = 1.08f;   // Prefabs/World/Doors/Poor small door
        // The fight pit's floor (Area1_Blockout/FightPit, untouched): world x, z, and the height nothing may reach under.
        private static readonly Rect PitFloor = Rect.MinMaxRect(47.5f, 19.3f, 58f, 30f);
        private const float PIT_CLEAR_UNDER = 3f;
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private BossCompoundBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Boss Compound Prefab");
            JObject parts = Parts();
            Assert.IsTrue(BossCompoundBuilder.TryRead(parts, out _facts, out string problem), problem);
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

        /// <summary>A world point of the build brief, where the test's instance has it.</summary>
        private Vector3 At(float x, float y, float z) => _instance.transform.TransformPoint(new Vector3(x - _facts.Centre.x, y, z - _facts.Centre.y));

        private float WalkTop(string piece, string name)
        {
            Transform box = Piece(piece).Find(name);
            Assert.IsNotNull(box, $"walk surface '{piece}/{name}'");
            Assert.IsNotNull(box.GetComponent<BoxCollider>(), name);
            return box.position.y + box.localScale.y * 0.5f - Away.y;
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(BossCompoundBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("no house", p => p["pieces"][0]["name"] = "Hall"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a short anchor", p => p["anchors"]["house"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
                ("an unknown kit prop", p => KitProp(p)["kit"] = "SM_Nothing"),
                ("no herbs", p => p.Remove("herbs")),
                ("a herb in no piece", p => p["herbs"][0]["piece"] = "Nowhere"),
                ("no door", p => p.Remove("door")),
                ("a door of no height", p => p["door"]["scaleY"] = 0f),
                ("no restricted boxes", p => p["restricted"] = new JArray()),
                ("a restricted box inside out", p => p["restricted"][0][1] = -100f),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(BossCompoundBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        private static JToken KitProp(JObject parts)
        {
            foreach (JToken piece in parts["pieces"])
                foreach (JToken prop in piece["goods"]) return prop;
            Assert.Fail("the parts file places no kit prop");
            return null;
        }

        [Test]
        public void Doorways_AndTheGate_AreHighAndWideEnough_AndStandClear()
        {
            float[] house = _facts.Anchor("house");   // min x, max x, min z, max z, floor, wall top
            float[] gate = _facts.Anchor("gate");     // post x, post x, z, lintel
            float floor = house[4];
            Assert.GreaterOrEqual(gate[3] - floor, DOOR_HEIGHT, "the gate's lintel");
            Assert.GreaterOrEqual(gate[1] - gate[0] - 0.2f, DOOR_WIDTH, "between the gate's posts");
            // Each: a walker's box (0.6 m wide) through the opening, 0.5 m either side of the wall. World x, z of its middle.
            // The north door's sill is the box's floor (steps climb to it inside the hall): its y is the box's.
            float box = _facts.Anchor("box")[4];
            var openings = new (string name, Vector3 centre, bool wallAlongZ)[]
            {
                ("the west door", new Vector3(house[0], floor, 12.2f), true),
                ("the north door", new Vector3(50.3f, box, house[3]), false),
                ("the east door", new Vector3(house[1], floor, 13.35f), true),
                ("the partition's door", new Vector3(51f, floor, 13.7f), true),
                ("the gate", new Vector3((gate[0] + gate[1]) * 0.5f, floor, gate[2]), false),
            };
            float tall = (DOOR_HEIGHT - 0.15f) * 0.5f;
            foreach ((string name, Vector3 centre, bool wallAlongZ) in openings)
            {
                Vector3 at = At(centre.x, centre.y + 0.1f + tall, centre.z);
                Vector3 half = wallAlongZ ? new Vector3(0.5f, tall, 0.3f) : new Vector3(0.3f, tall, 0.5f);
                foreach (Collider hit in Physics.OverlapBox(at, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"'{hit.name}' stands in {name}");
            }
            // The west doorway takes the project's door leaf.
            JObject door = _facts.Door;
            Assert.AreEqual("House", (string)door["piece"]);
            Assert.GreaterOrEqual(DOOR_LEAF_HEIGHT * (float)door["scaleY"], DOOR_HEIGHT - 0.01f, "the leaf fills the doorway's height");
            Assert.GreaterOrEqual((float)door["opening"][1] - (float)door["opening"][0], DOOR_LEAF_WIDTH, "the doorway takes the leaf");
        }

        [Test]
        public void FloorsAndDecks_AreWalkSurfacesAtTheBriefsHeights_JoinedByStairsAWalkerCanClimb()
        {
            float floor = _facts.Anchor("house")[4];
            float landing = _facts.Anchor("landing")[4];
            float[] stand = _facts.Anchor("stand");   // min x, max x, min z, max z, front tier, back tier
            float box = _facts.Anchor("box")[4];
            Assert.AreEqual(floor, WalkTop("House", "Floor_Walk"), 0.01f, "the house floor");
            Assert.AreEqual(floor, WalkTop("Porch", "Porch_Walk"), 0.01f, "the porch is level with the floor");
            Assert.AreEqual(landing, WalkTop("Landing", "Landing_Walk"), 0.01f, "the landing");
            Assert.AreEqual(stand[4], WalkTop("Stand", "Front_Walk"), 0.01f, "the stand's front tier");
            Assert.AreEqual(landing, stand[4], 0.001f, "the landing runs on into the front tier");
            Assert.AreEqual(stand[5], WalkTop("Stand", "Back_Walk"), 0.01f, "the stand's back tier");
            Assert.AreEqual(box, WalkTop("Box", "Box_Walk"), 0.01f, "the box");
            float step = WalkTop("Stand", "Step_Walk");
            Assert.LessOrEqual(step - stand[4], STEP, "the step up from the front tier");
            Assert.LessOrEqual(stand[5] - step, STEP, "the step up to the back tier");
            foreach ((string piece, string name) in new[] { ("Stair", "Stair_Walk"), ("Porch", "GateSteps_Walk"), ("House", "DoorSteps_Walk"), ("Box", "GardenSteps_Walk") })
            {
                Transform stair = Piece(piece).Find(name);
                Assert.IsNotNull(stair, $"{piece}/{name}");
                Assert.IsNotNull(stair.GetComponent<BoxCollider>(), name);
                Assert.LessOrEqual(Vector3.Angle(stair.up, Vector3.up), SLOPE, $"{piece}/{name} is too steep to walk");
                Assert.Greater(Vector3.Angle(stair.up, Vector3.up), 5f, $"{piece}/{name} is a ramp");
            }
            float[] foot = _facts.Anchor("stairFoot");   // world x, ground y, z
            Assert.Less(foot[1], landing - 1.5f, "the stair comes down to the square");
        }

        [Test]
        public void BoxRoof_RunsIntoTheHouseRoof_UnderItsRidge_AndTheChimneyClearsIt()
        {
            float ridge = _facts.Anchor("ridgeWorldY")[0];
            float[] house = _facts.Anchor("house");   // min x, max x, min z, max z, floor, wall top
            Bounds main = RoofBounds("House"), wing = RoofBounds("Box");
            Assert.AreEqual(ridge, main.max.y, 0.1f, "the ridge anchor is the roof's top");
            Assert.Less(wing.max.y, main.max.y - 0.15f, "the box's ridge dies into the house's north slope, under its ridge");
            Assert.Less(wing.min.z, house[3] - 1f, "the box's roof reaches back over the house wall, onto the house roof");
            Assert.Greater(wing.min.z, (house[2] + house[3]) * 0.5f, "and stops short of the house's ridge");
            Assert.GreaterOrEqual(_facts.Anchor("chimneyTop")[1], ridge + 0.4f, "the chimney stands above the ridge");
            // The roof's lowest point is the eave's tip, 0.3 m outside the rails; the plates over the deck's edge stand higher.
            Assert.GreaterOrEqual(wing.min.y - _facts.Anchor("box")[4], 1.95f, "headroom under the tip of the box's eaves");
        }

        /// <summary>World bounds of a piece's roof mesh, as placed by the brief (the instance stands far away).</summary>
        private Bounds RoofBounds(string piece)
        {
            Renderer[] renderers = Piece(piece).Find("Roof").GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            bounds.center += new Vector3(_facts.Centre.x, 0f, _facts.Centre.y) - _instance.transform.position;
            return bounds;
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            var lights = new[] { ("House", "HearthFire"), ("Porch", "GateLantern"), ("Box", "FireBasket_West"), ("Box", "FireBasket_East"), ("DryingShed", "ShedCandle") };
            foreach ((string piece, string name) in lights)
            {
                Transform holder = Piece(piece).Find(name);
                Assert.IsNotNull(holder, name + " is not a child of the piece " + piece);
                Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), name);
                Light light = holder.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(light, name);
                Assert.IsFalse(light.enabled, name + ": ClockNightLight switches it on at dusk");
            }
            Assert.AreEqual(lights.Length, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void Nothing_StandsOnThePitFloor()
        {
            Vector3 lo = At(PitFloor.xMin, -2f, PitFloor.yMin), hi = At(PitFloor.xMax, PIT_CLEAR_UNDER, PitFloor.yMax);
            var pit = new Bounds((lo + hi) * 0.5f, hi - lo);
            foreach (Renderer renderer in _instance.GetComponentsInChildren<Renderer>(true))
                Assert.IsFalse(renderer.bounds.Intersects(pit), $"{renderer.transform.parent.name}/{renderer.name} reaches the pit floor");
            foreach (Collider collider in _instance.GetComponentsInChildren<Collider>(true))
                Assert.IsFalse(collider.bounds.Intersects(pit), $"collider '{collider.name}' reaches the pit floor");
        }

        [Test]
        public void ThePorch_CoversTheGangCornersMasonry_OutToTheLanding_AndIsRailed()
        {
            // the user's change of 2026-12-21: from above, no rubble of the den's back wall or the cellar passage's cap
            // shows between the den's roof and the porch (gang corner WALL_A x 41.95..42.9, S2 x 42.9..44.45)
            float floor = _facts.Anchor("house")[4];
            float[] porch = _facts.Anchor("porch"), landing = _facts.Anchor("landing");
            Assert.AreEqual(floor, WalkTop("Porch", "Porch_Walk_Strip"), 0.01f, "the porch's strip is level with the porch");
            Assert.LessOrEqual(porch[0], 41.95f + 0.01f, "the porch reaches the den wall's west face");
            Transform piece = Piece("Porch");
            for (float x = porch[0] + 0.25f; x < 44.45f; x += 0.3f)   // clear of the west rail, up to the steps' rail
                for (float z = porch[2] + 0.15f; z < landing[2] - 0.2f; z += 0.3f)   // short of the strip's rail
                {
                    float? top = null;
                    foreach (RaycastHit hit in Physics.RaycastAll(At(x, floor + 0.5f, z), Vector3.down, 1f))
                        if (!hit.collider.isTrigger && hit.transform.IsChildOf(piece) && (top == null || hit.point.y > top)) top = hit.point.y;
                    Assert.IsNotNull(top, $"no porch deck at ({x:F2}, {z:F2})");
                    Assert.AreEqual(floor, top.Value - Away.y, 0.06f, $"the porch's deck at ({x:F2}, {z:F2})");
                }
            foreach ((string rail, Vector3 from, Vector3 to) in new[]
                     {
                         ("Rail_West", At(porch[0] + 0.6f, floor + 0.6f, 12.2f), Vector3.left), ("Rail_Strip", At(43f, floor + 0.6f, landing[2] - 0.5f), Vector3.forward),
                         ("Rail_South", At(44f, floor + 0.6f, porch[2] + 0.6f), Vector3.back),
                         ("Skirt_South", At(44f, floor - 0.4f, porch[2] + 0.6f), Vector3.back), ("Skirt_North", At(43f, floor - 0.35f, landing[2] - 0.5f), Vector3.forward),
                         ("Rail_Steps", At(44.1f, floor + 0.6f, landing[2] - 0.3f), Vector3.right),
                     })
            {
                bool found = false;
                foreach (RaycastHit hit in Physics.RaycastAll(from, to, 1f))
                    found |= !hit.collider.isTrigger && hit.transform.IsChildOf(piece) && hit.collider.name == rail;
                Assert.IsTrue(found, $"no '{rail}' on the porch's edge");
            }
            // the user's change of 2026-12-21: over the rails the porch is open on the south and on the strip's north side
            for (float x = porch[0] - 0.4f; x < porch[1] - 0.3f; x += 0.4f)   // from over the den's roof, where the old screen ran on
                foreach ((string side, Vector3 from, Vector3 to) in new[]
                         {
                             ("south", At(x, floor + 1.5f, porch[2] + 0.6f), Vector3.back), ("strip's north", At(x, floor + 1.5f, landing[2] - 0.5f), Vector3.forward),
                         })
                    foreach (RaycastHit hit in Physics.RaycastAll(from, to, 1.5f))
                        Assert.IsFalse(!hit.collider.isTrigger && hit.transform.IsChildOf(piece), $"'{hit.collider.name}' closes the porch's {side} side over its rail at x {x:F2}");
        }

        [Test]
        public void RestrictedBoxes_CoverTheHouseTheBoxAndTheGarden_AndLeaveThePublicPartsFree()
        {
            float[] house = _facts.Anchor("house"), porch = _facts.Anchor("porch"), box = _facts.Anchor("box"), landing = _facts.Anchor("landing");
            float[] stand = _facts.Anchor("stand"), foot = _facts.Anchor("stairFoot");
            // A trespass test asks where the player's feet are.
            var inside = new List<(string, Vector3)>
            {
                ("the hall", new Vector3(48.5f, house[4] + 0.05f, 12.2f)), ("the count room", new Vector3(52.5f, house[4] + 0.05f, 12.2f)),
                ("the porch", new Vector3((porch[0] + porch[1]) * 0.5f, house[4] + 0.05f, 12.2f)),
                ("the porch over the den's wall", new Vector3(porch[0] + 0.3f, house[4] + 0.05f, 12.2f)),
                ("the porch's strip by the landing", new Vector3(porch[0] + 1f, house[4] + 0.05f, landing[2] - 0.2f)),
                ("the box", new Vector3((box[0] + box[1]) * 0.5f, box[4] + 0.05f, (box[2] + box[3]) * 0.5f)),
                ("the drying shed", new Vector3(55.1f, 3.95f, 12.2f)),
            };
            JObject parts = Parts();
            for (int i = 0; i < _facts.Herbs.Count; i++)
            {
                JToken herb = _facts.Herbs[i];
                Vector3 at = Piece((string)herb["piece"]).TransformPoint(new Vector3((float)herb["position"][0], (float)herb["position"][1], (float)herb["position"][2])) - Away;
                inside.Add(($"herb {i}", new Vector3(at.x + _facts.Centre.x, at.y, at.z + _facts.Centre.y)));
            }
            var outside = new (string, Vector3)[]
            {
                ("the landing", new Vector3((landing[0] + landing[1]) * 0.5f, landing[4] + 0.05f, (landing[2] + landing[3]) * 0.5f)),
                ("the landing under the gate steps", new Vector3(45.2f, landing[4] + 0.05f, landing[2] + 0.6f)),
                ("the stand's front tier", new Vector3(stand[1] - 0.5f, stand[4] + 0.05f, stand[2] + 0.5f)),
                ("the stand's back tier", new Vector3(stand[0] + 0.5f, stand[5] + 0.05f, stand[3] - 0.5f)),
                ("the stair's foot", new Vector3(foot[0], foot[1] + 0.05f, foot[2])),
                ("the pit floor under the box", new Vector3(52f, -0.7f, 18.5f)),
            };
            foreach ((string name, Vector3 at) in inside) Assert.IsTrue(Restricted(at), name + " is not restricted");
            foreach ((string name, Vector3 at) in outside) Assert.IsFalse(Restricted(at), name + " is restricted");
            Assert.IsNotNull(parts["restricted"]);
        }

        private bool Restricted(Vector3 at)
        {
            foreach (JToken b in _facts.Restricted)
                if (at.x >= (float)b[0] && at.x <= (float)b[1] && at.z >= (float)b[2] && at.z <= (float)b[3] && at.y >= (float)b[4] && at.y <= (float)b[5]) return true;
            return false;
        }

        [Test]
        public void Herbs_StandInTheirBeds_SixToABed()
        {
            Assert.AreEqual(12, _facts.Herbs.Count);
            var perBed = new Dictionary<string, int>();
            foreach (JToken herb in _facts.Herbs)
            {
                string name = (string)herb["piece"];
                perBed[name] = perBed.TryGetValue(name, out int n) ? n + 1 : 1;
                Transform bed = Piece(name);
                Transform frame = bed.Find("Colliders/Bed");
                Assert.IsNotNull(frame, name + " has no 'Bed' collider");
                Bounds bounds = frame.GetComponent<BoxCollider>().bounds;
                Vector3 at = bed.TransformPoint(new Vector3((float)herb["position"][0], (float)herb["position"][1], (float)herb["position"][2]));
                Assert.IsTrue(at.x > bounds.min.x && at.x < bounds.max.x && at.z > bounds.min.z && at.z < bounds.max.z, $"a herb of {name} stands outside its frame");
                Assert.Less(Mathf.Abs(at.y - bounds.max.y), 0.15f, $"a herb of {name} is not on the bed's earth");
            }
            foreach (KeyValuePair<string, int> pair in perBed) Assert.AreEqual(6, pair.Value, pair.Key);
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            // Each piece is one object, so that it can be moved or switched off by hand in the scene.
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
                var goods = (JArray)token["goods"];
                Transform holder = piece.Find("Goods");
                Assert.AreEqual(goods.Count, holder == null ? 0 : holder.childCount, name + ": kit props");
                if (holder == null) continue;
                Assert.IsTrue(new SerializedObject(holder.GetComponent("NavMeshModifier")).FindProperty("m_IgnoreFromBuild").boolValue, name + ": kit plants stay out of the bake");
                foreach (Collider collider in holder.GetComponentsInChildren<Collider>(true)) Assert.IsFalse(collider.enabled, $"{name}: the kit plant '{collider.name}' blocks");
            }
            Assert.LessOrEqual((int)Parts()["total"], 50000, "the triangle budget (spec-area-1-boss-compound)");
        }
    }
}
