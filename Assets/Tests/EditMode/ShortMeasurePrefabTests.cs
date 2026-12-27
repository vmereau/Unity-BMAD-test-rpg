using System.Collections.Generic;
using System.IO;
using Game.Editor.World;
using Game.Player;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The contract the game relies on in the generated Short Measure prefab (Tools/World/Build Short Measure Prefab), with
    /// every piece where the model script put it: doorways high and wide enough and clear; both stairs, the cellar's stair and
    /// its ladder walkable from end to end; the common room's middle empty; its walls shut the garrison's ring but for one
    /// door; the restricted boxes cover the house's rooms and the guards' corner and leave the public ones out; lanterns
    /// follow the clock and hearths burn by day. Sizes come from the model's parts file.
    /// </summary>
    public class ShortMeasurePrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/ShortMeasure/ShortMeasure.prefab";
        private const string MODEL = "Assets/_Game/Art/Environment/Camp/models/short measure/";
        private const string PARTS = MODEL + "ShortMeasure.json", GROUND = MODEL + "Source~/short_measure_ground.json";
        private const string PLAYER = "Assets/_Game/Data/Config/PlayerConfig.asset";
        private const string PIECES = "Pieces/", HOUSE = "House", CELLAR = "Cellar", HOUSE_AREA = "RA_ShortMeasure", GUARDS = "RA_ShortMeasureGuards";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const int BUDGET = 85000;                          // spec-area-1-short-measure, raised by the user
        /// <summary>World boxes (min x, max x, min z, max z) people walk through: nothing solid of the tavern stands in them.</summary>
        private static readonly (string name, float[] box)[] Lanes =
        {
            ("fort road", new[] { -10.1f, -7.2f, -30f, -13f }), ("Timberworks lane", new[] { -32f, -10f, -12.2f, -8.8f }), ("back alley, 2 m", new[] { -31.2f, -29.2f, -25f, -12.5f }),
            ("the garrison's yard", new[] { -27f, -20f, -33f, -29.4f }),
        };
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 1700f);

        private GameObject _instance;
        private ShortMeasureBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Short Measure Prefab");
            JObject parts = Parts();
            Assert.IsTrue(ShortMeasureBuilder.TryRead(parts, out _facts, out string problem), problem);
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

        /// <summary>A point of the world (x, y, z), as the instance stands far away.</summary>
        private Vector3 World(float x, float y, float z) => Away + new Vector3(x - _facts.Centre.x, y, z - _facts.Centre.y);

        /// <summary>Nothing solid of the prefab but walk surfaces touches this box, given in a frame of the prefab.</summary>
        private void AssertClear(Transform frame, Vector3 centre, Vector3 half, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(frame.TransformPoint(centre), half, frame.rotation, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"{what}: '{hit.transform.parent.parent.name}/{hit.name}' is in the way");
        }

        private void AssertBodyFits(Transform frame, Vector3 feet, string what) =>
            AssertClear(frame, feet + Vector3.up * (0.1f + (BODY_HEIGHT - 0.1f) * 0.5f), new Vector3(BODY, (BODY_HEIGHT - 0.1f) * 0.5f, BODY) * 0.98f, what);

        private static Vector3 Point(float[] anchor) => new Vector3(anchor[0], anchor[1], anchor[2]);

        /// <summary>Whether a point of the house's frame lies in a restricted box of this area.</summary>
        private bool Restricted(string area, Vector3 local)
        {
            foreach (ShortMeasureBuilder.AreaBox box in _facts.Restricted)   // House and Cellar share one frame
                if (box.Area == area && local.x >= box.Box[0] && local.x <= box.Box[1] && local.y >= box.Box[2] && local.y <= box.Box[3] && local.z >= box.Box[4] && local.z <= box.Box[5]) return true;
            return false;
        }

        private Vector3 Middle(string room, float up)
        {
            float[] b = _facts.Anchor(room);
            return new Vector3((b[0] + b[1]) * 0.5f, b[2] + up, (b[4] + b[5]) * 0.5f);
        }

        /// <summary>The walk surface under a point of the house's frame, within reach of a step.</summary>
        private float FloorUnder(Vector3 local, string what)
        {
            Vector3 from = Piece(HOUSE).TransformPoint(local + Vector3.up * 0.6f);
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 1.4f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.transform.IsChildOf(_instance.transform) && _walk.Contains(hit.collider.name)) best = Mathf.Max(best, hit.point.y);
            Assert.Greater(best, float.NegativeInfinity, $"{what}: no floor under {local}");
            return best - Piece(HOUSE).position.y;
        }

        /// <summary>A body goes along a line of points: a floor under every step of 10 cm, no jump over a step, nothing in the way.</summary>
        private void AssertWalk(string what, params Vector3[] points)
        {
            float floor = FloorUnder(points[0], what);
            for (int i = 1; i < points.Length; i++)
            {
                float length = Vector3.Distance(points[i - 1], points[i]);
                for (float at = 0f; at <= length; at += 0.1f)
                {
                    Vector3 p = Vector3.Lerp(points[i - 1], points[i], at / length);
                    float next = FloorUnder(new Vector3(p.x, floor, p.z), $"{what}, leg {i}");
                    Assert.Less(Mathf.Abs(next - floor), STEP, $"{what}, leg {i}: a step at {p}");
                    floor = next;
                    foreach (Collider hit in Physics.OverlapCapsule(Piece(HOUSE).TransformPoint(new Vector3(p.x, floor + 0.35f + BODY, p.z)), Piece(HOUSE).TransformPoint(new Vector3(p.x, floor + BODY_HEIGHT - BODY, p.z)), BODY * 0.95f, ~0, QueryTriggerInteraction.Ignore))
                        Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name), $"{what}, leg {i}: '{hit.transform.parent.parent.name}/{hit.name}' is in the way at {p}");
                }
            }
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(ShortMeasureBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            JToken With(JObject parts, string list)
            {
                foreach (JToken piece in parts["pieces"])
                    if (((JArray)piece[list]).Count > 0) return piece;
                Assert.Fail("no piece has " + list);
                return null;
            }
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99), ("no pieces", p => p.Remove("pieces")), ("no cellar", p => p["pieces"][1]["name"] = "Hole"),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)), ("no floor", p => p.Remove("floor")),
                ("no holes", p => p["holes"] = new JArray()), ("a hole inside out", p => p["holes"][0] = new JArray(1f, 1f, 0f, 0f)),
                ("two pieces of one name", p => p["pieces"][3]["name"] = p["pieces"][2]["name"]),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a piece without ladders", p => ((JObject)p["pieces"][0]).Remove("ladders")), ("a flat ladder", p => With(p, "ladders")["ladders"][0]["height"] = 0f),
                ("a lamp of another name", p => With(p, "lamps")["lamps"][0]["name"] = "Lamp"), ("no hearth light", p => With(p, "lights")["lights"][0]["name"] = "Fire"),
                ("a room inside out", p => p["anchors"]["roomHall"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)), ("a short hinge", p => p["anchors"]["hingeRoom1"] = new JArray(1f, 2f)),
                ("no restricted ground", p => p.Remove("restricted")), ("a restricted box in a piece that is not there", p => p["restricted"][0]["piece"] = "Kennels"),
                ("a third restricted area", p => p["restricted"][0]["area"] = "RA_Other"), ("no guards' corner", p => ((JArray)p["restricted"]).Last.Remove()),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(ShortMeasureBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void TheLayout_MustHaveTheTavernWhereTheModelWasBuilt()
        {
            Assert.IsTrue(ShortMeasureBuilder.CanSeat(_facts.Centre, out _, out string problem), problem);
            Assert.IsFalse(ShortMeasureBuilder.CanSeat(_facts.Centre + Vector2.right, out _, out problem));
            Assert.IsNotNull(problem);
        }

        [Test]
        public void CutHoles_OpensTheCellarAndTheHatch_AndNothingElse()
        {
            const int cells = 1024;   // the scene terrain's 1000 m on 1024 hole cells
            const float size = 1000f, cell = size / cells;
            var holes = new bool[cells, cells];
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++) holes[z, x] = true;
            Assert.IsTrue(ShortMeasureBuilder.CutHoles(holes, new Vector2(-size * 0.5f, -size * 0.5f), size));
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    float atX = (x + 0.5f) * cell - size * 0.5f, atZ = (z + 0.5f) * cell - size * 0.5f;
                    bool listed = false;
                    foreach (JToken hole in _facts.Holes) listed |= atX > (float)hole[0] && atX < (float)hole[2] && atZ > (float)hole[1] && atZ < (float)hole[3];
                    if (listed == holes[z, x]) Assert.Fail($"the cell at {atX:F2}, {atZ:F2} is {(listed ? "solid over the cellar" : "open beside it")}");
                }
        }

        [Test]
        public void Doorways_AreHighAndWideEnough_AndStandClear()
        {
            foreach (string anchor in new[] { "doorMain", "doorAlley", "doorYard", "doorGuards", "doorCasks", "doorStore", "doorService", "doorDormitory", "doorBalcony", "doorKeeper", "doorRoom1", "doorRoom2", "doorRoom3" })
            {
                float[] door = _facts.Anchor(anchor);
                bool alongX = door[1] - door[0] > door[5] - door[4];
                float width = alongX ? door[1] - door[0] : door[5] - door[4];
                Assert.GreaterOrEqual(width, DOOR_WIDTH - 0.001f, anchor + " width");
                Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT - 0.001f, anchor + " height");
                float across = width * 0.5f - 0.12f, tall = DOOR_HEIGHT * 0.5f - 0.05f;
                AssertClear(Piece(HOUSE), Middle(anchor, 0.05f + DOOR_HEIGHT * 0.5f), alongX ? new Vector3(across, tall, 0.45f) : new Vector3(0.45f, tall, across), anchor);
            }
        }

        [Test]
        public void EveryRoom_IsReachedOnFoot()
        {
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            AssertWalk("main door to the bar", P(7.2f, 0f, 1.65f), P(3f, 0f, 2.6f), P(0.7f, 0f, 3.2f));
            AssertWalk("the stair and the gallery", P(7.15f, 0f, 5.75f), P(7.15f, 0f, 6.9f), P(1f, 3.2f, 6.9f), P(-1.6f, 3.2f, 6.9f), P(-1.6f, 3.2f, -0.35f), P(5.45f, 3.2f, -0.35f));
            AssertWalk("room 1", P(-0.85f, 3.2f, -0.35f), P(-0.85f, 3.2f, -2.4f));
            AssertWalk("room 2", P(1.5f, 3.2f, -0.35f), P(1.5f, 3.2f, -2.2f));
            AssertWalk("room 3 and the balcony", P(5.45f, 3.2f, -0.35f), P(5.45f, 3.2f, -4.3f), P(8.5f, 3.2f, -4.3f));
            AssertWalk("the dormitory from the gallery", P(-1.6f, 3.2f, 2.8f), P(-3.4f, 3.2f, 2.8f));
            AssertWalk("the kitchen from the hall", P(-1.2f, 0f, 6.1f), P(-3.4f, 0f, 6.1f));
            AssertWalk("the service stair", P(-7.2f, 0f, 1.1f), P(-7.2f, 0f, 1.45f), P(-7.2f, 3.2f, 6.55f));
            AssertWalk("the ration store", P(-5.55f, 0f, -0.4f), P(-5.55f, 0f, -2f));
            AssertWalk("the keeper's room", P(-5.55f, 3.2f, -0.4f), P(-5.55f, 3.2f, -2.4f));
            AssertWalk("the cask room", P(-1.5f, 0f, -0.3f), P(-1.5f, 0f, -1.8f));
            AssertWalk("down to the cellar", P(-2.2f, 0f, -1.9f), P(-2.2f, 0f, -2.15f), P(-2.2f, -2.55f, -6.45f), P(-3.4f, -2.55f, -6.2f), P(-3.4f, -2.55f, -2.57f), P(-8.1f, -2.55f, -2.57f));
            AssertWalk("the guards' corner to the yard door", P(5.4f, 0f, -0.3f), P(5.4f, 0f, -2.6f), P(4.45f, 0f, -4f), P(4.45f, 0f, -7.3f));
            AssertWalk("the alley door", P(-6.6f, 0f, 1.1f), P(-7.6f, 0f, 1.1f));
        }

        /// <summary>Room 2's window over the lean-to: a wall to chest height under it, and too low for a crouched body, so it is no way out.</summary>
        [Test]
        public void TheYardWindow_IsAWindow_NobodyGetsThroughIt()
        {
            float[] opening = _facts.Anchor("yardWindow");
            float floor = _facts.Anchor("doorBalcony")[2];   // the upper floor
            var player = AssetDatabase.LoadAssetAtPath<PlayerConfigSO>(PLAYER);
            Assert.IsNotNull(player, PLAYER);
            Assert.GreaterOrEqual(opening[2] - floor, 0.8f, "the sill");
            Assert.Less(opening[3] - opening[2], player.crouchedHeight - 0.2f, "the opening is lower than a crouched player");
            float x = (opening[0] + opening[1]) * 0.5f, z = (opening[4] + opening[5]) * 0.5f;
            bool Wall(float y)
            {
                foreach (Collider hit in Physics.OverlapBox(Piece(HOUSE).TransformPoint(new Vector3(x, y, z)), new Vector3(0.3f, 0.04f, 0.05f), Piece(HOUSE).rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.name.StartsWith("Wall_South"))
                        return true;
                return false;
            }
            foreach ((float y, string what) in new[] { (floor + 0.2f, "at the foot"), (floor + 0.5f, "at the knees"), (opening[2] - 0.1f, "under the sill"), (opening[3] + 0.15f, "over the window") })
                Assert.IsTrue(Wall(y), "solid wall " + what);
            AssertClear(Piece(HOUSE), new Vector3(x, (opening[2] + opening[3]) * 0.5f, z), new Vector3(0.35f, 0.3f, 0.2f), "the opening itself");
        }

        /// <summary>A brawl needs floor: 6 m from the bar to the window table, 3.8 m from the gallery's posts to the table by the stair.</summary>
        [Test]
        public void TheCommonRoomsMiddle_IsEmpty() =>
            AssertClear(Piece(HOUSE), new Vector3(3.26f, 1.1f, 2.53f), new Vector3(3f, 0.9f, 1.9f), "the middle of the common room");

        [Test]
        public void TheHatchLadder_HasRoomForAClimber()
        {
            var ladders = _instance.GetComponentsInChildren<Ladder>(true);
            Assert.AreEqual(1, ladders.Length);
            Assert.IsNotNull(ladders[0].Skin, "a skin puts the rungs where the climb clips look for them");
            Transform ladder = ladders[0].transform;
            Assert.AreEqual(Piece(CELLAR), ladder.parent);
            foreach (JToken piece in Parts()["pieces"])
                foreach (JToken entry in piece["ladders"])
                {
                    float height = (float)entry["height"];
                    AssertClear(ladder, new Vector3(0f, height * 0.5f + 0.1f, -0.42f), new Vector3(0.24f, height * 0.5f - 0.1f, 0.24f), "the climber's shaft");
                    AssertClear(ladder, new Vector3(0f, height + 1f, -0.42f), new Vector3(0.24f, 0.8f, 0.24f), "over the hatch");
                    AssertBodyFits(ladder, new Vector3(0f, height, 0.83f), "where the climb ends");
                }
            // Stores in the shaft's mouth leave NPCs no way to the ladder's foot: the bake then drops the shaft's floor.
            AssertClear(Piece(CELLAR), new Vector3(-7.55f, -1.6f, -2.17f), new Vector3(0.85f, 0.85f, 0.6f), "from the ladder's foot into the cellar");
        }

        [Test]
        public void Lanes_StayClear_AndTheDoorStepsAreLow()
        {
            foreach ((string name, float[] b) in Lanes)
                AssertClear(_instance.transform, new Vector3((b[0] + b[1]) * 0.5f - _facts.Centre.x, 1.6f, (b[2] + b[3]) * 0.5f - _facts.Centre.y), new Vector3((b[1] - b[0]) * 0.5f, 0.9f, (b[3] - b[2]) * 0.5f), name);
            // From the ground outside each door up to its floor, walking in: the highest solid under each 10 cm rises by less than a step.
            JObject ground = JObject.Parse(File.ReadAllText(GROUND));
            float[][] heights = ground["heights"].ToObject<float[][]>();
            float minX = (float)ground["minX"], minZ = (float)ground["minZ"], step = (float)ground["step"];
            foreach ((string door, Vector3 outward) in new[] { ("doorMain", Vector3.right), ("doorAlley", Vector3.left), ("doorYard", Vector3.back) })
            {
                float last = float.NaN;
                for (float at = 2.4f; at >= -0.4f; at -= 0.1f)
                {
                    Vector3 local = Middle(door, 0f) + outward * at;
                    int row = Mathf.RoundToInt((local.z + _facts.Centre.y - minZ) / step), column = Mathf.RoundToInt((local.x + _facts.Centre.x - minX) / step);
                    float top = heights[row][column] - _facts.Floor;
                    foreach (RaycastHit hit in Physics.RaycastAll(Piece(HOUSE).TransformPoint(local + Vector3.up * 0.8f), Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.transform.IsChildOf(_instance.transform)) top = Mathf.Max(top, hit.point.y - Piece(HOUSE).position.y);
                    if (!float.IsNaN(last)) Assert.Less(Mathf.Abs(top - last), STEP, $"{door}: a step of {top - last:F2} m at {at:F1} m outside");
                    last = top;
                }
                Assert.AreEqual(0f, last, 0.02f, door + " ends on the floor");
            }
        }

        /// <summary>The garrison's ring: at a body's height the south wall and the west wall south of the second gate are solid but at the yard door.</summary>
        [Test]
        public void TheWallsOnTheGarrison_AreShut_ButForTheYardDoor()
        {
            bool Shut(Vector3 from, Vector3 along)
            {
                foreach (RaycastHit hit in Physics.SphereCastAll(Piece(HOUSE).TransformPoint(from), 0.25f, along, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.transform.IsChildOf(Piece(HOUSE)) && hit.transform.name.StartsWith("Wall_")) return true;   // a crate or a rack behind a gap doesn't shut it
                return false;
            }
            float[] door = _facts.Anchor("doorYard");
            for (float x = -7.85f; x <= 7.85f; x += 0.1f)
                if (x < door[0] - 0.3f || x > door[1] + 0.3f) Assert.IsTrue(Shut(new Vector3(x, 0.9f, -8.6f), Vector3.forward), $"the south wall is open at x {x:F1}");
            for (float z = -7.6f; z <= -4.1f; z += 0.1f) Assert.IsTrue(Shut(new Vector3(-8.9f, 0.9f, z), Vector3.right), $"the west wall is open at z {z:F1}");
        }

        [Test]
        public void RestrictedGround_CoversTheHouseAndTheGuardsCorner_AndLeavesThePublicRoomsOut()
        {
            foreach (string room in new[] { "roomKitchen", "roomStore", "roomCasks", "roomKeeper", "roomCellar" })
            {
                Assert.IsTrue(Restricted(HOUSE_AREA, Middle(room, 1.2f)), room);
                Assert.IsFalse(Restricted(GUARDS, Middle(room, 1.2f)), room);
            }
            Assert.IsTrue(Restricted(GUARDS, Middle("roomGuards", 1.2f)));
            Assert.IsFalse(Restricted(HOUSE_AREA, Middle("roomGuards", 1.2f)));
            var free = new List<(string what, Vector3 at)> { ("the balcony", new Vector3(8.5f, 4.1f, -4.3f)), ("Harl's spot", Point(_facts.Anchor("roadSpot")) + Vector3.up), ("the main door's step", new Vector3(8.8f, 0.7f, 1.65f)),
                ("the alley's step", new Vector3(-8.3f, 0.8f, 1.1f)), ("the yard step", new Vector3(4.45f, 0.8f, -8.1f)) };
            foreach (string room in new[] { "roomHall", "roomDormitory", "room1", "room2", "room3" }) free.Add((room, Middle(room, 1.2f)));
            for (float z = -0.9f; z < 7.4f; z += 0.5f) free.Add(($"the gallery at z {z:F1}", new Vector3(-1.6f, 4.1f, z)));
            for (float z = 1.4f; z < 7.2f; z += 0.5f) free.Add(($"the hall by the kitchen wall at z {z:F1}", new Vector3(-2f, 0.9f, z)));
            foreach ((string what, Vector3 at) in free) Assert.IsFalse(Restricted(HOUSE_AREA, at) || Restricted(GUARDS, at), what + " is free");
            foreach (ShortMeasureBuilder.AreaBox house in _facts.Restricted)
                foreach (ShortMeasureBuilder.AreaBox guards in _facts.Restricted)
                    if (house.Area == HOUSE_AREA && guards.Area == GUARDS)
                        Assert.IsFalse(house.Box[0] < guards.Box[1] && guards.Box[0] < house.Box[1] && house.Box[2] < guards.Box[3] && guards.Box[2] < house.Box[3] && house.Box[4] < guards.Box[5] && guards.Box[4] < house.Box[5], house.Name + " overlaps the guards' corner");
        }

        [Test]
        public void Lights_FollowTheClock_TheHearthsAreClockHearths_AndTheCellarBurnsAtAllHours()
        {
            var night = new List<string> { "HallLantern", "GalleryCandle", "GuardsLantern", "StoreLantern", "CaskLantern", "DoorLantern", "KitchenLantern", "Room1Candle", "Room2Candle", "Room3Candle", "DormitoryCandle", "KeeperCandle", "KitchenCandle" };
            // The kitchen's fire is the bread oven's, a cooking station of the scene: the prefab keeps its chimney smoke only.
            var fires = new List<string> { "HallHearthFire", "GuardsHearthFire" };
            int cellar = 0;
            foreach (Light light in _instance.GetComponentsInChildren<Light>(true))
            {
                Transform holder = light.transform.parent;
                if (holder.name == "CellarLantern")
                {
                    cellar++;
                    Assert.IsTrue(light.enabled, "the cellar's lantern is lit");
                    Assert.IsNull(holder.GetComponent<ClockNightLight>());
                }
                else if (fires.Remove(holder.name))
                {
                    var hearth = holder.GetComponent<ClockHearth>();
                    Assert.IsNotNull(hearth, holder.name);
                    Assert.IsNull(holder.GetComponent<ClockNightLight>(), holder.name);
                    var so = new SerializedObject(hearth);
                    Assert.IsNotNull(so.FindProperty("_light").objectReferenceValue, holder.name);
                    Assert.Less(so.FindProperty("_startHour").floatValue, so.FindProperty("_endHour").floatValue, holder.name + ": hours within one day");
                }
                else
                {
                    Assert.IsTrue(night.Remove(holder.name), $"an unexpected light '{holder.name}'");
                    Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), holder.name);
                    Assert.IsFalse(light.enabled, holder.name + ": the clock switches it on");
                }
            }
            Assert.AreEqual(1, cellar);
            Assert.IsEmpty(night);
            Assert.IsEmpty(fires);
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
            Assert.LessOrEqual((int)Parts()["total"], BUDGET, "the triangle budget (spec-area-1-short-measure)");
        }
    }
}
