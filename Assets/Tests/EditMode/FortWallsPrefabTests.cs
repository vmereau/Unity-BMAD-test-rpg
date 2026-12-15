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
    /// from the model's parts file.
    /// </summary>
    public class FortWallsPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/World/FortWalls/FortWalls.prefab";
        private const string PARTS = "Assets/_Game/Art/Environment/Fort/models/fort walls/FortWalls.json";
        private const string LAYOUT = "docs/World/Areas/area-001/layout.json";
        private const float DOOR_HEIGHT = 2.1f;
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
            int expected = 0;
            foreach (JToken piece in Parts()["pieces"])
            {
                Transform holder = _instance.transform.Find("Pieces/" + (string)piece["name"]);
                foreach (string list in new[] { "lanterns", "lights", "windows" })
                {
                    if (!(piece[list] is JArray entries)) continue;
                    foreach (JToken entry in entries)
                    {
                        expected++;
                        Transform found = holder.Find((string)entry["name"]);
                        Assert.IsNotNull(found, $"{piece["name"]}/{entry["name"]}");
                        Assert.IsNotNull(found.GetComponentInChildren<ClockNightLight>(true), $"{piece["name"]}/{entry["name"]} has no ClockNightLight");
                    }
                }
            }
            Assert.GreaterOrEqual(expected, 6, "two gate baskets, the postern lantern, a lantern per stair, the keep's lit slit");
            Assert.AreEqual(expected, _instance.GetComponentsInChildren<ClockNightLight>(true).Length, "no other night light");
            Assert.AreEqual(expected, _instance.GetComponentsInChildren<Light>(true).Length, "no light without a clock");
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
                        Assert.IsTrue(material != null && (material.name.StartsWith("M_Camp_") || material.name.StartsWith("M_Fort_")), $"{name}/{part}: material '{(material == null ? "none" : material.name)}'");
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
                         "Tower_NE", "Tower_SE", "Tower_S", "Gatehouse", "PosternBridge", "Stair_West", "Stair_South", "Breach" })
                Assert.IsNotNull(pieces.Find(name), name);
            Assert.LessOrEqual((int)Parts()["total"], 150000, "the triangle budget (spec-area-1-fort-walls)");
        }
    }
}
