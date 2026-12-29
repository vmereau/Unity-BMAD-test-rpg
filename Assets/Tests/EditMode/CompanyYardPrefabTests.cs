using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The Company yard's generated prefab (spec-area-1-company-yard) as its script builds it, not a scene with pieces moved by hand:
    /// doorways, steps, the ladder, the lanes the camp walks, the lantern, and parts files that must be refused.
    /// </summary>
    public class CompanyYardPrefabTests
    {
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const float TOP = 5.7f;                            // world y: the fort tower keeps its foot in the view from the square
        private const int BUDGET = 60000;
        // World sizes of the neighbours: the inner fence's box, the store's north wall, its eave, its porch's west end.
        private const float PALISADE = 8.7f, STORE_WALL = 1.6f, STORE_EAVE = 2.5f, STORE_PORCH = -5.9f;
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 2600f);

        /// <summary>The lanes no piece may stand in: from, to (world x, z) and full width.</summary>
        private static readonly (string name, Vector2 from, Vector2 to, float width)[] Lanes =
        {
            ("the gate way", new Vector2(0f, 8f), new Vector2(0f, -20f), 4f),
            ("the quarry road", new Vector2(-2f, -0.5f), new Vector2(20f, -0.5f), 3.6f),   // 4 m but for the well's ring, 0.4 m into it
            ("past the tailor's south corner", new Vector2(9.3f, -11f), new Vector2(15.8f, -19.3f), 3f),
            ("the fort road", new Vector2(0.4f, -18f), new Vector2(11f, -18f), 5f),
            ("the lane to the tavern", new Vector2(-0.5f, -19.6f), new Vector2(-6f, -21.4f), 3f),
            ("the store's front", new Vector2(-4.5f, -1f), new Vector2(-4.5f, -14f), 3f),
            ("before the tailor's counter", new Vector2(9.6f, -2.6f), new Vector2(9.6f, -10.5f), 1.6f),
        };

        private GameObject _instance;
        private FarmBuilder.Facts _facts;
        private JObject _ground;

        private static JObject Parts() => JObject.Parse(File.ReadAllText(CompanyYardBuilder.Yard.Parts));

        [OneTimeSetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CompanyYardBuilder.Yard.Prefab);
            Assert.IsNotNull(prefab, $"{CompanyYardBuilder.Yard.Prefab} is missing: run {CompanyYardBuilder.Yard.Command}");
            Assert.IsTrue(FarmBuilder.TryRead(CompanyYardBuilder.Yard, Parts(), out _facts, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave;
            _ground = JObject.Parse(File.ReadAllText(CompanyYardBuilder.GROUND_PATH));
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private Transform Piece(string name)
        {
            Transform piece = _instance.transform.Find("Pieces/" + name);
            Assert.IsNotNull(piece, name);
            return piece;
        }

        private float Height(float x, float z) =>
            (float)_ground["heights"][Mathf.RoundToInt((z - (float)_ground["minZ"]) / (float)_ground["step"])][Mathf.RoundToInt((x - (float)_ground["minX"]) / (float)_ground["step"])];

        private void AssertClear(Vector3 centre, Vector3 half, Quaternion turn, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(centre, half, turn, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform), $"{what}: {hit.transform.parent.name}/{hit.name} stands in it");
        }

        private void AssertBodyFits(Vector3 feet, string what) =>
            AssertClear(feet + Vector3.up * (STEP + (BODY_HEIGHT - STEP) * 0.5f), new Vector3(BODY, (BODY_HEIGHT - STEP) * 0.5f, BODY) * 0.98f, Quaternion.identity, what);

        [Test]
        public void MalformedPartsFiles_AreRefusedWithoutAThrow()
        {
            FarmBuilder.Site site = CompanyYardBuilder.Yard;
            Assert.IsFalse(FarmBuilder.TryRead(site, null, out _, out string problem));
            Assert.IsNotNull(problem);
            foreach ((string what, System.Action<JObject> change) in new (string, System.Action<JObject>)[]
            {
                ("another version", p => p["version"] = 99),
                ("no pieces", p => p.Remove("pieces")),
                ("no tailor's house", p => p["pieces"].First(x => (string)x["name"] == CompanyYardBuilder.HOUSE)["name"] = "Kennels"),
                ("no muster board", p => p["pieces"].First(x => (string)x["name"] == "MusterBoard")["name"] = "Kennels"),
                ("a short anchor", p => p["anchors"]["doorShop"] = new JArray(1f, 2f)),
                ("no counter anchor", p => ((JObject)p["anchors"]).Remove("counterInside")),
                ("no lantern", p => p["pieces"].First(x => (string)x["name"] == CompanyYardBuilder.HOUSE)["lamps"] = new JArray()),
                ("a piece without a position", p => ((JObject)p["pieces"][0]).Remove("position")),
                ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                ("a rock of an unknown kit", p => Rock(p)["kit"] = "SM_Rock_99"),
                ("a rock without a scale", p => ((JObject)Rock(p)).Remove("scale")),
                ("a rock of no size", p => Rock(p)["scale"][1] = 0f),
                ("a rock turned by three numbers", p => Rock(p)["rotation"] = new JArray(0f, 0f, 0f)),
                ("a rock turned by nothing", p => Rock(p)["rotation"] = new JArray(0f, 0f, 0f, 0f)),
                ("rocks that are no list", p => Face(p)["rocks"] = "many"),
                ("no rocks in a rock face", p => ((JArray)Rock(p).Parent).Clear()),
                ("plants that are no list", p => p["pieces"].First(x => x["plants"] != null)["plants"] = new JObject()),
            })
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FarmBuilder.TryRead(site, parts, out _, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        private static JToken Face(JObject parts) => parts["pieces"].First(p => (string)p["name"] == "Rocks_KeepFoot");

        private static JToken Rock(JObject parts) => Face(parts)["rocks"][0];

        [TestCase("doorShop")]
        [TestCase("doorBack")]
        public void Doorways_AreHighAndWideEnough_AndStandClear(string anchor)
        {
            float[] door = _facts.Anchor(anchor);   // x, x, y, y, z, z
            bool alongX = anchor == "doorBack";
            float width = alongX ? door[1] - door[0] : door[5] - door[4];
            Assert.GreaterOrEqual(width, DOOR_WIDTH - 0.001f);
            Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT - 0.001f);
            Transform frame = Piece(CompanyYardBuilder.HOUSE);
            var centre = new Vector3((door[0] + door[1]) * 0.5f, door[2] + 0.05f + DOOR_HEIGHT * 0.5f, (door[4] + door[5]) * 0.5f);
            float across = width * 0.5f - 0.12f, tall = DOOR_HEIGHT * 0.5f - 0.05f;
            AssertClear(frame.TransformPoint(centre), alongX ? new Vector3(across, tall, 0.6f) : new Vector3(0.6f, tall, across), frame.rotation, anchor);
        }

        [Test]
        public void TheHousesSteps_AreLowEnough_FromTheGroundToTheFloor()
        {
            float Top(string box) => Piece(CompanyYardBuilder.HOUSE).GetComponentsInChildren<BoxCollider>().First(c => c.name == box).bounds.max.y - Away.y;
            float floor = Top("Floor_Walk");
            Assert.AreEqual(Piece(CompanyYardBuilder.HOUSE).localPosition.y, floor, 0.01f);
            foreach ((string step, float x, float z) in new[] { ("Step_Walk", 10.3f, -6.2f), ("BackStep_Walk", 13.1f, -11.4f) })
            {
                Assert.That(Top(step) - Height(x, z), Is.InRange(-0.05f, STEP), step + " from the ground");
                Assert.That(floor - Top(step), Is.InRange(0f, STEP), step + " to the floor");
            }
        }

        [Test]
        public void TheRoom_HasRoomForABody_AtTheCounterTheLoomAndBothEndsOfTheLadder()
        {
            Transform house = Piece(CompanyYardBuilder.HOUSE);
            foreach (string spot in new[] { "counterInside", "loom" })
            {
                float[] at = _facts.Anchor(spot);
                AssertBodyFits(house.TransformPoint(at[0], at[1], at[2]), spot);
            }
            float[] outside = _facts.Anchor("counterOutside");
            AssertBodyFits(house.TransformPoint(outside[0], outside[1], outside[2]), "the customer's place");
            var ladder = house.GetComponentInChildren<Ladder>(true);
            Assert.IsNotNull(ladder);
            AssertBodyFits(ladder.FootStand, "the ladder's foot");
            AssertBodyFits(ladder.TopStand, "the ladder's top");
        }

        [Test]
        public void TheLanes_AreClearOfEveryPiece()
        {
            foreach ((string name, Vector2 from, Vector2 to, float width) in Lanes)
            {
                Vector2 along = to - from;
                Quaternion turn = Quaternion.LookRotation(new Vector3(along.x, 0f, along.y));
                const float LENGTH = 0.5f, LOW = 0.15f, HIGH = 2.1f;   // from just over the ground, so a log or a trough counts too, to a doorway's height: eaves pass over
                int count = Mathf.CeilToInt(along.magnitude / LENGTH);
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = Vector2.Lerp(from, to, (i + 0.5f) / count);
                    for (float side = -width * 0.5f + 0.25f; side < width * 0.5f; side += LENGTH)
                    {
                        Vector3 spot = new Vector3(at.x, 0f, at.y) + turn * new Vector3(side, 0f, 0f);
                        AssertClear(Away + new Vector3(spot.x, Height(spot.x, spot.z) + (LOW + HIGH) * 0.5f, spot.z), new Vector3(0.24f, (HIGH - LOW) * 0.5f, LENGTH * 0.5f), turn, name);
                    }
                }
            }
        }

        [Test]
        public void TheTwoLanterns_Burn_AndTheClockSwitchesThem()
        {
            Light[] lights = _instance.GetComponentsInChildren<Light>(true);
            CollectionAssert.AreEquivalent(new[] { "TailorLantern", "ShedLantern" }, lights.Select(l => l.transform.parent.name));
            foreach (Light light in lights)
            {
                Assert.IsTrue(light.transform.parent.TryGetComponent(out ClockNightLight _), light.transform.parent.name);
                Assert.IsFalse(light.enabled, "off by default");
            }
        }

        [Test]
        public void TheYard_StaysLow_AndWithinItsBudget()
        {
            Assert.Less(_instance.GetComponentsInChildren<MeshRenderer>(true).Max(r => r.bounds.max.y) - Away.y, TOP);
            int kit = _instance.GetComponentsInChildren<MeshFilter>(true).Where(IsKitMesh).Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (int)(f.sharedMesh.GetIndexCount(i) / 3)));
            Assert.Greater(kit, 0, "the rocks at the fort's foot");
            Assert.Less((int)Parts()["total"] + kit, BUDGET);
            Assert.IsEmpty(_facts.Restricted);
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            Transform root = _instance.transform, pieces = root.Find("Pieces");
            Assert.AreEqual(1, root.childCount, "everything is under Pieces");
            var listed = (JArray)Parts()["pieces"];
            Assert.AreEqual(listed.Count, pieces.childCount);
            foreach (JToken token in listed)
            {
                var name = (string)token["name"];
                Transform piece = Piece(name);
                var at = new Vector3((float)token["position"][0], (float)token["position"][1], (float)token["position"][2]);
                Assert.Less(Vector3.Distance(at, piece.localPosition), 0.001f, name + " position");
                Assert.AreEqual(0f, Mathf.DeltaAngle((float)token["yaw"], piece.localEulerAngles.y), 0.01f, name + " yaw");
                var seen = new HashSet<string>();
                foreach (Transform child in piece) Assert.IsTrue(seen.Add(child.name), $"{name} has two children called '{child.name}'");
                foreach (JToken mesh in token["meshes"])
                    Assert.IsTrue(piece.GetComponentsInChildren<MeshFilter>(true).Any(f => f.name == (string)mesh["part"]), $"{name} has no mesh '{(string)mesh["part"]}'");
                Assert.IsNotEmpty(piece.GetComponentsInChildren<Collider>(), name + " would be walked through");
                AssertKit(piece, token["rocks"], FortSideEntranceBuilder.ROCKS);
                AssertKit(piece, token["plants"], FarmBuilder.PLANTS);
            }
        }

        private static void AssertKit(Transform piece, JToken list, string under)
        {
            Transform built = piece.Find(under);
            Assert.AreEqual(list == null ? 0 : list.Count(), built == null ? 0 : built.childCount, $"{piece.name}/{under}: rebuild the prefab");
            for (int i = 0; list != null && i < list.Count(); i++)
            {
                Transform one = built.GetChild(i);
                Vector3 Three(string field) => new Vector3((float)list[i][field][0], (float)list[i][field][1], (float)list[i][field][2]);
                JToken turn = list[i]["rotation"];
                Assert.AreEqual($"{(string)list[i]["kit"]}_{i:00}", one.name);
                Assert.Less(Vector3.Distance(Three("position"), one.localPosition), 0.001f, $"{piece.name}/{one.name} position");
                Assert.Less(Vector3.Distance(Three("scale"), one.localScale), 0.001f, $"{piece.name}/{one.name} scale");
                Assert.Less(Quaternion.Angle(new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]).normalized, one.localRotation), 0.1f, $"{piece.name}/{one.name} rotation");
            }
        }

        [Test]
        public void ThePrefab_IsRefused_WhenItsRocksOrPlantsAreNotThePartsFiles()
        {
            Assert.IsTrue(Built(Parts()), "the prefab as it is");
            foreach (string list in new[] { "rocks", "plants" })
            {
                JObject moved = Parts(), fewer = Parts();
                JToken First(JObject parts) => parts["pieces"].First(p => p[list] is JArray entries && entries.Count > 1)[list];
                First(moved)[0]["position"][0] = (float)First(moved)[0]["position"][0] + 0.5f;
                First(fewer)[0].Remove();
                Assert.IsFalse(Built(moved), list + " moved");
                Assert.IsFalse(Built(fewer), list + " missing");
            }

            bool Built(JObject parts)
            {
                var arguments = new object[] { CompanyYardBuilder.Yard, _instance.transform.Find("Pieces"), parts, true, null };
                return (bool)typeof(FarmBuilder).GetMethod("BuiltFrom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, arguments);
            }
        }

        [Test]
        public void APieceOfRocksAlone_IsReadOnlyByABuilderThatBuildsThem()
        {
            Assert.IsFalse(GuardPostBuilder.TryReadPieces(Parts(), out _, out string problem));
            StringAssert.Contains("Rocks_", problem);
            Assert.IsTrue(GuardPostBuilder.TryReadPieces(Parts(), out _, out problem, true), problem);
        }

        /// <summary>A kit rock's or plant's nearest mesh: the farther ones stand in for it, never beside it.</summary>
        private static bool IsKitMesh(MeshFilter filter)
        {
            if (filter.GetComponentInParent<LODGroup>() is LODGroup group && group != null) return group.GetLODs()[0].renderers.Any(r => r != null && r.gameObject == filter.gameObject);
            for (Transform t = filter.transform; t != null; t = t.parent)
                if (t.name == FortSideEntranceBuilder.ROCKS || t.name == FarmBuilder.PLANTS) return true;
            return false;
        }

        [Test]
        public void TheRocks_StayUnderTheFort_AndThePlantsStopNobody()
        {
            foreach (string name in new[] { "Rocks_KeepFoot", "Rocks_CliffFoot", "Rocks_BandWest", "Rocks_BandMiddle", "Rocks_BandEast" })
            {
                Transform rocks = Piece(name).Find(FortSideEntranceBuilder.ROCKS);
                Assert.IsTrue(rocks.GetComponent("NavMeshModifier") != null, name + " would be walked on");
                foreach (Transform rock in rocks)
                {
                    var collider = rock.GetComponentInChildren<MeshCollider>();
                    float top = collider.sharedMesh.vertices.Max(v => collider.transform.TransformPoint(v).y) - Away.y, x = collider.bounds.center.x - Away.x;   // a turned rock's bounds reach over it
                    Assert.Less(top, name.StartsWith("Rocks_Band") ? 1.8f : x < 6f ? 3.6f : 4.5f, $"{name}/{rock.name}");
                }
            }
            foreach (Transform plants in _instance.GetComponentsInChildren<Transform>(true).Where(t => t.name == FarmBuilder.PLANTS))
                Assert.IsEmpty(plants.GetComponentsInChildren<Collider>(true));
        }

        [Test]
        public void TheShed_IsRoofedOverItsWagon_AndTheBunkHasItsSide()
        {
            Transform wagon = Piece("ConvoyWagon"), bunk = Piece("CarterBunk");
            Assert.IsTrue(Physics.Raycast(wagon.position + Vector3.up * 2.2f, Vector3.up, out RaycastHit hit, 5f) && hit.collider.transform.IsChildOf(Piece(CompanyYardBuilder.SHED)), "no roof over the wagon");
            float[] beside = _facts.Anchor("bunk");
            Vector3 stand = bunk.TransformPoint(beside[0], 0f, -0.85f);
            AssertBodyFits(new Vector3(stand.x, Away.y + Height(stand.x - Away.x, stand.z - Away.z), stand.z), "beside the bunk");
        }

        [Test]
        public void TheBoard_LeansOnTheStoresWall_AndLooksAway_WithNothingPaintedOnIt()
        {
            Transform board = Piece("MusterBoard");
            Assert.Greater(Vector3.Dot(board.TransformDirection(Vector3.left), Vector3.forward), 0.99f, "its pegs look north");
            Assert.IsNull(board.Find("Marks"));
            Bounds all = board.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Assert.That(all.min.z - Away.z, Is.InRange(1.45f, STORE_WALL), "no gap to the wall");
            Assert.Less(all.max.y - Away.y, STORE_EAVE);
            Assert.Less(all.max.x - Away.x, STORE_PORCH);
        }

        [Test]
        public void TheShed_StandsAgainstThePalisade_WithNoRoomBehindIt()
        {
            Transform shed = Piece(CompanyYardBuilder.SHED);
            float back = shed.GetComponentsInChildren<BoxCollider>().First(c => c.name == "Wall_Back").bounds.max.z - Away.z;
            Assert.That(PALISADE - back, Is.InRange(0f, BODY * 2f), "a gap somebody can stand in");
            var roof = shed.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Roof");
            int shingles = System.Array.FindIndex(roof.sharedMaterials, m => m.name == "M_Camp_Shingle");   // the moss cards' empty corners reach past them
            Assert.GreaterOrEqual(shingles, 0);
            Mesh mesh = roof.GetComponent<MeshFilter>().sharedMesh;
            using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var corners = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            using var order = new Unity.Collections.NativeArray<int>(data[0].GetSubMesh(shingles).indexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(corners);
            data[0].GetIndices(order, shingles);
            float edge = float.MinValue;
            foreach (int i in order) edge = Mathf.Max(edge, roof.transform.TransformPoint(corners[i]).z - Away.z);
            Assert.That(edge, Is.InRange(PALISADE - 0.05f, PALISADE + 0.13f), "the shingles end at the logs");
        }
    }
}
