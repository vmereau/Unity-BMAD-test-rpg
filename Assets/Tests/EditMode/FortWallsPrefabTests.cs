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
    /// The contract the game relies on in the generated fort walls prefab (Tools/World/Build Fort Walls Prefab), with
    /// every piece where the model script put it: the wall-walk is there to stand on all round, both stairs reach it,
    /// the cart passage and the postern are high and wide enough, no low tower outgrows the keep's landmark, the lights
    /// are night lights, every piece is one movable object, and the model stands on the layout's lines. Sizes come
    /// from the model's parts file. Of the keep: a ladder joins every floor with room for a climber, the archway stands
    /// open under its raised gate, and the holes and restricted boxes lie where its rooms are.
    /// </summary>
    public class FortWallsPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/FortWalls/FortWalls.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Fort/models/fort walls/FortWalls.json";
        private const string LAYOUT = "docs/World/Areas/area-001/layout.json";
        private const float DOOR_HEIGHT = 2.1f;
        private const float INNER_HALF = 3f;   // the keep's rooms, from its middle
        private const float STEP = 0.3f;   // the player's stepOffset
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer.
        private static readonly Vector3 Away = new Vector3(0f, 6000f, 900f);

        private GameObject _instance;
        private FortWallsBuilder.Facts _fort;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(prefab, $"{PREFAB} is missing: run Tools/World/Build Fort Walls Prefab");
            Assert.IsTrue(FortWallsBuilder.TryRead(Parts(), out _fort, out string problem), problem);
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

        /// <summary>A world point where the test instance stands.</summary>
        private Vector3 At(float worldX, float worldY, float worldZ) => Away + new Vector3(worldX, worldY, worldZ) - _fort.Origin;

        private bool Ground(float worldX, float worldZ, float fromY, out RaycastHit hit)
        {
            foreach (RaycastHit found in Sorted(Physics.RaycastAll(At(worldX, fromY, worldZ), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore)))
            {
                if (!found.transform.IsChildOf(_instance.transform)) continue;
                hit = found;
                return true;
            }
            hit = default;
            return false;
        }

        private static RaycastHit[] Sorted(RaycastHit[] hits)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            return hits;
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(FortWallsBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("a piece without a position", p => ((JObject)p["pieces"][1]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("a mesh without a part", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("part")),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("no anchors", p => p.Remove("anchors")),
                ("an anchor that is not numbers", p => p["anchors"]["gate"] = new JArray("x")),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
                ("no tower", p => p.Remove("tower")),
                ("no lines", p => p.Remove("lines")),
                ("a line of one point", p => p["lines"]["fort-wall-north"] = new JArray(new JArray(1f, 2f))),
                ("a replaced palisade that is no line", p => p["replacedPalisade"] = "outer-fence"),
                ("a window without a size", p => ((JObject)p["pieces"][0]["windows"][0]).Remove("size")),
                ("no holes", p => p.Remove("holes")),
                ("a hole of three numbers", p => p["holes"][0] = new JArray(1f, 2f, 3f)),
                ("no restricted boxes", p => p.Remove("restricted")),
                ("a restricted box without a size", p => ((JObject)p["restricted"][0]).Remove("size")),
                ("a ladder without a height", p => ((JObject)p["pieces"][0]["ladders"][0]).Remove("height")),
                ("a missing ladder", p => ((JArray)p["pieces"][0]["ladders"]).RemoveAt(0)),
                ("ladders that are no list", p => p["pieces"][0]["ladders"] = new JObject()),
                ("no hinge for a door", p => ((JObject)p["anchors"]).Remove("hingeEast")),
                ("a link without its end", p => ((JObject)Piece(p, "Underkeep")["links"][0]).Remove("end")),
                ("a flat ladder", p => p["pieces"][0]["ladders"][0]["height"] = 0f),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FortWallsBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void Model_StandsOnTheLayoutsLines_AndAMovedLineIsRefused()
        {
            var features = new Dictionary<string, JObject>();
            JToken layout = JToken.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "..", LAYOUT)));
            foreach (JToken feature in layout is JArray ? layout : layout["features"])
                if (feature is JObject entry && entry["id"] != null) features[(string)entry["id"]] = entry;
            Assert.IsTrue(FortWallsBuilder.MatchesLayout(_fort, features, out string problem), problem);
            Assert.AreEqual("hill-palisade", _fort.ReplacedPalisade);

            var moved = new Dictionary<string, JObject>(features);
            var line = (JObject)features["fort-wall-west"].DeepClone();
            line["points"][2][0] = (float)line["points"][2][0] + 1f;
            moved["fort-wall-west"] = line;
            Assert.IsFalse(FortWallsBuilder.MatchesLayout(_fort, moved, out problem));
            StringAssert.Contains("fort-wall-west", problem);

            moved = new Dictionary<string, JObject>(features);
            moved.Remove("hill-palisade");
            Assert.IsFalse(FortWallsBuilder.MatchesLayout(_fort, moved, out problem));
            Assert.IsNotNull(problem);
        }

        [Test]
        public void WallWalk_IsThereToStandOn_AlongEveryLine()
        {
            float walk = _fort.Anchor("walk")[0];
            Assert.GreaterOrEqual(_fort.Anchor("walk")[1], 1.2f, "clear width between the parapet and the rail");
            float[] breach = _fort.Anchor("breach");   // world x, z from, z to, the lowest stub's top
            float[] keep = _fort.Anchor("keep");       // world x, z, half side, merlon top
            foreach (KeyValuePair<string, Vector2[]> line in _fort.Lines)
            {
                for (int i = 0; i + 1 < line.Value.Length; i++)
                {
                    Vector2 middle = (line.Value[i] + line.Value[i + 1]) * 0.5f;
                    if (Mathf.Abs(middle.x - breach[0]) < 0.5f && middle.y > breach[1] - 0.5f && middle.y < breach[2] + 0.5f) continue;   // the gap
                    if (Mathf.Abs(middle.x - keep[0]) < keep[2] && Mathf.Abs(middle.y - keep[1]) < keep[2]) continue;                      // inside the keep
                    Assert.IsTrue(Ground(middle.x, middle.y, walk + 1f, out RaycastHit hit), $"{line.Key} stretch {i}: nothing to stand on at {middle}");
                    Assert.AreEqual(walk, hit.point.y - Away.y + _fort.BaseWorldY, 0.06f, $"{line.Key} stretch {i}: the walk's height at {middle}");
                }
            }
        }

        [Test]
        public void Stairs_ReachTheWalk_OnARampThePlayerCanClimb()
        {
            float walk = _fort.Anchor("walk")[0];
            foreach (string name in new[] { "stairWest", "stairSouth" })
            {
                float[] stair = _fort.Anchor(name);   // world: foot x, z, top x, z, width
                Assert.GreaterOrEqual(stair[4], 1f, name + " width");
                var foot = new Vector2(stair[0], stair[1]);
                var top = new Vector2(stair[2], stair[3]);
                float slope = Mathf.Atan2(walk - _fort.BaseWorldY, Vector2.Distance(foot, top)) * Mathf.Rad2Deg;
                Assert.Less(slope, 40f, name + " slope (the controller's limit is 45)");
                float last = _fort.BaseWorldY;
                for (int k = 1; k <= 8; k++)
                {
                    Vector2 at = Vector2.Lerp(foot, top, k / 8f - 0.03f);
                    Assert.IsTrue(Ground(at.x, at.y, walk + 1.5f, out RaycastHit hit), $"{name}: nothing under {at}");
                    float y = hit.point.y - Away.y + _fort.BaseWorldY;
                    Assert.Greater(y, last - 0.01f, $"{name}: the way up dips at {at}");
                    Assert.Less(y - last, (walk - _fort.BaseWorldY) / 8f + STEP, $"{name}: a jump in the way up at {at}");
                    last = y;
                }
                Assert.AreEqual(walk, last, 0.3f, name + " ends at the walk");
            }
        }

        [Test]
        public void CartPassage_AndPostern_AreHighAndWideEnough_AndThePassageStandsClear()
        {
            float[] gate = _fort.Anchor("gate");   // world x, z, half width, head, outward x, z
            Assert.GreaterOrEqual(gate[2] * 2f, 5f, "the cart passage's width");
            Assert.GreaterOrEqual(gate[3] - _fort.BaseWorldY, 3f, "the cart passage's height");
            Quaternion turn = Quaternion.LookRotation(new Vector3(gate[4], 0f, gate[5]));
            // A cart's box through the passage, clear of the open leaves along its sides.
            var names = new List<string>();
            foreach (Collider hit in Physics.OverlapBox(At(gate[0], _fort.BaseWorldY + 0.6f + 1.3f, gate[1]), new Vector3(gate[2] - 0.45f, 1.3f, 3f), turn, ~0, QueryTriggerInteraction.Ignore))
                if (hit.transform.IsChildOf(_instance.transform)) names.Add(hit.name);
            CollectionAssert.IsEmpty(names, "the cart passage");

            float[] postern = _fort.Anchor("postern");   // world x, z of the lane's middle, the lowest timber over it, the deck's underside
            Assert.GreaterOrEqual(postern[2] - _fort.BaseWorldY, DOOR_HEIGHT, "under the postern bridge");
            Assert.Greater(postern[3], postern[2], "the deck lies on its beams");
        }

        [Test]
        public void Towers_StayUnderTheKeep_AndTheBreachIsAStepNotAWall()
        {
            Assert.LessOrEqual(_fort.Anchor("towerTop")[0], 19f, "a low tower's top (FORT_WALLS_CONCEPTS.md -> Build brief)");
            Assert.Greater(_fort.Anchor("keep")[3], _fort.Anchor("towerTop")[0] + 6f, "the keep is the landmark");
            float[] breach = _fort.Anchor("breach");
            Assert.LessOrEqual(breach[3] - _fort.BaseWorldY, STEP * 2f, "the lowest stub is two steps from the bailey");
            Assert.IsNotNull(_instance.transform.Find("Pieces/Breach/NavMesh"), "a Not Walkable volume keeps agents out of the gap");
        }

        [Test]
        public void Lights_AreNightLights_EachWithItsPiece()
        {
            int expected = 0, always = 0;
            foreach (JToken piece in Parts()["pieces"])
            {
                Transform holder = _instance.transform.Find("Pieces/" + (string)piece["name"]);
                foreach (string list in new[] { "lanterns", "lights", "windows" })
                {
                    if (!(piece[list] is JArray entries)) continue;
                    foreach (JToken entry in entries)
                    {
                        Transform found = holder.Find((string)entry["name"]);
                        Assert.IsNotNull(found, $"{piece["name"]}/{entry["name"]}");
                        if ((bool?)entry["allHours"] == true)
                        {
                            // Under a roof with no window: lit at every hour, as in the tavern's cellar.
                            always++;
                            Light lit = found.GetComponentInChildren<Light>(true);
                            Assert.IsNotNull(lit, $"{piece["name"]}/{entry["name"]}");
                            Assert.IsTrue(lit.enabled, $"{piece["name"]}/{entry["name"]} burns at every hour");
                            Assert.IsNull(found.GetComponentInChildren<ClockNightLight>(true), $"{piece["name"]}/{entry["name"]} follows no clock");
                            continue;
                        }
                        expected++;
                        Assert.IsNotNull(found.GetComponentInChildren<ClockNightLight>(true), $"{piece["name"]}/{entry["name"]} has no ClockNightLight");
                    }
                }
            }
            Assert.GreaterOrEqual(expected, 6, "two gate baskets, the postern lantern, a lantern per stair, the keep's lit slit");
            Assert.AreEqual(expected, _instance.GetComponentsInChildren<ClockNightLight>(true).Length, "no other night light");
            Assert.AreEqual(4, always, "guardroom, store, undercroft and dungeon");
            Assert.AreEqual(expected + always, _instance.GetComponentsInChildren<Light>(true).Length, "no other light (a kit prop's, always on)");
        }

        [Test]
        public void KeepLadders_JoinEveryFloor_AndHaveRoomForAClimber()
        {
            float[] floors = _fort.Anchor("floors");   // world y, dungeon to roof
            Assert.AreEqual(7, floors.Length);
            var ladders = (JArray)Parts()["pieces"][0]["ladders"];
            Assert.AreEqual(floors.Length - 1, ladders.Count);
            Transform keep = _instance.transform.Find("Pieces/Keep");
            for (int i = 0; i < ladders.Count; i++)
            {
                string name = (string)ladders[i]["name"];
                Transform built = keep.Find(name + " (climb)");
                Assert.IsNotNull(built, name);
                var ladder = built.GetComponent<Ladder>();
                Assert.IsNotNull(ladder.Skin, name + ": a skin puts the rungs where the climb clips look for them");
                Assert.AreEqual(floors[i], WorldY(built.position.y), 0.011f, name + " stands on its floor");
                Assert.AreEqual(floors[i + 1], WorldY(built.position.y + ladder.Height), 0.011f, name + " ends on the next");
                foreach ((string where, Vector3 at) in new[] { ("foot", ladder.FootStand), ("top", ladder.TopStand) })
                {
                    Assert.IsTrue(Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore), $"{name}: nothing to stand on at its {where}");
                    Assert.AreEqual(where == "foot" ? floors[i] : floors[i + 1], WorldY(hit.point.y), 0.03f, $"{name}: the floor at its {where}");
                    AssertRoom(at + Vector3.up * 0.05f, 1.8f, $"{name}: a body at its {where}");
                }
                AssertRoom(ladder.PointAt(0.05f, 0f), ladder.Height + 1.8f, name + ": the climber's shaft");
                if (i == 0) continue;
                Vector3 apart = built.localPosition - keep.Find((string)ladders[i - 1]["name"] + " (climb)").localPosition;
                Assert.Greater(new Vector2(apart.x, apart.z).magnitude, 1.5f, name + ": not over the ladder below, or a fall goes on through two floors");
            }
        }

        [Test]
        public void KeepDoorways_AreHighEnough_AndLevelWithTheWalk()
        {
            foreach (string name in new[] { "doorSouth", "doorEast" })
            {
                float[] door = _fort.Anchor(name);   // along the wall from, to; floor, head; across it: outside, inside (world)
                bool south = name == "doorSouth";
                Assert.GreaterOrEqual(door[1] - door[0], 1f, name);
                Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT, name);
                float middle = (door[0] + door[1]) * 0.5f, inwards = Mathf.Sign(door[5] - door[4]);
                for (float across = -0.6f; across <= 1.6f; across += 0.2f)
                {
                    float c = door[4] + across * inwards, x = south ? middle : c, z = south ? c : middle;
                    AssertRoom(At(x, door[2] + 0.05f, z), DOOR_HEIGHT - 0.1f, $"{name}, {across:F1} m in");
                    Assert.IsTrue(Ground(x, z, door[2] + 1.5f, out RaycastHit hit), $"{name}: no floor {across:F1} m in");
                    Assert.AreEqual(door[2], WorldY(hit.point.y), STEP, $"{name}: the floor {across:F1} m in");
                }
            }
        }

        [Test]
        public void WatchRoomWindows_AreBarred_OnEverySide()
        {
            float[] keep = _fort.Anchor("keep");
            float eye = _fort.Anchor("floors")[5] + 1.6f;
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                Vector3 middle = At(keep[0], eye, keep[1]), across = new Vector3(side.z, 0f, side.x);
                var open = false;
                for (float a = -0.4f; a <= 0.4f; a += 0.02f)
                    if (!Physics.Raycast(middle + across * a, side, 6f, ~0, QueryTriggerInteraction.Ignore)) open = true;
                Assert.IsTrue(open, $"nothing to see to the {side}");
                Assert.IsTrue(Physics.SphereCast(middle, 0.25f, side, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore), $"a body fits through the window to the {side}");
                Assert.AreEqual("Window_Bar", hit.collider.name);
            }
        }

        [Test]
        public void Archway_StandsOpenUnderItsRaisedGate_AndTheDungeonIsClear()
        {
            float[] portal = _fort.Anchor("portal");         // world front x, middle z, half width, spring, floor, crown
            float[] room = _fort.Anchor("dungeon");          // world x from, to, z from, to, ceiling, floor
            Assert.GreaterOrEqual(portal[2] * 2f, 1f, "the archway's width");
            Assert.GreaterOrEqual(portal[5] - portal[4], DOOR_HEIGHT, "the archway's height");
            Assert.GreaterOrEqual(room[4] - room[5], 3f, "the dungeon's height");
            for (float x = portal[0] - 0.5f; x < room[0] + 1f; x += 0.25f)
                AssertRoom(At(x, portal[4] + 0.05f, portal[1]), DOOR_HEIGHT, $"the way in at x {x}");
            for (float x = portal[0] - 0.4f; x < room[0] + 1f; x += 0.25f)
            {
                Assert.IsTrue(Ground(x, portal[1], portal[4] + 1.5f, out RaycastHit hit), $"nothing to walk on at x {x}");
                Assert.AreEqual(portal[4], WorldY(hit.point.y), 0.03f, $"the way in is level at x {x}");
            }
            // From the room to the ladder's foot, under the podium's south wall.
            var foot = _instance.transform.Find("Pieces/Keep/Ladder_Dungeon (climb)").GetComponent<Ladder>().FootStand;
            float ladderX = foot.x - Away.x + _fort.Origin.x, ladderZ = foot.z - Away.z + _fort.Origin.z;
            for (float z = room[3] - 0.5f; z <= ladderZ; z += 0.25f)
            {
                AssertRoom(At(ladderX, room[5] + 0.05f, z), DOOR_HEIGHT, $"the corridor at z {z}");
                Assert.IsTrue(Ground(ladderX, z, room[5] + 1.5f, out RaycastHit under), $"no corridor floor at z {z}");
                Assert.AreEqual(room[5], WorldY(under.point.y), 0.03f, $"the corridor is level at z {z}");
            }
        }

        [Test]
        public void KeepHoles_LieUnderTheRooms_AndTheRestrictedBoxesCoverEveryFloor()
        {
            Assert.AreEqual(2, _fort.Holes.Count, "the keep's rooms and the passage; the dungeon is under solid ground");
            float[] keep = _fort.Anchor("keep");
            JToken first = _fort.Holes[0];
            Assert.LessOrEqual(Mathf.Abs((float)first[0] - keep[0]), keep[2] + 0.3f, "the hole stays under the podium");
            Assert.LessOrEqual(Mathf.Abs((float)first[2] - keep[0]), keep[2] + 0.3f, "the hole stays under the podium");
            Assert.LessOrEqual(Mathf.Abs((float)first[1] - keep[1]), keep[2] + 0.3f, "the hole stays under the podium");
            Assert.LessOrEqual(Mathf.Abs((float)first[3] - keep[1]), keep[2] + 0.3f, "the hole stays under the podium");

            Assert.IsTrue((float)first[0] <= keep[0] - INNER_HALF && (float)first[2] >= keep[0] + INNER_HALF && (float)first[1] <= keep[1] - INNER_HALF && (float)first[3] >= keep[1] + INNER_HALF,
                "the hole opens the whole undercroft");
            float[] portal = _fort.Anchor("portal");         // world front x, middle z, half width, spring, floor, crown
            JToken second = _fort.Holes[1];
            Assert.IsTrue((float)second[1] <= portal[1] - portal[2] && (float)second[3] >= portal[1] + portal[2], "the second hole is as wide as the archway");
            Assert.IsTrue((float)second[0] > portal[0] && (float)second[2] < _fort.Anchor("dungeon")[0], "and lies between its front and the dungeon");

            float[] room = _fort.Anchor("dungeon"), stand = _fort.Anchor("guardStand");
            var inside = new List<Vector3> { new Vector3((room[0] + room[1]) * 0.5f, room[5] + 1f, (room[2] + room[3]) * 0.5f) };
            foreach (float y in _fort.Anchor("floors")) if (y > 1f) inside.Add(new Vector3(keep[0], y + 1f, keep[1]));
            foreach (Vector3 point in inside) Assert.IsTrue(Restricted(point), $"{point} is not restricted");
            var rooms = new Bounds();   // round the keep and the underkeep: nothing is restricted past their walls
            rooms.SetMinMax(new Vector3(portal[0], room[5] - 0.2f, room[2]), new Vector3(room[1], keep[3] + 1f, keep[1] + keep[2]));
            foreach ((string name, Vector3 centre, Vector3 size) in _fort.Restricted)
                Assert.IsTrue(rooms.Contains(centre - size * 0.4999f) && rooms.Contains(centre + size * 0.4999f), name + " reaches past the walls");
            Assert.IsFalse(Restricted(new Vector3(stand[0] - 1f, 1f, stand[2])), "the lane past the guard is free");
            Assert.IsFalse(Restricted(new Vector3(keep[0], _fort.Anchor("walk")[0] + 1f, keep[1] + keep[2] + 0.6f)), "the wall-walk is free");
        }

        private static JToken Piece(JObject parts, string name)
        {
            foreach (JToken piece in parts["pieces"])
                if ((string)piece["name"] == name) return piece;
            return null;
        }

        private bool Restricted(Vector3 world)
        {
            foreach ((string _, Vector3 centre, Vector3 size) in _fort.Restricted)
                if (new Bounds(centre, size).Contains(world)) return true;
            return false;
        }

        private float WorldY(float y) => y - Away.y + _fort.BaseWorldY;

        /// <summary>A body's width of room (0.25 m round its middle) from a point up, free of the prefab's own colliders.</summary>
        private void AssertRoom(Vector3 from, float height, string what)
        {
            const float RADIUS = 0.25f;
            var names = new List<string>();
            foreach (Collider hit in Physics.OverlapCapsule(from + Vector3.up * RADIUS, from + Vector3.up * (height - RADIUS), RADIUS, ~0, QueryTriggerInteraction.Ignore))
                if (hit.transform.IsChildOf(_instance.transform)) names.Add(hit.name);
            CollectionAssert.IsEmpty(names, what);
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
                    foreach (Material material in mesh.GetComponent<MeshRenderer>().sharedMaterials)
                        Assert.IsTrue(material != null && (SiteInteriors.IsCampOrKit(material.name) || material.name.StartsWith("M_Fort_")), $"{name}/{part}: material '{(material == null ? "none" : material.name)}'");
                    Component modifier = mesh.GetComponent("NavMeshModifier");
                    switch ((string)meshToken["nav"])
                    {
                        case "walk":
                            Assert.IsNull(modifier, $"{name}/{part}: walked on, so no modifier");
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
            foreach (string name in new[] { "Keep", "Wall_North", "Wall_NorthHoarding", "Wall_West_A", "Wall_West_B", "Wall_East", "Wall_Back_1", "Wall_Back_2", "Wall_Back_3", "Wall_Back_4",
                         "Tower_NE", "Tower_SE", "Tower_S", "Gatehouse", "PosternBridge", "Stair_West", "Stair_South", "Breach", "Underkeep", "Underkeep_Lantern", "Keep_WatchTable", "Keep_RoofBench" })
                Assert.IsNotNull(pieces.Find(name), name);
            Assert.LessOrEqual((int)Parts()["total"], 150000, "the triangle budget (spec-area-1-fort-walls)");
            int keep = 0;
            foreach (JProperty mesh in ((JObject)Parts()["triangles"]).Properties())
                if (mesh.Name.StartsWith("Keep") || mesh.Name.StartsWith("Underkeep")) keep += (int)mesh.Value;
            Assert.Greater(keep, 0);
            Assert.LessOrEqual(keep, 35000, "keep and underkeep together (spec-area-1-fort-keep-interior)");
        }
    }
}
