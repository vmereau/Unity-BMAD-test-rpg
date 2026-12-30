using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The contract the game relies on in the generated fort dungeon prefab (Tools/World/Build Fort Dungeon Prefab), with every piece where
    /// the model script put it: every room has a floor to stand on and headroom, the stairs climb in steps the player takes, every door shuts its
    /// doorway and leaves it free once open, a talk passes through the bars and a body doesn't, the lamps light their own level alone, and the
    /// restricted boxes and the dry pocket cover the rooms. Sizes come from the model's parts file.
    /// </summary>
    public class FortDungeonPrefabTests
    {
        private const float STEP = 0.3f, RADIUS = 0.3f, HEIGHT = 1.8f;   // the player's body
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer.
        private static readonly Vector3 Away = new Vector3(0f, 6000f, 1200f);

        private GameObject _instance;
        private FortDungeonBuilder.Facts _facts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FortDungeonBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{FortDungeonBuilder.PREFAB_PATH} is missing: run Tools/World/Build Fort Dungeon Prefab");
            Assert.IsTrue(FortDungeonBuilder.TryRead(Parts(), out _facts, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(FortDungeonBuilder.PARTS_PATH));

        /// <summary>A world point where the test instance stands.</summary>
        private Vector3 At(Vector3 world) => Away + world - _facts.Origin;
        private Vector3 At(float x, float y, float z) => At(new Vector3(x, y, z));
        private Transform Piece(string name) => _instance.transform.Find($"{FortDungeonBuilder.PIECES}/{name}");

        private bool Ground(float x, float z, float fromY, out float y)
        {
            y = float.NaN;
            if (!Physics.Raycast(At(x, fromY, z), Vector3.down, out RaycastHit hit, 9f, ~0, QueryTriggerInteraction.Ignore)) return false;
            y = hit.point.y - Away.y + _facts.Origin.y;
            return true;
        }

        /// <summary>What a standing body would touch there, its feet a step off the floor.</summary>
        private string Blocker(Vector3 feet)
        {
            Collider[] found = Physics.OverlapCapsule(At(feet) + Vector3.up * (RADIUS + STEP), At(feet) + Vector3.up * (HEIGHT - RADIUS), RADIUS, ~0, QueryTriggerInteraction.Ignore);
            return found.Length == 0 ? null : $"{found[0].transform.parent?.parent?.name}/{found[0].name}";
        }

        private IEnumerable<(string name, Bounds box)> Rooms()
        {
            foreach (JProperty anchor in _facts.Anchors.Properties())
                if (anchor.Name.StartsWith("room", System.StringComparison.Ordinal)) yield return (anchor.Name, _facts.Box(anchor.Name));
        }

        [Test]
        public void PartsFile_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsFalse(FortDungeonBuilder.TryRead(null, out _, out string problem));
            Assert.IsNotNull(problem);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("another version", p => p["version"] = 99),
                ("a centre of three", p => p["centre"] = new JArray(1f, 2f, 3f)),
                ("no pieces", p => p.Remove("pieces")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("a collider without a size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("a flat ladder", p => p["pieces"][0]["ladders"][0]["height"] = 0f),
                ("a ladder without a skin", p => ((JObject)p["pieces"][0]["ladders"][0]).Remove("skin")),
                ("no anchors", p => p.Remove("anchors")),
                ("no pocket", p => ((JObject)p["anchors"]).Remove("pocket")),
                ("a pocket inside out", p => p["anchors"]["pocket"][1] = -100f),
                ("no doors", p => p.Remove("doors")),
                ("a door without a hinge", p => ((JObject)p["doors"][0]).Remove("hinge")),
                ("a door without a piece", p => p["doors"][0]["name"] = "Door_Nowhere"),
                ("a door named otherwise", p => p["pieces"].First(q => (string)q["name"] == (string)p["doors"][0]["name"])["name"] = p["doors"][0]["name"] = "Gate"),
                ("two doors on one piece", p => p["doors"][1]["name"] = p["doors"][0]["name"]),
                ("a room of three numbers", p => p["anchors"]["roomTurnkey"] = new JArray(1f, 2f, 3f)),
                ("no deep shell", p => p["pieces"].First(q => (string)q["name"] == "Shell_Deep")["name"] = "Shell_Other"),
                ("no desk for the study's spot", p => p["pieces"].First(q => (string)q["name"] == "Study_Desk")["name"] = "Desk"),
                ("a lock that is a list", p => p["doors"][0]["lock"] = new JArray("none")),
                ("a lamp that burns 'often'", p => p["pieces"].First(q => q["lanterns"].Any())["lanterns"][0]["allHours"] = "often"),
                ("an unknown lock", p => p["doors"][0]["lock"] = "a riddle"),
                ("no spots", p => p.Remove("spots")),
                ("two spots of one name", p => p["spots"][1]["name"] = p["spots"][0]["name"]),
                ("no holes", p => p.Remove("holes")),
                ("a hole of three numbers", p => p["holes"][0] = new JArray(1f, 2f, 3f)),
                ("no restricted boxes", p => p.Remove("restricted")),
                ("a restricted box of no level", p => p["restricted"][0]["name"] = "Gallery"),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FortDungeonBuilder.TryRead(parts, out _, out problem), what);
                Assert.IsNotEmpty(problem, what);
            }
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_WithItsMeshesAndColliders()
        {
            var parts = (JArray)Parts()["pieces"];
            Transform pieces = _instance.transform.Find(FortDungeonBuilder.PIECES);
            Assert.AreEqual(1, _instance.transform.childCount, "the root holds Pieces and nothing else");
            Assert.AreEqual(parts.Count, pieces.childCount);
            foreach (JToken piece in parts)
            {
                var name = (string)piece["name"];
                Transform built = pieces.Find(name);
                Assert.IsNotNull(built, name);
                Assert.Less(Vector3.Distance(built.localPosition, GuardPostBuilder.Vector(piece["position"])), 0.001f, name);
                Assert.AreEqual(((JArray)piece["meshes"]).Count, piece["meshes"].Count(m => built.GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh != null && f.sharedMesh.name == (string)m["object"])), name + "'s meshes");
                if (piece["colliders"] is JArray boxes && boxes.Count > 0 && !name.StartsWith("Door_", System.StringComparison.Ordinal))
                    Assert.AreEqual(boxes.Count, built.Find("Colliders").GetComponentsInChildren<BoxCollider>(true).Length, name + "'s colliders");
                foreach (MeshRenderer renderer in built.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (Material material in renderer.sharedMaterials) Assert.IsNotNull(material, $"{name}/{renderer.name} lacks a material");
            }
        }

        [Test]
        public void EveryRoom_HasAFloorAtItsLevel_AndHeadroom()
        {
            foreach ((string name, Bounds box) in Rooms())
            {
                // Low bars and furniture stand in some middles: a corner a metre in is enough to know the floor.
                bool any = false;
                foreach (float u in new[] { 0.2f, 0.5f, 0.8f })
                    foreach (float v in new[] { 0.2f, 0.5f, 0.8f })
                    {
                        float x = Mathf.Lerp(box.min.x, box.max.x, u), z = Mathf.Lerp(box.min.z, box.max.z, v);
                        Assert.IsTrue(Ground(x, z, box.min.y + 0.25f, out float y), $"{name}: no floor at ({x:F2}, {z:F2})");
                        any |= Mathf.Abs(y - box.min.y) < 0.03f && !Physics.Raycast(At(x, y + 0.1f, z), Vector3.up, 1.95f, ~0, QueryTriggerInteraction.Ignore);
                    }
                Assert.IsTrue(any, $"{name}: nowhere to stand upright on its floor");
            }
        }

        [TestCase("stairLower")]
        [TestCase("stairUpper")]
        [TestCase("stairDown")]
        public void Stairs_ClimbInStepsThePlayerTakes_WithHeadroom(string stair)
        {
            var a = (JArray)_facts.Anchors[stair];
            var foot = new Vector3((float)a[0], (float)a[2], (float)a[1]);
            var head = new Vector3((float)a[3], (float)a[5], (float)a[4]);
            float last = foot.y, half = (float)a[6] * 0.5f - RADIUS;
            foreach (float side in new[] { 0f, half, -half })
            {
                last = foot.y;
                for (float t = 0f; t <= 1f; t += 0.01f)
                {
                    Vector3 at = Vector3.Lerp(foot, head, t);
                    Assert.IsTrue(Ground(at.x + side, at.z, at.y + 1f, out float y), $"{stair}: a gap at {t:F2}, {side:F2} off the middle");
                    Assert.LessOrEqual(Mathf.Abs(y - last), STEP + 0.01f, $"{stair}: a step too high at {t:F2}");
                    // beside the wall a lantern may hang: headroom counts where one walks
                    Assert.IsFalse(Physics.Raycast(At(at.x + side * 0.6f, y + 0.1f, at.z), Vector3.up, 1.8f, ~0, QueryTriggerInteraction.Ignore), $"{stair}: head knocks at {t:F2}");
                    last = y;
                }
                Assert.AreEqual(head.y, last, STEP + 0.01f, $"{stair} reaches its top");
            }
        }

        [Test]
        public void Doors_ShutTheirDoorway_AndLeaveItFreeOnceOpen()
        {
            foreach (FortDungeonBuilder.Door door in _facts.Doors)
            {
                Transform hung = Piece(door.Name).Find(FortDungeonBuilder.DOOR);
                Assert.IsNotNull(hung, door.Name);
                Assert.Less(Vector3.Distance(hung.position, At(door.Hinge)), 0.01f, door.Name + "'s hinge");
                Assert.Less(Vector3.Angle(hung.right, door.Along), 0.5f, door.Name + "'s leaf runs the wrong way");
                Vector3 middle = At(door.Hinge) + door.Along * (door.Width * 0.5f) + Vector3.up, across = Vector3.Cross(Vector3.up, door.Along) * 0.5f;
                Transform leaf = hung.Find("Visual");
                Assert.IsTrue(Physics.Linecast(middle - across, middle + across, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(hung), door.Name + " doesn't shut its doorway");
                Assert.IsTrue(leaf.GetComponentsInChildren<MeshRenderer>().Length > 0, door.Name + "'s leaf draws nothing");

                leaf.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Physics.SyncTransforms();
                // the body passes in the free middle of the doorway, the opened leaf against its side
                for (float t = -0.6f; t <= 0.6f; t += 0.1f)
                    Assert.IsNull(Blocker(door.Hinge + door.Along * (door.Width * 0.5f + 0.03f) + Vector3.Cross(Vector3.up, door.Along) * t), $"{door.Name}: open, {t:F1} m through");
                leaf.localRotation = Quaternion.identity;
                Physics.SyncTransforms();
            }
        }

        [Test]
        public void Doors_CarryTheAgreedLocks_AndASaveIdOfTheirOwn()
        {
            var ids = new HashSet<string>();
            foreach (FortDungeonBuilder.Door door in _facts.Doors)
            {
                Transform hung = Piece(door.Name).Find(FortDungeonBuilder.DOOR);
                var locked = hung.GetComponent<Lockable>();
                Assert.AreEqual(door.Lock != FortDungeonBuilder.LOCK_NONE, locked.IsLocked, door.Name);
                Assert.AreEqual(door.Lock == FortDungeonBuilder.LOCK_KEY, locked.IsKeyOnly, door.Name);
                Assert.AreEqual(door.Lock == FortDungeonBuilder.LOCK_LATCH, locked.IsBarred, door.Name);
                bool keyed = door.Lock != FortDungeonBuilder.LOCK_NONE && door.Lock != FortDungeonBuilder.LOCK_LATCH;
                Assert.AreEqual(keyed, locked.KeyItem != null, door.Name + "'s key");
                bool picked = door.Lock == FortDungeonBuilder.LOCK_PICKED || door.Lock == FortDungeonBuilder.LOCK_CELLS;
                Assert.AreEqual(picked, locked.RequiredSkillId != null, door.Name + (picked ? " can't be picked" : " asks for a skill"));
                Assert.IsTrue(ids.Add(hung.GetComponent<SaveableObject>().SaveId), door.Name + "'s save id is taken");
                Assert.IsNotNull(hung.GetComponent("NavMeshModifier"), door.Name + " would be baked");
            }
            Assert.IsTrue(Lock("Door_Deep").IsKeyOnly);
            Assert.AreNotEqual(Lock("Door_Deep").KeyItem, Lock("Door_Gate").KeyItem);
            Assert.AreEqual(Lock("Door_Shelter").KeyItem, Lock("Door_Gate").KeyItem);
        }

        private Lockable Lock(string door) => Piece(door).Find(FortDungeonBuilder.DOOR).GetComponent<Lockable>();

        [Test]
        public void LadderCloset_OpensFromTheLaddersSideOnly()
        {
            Transform latch = Piece("Door_Closet").Find(FortDungeonBuilder.LATCH);
            Assert.IsNotNull(latch);
            Bounds hatch = Flat("hatch"), room = _facts.Box("roomTurnkey");
            Vector3 atLadder = At(hatch.center.x, 1f, hatch.center.z), inRoom = At(room.max.x - 1f, 1f, room.center.z);
            Assert.IsTrue(DoorLatch.IsOnLatchSide(latch.position, latch.forward, atLadder), "no way out from the ladder");
            Assert.IsFalse(DoorLatch.IsOnLatchSide(latch.position, latch.forward, inRoom), "opens from the turnkey's room");
            var ladder = Piece("Shell_Upper").GetComponentInChildren<Ladder>();
            Assert.IsNotNull(ladder);
        }

        private Bounds Flat(string anchor)
        {
            var a = (JArray)_facts.Anchors[anchor];
            var box = new Bounds();
            box.SetMinMax(new Vector3((float)a[0], 0f, (float)a[2]), new Vector3((float)a[1], 0f, (float)a[3]));
            return box;
        }

        [Test]
        public void Bars_LetATalkThrough_AndNoBody()
        {
            int slots = 0;
            foreach (JProperty anchor in _facts.Anchors.Properties())
            {
                if (!anchor.Name.StartsWith("slot", System.StringComparison.Ordinal)) continue;
                slots++;
                var a = (JArray)anchor.Value;
                float x = ((float)a[0] + (float)a[1]) * 0.5f, z = (float)a[2], low = (float)a[3], high = (float)a[4];
                Assert.IsFalse(Physics.Linecast(At(x, (low + high) * 0.5f, z - 0.3f), At(x, (low + high) * 0.5f, z + 0.3f), ~0, QueryTriggerInteraction.Ignore), anchor.Name + " is shut");
                Assert.IsTrue(Physics.Linecast(At(x, low - 0.3f, z - 0.3f), At(x, low - 0.3f, z + 0.3f), ~0, QueryTriggerInteraction.Ignore), anchor.Name + ": no bars under the slot");
                Assert.Less(high - low, 2f * RADIUS, anchor.Name + " lets a body through");
            }
            Assert.AreEqual(11, slots);
        }

        [Test]
        public void Spots_HaveRoomToStand_OnTheirFloor()
        {
            foreach ((string name, Vector3 at, float _) in _facts.Spots)
            {
                Assert.IsTrue(Ground(at.x, at.z, at.y + 0.25f, out float y), name + " has no floor");
                Assert.AreEqual(at.y, y, 0.05f, name);
                Assert.IsNull(Blocker(at), name);
            }
        }

        [Test]
        public void Lamps_LightTheirOwnLevelAlone_AndOnlyTheShelterFollowsTheClock()
        {
            foreach (JToken piece in Parts()["pieces"])
                foreach (JToken point in piece["lanterns"])
                {
                    Transform lamp = Piece((string)piece["name"]).Find((string)point["name"]);
                    Assert.IsNotNull(lamp, (string)point["name"]);
                    bool always = (bool?)point["allHours"] == true;
                    Assert.AreEqual(!always, lamp.GetComponentInChildren<ClockNightLight>(true) != null, lamp.name);
                    Assert.AreEqual(!always, lamp.position.y - Away.y + _facts.Origin.y > 5f, lamp.name + ": the lamps over the ground follow the clock, those under it never do");
                    if (!always) continue;
                    var light = lamp.GetComponentInChildren<Light>(true);
                    Assert.IsTrue(light.enabled, lamp.name);
                    Assert.AreEqual(LightShadows.Soft, light.shadows, lamp.name + " would shine through the floor");
                    Assert.IsNotNull(light.GetComponent<BuriedLight>(), lamp.name);
                    var so = new SerializedObject(light.GetComponent<BuriedLight>());
                    float up = so.FindProperty("_reachUp").floatValue, down = so.FindProperty("_reachDown").floatValue, height = light.transform.position.y - Away.y + _facts.Origin.y;
                    if (lamp.name.StartsWith("Lantern_Stair", System.StringComparison.Ordinal)) continue;
                    bool deep = height < -1.4f;
                    Assert.AreEqual(deep, BuriedLight.InSight(-5f, height, up, down), lamp.name + " seen from the deep level");
                    Assert.AreEqual(!deep, BuriedLight.InSight(2f, height, up, down), lamp.name + " seen from the upper level");
                    Assert.IsFalse(BuriedLight.InSight(12f, height, up, down), lamp.name + " burns for the bailey");
                }
        }

        [Test]
        public void EveryRoom_HasAFillLight_OfItsOwnLevel_SoATalkInACellCanBeRead()
        {
            Light[] fills = _instance.GetComponentsInChildren<Light>(true).Where(l => l.name.StartsWith(FortDungeonBuilder.FILL, System.StringComparison.Ordinal)).ToArray();
            foreach ((string name, Bounds box) in Rooms().Where(r => !r.name.StartsWith("roomWay", System.StringComparison.Ordinal)))
            {
                Light[] inside = fills.Where(l => box.Contains(l.transform.position - Away + _facts.Origin)).ToArray();
                Assert.IsNotEmpty(inside, name);
                bool deep = box.min.y < -3f;
                foreach (Light fill in inside)
                {
                    var so = new SerializedObject(fill.GetComponent<BuriedLight>());
                    float height = fill.transform.position.y - Away.y + _facts.Origin.y, up = so.FindProperty("_reachUp").floatValue, down = so.FindProperty("_reachDown").floatValue;
                    Assert.AreEqual(deep, BuriedLight.InSight(-5f, height, up, down), fill.name + " seen from the deep level");
                    Assert.AreEqual(!deep, BuriedLight.InSight(2f, height, up, down), fill.name + " seen from the upper level");
                }
            }
        }

        [Test]
        public void RestrictedBoxes_CoverEveryRoom_AndTheTwoLevelsStayApart()
        {
            foreach ((string name, Bounds box) in Rooms())
            {
                bool upper = box.min.y > -1f;
                foreach (float x in new[] { box.min.x + RADIUS, box.center.x, box.max.x - RADIUS })
                    foreach (float z in new[] { box.min.z + RADIUS, box.center.z, box.max.z - RADIUS })
                    {
                        var at = new Vector3(x, box.min.y + 1f, z);
                        var over = _facts.Restricted.Where(r => new Bounds(r.centre, r.size + Vector3.one * 0.01f).Contains(at)).ToArray();
                        Assert.IsNotEmpty(over, $"{name}: nobody's ground at ({x:F1}, {z:F1})");
                        foreach (var r in over) Assert.AreEqual(upper, FortDungeonBuilder.IsUpper(r.name), $"{name} stands in {r.name}, of the other level");
                    }
            }
        }

        /// <summary>A guard gives up a chase where the ground is nobody's: the ways in and between the levels have no gap for the feet.</summary>
        [Test]
        public void RestrictedBoxes_LeaveNoGap_OnTheWaysInAndBetweenTheLevels()
        {
            bool Held(Vector3 feet) => _facts.Restricted.Any(r => new Bounds(r.centre, r.size + Vector3.one * 0.001f).Contains(feet));
            FortDungeonBuilder.Door gate = _facts.Doors.Single(d => d.Name == "Door_Gate");
            Bounds gallery = _facts.Box("roomGallery"), lime = _facts.Box("roomLime"), hatch = Flat("hatch");
            Vector3 middle = gate.Hinge + gate.Along * (gate.Width * 0.5f);
            for (float x = middle.x - 0.2f; x <= gallery.min.x + 0.5f; x += 0.05f) Assert.IsTrue(Held(new Vector3(x, gallery.min.y, middle.z)), $"the gate at x {x:F2}");
            for (float y = lime.min.y; y <= gallery.min.y + 1f; y += 0.05f) Assert.IsTrue(Held(new Vector3(hatch.center.x, y, hatch.center.z)), $"the ladder at y {y:F2}");
            foreach (string stair in new[] { "stairLower", "stairUpper", "stairDown" })
            {
                var a = (JArray)_facts.Anchors[stair];
                Vector3 foot = new Vector3((float)a[0], (float)a[2], (float)a[1]), head = new Vector3((float)a[3], (float)a[5], (float)a[4]);
                for (float t = 0f; t <= 1f; t += 0.005f) Assert.IsTrue(Held(Vector3.Lerp(foot, head, t)), $"{stair} at {t:F2}");
            }
        }

        [Test]
        public void Pocket_HoldsEveryRoomUnderTheWater()
        {
            Bounds pocket = _facts.Box("pocket");
            foreach ((string name, Bounds box) in Rooms())
                if (box.min.y < -2f) Assert.IsTrue(pocket.Contains(box.min) && pocket.Contains(box.max), name);
        }

        /// <summary>The pocket has no water: where the ground over it came under the water's top, the lake would show a square hole.</summary>
        [Test]
        public void Pocket_IsSealedUnderTheGround()
        {
            const float WATER_TOP = -2f;
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
            var corner = new Vector3(-500f, -30f, -500f);   // Terrain_StartingArea
            Bounds pocket = _facts.Box("pocket");
            float step = data.size.x / (data.heightmapResolution - 1);
            int x0 = Mathf.FloorToInt((pocket.min.x - corner.x) / step), x1 = Mathf.CeilToInt((pocket.max.x - corner.x) / step);
            int z0 = Mathf.FloorToInt((pocket.min.z - corner.z) / step), z1 = Mathf.CeilToInt((pocket.max.z - corner.z) / step);
            float[,] heights = data.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            float lowest = heights.Cast<float>().Min() * data.size.y + corner.y;
            Assert.Greater(lowest, WATER_TOP + 1f, "the ground over the dry pocket");
        }

        [Test]
        public void WaterPocket_LeavesTheWaterWhole_EverywhereElse()
        {
            var outer = new Rect(-5f, -5f, 10f, 10f);
            var hole = Rect.MinMaxRect(-1f, 0f, 2f, 3f);
            List<Rect> parts = WaterPocket.Around(outer, hole);
            Assert.AreEqual(100f - 9f, parts.Sum(p => p.width * p.height), 0.001f);
            foreach (Rect part in parts) Assert.IsFalse(part.Overlaps(hole));
            Assert.AreEqual(outer, WaterPocket.Around(outer, new Rect(20f, 0f, 1f, 1f)).Single());
            Assert.IsEmpty(WaterPocket.Around(hole, outer));

            var water = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Water_Volume.prefab"));
            try
            {
                water.transform.position = Away + Vector3.down * 100f;
                water.transform.localScale = new Vector3(100f, 14f, 100f);
                Vector3 centre = water.transform.position;
                Rect Pocket(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(centre.x + x0, centre.z + z0, centre.x + x1, centre.z + z1);
                int before = water.transform.childCount;
                Assert.IsFalse(WaterPocket.Cut(water.transform, Pocket(-10f, -5f, 20f, 5f), "Test", out _), "a Not Walkable box on the water itself can't be split");
                water.GetComponent<NavMeshModifierVolume>().enabled = false;   // as in the scene: its volume is in halves on two children
                var half = new GameObject("NotWalkable_Test").AddComponent<NavMeshModifierVolume>();
                half.transform.SetParent(water.transform, false);
                half.center = new Vector3(-0.25f, 0f, 0f);
                half.size = new Vector3(0.5f, 1f, 1f);
                Assert.IsFalse(WaterPocket.Cut(water.transform, Pocket(200f, 0f, 210f, 10f), "Test", out _), "a pocket beside the water");
                Assert.IsFalse(WaterPocket.Cut(water.transform, Pocket(-60f, -60f, 60f, 60f), "Test", out _), "a pocket over all of it");
                Assert.IsTrue(water.GetComponents<BoxCollider>().Length == 1 && water.transform.childCount == before + 1, "a refused split changed something");
                Assert.IsFalse(WaterPocket.IsDry(water.transform, Pocket(-10f, -5f, 20f, 5f)));
                Assert.IsTrue(WaterPocket.Cut(water.transform, Rect.MinMaxRect(centre.x - 10f, centre.z - 5f, centre.x + 20f, centre.z + 5f), "Test", out string problem), problem);
                Assert.IsTrue(WaterPocket.IsDry(water.transform, Pocket(-10f, -5f, 20f, 5f)));
                Assert.IsFalse(WaterPocket.IsDry(water.transform, Pocket(-10f, -5f, 21f, 5f)), "a larger pocket is not dry yet");
                Rect dry = Rect.MinMaxRect(-0.1f, -0.05f, 0.2f, 0.05f);
                Transform[] sheets = water.transform.Cast<Transform>().Where(t => t.name.StartsWith("Surface", System.StringComparison.Ordinal)).ToArray();
                Assert.AreEqual(1f - 0.03f, sheets.Sum(t => t.localScale.x * t.localScale.y), 0.0001f, "the drawn water");
                foreach (Transform sheet in sheets) Assert.IsFalse(Shrunk(sheet.localPosition.x, sheet.localPosition.z, sheet.localScale.x, sheet.localScale.y).Overlaps(dry), sheet.name);
                NavMeshModifierVolume[] volumes = water.GetComponentsInChildren<NavMeshModifierVolume>().Where(v => v.enabled).ToArray();
                Assert.AreEqual(0.5f - 0.01f, volumes.Sum(v => v.size.x * v.size.z), 0.0001f, "the Not Walkable ground");
                foreach (NavMeshModifierVolume v in volumes) Assert.IsFalse(Shrunk(v.center.x, v.center.z, v.size.x, v.size.z).Overlaps(dry), v.name);
                Rect Shrunk(float x, float z, float w, float d) => new Rect(x - w * 0.5f + 0.0001f, z - d * 0.5f + 0.0001f, w - 0.0002f, d - 0.0002f);
                Physics.SyncTransforms();
                bool Wet(float x, float z) => Physics.OverlapSphere(centre + new Vector3(x, 0f, z), 0.1f, 1 << 4, QueryTriggerInteraction.Collide).Any(c => c.transform == water.transform);
                Assert.IsFalse(Wet(0f, 0f));
                Assert.IsFalse(Wet(19f, 4f));
                Assert.IsTrue(Wet(-11f, 0f) && Wet(21f, 0f) && Wet(0f, 6f) && Wet(0f, -6f) && Wet(49f, 49f));
                foreach (BoxCollider box in water.GetComponents<BoxCollider>()) Assert.AreEqual(centre.y + 7f, box.bounds.max.y, 0.001f, "the water's top moved");
                Assert.IsFalse(WaterPocket.Cut(water.transform, new Rect(0f, 0f, 1f, 1f), "Again", out _), "a split water is not split again");
            }
            finally
            {
                Object.DestroyImmediate(water);
            }
        }
    }
}
