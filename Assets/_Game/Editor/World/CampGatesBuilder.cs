using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The six Area 1 camp gates (arrival, compound, fort, fields, quarry, wood): one prefab each, built round one
    /// Blender model (<c>Art/Environment/Camp/models/camp gates</c>). Each gate is a set of <b>pieces</b> (gateway,
    /// leaves, towers, gangway, toll bar, chopping block...), each one object under <c>Pieces</c> with its meshes,
    /// colliders, Not Walkable volumes and lights as children: a piece moved or switched off by hand takes all of them
    /// along, and the Hand Edits window keeps the move through a Sites or Camp Edge run. A gate's frame: x along its
    /// road, z across the opening, origin on the ground in the opening's middle, turned by the layout's yaw. The
    /// model is fitted to a capture of the ground (<see cref="CaptureGround"/>). Look:
    /// <c>Art/Environment/Camp/GATES_CONCEPTS.md</c>; pipeline: <c>Prefabs/World/CampGates/CLAUDE.md</c>.
    /// </summary>
    public static class CampGatesBuilder
    {
        private const string TAG = "[CampGatesBuilder]";
        internal const string PREFAB_FOLDER = "Assets/_Game/Prefabs/World/CampGates/";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/camp gates/";
        private const string MODEL_PATH = MODEL_FOLDER + "CampGates.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "CampGates.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/camp_gates_ground.json";
        private const string SCRIPT = "build_camp_gates.py";
        // the dock gate's import: the round logs' slot already points at the palisade's wood
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/dock gate/DockGate.fbx";
        private const string FLAG = "Assets/_Game/Art/Materials/Blockout_CompanyFlag.mat";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string BANNER = "Banner";
        private const string MATERIAL_PREFIX = "M_Camp_";
        public const string PIECES = "Pieces";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private const float YAW_TOLERANCE = 0.5f;
        private const float GRID_HALF = 7f, GRID_STEP = 0.5f;
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const string LADDER_MESH = "Ladder";
        private const int INTERACTABLE_LAYER = 8;
        private const float PAD_UNDER_FLOOR = 0.12f, PAD_BLEND = 1.3f, LEVEL_TOLERANCE = 0.02f;

        /// <summary>Half side of the square round a tower's axis the palisade stops at: against the ends of the crib's logs.</summary>
        internal const float TOWER_FENCE_HALF = 1.9f;

        /// <summary>
        /// The levelled ground under an arrival tower, in the gate's frame: its middle's z (x is 0), the crib's half side and
        /// the plank floor's height above the gate's origin. The floor lies a whole number of ladder rungs (0.245 m, the first
        /// 0.2 up) under the 8.2 m deck. The ground capture hands these to the model script, which refuses other ground.
        /// </summary>
        internal static readonly (string piece, float z, float half, float floor)[] TowerPads =
        {
            ("Tower_S", -4.415f, 1.7f, 0.405f), ("Tower_N", 4.415f, 1.7f, -0.575f),
        };

        // The landing before the south tower's doorway, falling toward the road (gate frame: x and z ranges, heights above the
        // origin at its two z ends): the bank drops too steeply there for an NPC to walk in.
        private const float LANDING_X0 = 2f, LANDING_X1 = 2.9f, LANDING_Z0 = -5f, LANDING_Z1 = -3f, LANDING_Y0 = 0.285f, LANDING_Y1 = 0.1f;

        /// <summary>The cloth slot is the fields gate's straw sheaf here; every other slot is the dock gate's.</summary>
        internal static readonly (string slot, string material)[] Slots =
        {
            ("Wh_Tarp", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Straw.mat"),
        };

        /// <summary>The gates: prefab name, layout feature. The arrival gate has no point of its own: it stands between the two fence ends.</summary>
        public static readonly (string name, string feature)[] Gates =
        {
            ("ArrivalGate", "arrival-gate"), ("CompoundGate", "compound-gate"), ("FortGate", "ramp-gate"),
            ("FieldsGate", "fields-gate"), ("QuarryGate", "quarry-gate"), ("WoodGate", "wood-gate"),
        };

        internal const string ARRIVAL_GATE = "ArrivalGate", COMPOUND_GATE = "CompoundGate", FORT_GATE = "FortGate";
        internal const string FIELDS_GATE = "FieldsGate", QUARRY_GATE = "QuarryGate", WOOD_GATE = "WoodGate";

        public static string PrefabPath(string gate) => PREFAB_FOLDER + gate + ".prefab";

        /// <summary>What the parts file says about where a gate stands.</summary>
        public struct Facts
        {
            public string Name;
            /// <summary>World x, z of the origin.</summary>
            public Vector2 Centre;
            public float Yaw;
            /// <summary>World y of the origin: the captured ground the model was fitted to.</summary>
            public float GroundY;

            public Vector3 Origin => new Vector3(Centre.x, GroundY, Centre.y);
            public Quaternion Rotation => Quaternion.Euler(0f, Yaw, 0f);
        }

        /// <summary>Reads one gate's entry. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, string gate, out Facts facts, out JObject entry, out string problem)
        {
            facts = default;
            entry = null;
            if (parts == null)
            {
                problem = "no parts file";
                return false;
            }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION)
            {
                problem = $"'version' must be {VERSION}";
                return false;
            }
            if (!(parts["gates"] is JArray gates))
            {
                problem = "no list 'gates'";
                return false;
            }
            foreach (JToken token in gates)
                if (token is JObject candidate && candidate["name"]?.Type == JTokenType.String && (string)candidate["name"] == gate)
                    entry = candidate;
            if (entry == null)
            {
                problem = $"no gate '{gate}'";
                return false;
            }
            if (!(entry["centre"] is JArray centre) || centre.Count != 2 || !GuardPostBuilder.AllNumbers(centre)
                || !GuardPostBuilder.IsNumber(entry["yaw"]) || !GuardPostBuilder.IsNumber(entry["groundY"]))
            {
                problem = $"gate '{gate}' needs 'centre' [x, z], 'yaw' and 'groundY'";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(entry, out _, out problem))
            {
                problem = $"gate '{gate}': {problem}";
                return false;
            }
            foreach (JToken piece in (JArray)entry["pieces"])
            {
                if (!(piece["ladders"] is JArray ladders))
                {
                    problem = $"gate '{gate}', piece '{piece["name"]}': no list 'ladders'";
                    return false;
                }
                foreach (JToken ladder in ladders)
                    if (!(ladder is JObject) || ladder["name"]?.Type != JTokenType.String || !(ladder["position"] is JArray at) || at.Count != 3
                        || !GuardPostBuilder.AllNumbers(at) || !GuardPostBuilder.IsNumber(ladder["yaw"]) || !GuardPostBuilder.IsNumber(ladder["height"])
                        || !GuardPostBuilder.IsNumber(ladder["half"]))
                    {
                        problem = $"gate '{gate}', piece '{piece["name"]}': a ladder needs name, position, yaw, height and half";
                        return false;
                    }
            }
            facts = new Facts
            {
                Name = gate, Centre = new Vector2((float)centre[0], (float)centre[1]), Yaw = (float)entry["yaw"], GroundY = (float)entry["groundY"],
            };
            return true;
        }

        // ------------------------------------------------------------------------------ ground

        private static bool OnLevelGround(Vector3 local)
        {
            foreach ((string _, float z, float half, float _) in TowerPads)
                if (Mathf.Abs(local.x) <= half && Mathf.Abs(local.z - z) <= half) return true;
            return local.x >= LANDING_X0 && local.x <= LANDING_X1 && local.z >= LANDING_Z0 && local.z <= LANDING_Z1;
        }

        [MenuItem("Tools/World/Level Arrival Tower Ground")]
        private static void LevelMenu() => LevelTowerGround();

        /// <summary>
        /// Levels the live terrain under the two arrival towers (<see cref="TowerPads"/>), easing out over
        /// <see cref="PAD_BLEND"/> metres outside their cribs. Undoable; a second run changes nothing. Capture the sculpt
        /// afterwards, then the gates' ground.
        /// </summary>
        internal static bool LevelTowerGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                GameLog.Error(TAG, "No active terrain; nothing levelled.");
                return false;
            }
            string problem = null;
            if (!Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out problem)
                || !TryLayoutPose(features, "arrival-gate", out Vector2 at, out float yaw, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing levelled.");
                return false;
            }
            float groundY = Area1BlockoutBuilder.Ground(terrain, at);   // the opening's middle, outside both pads
            TerrainData data = terrain.terrainData;
            int last = data.heightmapResolution - 1;
            Vector3 origin = terrain.transform.position, size = data.size;
            float reach = 0f;
            foreach ((string _, float z, float half, float _) in TowerPads) reach = Mathf.Max(reach, Mathf.Abs(z) + (half + PAD_BLEND) * 1.5f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((at.x - reach - origin.x) / size.x * last), 0, last);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((at.x + reach - origin.x) / size.x * last), 0, last);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((at.y - reach - origin.z) / size.z * last), 0, last);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((at.y + reach - origin.z) / size.z * last), 0, last);
            float[,] heights = data.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            Quaternion toGate = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f));
            int changed = 0;
            for (int j = 0; j <= z1 - z0; j++)
                for (int i = 0; i <= x1 - x0; i++)
                {
                    var world = new Vector3(origin.x + (x0 + i) / (float)last * size.x - at.x, 0f, origin.z + (z0 + j) / (float)last * size.z - at.y);
                    Vector3 local = toGate * world;
                    void Level(float dx, float dz, float height)
                    {
                        float weight = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(dx * dx + dz * dz) / PAD_BLEND);
                        if (weight <= 0f) return;
                        float target = (groundY + height - origin.y) / size.y;
                        heights[j, i] = Mathf.Lerp(heights[j, i], target, weight);
                    }
                    float before = heights[j, i];
                    float slope = Mathf.InverseLerp(LANDING_Z0 + 1f, LANDING_Z1, local.z);
                    Level(Mathf.Max(0f, LANDING_X0 - local.x, local.x - LANDING_X1), Mathf.Max(0f, LANDING_Z0 - local.z, local.z - LANDING_Z1),
                        Mathf.Lerp(LANDING_Y0, LANDING_Y1, slope));
                    foreach ((string _, float z, float half, float floor) in TowerPads)
                        Level(Mathf.Max(0f, Mathf.Abs(local.x) - half), Mathf.Max(0f, Mathf.Abs(local.z - z) - half), floor - PAD_UNDER_FLOOR);
                    // Only the pads and the landing decide whether the ground is still to be levelled: the eased rims creep at every run.
                    if (Mathf.Abs(heights[j, i] - before) * size.y > LEVEL_TOLERANCE && OnLevelGround(local)) changed++;
                }
            if (changed == 0)
            {
                GameLog.Info(TAG, "The arrival towers' ground is level already; nothing changed.");
                return true;
            }
            Undo.RegisterCompleteObjectUndo(data, "Level arrival tower ground");
            data.SetHeights(x0, z0, heights);
            EditorUtility.SetDirty(data);
            GameLog.Info(TAG, $"Levelled the arrival towers' ground ({changed} height samples on the pads). Capture the sculpt, then the gates' ground.");
            return true;
        }


        [MenuItem("Tools/World/Capture Camp Gates Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// Writes the ground round each gate (heights above the origin's on a grid in the gate's frame) for the
        /// Blender script, which fits posts, leaves and props to it. Rerun it, then the script, after the ground
        /// at a gate changes.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                GameLog.Error(TAG, "No active terrain; nothing captured.");
                return false;
            }
            if (!Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out string problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing captured.");
                return false;
            }
            var gates = new JArray();
            foreach ((string name, string feature) in Gates)
            {
                if (!TryLayoutPose(features, feature, out Vector2 at, out float yaw, out problem))
                {
                    GameLog.Error(TAG, $"{problem}; nothing captured.");
                    return false;
                }
                float origin = Area1BlockoutBuilder.Ground(terrain, at);
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                int count = Mathf.RoundToInt(GRID_HALF * 2f / GRID_STEP) + 1;
                var rows = new JArray();
                for (int i = 0; i < count; i++)            // rows along local x
                {
                    var row = new JArray();
                    for (int j = 0; j < count; j++)        // columns along local z
                    {
                        Vector3 local = new Vector3(-GRID_HALF + i * GRID_STEP, 0f, -GRID_HALF + j * GRID_STEP);
                        Vector3 world = turn * local;
                        float h = Area1BlockoutBuilder.Ground(terrain, at + new Vector2(world.x, world.z)) - origin;
                        row.Add(System.Math.Round(h, 3));
                    }
                    rows.Add(row);
                }
                var gate = new JObject
                {
                    ["name"] = name, ["feature"] = feature, ["centre"] = new JArray(System.Math.Round(at.x, 3), System.Math.Round(at.y, 3)),
                    ["yaw"] = System.Math.Round(yaw, 3), ["groundY"] = System.Math.Round(origin, 3), ["half"] = GRID_HALF, ["step"] = GRID_STEP, ["heights"] = rows,
                };
                if (name == ARRIVAL_GATE)
                {
                    var pads = new JArray();
                    foreach ((string piece, float z, float half, float floor) in TowerPads)
                        pads.Add(new JObject { ["piece"] = piece, ["z"] = System.Math.Round(z, 3), ["half"] = System.Math.Round(half, 3), ["floor"] = System.Math.Round(floor, 3) });
                    gate["pads"] = pads;
                }
                gates.Add(gate);
            }
            var data = new JObject
            {
                ["_about"] = "Written by Tools/World/Capture Camp Gates Ground: per gate, heights[i][j] is the ground at local x = -half + i * step, " +
                             "z = -half + j * step, above the origin's (groundY, world). Read by build_camp_gates.py.",
                ["gates"] = gates,
            };
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(GROUND_PATH)));
            File.WriteAllText(Path.GetFullPath(GROUND_PATH),data.ToString(Newtonsoft.Json.Formatting.None));
            GameLog.Info(TAG, $"Captured the ground of {gates.Count} gates to {GROUND_PATH}. Run {SCRIPT}, then Tools/World/Build Camp Gate Prefabs.");
            return true;
        }

        /// <summary>Where the layout puts a gate: its point and yaw; the arrival gate between the two fence ends either side of the road.</summary>
        public static bool TryLayoutPose(Dictionary<string, JObject> features, string feature, out Vector2 at, out float yaw, out string problem)
        {
            at = default;
            yaw = 0f;
            problem = null;
            if (feature == "arrival-gate")
            {
                if (!features.TryGetValue("outer-fence-2", out JObject west) || !Area1BlockoutBuilder.HasPoints(west)
                    || !features.TryGetValue("outer-fence-3", out JObject east) || !Area1BlockoutBuilder.HasPoints(east))
                {
                    problem = "the layout has no usable 'outer-fence-2' / 'outer-fence-3' (the arrival gate stands between them)";
                    return false;
                }
                Vector2[] w = Area1BlockoutBuilder.Points(west);
                Vector2 left = w[w.Length - 1], right = Area1BlockoutBuilder.Points(east)[0];
                at = (left + right) * 0.5f;
                Vector2 across = right - left;
                yaw = Mathf.Atan2(across.x, across.y) * Mathf.Rad2Deg;   // local +z from the south tower to the north one
                return true;
            }
            if (!features.TryGetValue(feature, out JObject point) || !Area1BlockoutBuilder.HasPosition(point))
            {
                problem = $"the layout has no usable feature '{feature}'";
                return false;
            }
            at = Area1BlockoutBuilder.Position(point);
            yaw = Area1BlockoutBuilder.IsNumber(point["yaw"]) ? (float)point["yaw"] : 0f;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefabs

        [MenuItem("Tools/World/Build Camp Gate Prefabs")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the six prefabs from the model and its parts file. A missing model, a model object the parts
        /// file names, a malformed parts file or a material that is not a camp material stops before saving, so the
        /// prefabs (and the scene instances that follow them) are left as they were.
        /// </summary>
        internal static bool Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                Remap();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var flag = AssetDatabase.LoadAssetAtPath<Material>(FLAG);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (flag == null) absent.Add(FLAG);
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            if (ladderConfig == null) absent.Add(LADDER_CONFIG);
            if (ladderEvent == null) absent.Add(LADDER_EVENT);
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; the prefabs left as they were.");
                return false;
            }
            var entries = new List<JObject>();
            foreach ((string gate, string _) in Gates)
            {
                if (!TryRead(parts, gate, out _, out JObject entry, out string problem))
                {
                    GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); the prefabs left as they were.");
                    return false;
                }
                entries.Add(entry);
            }

            var check = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(check, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                bool complete = true;
                foreach (JObject entry in entries) complete &= CheckModel(check.transform, entry);
                if (!complete) return false;
            }
            finally
            {
                Object.DestroyImmediate(check);
            }

            if (!AssetDatabase.IsValidFolder(PREFAB_FOLDER.TrimEnd('/')))
            {
                Directory.CreateDirectory(PREFAB_FOLDER);
                AssetDatabase.Refresh();
            }
            int saved = 0;
            foreach (JObject entry in entries)
            {
                string gate = (string)entry["name"];
                var root = new GameObject(gate);
                try
                {
                    var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                    PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var pieces = new GameObject(PIECES).transform;
                    pieces.SetParent(root.transform, false);
                    foreach (JToken piece in entry["pieces"])
                    {
                        GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, flag);
                        foreach (JToken ladder in piece["ladders"])
                            BuildLadder(pieces.Find((string)piece["name"]), (JObject)ladder, ladderConfig, ladderEvent);
                    }
                    Object.DestroyImmediate(source);   // the other gates' meshes go with it
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(gate), out bool ok);
                    if (ok) saved++;
                    else GameLog.Error(TAG, $"Could not save {PrefabPath(gate)}");
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }
            GameLog.Info(TAG, $"Saved {saved} of {entries.Count} gate prefabs under {PREFAB_FOLDER} ({parts.Value<int?>("total")} triangles).");
            return saved == entries.Count;
        }

        /// <summary>
        /// The climbable ladder of a piece: the <see cref="Ladder"/>, a solid slab where the rungs are (it stops a walker and
        /// the interaction ray) and a trigger between the stringers above the deck, so it is found from up there too.
        /// </summary>
        internal static void BuildLadder(Transform piece, JObject entry, LadderConfigSO config, GameEventSO_LadderRequest request)
        {
            var root = new GameObject((string)entry["name"] + " (climb)") { layer = INTERACTABLE_LAYER };
            root.transform.SetParent(piece, false);
            var at = (JArray)entry["position"];
            root.transform.localPosition = new Vector3((float)at[0], (float)at[1], (float)at[2]);
            root.transform.localRotation = Quaternion.Euler(0f, (float)entry["yaw"], 0f);
            float height = (float)entry["height"], half = (float)entry["half"];

            var rungs = root.AddComponent<BoxCollider>();
            rungs.center = new Vector3(0f, (height - 0.1f) * 0.5f, 0f);
            rungs.size = new Vector3(half * 2f + 0.08f, height - 0.1f, 0.08f);
            var above = root.AddComponent<BoxCollider>();
            above.isTrigger = true;
            above.center = new Vector3(0f, height + 0.5f, 0f);
            above.size = new Vector3(half * 2f + 0.08f, 1f, 0.12f);

            var ladder = new SerializedObject(root.AddComponent<Ladder>());
            ladder.FindProperty("_height").floatValue = height;
            ladder.FindProperty("_config").objectReferenceValue = config;
            ladder.FindProperty("_onLadderRequested").objectReferenceValue = request;
            ladder.ApplyModifiedPropertiesWithoutUndo();

            Transform mesh = piece.Find((string)entry["mesh"] ?? LADDER_MESH);   // a piece with several ladders names each one's mesh
            if (mesh == null || !mesh.TryGetComponent(out MeshRenderer renderer)) return;
            var highlight = new SerializedObject(root.AddComponent<InteractionHighlight>());
            SerializedProperty targets = highlight.FindProperty("_targets");
            targets.arraySize = 1;
            targets.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            highlight.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The model's materials (Wh_*) point at the dock gate's (round logs: the palisade's wood), except <see cref="Slots"/>.</summary>
        private static void Remap()
        {
            var source = AssetImporter.GetAtPath(REMAP_SOURCE) as ModelImporter;
            var target = AssetImporter.GetAtPath(MODEL_PATH) as ModelImporter;
            if (source == null || target == null) return;
            var own = new Dictionary<string, Material>();
            foreach ((string slot, string material) in Slots)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Material>(material);
                if (asset != null) own[slot] = asset;
            }
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = target.GetExternalObjectMap();
            bool changed = false;
            var done = new HashSet<string>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
            {
                if (pair.Key.type != typeof(Material) || pair.Value == null) continue;
                done.Add(pair.Key.name);
                Object wanted = own.TryGetValue(pair.Key.name, out Material mine) ? mine : pair.Value;
                if (have.TryGetValue(pair.Key, out Object current) && current == wanted) continue;
                target.AddRemap(pair.Key, wanted);
                changed = true;
            }
            // slots the dock gate does not use (its model has no cloth) still come from the warehouse's map
            var warehouse = AssetImporter.GetAtPath("Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx") as ModelImporter;
            if (warehouse != null)
                foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in warehouse.GetExternalObjectMap())
                {
                    if (pair.Key.type != typeof(Material) || pair.Value == null || done.Contains(pair.Key.name)) continue;
                    Object wanted = own.TryGetValue(pair.Key.name, out Material mine) ? mine : pair.Value;
                    if (have.TryGetValue(pair.Key, out Object current) && current == wanted) continue;
                    target.AddRemap(pair.Key, wanted);
                    changed = true;
                }
            if (changed) target.SaveAndReimport();
        }

        /// <summary>Every mesh a gate's entry names is in the model, on camp materials (the banner takes the flag). Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject entry)
        {
            bool complete = true;
            foreach (JToken piece in entry["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}'; the prefabs left as they were.");
                        complete = false;
                        continue;
                    }
                    if ((string)mesh["part"] == BANNER) continue;
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && material.name.StartsWith(MATERIAL_PREFIX)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to {MATERIAL_PREFIX}* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ------------------------------------------------------------------------- Sites / Camp Edge

        /// <summary>
        /// Whether a generated gate can stand where the layout puts it: the prefab and the model exist, the parts
        /// file reads, and the layout's point and yaw are those the model was built for. False, with what is wrong,
        /// otherwise (the tool then builds the graybox gate, where there was one).
        /// </summary>
        internal static bool CanSeat(Dictionary<string, JObject> features, string gate, out Facts facts, out GameObject prefab, out string problem)
        {
            facts = default;
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(gate));
            if (prefab == null)
            {
                problem = $"{PrefabPath(gate)} not found (run Tools/World/Build Camp Gate Prefabs)";
                return false;
            }
            // The prefab outlives what it was built from: without the model it would stand as colliders with nothing drawn.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH) == null)
            {
                problem = $"{MODEL_PATH} not found (run {SCRIPT})";
                return false;
            }
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), gate, out facts, out _, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            string feature = System.Array.Find(Gates, g => g.name == gate).feature;
            if (!TryLayoutPose(features, feature, out Vector2 at, out float yaw, out problem)) return false;
            if (Vector2.Distance(at, facts.Centre) > POSE_TOLERANCE || Mathf.Abs(Mathf.DeltaAngle(yaw, facts.Yaw)) > YAW_TOLERANCE)
            {
                problem = $"the layout's {feature} stands at {at} turned {yaw:0.#}, the model at {facts.Centre} turned {facts.Yaw:0.#}: " +
                          $"run Tools/World/Capture Camp Gates Ground, {SCRIPT} and Build Camp Gate Prefabs, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands a prefab instance where the model was built for. Called again after the saved hand edits are
        /// applied: the root's pose comes from the parts file, never from an edit saved for the old graybox gate
        /// (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, Facts facts)
        {
            if (root != null) root.SetPositionAndRotation(facts.Origin, facts.Rotation);
        }

        /// <summary>A new instance of the gate's prefab under <paramref name="parent"/>, named <paramref name="name"/> and seated.</summary>
        internal static Transform Instantiate(GameObject prefab, Transform parent, string name, Facts facts)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            Seat(instance.transform, facts);
            return instance.transform;
        }
    }
}
