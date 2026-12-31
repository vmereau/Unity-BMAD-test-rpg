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
    /// The four generated farm prefabs (<c>FarmBuilder</c>: tithe barn, working yard, manager's house, fields), every piece where
    /// its model script put it: doorways high and wide enough and clear, the farm's walks and work spots with room for a body,
    /// floors low enough to step onto, the barn alone restricted, lights on the clock, one fence broken where the wolves came in,
    /// every piece one movable object. Sizes come from the parts files.
    /// </summary>
    public class FarmPrefabTests
    {
        private const string GROUND = "Assets/_Game/Art/Environment/Camp/models/farm/Source~/farm_ground.json";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float STEP = 0.3f;                           // the player's stepOffset
        private const float BODY = 0.3f, BODY_HEIGHT = 1.8f;       // the NavMesh agent
        private const float BARN_RIDGE = 9f;                       // world y: under the fort's wall-walk view (spec-area-1-tithe-barn)
        private const int BUDGET = 60000;                          // each site
        // Far from anything a loaded scene holds, so only the prefabs' own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 2300f);

        /// <summary>The ways people walk, world x, z, on the ground.</summary>
        private static readonly (string name, Vector2[] points)[] Ways =
        {
            ("the track", new[] { new Vector2(-15f, -52.5f), new Vector2(-15.5f, -62f), new Vector2(-13f, -70f), new Vector2(-12f, -78f), new Vector2(-10.6f, -87.6f), new Vector2(-8.6f, -91.2f), new Vector2(-4f, -92.6f), new Vector2(1f, -90.5f) }),
            ("the barn's doors to the byre", new[] { new Vector2(1f, -89.4f), new Vector2(1.6f, -94f), new Vector2(0.8f, -99f), new Vector2(-2f, -100.4f) }),
            ("the well to the mill", new[] { new Vector2(-2.6f, -95.4f), new Vector2(-7f, -96.4f), new Vector2(-11f, -96.4f) }),
            ("the cart way to the wheat", new[] { new Vector2(1.4f, -91.5f), new Vector2(6f, -97.4f), new Vector2(12f, -99.4f), new Vector2(20f, -100f) }),
            ("the byre's front", new[] { new Vector2(4.6f, -100.6f), new Vector2(-2f, -100.4f), new Vector2(-9.4f, -100.8f) }),
            ("the field lane", new[] { new Vector2(17f, -99.5f), new Vector2(17f, -121f), new Vector2(-14f, -121f) }),
        };

        /// <summary>Where the scene's workers and guards stand (world x, z).</summary>
        private static readonly Vector2[] Spots =
        {
            new Vector2(-17.5f, -62f), new Vector2(1f, -89.6f), new Vector2(19.5f, -98f), new Vector2(19.5f, -102f), new Vector2(26.6f, -92f), new Vector2(35.4f, -108f),
            new Vector2(27f, -127.6f), new Vector2(-1f, -131.6f), new Vector2(-27f, -97.1f), new Vector2(-34.1f, -68f), new Vector2(-31f, -64f), new Vector2(-2.4f, -98f), new Vector2(0.4f, -98f), new Vector2(-1f, -100.2f),
        };

        private readonly Dictionary<FarmBuilder.Site, GameObject> _instances = new Dictionary<FarmBuilder.Site, GameObject>();
        private readonly Dictionary<FarmBuilder.Site, FarmBuilder.Facts> _facts = new Dictionary<FarmBuilder.Site, FarmBuilder.Facts>();
        private readonly HashSet<string> _walk = new HashSet<string>();
        private JObject _ground;

        private static string PrefabOf(FarmBuilder.Site site) => $"Assets/_Game/Prefabs/World/Farm/{site.Name}.prefab";
        private static JObject Parts(FarmBuilder.Site site) => JObject.Parse(File.ReadAllText(site.Parts));

        [OneTimeSetUp]
        public void SetUp()
        {
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabOf(site));
                Assert.IsNotNull(prefab, $"{PrefabOf(site)} is missing: run Tools/World/Build Farm Prefabs");
                JObject parts = Parts(site);
                Assert.IsTrue(FarmBuilder.TryRead(site, parts, out FarmBuilder.Facts facts, out string problem), $"{site.Name}: {problem}");
                _facts[site] = facts;
                foreach (JToken piece in parts["pieces"])
                    foreach (JToken box in piece["walk"]) _walk.Add((string)box["name"]);
                GameObject instance = Object.Instantiate(prefab, Away, Quaternion.identity);
                instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
                _instances[site] = instance;
            }
            _ground = JObject.Parse(File.ReadAllText(GROUND));
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            foreach (GameObject instance in _instances.Values)
                if (instance != null) Object.DestroyImmediate(instance);
            _instances.Clear();
        }

        private Transform Piece(FarmBuilder.Site site, string name)
        {
            Transform piece = _instances[site].transform.Find("Pieces/" + name);
            Assert.IsNotNull(piece, $"{site.Name}: piece {name}");
            return piece;
        }

        private float Height(float x, float z) =>
            (float)_ground["heights"][Mathf.RoundToInt((z - (float)_ground["minZ"]) / (float)_ground["step"])][Mathf.RoundToInt((x - (float)_ground["minX"]) / (float)_ground["step"])];

        private void AssertClear(Vector3 centre, Vector3 half, Quaternion turn, string what)
        {
            foreach (Collider hit in Physics.OverlapBox(centre, half, turn, ~0, QueryTriggerInteraction.Ignore))
            {
                bool ours = _instances.Values.Any(i => hit.transform.IsChildOf(i.transform));
                Assert.IsFalse(ours && !_walk.Contains(hit.name), $"{what}: '{(hit.transform.parent != null ? hit.transform.parent.name : "")}/{hit.name}' is in the way");
            }
        }

        private void AssertBodyFits(Vector3 feet, string what) =>
            AssertClear(feet + Vector3.up * (STEP + (BODY_HEIGHT - STEP) * 0.5f), new Vector3(BODY, (BODY_HEIGHT - STEP) * 0.5f, BODY) * 0.98f, Quaternion.identity, what);

        [Test]
        public void MalformedPartsFiles_AreRefusedWithoutAThrow()
        {
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
            {
                Assert.IsFalse(FarmBuilder.TryRead(site, null, out _, out string problem));
                Assert.IsNotNull(problem);
                var edits = new List<(string what, System.Action<JObject> change)>
                {
                    ("another version", p => p["version"] = 99),
                    ("no pieces", p => p.Remove("pieces")),
                    ("no plots", p => p.Remove("plots")),
                    ("a plot of one number", p => ((JObject)p["plots"]).Properties().First().Value = new JArray(1f)),
                    ("no anchors", p => p.Remove("anchors")),
                    ("a short anchor", p => p["anchors"][site.Anchors[0].Item1] = new JArray(1f, 2f)),
                    ("no list of restricted boxes", p => p.Remove("restricted")),
                    ("a restricted box in no piece", p => p["restricted"] = new JArray(new JObject { ["area"] = "RA_X", ["name"] = "X", ["piece"] = "Kennels", ["box"] = new JArray(0f, 1f, 0f, 1f, 0f, 1f), ["hours"] = null })),
                    ("no list of doors", p => p.Remove("doors")),
                    ("a door without leaves", p => p["doors"] = new JArray(new JObject { ["name"] = "X", ["piece"] = p["pieces"][0]["name"], ["leaves"] = new JArray() })),
                    ("a piece without a position", p => ((JObject)p["pieces"][0]).Remove("position")),
                    ("two pieces of one name", p => p["pieces"][1]["name"] = p["pieces"][0]["name"]),
                    ("a piece without lamps", p => ((JObject)p["pieces"][0]).Remove("lamps")),
                };
                if (site.Needed.Length > 0) edits.Add(("no " + site.Needed[0], p => p["pieces"].First(x => (string)x["name"] == site.Needed[0])["name"] = "Kennels"));
                foreach ((string what, System.Action<JObject> change) in edits)
                {
                    JObject parts = Parts(site);
                    change(parts);
                    Assert.IsFalse(FarmBuilder.TryRead(site, parts, out _, out problem), $"{site.Name}: {what}");
                    Assert.IsNotNull(problem, what);
                }
            }
        }

        [Test]
        public void TheLayout_StillHasEveryPlotWhereItsModelWasBuilt()
        {
            JObject layout = JObject.Parse(File.ReadAllText("docs/World/Areas/area-001/layout.json"));
            Dictionary<string, JObject> features = layout["features"].Cast<JObject>().Where(f => f["id"] != null).ToDictionary(f => (string)f["id"]);
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
            {
                Assert.IsTrue(FarmBuilder.CanSeat(site, features, out string problem), $"{site.Name}: {problem}");
                string plot = _facts[site].Plots[0].feature;
                JObject was = features[plot];
                features.Remove(plot);
                Assert.IsFalse(FarmBuilder.CanSeat(site, features, out problem), $"{site.Name} without its plot");
                Assert.IsNotNull(problem);
                features[plot] = was;
            }
        }

        [Test]
        public void Doorways_AreHighAndWideEnough_AndStandClear()
        {
            var doors = new[] { (FarmBuilder.Barn, "TitheBarn", "doorCart"), (FarmBuilder.Barn, "TitheBarn", "doorHatch"), (FarmBuilder.House, "ManagersHouse", "doorHouse"), (FarmBuilder.House, "ManagersHouse", "doorChamber") };
            foreach ((FarmBuilder.Site site, string piece, string anchor) in doors)
            {
                float[] door = _facts[site].Anchor(anchor);   // x, x, y, y, z, z
                bool alongX = door[1] - door[0] > door[5] - door[4];
                float width = alongX ? door[1] - door[0] : door[5] - door[4];
                Assert.GreaterOrEqual(width, DOOR_WIDTH - 0.001f, anchor + " width");
                Assert.GreaterOrEqual(door[3] - door[2], DOOR_HEIGHT - 0.001f, anchor + " height");
                Transform frame = Piece(site, piece);
                var centre = new Vector3((door[0] + door[1]) * 0.5f, door[2] + 0.05f + DOOR_HEIGHT * 0.5f, (door[4] + door[5]) * 0.5f);
                float across = width * 0.5f - 0.12f, tall = DOOR_HEIGHT * 0.5f - 0.05f;
                AssertClear(frame.TransformPoint(centre), alongX ? new Vector3(across, tall, 0.6f) : new Vector3(0.6f, tall, across), frame.rotation, anchor);
            }
        }

        [Test]
        public void TheWaysAndTheSpots_HaveRoomForABody()
        {
            foreach ((string name, Vector2[] points) in Ways)
                for (int i = 0; i < points.Length - 1; i++)
                    for (float t = 0f; t <= 1f; t += 0.25f / Vector2.Distance(points[i], points[i + 1]))
                    {
                        Vector2 at = Vector2.Lerp(points[i], points[i + 1], t);
                        AssertBodyFits(Away + new Vector3(at.x, Height(at.x, at.y), at.y), $"{name} at {at}");
                    }
            foreach (Vector2 spot in Spots) AssertBodyFits(Away + new Vector3(spot.x, Height(spot.x, spot.y), spot.y), $"spot {spot}");
            float[] thresher = _facts[FarmBuilder.Yard].Anchor("threshing");
            AssertBodyFits(Piece(FarmBuilder.Yard, "ThreshingShed").TransformPoint(thresher[0], thresher[1], thresher[2]), "the threshing spot");
        }

        [Test]
        public void Floors_AreLowEnoughToStepOnto()
        {
            float Top(FarmBuilder.Site site, string piece, string box) => Piece(site, piece).GetComponentsInChildren<BoxCollider>().First(c => c.name == box).bounds.max.y - Away.y;
            Assert.That(Top(FarmBuilder.Barn, "TitheBarn", "Floor_Walk") - Height(1f, -88.4f), Is.InRange(-0.08f, STEP), "the yard to the barn");
            float floor = Top(FarmBuilder.Yard, "ThreshingShed", "Floor_Walk");
            Assert.That(floor - Height(8.6f, -93f), Is.InRange(-0.08f, STEP), "the yard to the threshing floor");
            Transform house = Piece(FarmBuilder.House, "ManagersHouse");
            float below = Height(-16.4f, -60f);
            foreach (float top in house.GetComponentsInChildren<BoxCollider>().Where(c => _walk.Contains(c.name)).Select(c => c.bounds.max.y - Away.y).Distinct().OrderBy(y => y))
            {
                Assert.That(top - below, Is.InRange(-0.08f, STEP), "the porch's steps, up to the floor");
                below = top;
            }
        }

        [Test]
        public void OnlyTheBarn_IsRestricted_InsideItsWalls()
        {
            foreach (FarmBuilder.Site site in FarmBuilder.Sites) Assert.AreEqual(site == FarmBuilder.Barn ? 1 : 0, _facts[site].Restricted.Length, site.Name);
            GarrisonBuilder.AreaBox box = _facts[FarmBuilder.Barn].Restricted[0].Box;
            float[] room = _facts[FarmBuilder.Barn].Anchor("roomBarn"), guard = _facts[FarmBuilder.Barn].Anchor("guard");
            Assert.IsTrue(box.Box[0] >= room[0] && box.Box[1] <= room[1] && box.Box[4] >= room[4] && box.Box[5] <= room[5], "inside the walls");
            Assert.Less(guard[2], box.Box[4], "the guard and whoever talks to them stand outside it");
        }

        [Test]
        public void TheLoadingDoor_OpensOnTheLoft_OutOfReachFromTheGround()
        {
            const float JUMP = 1.4f;   // the player's best standing jump, with room to spare
            float[] door = _facts[FarmBuilder.Barn].Anchor("doorLoad");   // x, x, y, y, z, z
            Transform barn = Piece(FarmBuilder.Barn, "TitheBarn");
            var centre = new Vector3((door[0] + door[1]) * 0.5f, (door[2] + door[3]) * 0.5f, (door[4] + door[5]) * 0.5f);
            AssertClear(barn.TransformPoint(centre), new Vector3(0.5f, (door[3] - door[2]) * 0.5f - 0.05f, (door[5] - door[4]) * 0.5f - 0.05f), barn.rotation, "the loading door");
            float loft = barn.GetComponentsInChildren<BoxCollider>().First(c => c.name == "Loft_Walk").bounds.max.y;
            float sill = barn.TransformPoint(centre).y - centre.y + door[2];
            Assert.That(sill - loft, Is.InRange(-0.02f, 0.1f), "level with the loft");
            float Top(string box) => barn.GetComponentsInChildren<BoxCollider>().First(c => c.name == box).bounds.max.y;
            Assert.Greater(sill - Top("HoistSheaves"), JUMP, "from the straw to the sill");
            Assert.Greater(Top("HoistLoad") - Top("HoistSheaves"), JUMP, "from the straw onto the hanging load");
        }

        [Test]
        public void TheCartDoors_FollowTheClock_AndStandOpenAsBuilt()
        {
            var doors = _instances[FarmBuilder.Barn].GetComponentsInChildren<ClockDoors>(true);
            CollectionAssert.AreEquivalent(new[] { "CartDoors", "LoadingDoor" }, doors.Select(d => d.name));
            foreach (ClockDoors pair in doors) AssertOnTheClock(pair);
        }

        private static void AssertOnTheClock(ClockDoors pair)
        {
            var data = new SerializedObject(pair);
            Assert.AreEqual(2, data.FindProperty("_leaves").arraySize);
            for (int i = 0; i < 2; i++) Assert.IsNotNull(data.FindProperty("_leaves").GetArrayElementAtIndex(i).FindPropertyRelative("hinge").objectReferenceValue, "hinge " + i);
            JToken door = Parts(FarmBuilder.Barn)["doors"].Single(d => (string)d["name"] == pair.name);
            Assert.AreEqual(6f, data.FindProperty("_openHour").floatValue);
            Assert.AreEqual(20f, data.FindProperty("_shutHour").floatValue);
            for (int i = 0; i < 2; i++)
            {
                var hinge = (Transform)data.FindProperty("_leaves").GetArrayElementAtIndex(i).FindPropertyRelative("hinge").objectReferenceValue;
                Assert.AreEqual(0f, Mathf.DeltaAngle((float)door["leaves"][i]["openYaw"], hinge.localEulerAngles.y), 0.1f, "built open");
            }
            var obstacle = data.FindProperty("_obstacle").objectReferenceValue as Behaviour;
            Assert.IsNotNull(obstacle);
            Assert.IsFalse(obstacle.enabled, "open doors carve nothing");
            foreach ((string field, bool shown) in new[] { ("_shownShut", false), ("_shownOpen", true) })
                for (int i = 0; i < data.FindProperty(field).arraySize; i++)
                    Assert.AreEqual(shown, ((GameObject)data.FindProperty(field).GetArrayElementAtIndex(i).objectReferenceValue).activeSelf, field);
        }

        [Test]
        public void Lights_FollowTheClock_OffByDefault()
        {
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
            {
                List<string> names = site.Lights.Select(l => l.Item1).ToList();
                foreach (Light light in _instances[site].GetComponentsInChildren<Light>(true))
                {
                    Transform holder = light.transform.parent;
                    Assert.IsTrue(names.Remove(holder.name), $"{site.Name}: '{holder.name}' is no light of the plan");
                    Assert.IsNotNull(holder.GetComponent<ClockNightLight>(), holder.name);
                    Assert.IsFalse(light.enabled, holder.name + ": the clock switches it on");
                }
                Assert.IsEmpty(names, site.Name);
            }
        }

        [Test]
        public void TheBarn_IsTheTallestRoof_AndStaysUnderTheFort()
        {
            float Ridge(FarmBuilder.Site site) => _instances[site].GetComponentsInChildren<MeshRenderer>(true).Max(r => r.bounds.max.y) - Away.y;
            float barn = Ridge(FarmBuilder.Barn);
            Assert.Less(barn, BARN_RIDGE);
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
                if (site != FarmBuilder.Barn) Assert.Less(Ridge(site), barn, site.Name);
        }

        [Test]
        public void TheBarleyFence_IsDownWhereTheWolvesTrailStarts()
        {
            float[] gap = _facts[FarmBuilder.Fields].Anchor("trampled");
            bool starts = JObject.Parse(File.ReadAllText("docs/World/Areas/area-001/wilds.json")).SelectTokens("$..trail.points")
                .Any(p => Vector2.Distance(new Vector2(gap[0], gap[2]), new Vector2((float)p[0][0], (float)p[0][1])) < 2.5f);
            Assert.IsTrue(starts, "wilds.json's drag trail starts away from build_farm_fields.py's BROKEN");
            AssertBodyFits(Away + new Vector3(gap[0], Height(gap[0], gap[2]), gap[2]), "the gap");
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            foreach (FarmBuilder.Site site in FarmBuilder.Sites)
            {
                Transform root = _instances[site].transform, pieces = root.Find("Pieces");
                Assert.IsNotNull(pieces, site.Name);
                Assert.AreEqual(1, root.childCount, site.Name + ": everything is under Pieces");
                var listed = (JArray)Parts(site)["pieces"];
                Assert.AreEqual(listed.Count, pieces.childCount, site.Name);
                foreach (JToken token in listed)
                {
                    string name = $"{site.Name}/{(string)token["name"]}";
                    Transform piece = Piece(site, (string)token["name"]);
                    var at = new Vector3((float)token["position"][0], (float)token["position"][1], (float)token["position"][2]);
                    Assert.Less(Vector3.Distance(at, piece.localPosition), 0.001f, name + " position");
                    Assert.AreEqual(0f, Mathf.DeltaAngle((float)token["yaw"], piece.localEulerAngles.y), 0.01f, name + " yaw");
                    var seen = new HashSet<string>();
                    foreach (Transform child in piece) Assert.IsTrue(seen.Add(child.name), $"{name} has two children called '{child.name}'");
                    if (!token["meshes"].HasValues) Assert.IsTrue(token["goods"].HasValues, name + " has neither meshes nor goods");
                    foreach (JToken mesh in token["meshes"])
                        Assert.IsTrue(piece.GetComponentsInChildren<MeshFilter>(true).Any(f => f.name == (string)mesh["part"]), $"{name} has no mesh '{(string)mesh["part"]}'");
                    foreach (string list in new[] { "colliders", "walk" })
                    {
                        var boxes = new HashSet<string>();
                        foreach (JToken box in token[list])
                        {
                            Assert.IsTrue(boxes.Add((string)box["name"]), $"{name}: two boxes '{(string)box["name"]}'");
                            foreach (JToken size in box["size"]) Assert.Greater((float)size, 0.01f, $"{name}/{(string)box["name"]} has no thickness");
                            Assert.IsTrue(piece.GetComponentsInChildren<BoxCollider>(true).Any(c => c.name == (string)box["name"]), $"{name}: no box '{(string)box["name"]}'");
                        }
                    }
                }
                int triangles = 0;
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                    for (int s = 0; filter.name != "Glow" && s < filter.sharedMesh.subMeshCount; s++) triangles += (int)(filter.sharedMesh.GetIndexCount(s) / 3);
                Assert.LessOrEqual(triangles, BUDGET, site.Name + ": the triangle budget");
            }
        }
    }
}
