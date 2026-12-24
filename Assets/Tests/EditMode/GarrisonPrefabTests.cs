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
    /// The contract the game relies on in the generated garrison prefab (Tools/World/Build Garrison Prefab), with every
    /// piece where the model script put it: with its gates shut nobody walks into the yard, with one open the yard is
    /// reached; the doorways are high and wide enough and stand clear; the six beds and the men's spots have room; the
    /// tower's ladder has a climber's shaft; the restricted ground covers the quarter and leaves the public places out;
    /// the six lights follow the clock; every piece is one movable object. Sizes come from the model's parts file.
    /// </summary>
    public class GarrisonPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/Garrison/Garrison.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Camp/models/garrison/Garrison.json";
        private const string PIECES = "Pieces/", YARD = "RA_Garrison", STORES = "RA_GarrisonStores", LEDGERS = "RA_GarrisonLedgerRoom";
        private const string GROUND = "Assets/_Game/Art/Environment/Camp/models/garrison/Source~/garrison_ground.json";
        private const float BANK = 1.9f;                           // world y: higher ground is the west bank's face (the yard is 0.6)
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const int BUDGET = 75000;                          // spec-area-1-garrison, raised by the user
        /// <summary>The palisade behind the garrison (layout.json, outer-fence): the yard's south and west side.</summary>
        private static readonly Vector2[] Palisade = { new Vector2(-14.4f, -48.6f), new Vector2(-31.5f, -43.3f), new Vector2(-46f, -37f), new Vector2(-47.5f, -32f), new Vector2(-50f, -28f), new Vector2(-53f, -20f) };
        // World x from, x to, z from, z to: ground the garrison must leave free.
        private static readonly (string name, float[] box)[] Lanes =
        {
            ("fort road", new[] { -10.4f, -7.2f, -40f, -21f }), ("fort road to the fields gate", new[] { -13.6f, -10f, -47.5f, -41.5f }), ("Timberworks lane", new[] { -30f, -6f, -12.2f, -8.8f }), ("the alley behind the staff house", new[] { -31.1f, -27.6f, -24.6f, -21f }),
        };
        /// <summary>The Short Measure's outer walls: world min x, max x, min z, max z.</summary>
        private static readonly float[] Tavern = { -27.4f, -11.6f, -28.9f, -13.6f };
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 1300f);

        private GameObject _instance;
        private GarrisonBuilder.Facts _facts;
        private HashSet<string> _walk;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Garrison Prefab");
            JObject parts = Parts();
            Assert.IsTrue(GarrisonBuilder.TryRead(parts, out _facts, out string problem), problem);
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

        /// <summary>Whether a world point (of the far instance) lies in a restricted box of this area.</summary>
        private bool Restricted(string area, Vector3 point)
        {
            foreach (GarrisonBuilder.AreaBox box in _facts.Restricted)
            {
                if (box.Area != area) continue;
                Vector3 local = BoxFrame(box).inverse.MultiplyPoint3x4(point);
                if (Mathf.Abs(local.x) <= box.Size.x * 0.5f && Mathf.Abs(local.y) <= box.Size.y * 0.5f && Mathf.Abs(local.z) <= box.Size.z * 0.5f) return true;
            }
            return false;
        }

        /// <summary>The box's middle and turn, as the place command gives them.</summary>
        private Matrix4x4 BoxFrame(GarrisonBuilder.AreaBox box)
        {
            Matrix4x4 frame = box.Piece.Length > 0 ? Piece(box.Piece).localToWorldMatrix : Matrix4x4.TRS(World(box.Frame.x, 0f, box.Frame.y), Quaternion.Euler(0f, box.Frame.z, 0f), Vector3.one);
            return frame * Matrix4x4.Translate(box.Centre);
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(GarrisonBuilder.TryRead(null, out _, out string problem));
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
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][3]["name"] = p["pieces"][2]["name"]),
                ("no barracks", p => p["pieces"][0]["name"] = "Shed"),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a piece without ladders", p => ((JObject)p["pieces"][0]).Remove("ladders")),
                ("a piece without lamps", p => ((JObject)p["pieces"][0]).Remove("lamps")),
                ("a ladder without its mesh", p => ((JObject)With(p, "ladders")["ladders"][0]).Remove("mesh")),
                ("a flat ladder", p => With(p, "ladders")["ladders"][0]["height"] = 0f),
                ("a lamp without a side", p => ((JObject)With(p, "lamps")["lamps"][0]).Remove("out")),
                ("a lamp of another name", p => With(p, "lamps")["lamps"][0]["name"] = "Lamp"),
                ("no hearth light", p => With(p, "lights")["lights"][0]["name"] = "Fire"),
                ("a room inside out", p => p["anchors"]["roomBarracks"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)),
                ("a short anchor", p => p["anchors"]["bed3"] = new JArray(1f, 2f)),
                ("no anchors", p => p.Remove("anchors")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
                ("no restricted ground", p => p.Remove("restricted")),
                ("a restricted box inside out", p => p["restricted"][0]["box"] = new JArray(5f, 1f, 0f, 3f, 0f, 3f)),
                ("a restricted box in a piece that is not there", p => p["restricted"][0]["piece"] = "Kennels"),
                ("two restricted boxes of one name", p => p["restricted"][1]["name"] = p["restricted"][0]["name"]),
                ("a third restricted area", p => p["restricted"][0]["area"] = "RA_Other"),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(GarrisonBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void TheLayout_MustHaveTheBarracksWhereTheModelWasBuilt()
        {
            Assert.IsTrue(GarrisonBuilder.CanSeat(_facts.Centre, out _, out string problem), problem);
            Assert.IsFalse(GarrisonBuilder.CanSeat(_facts.Centre + Vector2.right, out _, out problem));
            Assert.IsNotNull(problem);
        }

        [Test]
        public void Doorways_AreHighAndWideEnough_AndStandClear()
        {
            foreach ((string piece, string anchor) in new[] { ("Barracks", "doorBarracks"), ("Barracks", "doorArmoury"), ("StaffHouse", "doorStaff"), ("StaffHouse", "doorLedger"),
                         ("Tower", "doorTower") })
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
            foreach ((string piece, string gate, float width) in new[] { ("MainGate", "mainGate", 2.7f), ("SecondGate", "secondGate", 1.9f) })
            {
                float[] g = _facts.Anchor(gate);   // x, x, z, z in the gate's frame, on the ground
                float head = _facts.Anchor(gate + "Head")[0];
                Assert.GreaterOrEqual(Mathf.Max(g[1] - g[0], g[3] - g[2]), width, gate + " width");
                Assert.GreaterOrEqual(head, DOOR_HEIGHT, gate + " height");
                var half = new Vector3(Mathf.Max((g[1] - g[0]) * 0.5f, 0.5f) - 0.05f, DOOR_HEIGHT * 0.5f - 0.1f, Mathf.Max((g[3] - g[2]) * 0.5f, 0.5f) - 0.05f);
                AssertClear(Piece(piece), new Vector3((g[0] + g[1]) * 0.5f, DOOR_HEIGHT * 0.5f + 0.1f, (g[2] + g[3]) * 0.5f), half, gate);
            }
        }

        [Test]
        public void Floors_LieWhereTheirRoomsSay_AndNoSillIsTooHigh()
        {
            float Top(string piece, string walk)
            {
                Transform floor = Piece(piece).Find(walk);
                Assert.IsNotNull(floor, $"walk surface '{piece}/{walk}'");
                Assert.IsNotNull(floor.GetComponent<BoxCollider>(), walk);
                return floor.localPosition.y + floor.localScale.y * 0.5f;
            }
            foreach ((string piece, string walk, string door) in new[] { ("Barracks", "Floor_Walk", "doorBarracks"), ("Barracks", "Armoury_Walk", "doorArmoury"), ("StaffHouse", "Floor_Walk", "doorStaff"),
                         ("Tower", "Room_Walk", "doorTower") })
                Assert.AreEqual(_facts.Anchor(door)[2], Top(piece, walk), 0.011f, $"{piece}: the {walk} is level with {door}");
            Assert.AreEqual(Top("StaffHouse", "Floor_Walk"), Top("StaffHouse", "Porch_Walk"), 0.05f, "the porch is level with the hall");
            Assert.AreEqual(_facts.Anchor("watchman")[1], Top("Tower", "Deck_Walk"), 0.011f, "the watchman stands on the deck");
            Assert.Less(Piece("Barracks").position.y - Away.y - 0.6f, STEP, "the yard (0.6) to the barracks' floor");
        }

        /// <summary>From the ground in front of each door to its step, and from the step to the floor behind it.</summary>
        [Test]
        public void DoorSteps_AreLowEnoughToWalkUp_FromTheGroundInFrontOfThem()
        {
            JObject ground = JObject.Parse(File.ReadAllText(GROUND));
            float groundX = (float)ground["minX"], groundZ = (float)ground["minZ"], groundStep = (float)ground["step"];
            float[][] heights = ground["heights"].ToObject<float[][]>();
            foreach ((string piece, string step, string walk, Vector3 outward) in new[] { ("Barracks", "Step_Door", "Floor_Walk", Vector3.forward), ("Barracks", "Step_Armoury", "Armoury_Walk", Vector3.forward),
                         ("StaffHouse", "PorchStep_1", "PorchStep_0", Vector3.forward), ("StaffHouse", "PorchStep_0", "Porch_Walk", Vector3.forward) })
            {
                BoxCollider Box(string name)
                {
                    foreach (BoxCollider box in Piece(piece).GetComponentsInChildren<BoxCollider>())
                        if (box.name == name) return box;
                    Assert.Fail($"'{piece}/{name}' has no box");
                    return null;
                }
                Bounds foot = Box(step).bounds;
                float up = Box(walk).bounds.max.y - foot.max.y;
                Assert.That(up, Is.InRange(-0.01f, STEP), $"{piece}: from {step} up to {walk}");
                if (step == "PorchStep_0") continue; // stands on the step before it, not on the ground
                Transform box2 = Box(step).transform;
                Vector3 half = Vector3.Scale(Box(step).size, box2.lossyScale) * 0.5f, side = Vector3.Cross(Vector3.up, outward);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 local = outward * (Mathf.Abs(Vector3.Dot(half, outward)) + 0.2f) + side * (k * Mathf.Abs(Vector3.Dot(half, side)));
                    Vector3 at = box2.position + box2.rotation * local - Away;
                    int row = Mathf.RoundToInt((at.z + _facts.Centre.y - groundZ) / groundStep), column = Mathf.RoundToInt((at.x + _facts.Centre.x - groundX) / groundStep);
                    Assert.Less(foot.max.y - Away.y - heights[row][column], STEP, $"{piece}: from the ground up to {step}, side {k}");
                }
            }
        }

        /// <summary>
        /// A body's walk from the middle of the yard, over the prefab's colliders, the palisade and the west bank behind it: with the
        /// gates shut it stays inside, and each gate, opened alone, lets it out. The Short Measure, a prefab of its own whose walls close the
        /// ring's north-east corner, counts as a solid block here (its yard door: ShortMeasurePrefabTests).
        /// </summary>
        [Test]
        public void TheYard_IsClosed_ButForItsGates()
        {
            const float cell = 0.2f, minX = -54f, minZ = -50f, height = 1.45f;
            const int columns = 235, rows = 160;
            var solid = new bool[columns, rows];
            var body = new Vector3(BODY, 0.4f, BODY);
            JObject ground = JObject.Parse(File.ReadAllText(GROUND));
            float groundX = (float)ground["minX"], groundZ = (float)ground["minZ"], groundStep = (float)ground["step"];
            float[][] heights = ground["heights"].ToObject<float[][]>();
            for (int i = 0; i < columns; i++)
                for (int k = 0; k < rows; k++)
                {
                    float x = minX + i * cell, z = minZ + k * cell;
                    for (int s = 0; s < Palisade.Length - 1 && !solid[i, k]; s++) solid[i, k] = ToSegment(new Vector2(x, z), Palisade[s], Palisade[s + 1]) < 0.5f;
                    int row = Mathf.Clamp(Mathf.RoundToInt((z - groundZ) / groundStep), 0, heights.Length - 1), column = Mathf.Clamp(Mathf.RoundToInt((x - groundX) / groundStep), 0, heights[0].Length - 1);
                    solid[i, k] |= heights[row][column] > BANK || (x > Tavern[0] - BODY && x < Tavern[1] + BODY && z > Tavern[2] - BODY && z < Tavern[3] + BODY);
                    if (solid[i, k]) continue;
                    foreach (Collider hit in Physics.OverlapBox(World(x, height, z), body, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.transform.IsChildOf(_instance.transform) && !_walk.Contains(hit.name)) { solid[i, k] = true; break; }
                }
            (int, int) At(float x, float z) => (Mathf.RoundToInt((x - minX) / cell), Mathf.RoundToInt((z - minZ) / cell));
            Vector2 Map(string piece, Vector3 local)
            {
                Vector3 at = Piece(piece).TransformPoint(local) - Away;
                return new Vector2(at.x, at.z) + _facts.Centre;
            }
            var ways = new (string name, Vector2 at, float reach)[]
            {
                ("main gate", Map("MainGate", Vector3.zero), 1.9f),
                ("second gate", Map("SecondGate", Vector3.zero), 1.4f),
            };
            for (int open = -1; open < ways.Length; open++)
            {
                var seen = new bool[columns, rows];
                var queue = new Queue<(int, int)>();
                var from = new Dictionary<(int, int), (int, int)>();
                (int, int) start = At(-28.7f, -32.6f);
                Assert.IsFalse(solid[start.Item1, start.Item2], "the yard's middle is free");
                queue.Enqueue(start);
                seen[start.Item1, start.Item2] = true;
                while (queue.Count > 0)
                {
                    (int i, int k) = queue.Dequeue();
                    foreach ((int di, int dk) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = k + dk;
                        if (a < 0 || b < 0 || a >= columns || b >= rows || seen[a, b] || solid[a, b]) continue;
                        var at = new Vector2(minX + a * cell, minZ + b * cell);
                        bool shut = false;
                        for (int w = 0; w < ways.Length; w++) shut |= w != open && Vector2.Distance(at, ways[w].at) < ways[w].reach;
                        if (shut) continue;
                        seen[a, b] = true;
                        from[(a, b)] = (i, k);
                        queue.Enqueue((a, b));
                    }
                }
                (int, int) road = At(-9f, -35f), alley = At(-29.6f, -22f);
                foreach ((int i, int k) in new[] { road, alley }) Assert.IsFalse(solid[i, k], $"the ground outside at cell ({i}, {k}) can be reached at all");
                bool outside = seen[road.Item1, road.Item2] || seen[alley.Item1, alley.Item2];
                (int, int) end = seen[road.Item1, road.Item2] ? road : alley;
                int behind = 0;   // the strip behind the staff house, where a way out past its west end would lead
                for (int i = At(-50f, -19.2f).Item1; i <= At(-33f, -19.2f).Item1; i++)
                {
                    if (!solid[i, At(0f, -19.2f).Item2]) behind++;
                    if (outside || !seen[i, At(0f, -19.2f).Item2]) continue;
                    outside = true;
                    end = (i, At(0f, -19.2f).Item2);
                }
                Assert.Greater(behind, 20, "there is ground to stand on behind the staff house");
                if (open < 0)
                {
                    string where = "";   // the way out, a point per metre
                    if (outside)
                        for (int step = 0; end != start; step++, end = from[end])
                            if (step % 5 == 0) where = $" ({minX + end.Item1 * cell:F1}, {minZ + end.Item2 * cell:F1})" + where;
                    Assert.IsFalse(outside, "with every way shut the yard leaks along" + where);
                    // Wherever a man can stand with the ways in shut is ground of one of the two restricted areas.
                    var free = new List<string>();
                    for (int i = 0; i < columns; i++)
                        for (int k = 0; k < rows; k++)
                        {
                            var at = new Vector2(minX + i * cell, minZ + k * cell);
                            if (seen[i, k] && !Restricted(YARD, World(at.x, height, at.y)) && !Restricted(STORES, World(at.x, height, at.y)) && !Restricted(LEDGERS, World(at.x, height, at.y))) free.Add($"({at.x:F1}, {at.y:F1})");
                        }
                    Assert.IsEmpty(free, "unrestricted ground inside: " + string.Join(" ", free));
                }
                else Assert.IsTrue(outside, $"the {ways[open].name} lets nobody through");
            }
        }

        private static float ToSegment(Vector2 p, Vector2 a, Vector2 b) => Vector2.Distance(p, Vector2.Lerp(a, b, Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude));

        [Test]
        public void Beds_StandFree_AndTheirOwnersReachThem()
        {
            Transform barracks = Piece("Barracks");
            float[] room = _facts.Anchor("roomBarracks");
            float[] approach = { 2.2f, 2.2f, 2.2f, 2.2f, 2.1f, 2.1f };   // GarrisonBuilder.Beds: every bed has a footlocker at its foot now
            for (int i = 0; i < 6; i++)
            {
                float[] at = _facts.Anchor("bed" + i);   // 2 x 1.08 m, its length along the room's z
                Assert.IsTrue(at[0] - 0.54f > room[0] - 0.02f && at[0] + 0.54f < room[1] + 0.02f && at[2] - 1f > room[4] - 0.02f && at[2] + 1f < room[5] + 0.02f, $"bed {i} is inside the room");
                AssertClear(barracks, Point(at) + Vector3.up * 0.31f, new Vector3(0.49f, 0.25f, 0.95f), "bed " + i);
                AssertBodyFits(barracks, new Vector3(at[0], at[1], at[2] + approach[i]), $"where the owner of bed {i} stands");
            }
        }

        [Test]
        public void EverySpot_HasRoomToStand()
        {
            foreach ((string piece, string spot) in new[] { ("Tower", "watchman"), ("Tower", "sergeant"),
                         ("Well", "yardEdwy"), ("Well", "yardFarmWatch"), ("Well", "yardQuarryRoad"), ("Pell_0", "drillNorthPost"), ("Pell_0", "drillNightPatrol") })
                AssertBodyFits(Piece(piece), Point(_facts.Anchor(spot)), spot);
            Transform root = _instance.transform;
            foreach ((string name, float[] b) in Lanes)
                AssertClear(root, new Vector3((b[0] + b[1]) * 0.5f - _facts.Centre.x, 1.4f, (b[2] + b[3]) * 0.5f - _facts.Centre.y), new Vector3((b[1] - b[0]) * 0.5f, 0.8f, (b[3] - b[2]) * 0.5f), name);
        }

        /// <summary>Its roof clears the inn's south ridge (y 8.5, beside it) and stays under the north one (9.4): no second tower rivals the fort's.</summary>
        [Test]
        public void TheTowersRoof_ClearsTheInnsNearRidge_AndStaysUnderTheFarOne()
        {
            const float SOUTH_RIDGE = 8.5f, NORTH_RIDGE = 9.4f;   // designed heights: SHORT_MEASURE_CONCEPTS.md
            float top = float.MinValue;
            foreach (Renderer part in Piece("Tower").GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, part.bounds.max.y - World(0f, 0f, 0f).y);
            Assert.Greater(top, SOUTH_RIDGE, "the roof over the inn's near ridge");
            Assert.Less(top, NORTH_RIDGE, "the roof under the inn's far ridge");
        }

        [Test]
        public void TheTowersLadder_HasItsRungsSpacing_AndRoomForAClimber()
        {
            var ladders = _instance.GetComponentsInChildren<Ladder>(true);
            Assert.AreEqual(1, ladders.Length);
            Assert.IsNotNull(ladders[0].Skin, "a skin puts the rungs where the climb clips look for them");
            Transform tower = Piece("Tower"), ladder = ladders[0].transform;
            Assert.AreEqual(tower, ladder.parent, "the ladder moves with the tower");
            foreach (JToken piece in Parts()["pieces"])
                foreach (JToken entry in piece["ladders"])
                {
                    float height = (float)entry["height"];
                    Assert.AreEqual(_facts.Anchor("watchman")[1], ladder.localPosition.y + height, 0.03f, "the ladder ends on the deck");
                    AssertClear(ladder, new Vector3(0f, (height + BODY_HEIGHT) * 0.5f + 0.1f, -0.42f), new Vector3(0.24f, (height + BODY_HEIGHT) * 0.5f - 0.1f, 0.24f), "the climber's shaft");
                    AssertBodyFits(ladder, new Vector3(0f, height, 0.83f), "where the climb ends");
                    AssertBodyFits(ladder, new Vector3(0f, 0.1f, -0.8f), "the ladder's foot");
                }
        }

        [Test]
        public void RestrictedGround_CoversTheQuarter_LeavesThePublicPlacesOut_AndNeverOverlapsTheStores()
        {
            Vector3 In(string piece, string anchor, float up = 0.9f)
            {
                float[] a = _facts.Anchor(anchor);
                Vector3 at = a.Length == 6 ? new Vector3((a[0] + a[1]) * 0.5f, a[2], (a[4] + a[5]) * 0.5f) : Point(a);
                return Piece(piece).TransformPoint(at + Vector3.up * up);
            }
            var yard = new List<(string what, Vector3 at)>
            {
                ("the middle of the yard", World(-28.7f, 1.5f, -32.6f)), ("the well", World(-26.6f, 1.5f, -31.4f)), ("the fire", World(-18.3f, 1.5f, -35.1f)), ("the pells", World(-32f, 1.5f, -37f)),
                ("the butts", World(-42f, 1.5f, -32.5f)), ("inside the main gate", World(-14.5f, 1.2f, -35f)), ("inside the second gate", World(-30f, 1.5f, -26.4f)),
                ("the barracks", In("Barracks", "roomBarracks")), ("the staff house", In("StaffHouse", "roomStaff")), ("the porch", In("StaffHouse", "porch")),
                ("the tower's room", In("Tower", "roomTower")), ("the tower's deck", In("Tower", "watchman")),
            };
            for (int i = 0; i < 6; i++) yard.Add(("bed " + i, In("Barracks", "bed" + i)));
            float deck = _facts.Anchor("watchman")[1];   // the ladder is restricted from its foot to a climber's head over the deck
            for (float up = 0.1f; up < deck + 1.7f; up += 0.1f) yard.Add(($"the tower's ladder, {up:F1} m up", Piece("Tower").TransformPoint(new Vector3(-2.35f, up, 0.8f))));
            foreach ((string what, Vector3 at) in yard)
            {
                Assert.IsTrue(Restricted(YARD, at), what + " is restricted");
                Assert.IsFalse(Restricted(STORES, at) || Restricted(LEDGERS, at), what + " is not in the stores");
            }
            Assert.IsTrue(Restricted(STORES, In("Barracks", "roomArmoury")), "the armoury is restricted for everyone");
            Assert.IsTrue(Restricted(LEDGERS, In("StaffHouse", "roomLedger")), "the ledger room is restricted");
            Assert.IsFalse(Restricted(STORES, In("StaffHouse", "roomLedger")), "the runner's errand opens the ledger room, never the armoury");
            foreach ((string what, Vector3 at) in new[]
                     {
                         ("the fort road", World(-9f, 1.1f, -35f)), ("the road before the gate", World(-11.3f, 1.1f, -35f)), ("the alley at the hatch", World(-32f, 1.5f, -22.1f)), ("the queue", World(-31.8f, 1.5f, -21f)),
                         ("the tavern's guards' corner", World(-15f, 1.75f, -26f)), ("the tavern's back rooms", World(-25f, 1.75f, -26f)),
                     })
                Assert.IsFalse(Restricted(YARD, at) || Restricted(STORES, at) || Restricted(LEDGERS, at), what + " is free");
            // The areas never overlap: no point of a stores or ledger box lies in a yard box.
            foreach (GarrisonBuilder.AreaBox box in _facts.Restricted)
            {
                if (box.Area == YARD) continue;
                Matrix4x4 frame = BoxFrame(box);
                for (int i = 0; i <= 10; i++)
                    for (int j = 0; j <= 4; j++)
                        for (int k = 0; k <= 10; k++)
                            Assert.IsFalse(Restricted(YARD, frame.MultiplyPoint3x4(Vector3.Scale(box.Size, new Vector3(i * 0.1f - 0.5f, j * 0.25f - 0.5f, k * 0.1f - 0.5f)))), box.Name + " overlaps the yard's area");
            }
        }

        [Test]
        public void Lights_FollowTheClock_OffByDefault()
        {
            // The barracks' fire is the hearth range's, a cooking station of the scene: the prefab keeps its chimney smoke only.
            var names = new List<string> { "StaffHouse/HearthFire", "SergeantCandle", "BarracksLantern", "PorchLantern", "GateLantern", "SecondGateLantern", "DoorEndLantern", "ArmouryCandle", "ClerkCandle", "LedgerCandle" };
            foreach (Light light in _instance.GetComponentsInChildren<Light>(true))
            {
                Transform holder = light.transform.parent;
                string name = holder.name == "HearthFire" ? $"{holder.parent.name}/{holder.name}" : holder.name;
                Assert.IsTrue(names.Remove(name), $"no other light than these ('{name}')");
                if (name == "StaffHouse/HearthFire") Assert.IsNotNull(holder.GetComponent<ClockHearth>(), "the staff's hearth is kept by day");
                else Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), name);
                Assert.IsFalse(light.enabled, holder.name + ": the clock switches it on");
            }
            Assert.IsEmpty(names);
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
            Assert.LessOrEqual((int)Parts()["total"], BUDGET, "the triangle budget (spec-area-1-garrison)");
        }
    }
}
