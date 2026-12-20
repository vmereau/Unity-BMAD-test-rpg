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
    /// The contract the game relies on in the generated gang corner prefab (Tools/World/Build Gang Corner Prefab),
    /// with every piece where the model script put it (not a hand-moved one): doorways high and wide enough and clear,
    /// the way from the den's door through the passage and the cellar up into the boss's hall continuous, the boss's
    /// floor open over the flight, the terrain holes hidden inside the cellar's walls, the lights wired, and every
    /// piece one movable object carrying its own meshes, colliders and lights. Sizes come from the model's parts file.
    /// </summary>
    public class GangCornerPrefabTests
    {
        private const string PIECES = "Pieces/";
        private const string BOSS_PREFAB = "Assets/_Game/Prefabs/World/BossCompound/BossCompound.prefab";
        private const string BOSS_PARTS = "Assets/_Game/Art/Environment/Camp/models/boss compound/BossCompound.json";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float HEADROOM = 1.95f;                       // Editor/World/CLAUDE.md -> NavMesh bake
        private const float STEP = 0.3f;                            // the player's step offset
        private const float TERRAIN_MIN = -500f, TERRAIN_SIZE = 1000f;
        private const int HOLES = 1024;
        // Far from anything a loaded scene holds, so only the prefabs' own colliders answer the tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private JObject _parts;
        private GangCornerBuilder.Facts _facts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GangCornerBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{GangCornerBuilder.PREFAB_PATH} is missing: run Tools/World/Build Gang Corner Prefab");
            _parts = Parts();
            Assert.IsTrue(GangCornerBuilder.TryRead(_parts, out _facts, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away + _facts.Origin, Quaternion.identity);   // world x, z plus Away
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(GangCornerBuilder.PARTS_PATH));

        private Transform Piece(string name)
        {
            Transform piece = _instance.transform.Find(PIECES + name);
            Assert.IsNotNull(piece, $"the prefab has no piece '{name}'");
            return piece;
        }

        private static Vector3 V(JToken a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);

        /// <summary>The highest walk surface or solid of the prefabs under a world point (brief coordinates), from <paramref name="from"/> down.</summary>
        private float? Ground(float x, float from, float z, Transform within, float reach = 3f)
        {
            float? top = null;
            foreach (RaycastHit hit in Physics.RaycastAll(Away + new Vector3(x, from, z), Vector3.down, reach))
            {
                if (hit.collider.isTrigger || !hit.transform.IsChildOf(within)) continue;
                float y = hit.point.y - Away.y;
                if (top == null || y > top) top = y;
            }
            return top;
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_WithItsOwnChildren()
        {
            Assert.AreEqual(((JArray)_parts["pieces"]).Count, _instance.transform.Find("Pieces").childCount, "one object per piece, nothing else");
            foreach (JToken token in _parts["pieces"])
            {
                string name = (string)token["name"];
                Transform piece = Piece(name);
                Assert.Less(Vector3.Distance(piece.localPosition, V(token["position"])), 0.001f, $"{name}: position");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(piece.localEulerAngles.y, (float)token["yaw"])), 0.01f, $"{name}: yaw");
                var seen = new HashSet<string>();
                foreach (Transform child in piece) Assert.IsTrue(seen.Add(child.name), $"{name}: two children called '{child.name}'");
                foreach (JToken mesh in token["meshes"])
                {
                    Transform part = piece.Find((string)mesh["part"]);
                    Assert.IsNotNull(part, $"{name}: mesh '{mesh["part"]}'");
                    Assert.IsNotNull(part.GetComponent<MeshRenderer>(), $"{name}/{part.name}: renderer");
                    // the test assembly does not reference Unity.AI.Navigation: read the modifier's serialized fields
                    Component modifier = part.GetComponent("NavMeshModifier");
                    SerializedObject so = modifier == null ? null : new SerializedObject(modifier);
                    switch ((string)mesh["nav"])
                    {
                        case "notWalkable":
                            Assert.IsTrue(so != null && so.FindProperty("m_OverrideArea").boolValue && so.FindProperty("m_Area").intValue == 1, $"{name}/{part.name}: Not Walkable");
                            break;
                        case "ignore":
                            Assert.IsTrue(so != null && so.FindProperty("m_IgnoreFromBuild").boolValue, $"{name}/{part.name}: left out of the bake");
                            break;
                        default:
                            Assert.IsNull(modifier, $"{name}/{part.name}: baked as it is");
                            break;
                    }
                    foreach (Material material in part.GetComponent<MeshRenderer>().sharedMaterials)
                        Assert.IsTrue(material != null && material.name.StartsWith("M_Camp_"), $"{name}/{part.name}: camp material");
                }
                int colliders = ((JArray)token["colliders"]).Count;
                Transform holder = piece.Find("Colliders");
                Assert.AreEqual(colliders, holder == null ? 0 : holder.childCount, $"{name}: colliders");
                int volumes = ((JArray)token["notWalkable"]).Count;
                Transform nav = piece.Find("NavMesh");
                Assert.AreEqual(volumes, nav == null ? 0 : nav.childCount, $"{name}: Not Walkable volumes");
                foreach (JToken light in token["lights"]) Assert.IsNotNull(piece.Find((string)light["name"]), $"{name}: light '{light["name"]}'");
                foreach (JToken lantern in token["lanterns"]) Assert.IsNotNull(piece.Find((string)lantern["name"]), $"{name}: lantern '{lantern["name"]}'");
            }
        }

        [Test]
        public void PartMaterials_AreOnTheirParts()
        {
            foreach ((string part, string material) in GangCornerBuilder.PartMaterials)
            {
                foreach (JToken token in _parts["pieces"])
                {
                    Transform mesh = Piece((string)token["name"]).Find(part);
                    if (mesh == null) continue;
                    foreach (Material used in mesh.GetComponent<MeshRenderer>().sharedMaterials) Assert.AreEqual(material, used.name, $"{token["name"]}/{part}");
                }
            }
        }

        [Test]
        public void EveryDoorway_IsHighAndWideEnough_AndStandsClear()
        {
            foreach (JToken door in _parts["doors"])
            {
                string where = $"{door["piece"]}/{door["wall"]}";
                float from = (float)door["from"], to = (float)door["to"], head = (float)door["head"];
                Assert.GreaterOrEqual(to - from, DOOR_WIDTH - 0.001f, $"{where}: width");
                Assert.GreaterOrEqual(head, DOOR_HEIGHT, $"{where}: height");
                // the header's box spans the doorway: a capsule-sized box under it must touch no collider of the piece
                Transform piece = Piece((string)door["piece"]);
                Transform header = piece.Find("Colliders/" + (string)door["wall"] + "_Header");
                Assert.IsNotNull(header, $"{where}: header collider");
                var box = header.GetComponent<BoxCollider>();
                Vector3 centre = header.TransformPoint(box.center);
                centre.y = piece.position.y + DOOR_HEIGHT * 0.5f + 0.02f;
                Vector3 half = box.size * 0.5f;
                bool alongX = half.x > half.z;
                var probe = new Vector3(alongX ? DOOR_WIDTH * 0.5f - 0.03f : 0.3f, DOOR_HEIGHT * 0.5f - 0.03f, alongX ? 0.3f : DOOR_WIDTH * 0.5f - 0.03f);
                foreach (Collider hit in Physics.OverlapBox(centre, probe, header.rotation))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger, $"{where}: '{hit.name}' stands in the doorway");
            }
            JToken den = _parts["anchors"]["denDoor"];
            Assert.GreaterOrEqual((float)den["opening"][1] - (float)den["opening"][0], DOOR_WIDTH, "the den's door: width");
            Assert.GreaterOrEqual((float)den["opening"][2], DOOR_HEIGHT, "the den's door: height");
        }

        [Test]
        public void TheWay_FromTheDensDoor_ToTheBossHall_IsContinuous()
        {
            // along the passage's middle, then across the room to the flight's foot, then up the flight: the walk
            // surface never steps more than the player can, and nothing hangs under head height over it
            JToken cellar = _parts["cellar"];
            float[] room = cellar["room"].ToObject<float[]>(), opening = cellar["opening"].ToObject<float[]>(), passage = cellar["passage"].ToObject<float[]>();
            float floor = (float)cellar["floorWorldY"], foot = (float)cellar["flightFoot"];
            Transform piece = Piece(GangCornerBuilder.CELLAR);
            Vector3 door = piece.TransformPoint(V(_parts["anchors"]["denDoor"]["position"])) - Away;
            Vector3 head = piece.TransformPoint(V(_parts["anchors"]["flightHead"]["position"])) - Away;
            float pz = (passage[0] + passage[1]) * 0.5f, fz = (opening[2] + opening[3]) * 0.5f;
            var route = new List<Vector3>
            {
                new Vector3(door.x + 0.3f, door.y, pz), new Vector3(room[0] + 0.5f, floor, pz), new Vector3(foot + 0.45f, floor, pz),
                new Vector3(foot + 0.45f, floor, fz), new Vector3(foot - 0.05f, floor, fz), new Vector3(opening[0] + 0.05f, head.y, fz),
            };
            float? last = null;
            for (int leg = 0; leg < route.Count - 1; leg++)
            {
                Vector3 a = route[leg], b = route[leg + 1];
                int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.1f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
                    float? ground = Ground(p.x, Mathf.Max(a.y, b.y) + 0.9f, p.z, piece);
                    Assert.IsNotNull(ground, $"no walk surface at ({p.x:F2}, {p.z:F2})");
                    if (last != null) Assert.LessOrEqual(Mathf.Abs(ground.Value - last.Value), STEP, $"a step of {ground.Value - last.Value:F2} m at ({p.x:F2}, {p.z:F2})");
                    last = ground;
                    if (leg == route.Count - 2) continue;   // the flight comes up through the hall's floor: its head room is the hall's
                    foreach (RaycastHit hit in Physics.RaycastAll(Away + new Vector3(p.x, ground.Value + 0.05f, p.z), Vector3.up, HEADROOM - 0.05f))
                        Assert.IsFalse(!hit.collider.isTrigger && hit.transform.IsChildOf(_instance.transform), $"'{hit.collider.name}' hangs {hit.distance + 0.05f:F2} m over the walk at ({p.x:F2}, {p.z:F2})");
                }
            }
            Assert.AreEqual(head.y, last.Value, 0.06f, "the flight ends level with the hall's floor");
            // the opening runs on past the flight's foot, so a head clears the hall's floor on the lowest treads
            Assert.GreaterOrEqual(opening[1] - foot, 0.4f, "the hall's opening must run on past the flight's foot");
        }

        [Test]
        public void TheBossHall_IsOpenOverTheFlight_AndRailedOnThreeSides()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BOSS_PREFAB);
            Assert.IsNotNull(prefab, BOSS_PREFAB);
            JObject bossParts = JObject.Parse(File.ReadAllText(BOSS_PARTS));
            float[] centre = bossParts["centre"].ToObject<float[]>(), opening = _parts["cellar"]["opening"].ToObject<float[]>();
            GameObject boss = Object.Instantiate(prefab, Away + new Vector3(centre[0], 0f, centre[1]), Quaternion.identity);
            boss.hideFlags = HideFlags.DontSave;
            try
            {
                Physics.SyncTransforms();
                Transform cellar = Piece(GangCornerBuilder.CELLAR);
                float hall = (cellar.TransformPoint(V(_parts["anchors"]["flightHead"]["position"])) - Away).y;
                for (float x = opening[0] + 0.15f; x < opening[1]; x += 0.3f)
                    for (float z = opening[2] + 0.15f; z < opening[3]; z += 0.3f)
                        Assert.IsNull(Ground(x, hall + 0.5f, z, boss.transform, 1f), $"the hall's floor is closed over the flight at ({x:F2}, {z:F2})");
                // the hall's floor carries on all round the opening, level with the flight's head
                foreach ((float x, float z) in new[] { (opening[0] - 0.4f, (opening[2] + opening[3]) * 0.5f), (opening[0] + 1f, opening[2] - 0.3f), (opening[0] + 1f, opening[3] + 0.3f) })
                {
                    float? floor = Ground(x, hall + 0.5f, z, boss.transform, 1f);
                    Assert.IsNotNull(floor, $"no hall floor at ({x:F2}, {z:F2})");
                    Assert.AreEqual(hall, floor.Value, 0.02f, $"the hall's floor at ({x:F2}, {z:F2})");
                }
                // a rail on the north, south and east edges; the west edge is the flight's head
                float mx = (opening[0] + opening[1]) * 0.5f, mz = (opening[2] + opening[3]) * 0.5f;
                foreach ((string side, Vector3 from, Vector3 to) in new[]
                         {
                             ("north", new Vector3(mx, hall + 0.6f, mz), Vector3.forward), ("south", new Vector3(mx, hall + 0.6f, mz), Vector3.back),
                             ("east", new Vector3(mx, hall + 0.6f, mz), Vector3.right),
                         })
                {
                    bool railed = false;
                    foreach (RaycastHit hit in Physics.RaycastAll(Away + from, to, 2f))   // the rail itself: the hall's table stands on the south ray too
                        railed |= !hit.collider.isTrigger && hit.transform.IsChildOf(boss.transform) && hit.collider.name.StartsWith("Rail_Cellar");
                    Assert.IsTrue(railed, $"no rail on the opening's {side} edge");
                }
                bool west = false;
                foreach (RaycastHit hit in Physics.RaycastAll(Away + new Vector3(mx, hall + 0.6f, mz), Vector3.left, mx - opening[0] + 0.3f))
                    west |= !hit.collider.isTrigger && hit.transform.IsChildOf(boss.transform);
                Assert.IsFalse(west, "something of the hall closes the flight's head");
            }
            finally
            {
                Object.DestroyImmediate(boss);
            }
        }

        [Test]
        public void TerrainHoles_AreWholeCells_HiddenInsideTheCellarsWalls()
        {
            float cell = TERRAIN_SIZE / HOLES;
            float[] room = _parts["cellar"]["room"].ToObject<float[]>();
            var bounds = new Bounds();
            bool any = false;
            foreach (Renderer renderer in Piece(GangCornerBuilder.CELLAR).GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name != "Masonry") continue;
                bounds = renderer.bounds;
                any = true;
            }
            Assert.IsTrue(any, "the cellar's masonry");
            foreach (JToken hole in _parts["holes"])
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, new Vector2(TERRAIN_MIN, TERRAIN_MIN), TERRAIN_SIZE, HOLES);
                Assert.Greater(cells.width * cells.height, 0, "a hole with no cell");
                for (int i = 0; i < 4; i++)
                    Assert.AreEqual(0f, Mathf.Repeat(((float)hole[i] - TERRAIN_MIN) / cell + 0.5f, 1f) - 0.5f, 0.001f, "a hole edge off the cell grid");
                Assert.Greater((float)hole[0] + Away.x, bounds.min.x, "hole west of the masonry");
                Assert.Less((float)hole[2] + Away.x, bounds.max.x, "hole east of the masonry");
                Assert.Greater((float)hole[1] + Away.z, bounds.min.z, "hole south of the masonry");
                Assert.Less((float)hole[3] + Away.z, bounds.max.z, "hole north of the masonry");
            }
            // the room's hole reaches past every inside face (no terrain inside the room), and stops inside the walls
            JToken last = _parts["holes"][((JArray)_parts["holes"]).Count - 1];
            Assert.LessOrEqual((float)last[0], room[0]);
            Assert.GreaterOrEqual((float)last[2], room[1]);
            Assert.LessOrEqual((float)last[1], room[2]);
            Assert.GreaterOrEqual((float)last[3], room[3]);
        }

        [Test]
        public void CutHoles_OpensOnlyTheCellsOfThePartsFile()
        {
            var holes = new bool[HOLES, HOLES];
            for (int z = 0; z < HOLES; z++)
                for (int x = 0; x < HOLES; x++)
                    holes[z, x] = true;
            Assert.IsTrue(GangCornerBuilder.CutHoles(holes, new Vector2(TERRAIN_MIN, TERRAIN_MIN), TERRAIN_SIZE));
            int expected = 0, open = 0;
            foreach (JToken hole in _parts["holes"])
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, new Vector2(TERRAIN_MIN, TERRAIN_MIN), TERRAIN_SIZE, HOLES);
                expected += cells.width * cells.height;
            }
            foreach (bool solid in holes)
                if (!solid) open++;
            Assert.AreEqual(expected, open);
            Assert.Less(open, 40, "a cellar, not a quarry");
        }

        [Test]
        public void Lights_AreNightLights_ExceptTheCellarsLantern()
        {
            var lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(6, lights.Length, "the gang fire, the den's brazier, the hearth, the porch and market lanterns, the cellar's lantern");
            foreach (Light light in lights)
            {
                bool cellar = light.transform.IsChildOf(Piece(GangCornerBuilder.CELLAR));
                if (cellar)
                {
                    Assert.IsTrue(light.enabled, "the cellar's lantern burns at all hours");
                    Assert.IsNull(light.GetComponentInParent<ClockNightLight>(), "the cellar's lantern follows no clock");
                    continue;
                }
                Assert.IsFalse(light.enabled, $"{light.transform.parent.name}: off until dusk");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), $"{light.transform.parent.name}: ClockNightLight");
            }
            Light brazier = Piece(GangCornerBuilder.DEN).Find(GangCornerBuilder.DEN_BRAZIER).GetComponentInChildren<Light>(true);
            Light fire = Piece("GangFire").Find("GangFire").GetComponentInChildren<Light>(true);
            Assert.Less(brazier.intensity, fire.intensity, "the brazier is coals, weaker than the fire");
        }

        [Test]
        public void Anchors_LieInsideTheirPieces()
        {
            foreach (string name in new[] { "ketchBed", "ketchShelf", "silasNight", "cassiusNight" })
            {
                JToken anchor = _parts["anchors"][name];
                Transform piece = Piece((string)anchor["piece"]);
                Vector3 at = piece.TransformPoint(V(anchor["position"]));
                var bounds = new Bounds(piece.position, Vector3.zero);
                foreach (Renderer renderer in piece.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(renderer.bounds);
                Assert.IsTrue(bounds.Contains(at), $"anchor '{name}' lies outside {piece.name}");
                if (name == "ketchShelf") continue;
                // a floor under it, within a step
                float? ground = Ground(at.x - Away.x, at.y - Away.y + 0.5f, at.z - Away.z, piece, 1.2f);
                if (ground != null) Assert.AreEqual(at.y - Away.y, ground.Value, 0.1f, $"anchor '{name}' is off its floor");
            }
            JToken restricted = _parts["anchors"]["restricted"];
            float[] room = _parts["cellar"]["room"].ToObject<float[]>();
            Vector3 centre = Piece((string)restricted["piece"]).TransformPoint(V(restricted["centre"])) - Away, size = V(restricted["size"]);
            Assert.GreaterOrEqual(centre.x - size.x * 0.5f, room[0] - 0.01f, "the restricted box starts inside the room, not in the passage");
            Assert.LessOrEqual(centre.x + size.x * 0.5f, room[1] + 0.01f);
        }

        [Test]
        public void BedsAndTheDoor_AreTheGamesPrefabs()
        {
            // the bunks and pallets are modelled dressing; the only bed is Ketch's own, moved in by the place command
            foreach (JToken piece in _parts["pieces"])
                foreach (JToken good in piece["goods"])
                    Assert.AreNotEqual("Bed_FloorPallet", (string)good["kit"], $"{piece["name"]}: a new bed is a new place to sleep (out of this spec)");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab").GetComponent<Bed>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Doors/Poor small door.prefab").GetComponent<DoorInteractable>());
        }

        [Test]
        public void FireSeats_AreSeatPrefabs_AndFaceTheFire()
        {
            // spec-area-1-gang-corner, Always: fire benches are seat prefabs (a place to sit, not a modelled plank)
            Vector3 fire = Vector3.zero;
            foreach (JToken piece in _parts["pieces"])
                if ((string)piece["name"] == "GangFire") fire = V(piece["position"]);
            int seats = 0;
            foreach (JToken piece in _parts["pieces"])
                foreach (JToken good in (JArray)piece["goods"])
                {
                    string kit = (string)good["kit"];
                    if (!kit.StartsWith("Seat_")) continue;
                    seats++;
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/World/Seats/{kit}.prefab")?.GetComponentInChildren<Game.World.Seat>(true), $"{kit} is no seat prefab");
                    Vector3 at = V(piece["position"]) + V(good["position"]);
                    Vector3 faces = Quaternion.Euler(V(good["euler"])) * Vector3.right, toFire = fire - at;
                    toFire.y = 0f;
                    Assert.Greater(Vector3.Dot(faces, toFire.normalized), 0.9f, $"the seat of {piece["name"]} does not face the fire");
                    Assert.Greater(toFire.magnitude, 1.5f, $"the seat of {piece["name"]} stands in the fire's ring");
                }
            Assert.AreEqual(4, seats, "three benches and the log");
            // Brann's spot: between the west bench and the ring, clear of both
            JToken spot = _parts["anchors"]["brannSpot"];
            Vector3 stand = Piece((string)spot["piece"]).TransformPoint(V(spot["position"]));
            Assert.IsFalse(Physics.CheckCapsule(stand + Vector3.up * 0.4f, stand + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore), "something stands on Brann's spot");
        }

        [Test]
        public void TheChimney_IsNoStepUpFromTheRoof()
        {
            // from its top (0.85 m, then 1.6 m over the roof) a running jump cleared the inner palisade
            foreach (BoxCollider box in Piece("LongRoom").GetComponentsInChildren<BoxCollider>())
            {
                if (box.name != "Chimney") continue;
                Bounds b = box.bounds;
                float roof = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(b.max.x + 0.4f, b.max.y + 1f, b.center.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.collider != box) roof = Mathf.Max(roof, hit.point.y);
                Assert.Greater(b.max.y - roof, 1.9f, "the chimney's top is within a jump (1.27 m) and a step (0.3 m) of the roof beside it");
                return;
            }
            Assert.Fail("the long room has no 'Chimney' collider");
        }

        [Test]
        public void EveryMesh_StaysNearItsPiece()
        {
            // A helper called with a mesh taken outside its frame drew the market's casks at the world's origin: the
            // colliders were right, the mesh's bounds 27 m wide (and the clutter put the piece's litter in the east court).
            foreach (Transform piece in _instance.transform.Find(PIECES.TrimEnd('/')))
                foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Vector3 off = r.bounds.center - piece.position;
                    off.y = 0f;
                    Assert.Less(off.magnitude, 6f, $"{piece.name}/{r.name} is drawn {off.magnitude:F1} m from its piece");
                    Assert.Less(r.bounds.extents.magnitude, 8f, $"{piece.name}/{r.name} is {r.bounds.extents.magnitude:F1} m across");
                }
        }

        [Test]
        public void Triangles_StayUnderTheBudget()
        {
            Assert.LessOrEqual((int)_parts["total"], 60000, "spec-area-1-gang-corner: more than 60,000 triangles is Ask First");
        }

        [Test]
        public void TryRead_RefusesMalformedPartsFiles_WithoutThrowing()
        {
            var cases = new List<JObject> { null, new JObject() };
            foreach (string field in new[] { "version", "centre", "groundWorldY", "pieces", "doors", "holes", "anchors" })
            {
                JObject broken = Parts();
                broken.Remove(field);
                cases.Add(broken);
            }
            JObject wrong = Parts();
            wrong["version"] = GangCornerBuilder.VERSION + 1;
            cases.Add(wrong);
            JObject door = Parts();
            ((JObject)door["doors"][0]).Remove("head");
            cases.Add(door);
            JObject hole = Parts();
            hole["holes"][0][2] = (float)hole["holes"][0][0] - 1f;
            cases.Add(hole);
            foreach (string name in GangCornerBuilder.Anchors)
            {
                JObject anchor = Parts();
                ((JObject)anchor["anchors"]).Remove(name);
                cases.Add(anchor);
            }
            JObject scale = Parts();
            ((JObject)scale["anchors"]["denDoor"]).Remove("scaleY");
            cases.Add(scale);
            JObject flat = Parts();
            flat["anchors"]["denDoor"]["scaleY"] = 0f;
            cases.Add(flat);
            JObject stranger = Parts();   // an anchor on a piece the file does not hold
            stranger["anchors"]["ketchBed"]["piece"] = "NoSuchPiece";
            cases.Add(stranger);
            JObject unnamed = Parts();
            unnamed["anchors"]["silasNight"]["piece"] = JValue.CreateNull();
            cases.Add(unnamed);
            JObject closed = Parts();
            closed.Remove("cellar");
            cases.Add(closed);
            foreach (JObject broken in cases)
            {
                Assert.IsFalse(GangCornerBuilder.TryRead(broken, out _, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
