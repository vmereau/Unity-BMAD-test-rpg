using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The timber yard and sick house inside the wood gate: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/timber yard</c>) and the command that settles what the scene owns in it. The prefab
    /// is a set of <b>pieces</b>, each one object under <c>Pieces</c>: the saw stage and its skids, the carpenters' shop and
    /// what stands in it, the drying shed, the sick house, the dead-house, the yard's things and the bank's kit rocks. A
    /// piece moved by hand takes its meshes, colliders and lights along, and the Hand Edits window keeps the move through a
    /// Sites run. <see cref="Area1SitesBuilder"/> seats it as <c>TimberYard/Yard</c>, beside the forge and store, its origin
    /// at the layout's <c>timber-yard</c> on world y 0, not turned. Look: <c>Art/Environment/Camp/TIMBER_YARD_CONCEPTS.md</c>.
    /// </summary>
    public static class TimberYardBuilder
    {
        private const string TAG = "[TimberYardBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/TimberYard/TimberYard.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/timber yard/";
        private const string MODEL_PATH = MODEL_FOLDER + "TimberYard.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "TimberYard.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/timber_yard_ground.json";
        private const string SCRIPT = "build_timber_yard.py";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        internal const string PARENT = "TimberYard";
        internal const string ROOT = "Yard";       // a child of TimberYard, beside ForgeStore
        internal const string PIECES = "Pieces";
        private const string LAYOUT_FEATURE = "timber-yard";
        internal const string SICK_HOUSE = "SickHouse", SHOP = "CarpentersShop", BLOCK = "HewingBlock", BEAM = "HewingBeam", BRAZIER = "Brazier";
        /// <summary>The pieces the place command reads: the scene must hold them, switched on.</summary>
        private static readonly string[] Needed = { SICK_HOUSE, SHOP, BLOCK, BEAM };
        /// <summary>What the prefab replaces under <see cref="PARENT"/>, for the first placing without a Sites run.</summary>
        private static readonly string[] Graybox =
        {
            "Logs_0", "Logs_1", "SawPit", "SawRoof", "SeasoningShed", "CharcoalClamp", "Logs_Clamp", "Cart_0", "Cart_1", "TallyBoard", "CarpentersShop",
        };
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private const int NIGHT_START = 21, NIGHT_END = 6;

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = -57f, GRID_MAX_X = -28f, GRID_MIN_Z = -27f, GRID_MAX_Z = 7f, GRID_STEP = 0.5f;

        private const string FIRE = "BrazierFire";
        private static readonly Color EmberGlow = new Color(1.5f, 0.42f, 0.1f, 0.55f);

        /// <summary>The lamps and the brazier, to be judged in Play at 23:00: the porch leads, the embers come second.</summary>
        private static readonly (string name, Color color, float intensity, float range)[] Lights =
        {
            ("PorchLantern", new Color(1f, 0.7f, 0.42f), 5f, 7.5f), ("WardCandle", new Color(1f, 0.6f, 0.32f), 2.5f, 5.5f),
            (FIRE, new Color(1f, 0.45f, 0.2f), 3f, 5f), ("ShopLantern", new Color(1f, 0.7f, 0.42f), 3.5f, 6f), ("TreatmentCandle", new Color(1f, 0.6f, 0.32f), 2.5f, 5f),
        };

        /// <summary>The slots the warehouse's materials don't cover, or that this model uses for something else.</summary>
        internal static readonly (string slot, string material)[] Slots = SiteInteriors.WithInside(
            ("Wh_Earth", MATERIALS + "M_Camp_Charcoal.mat"), ("Wh_Tarp", MATERIALS + "M_Camp_SackCloth.mat"),
            ("Ga_Log", MATERIALS + "M_Camp_PalisadeLog.mat"), ("Ga_LogTip", MATERIALS + "M_Camp_NewLog.mat"),
            ("Ga_Straw", MATERIALS + "M_Camp_StrawPale.mat"), ("Ga_Canvas", MATERIALS + "M_Camp_Tarp.mat"), ("Ga_Linen", MATERIALS + "M_Camp_Linen.mat"),
            ("Ty_Wool", MATERIALS + "M_Camp_WoolWorn.mat"), ("Ty_Sawdust", MATERIALS + "M_Camp_Sawdust.mat"), ("Ty_Clay", MATERIALS + "M_Camp_Clay.mat"));

        /// <summary>Points are x, y, z, yaw; rooms and doorways x, x, y, y, z, z; the slot x, x, z, z; each in the frame of the piece it belongs to.</summary>
        private static readonly (string name, int count)[] Anchors =
        {
            ("deck", 4), ("stageSteps", 4), ("slot", 4), ("doorYard", 6), ("doorTools", 6), ("bay", 6), ("roomTools", 6), ("aisle", 4),
            ("doorWard", 6), ("doorRoom", 6), ("doorBack", 6), ("roomWard", 6), ("roomTreatment", 6), ("porch", 6), ("ward", 4),
            ("doorDead", 6), ("deadRoom", 4), ("workBeam", 4), ("workBlock", 4), ("seatLog", 4),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string SEATED = "/Area1_Blockout/" + PARENT + "/" + ROOT;
        private const string AREAS = "/RestrictedAreas";
        private const string SEAT_LOG = "/Camp/TimberYard/Seat_Shelter_Log";
        internal const string TREATMENT_AREA = "RA_SickHouseTreatment", TOOLS_AREA = "RA_CarpentersToolRoom";
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";

        /// <summary>The two sawyers: their work spot, themselves, and the piece and anchor both stand at.</summary>
        private static readonly (string spot, string npc, string piece, string anchor)[] Sawyers =
        {
            ("/NpcRoutineSpots/Spot_CampWorker_Timber4_Work", "/NPCs/Workers/CampWorker_Timber4", BLOCK, "workBlock"),
            ("/NpcRoutineSpots/Spot_CampWorker_Timber5_Work", "/NPCs/Workers/CampWorker_Timber5", BEAM, "workBeam"),
        };

        /// <summary>What the parts file says about where the yard stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin: the layout's <c>timber-yard</c>.</summary>
            public Vector2 Centre;
            public JObject Anchors;
            public GarrisonBuilder.AreaBox[] Restricted;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);

            public float[] Anchor(string name) => GarrisonBuilder.Numbers(Anchors[name]);
        }

        /// <summary>Reads the facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out Facts facts, out string problem)
        {
            facts = default;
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
            if (!GarrisonBuilder.IsNumbers(parts["centre"], 2))
            {
                problem = "'centre' must be [x, z]";
                return false;
            }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            foreach ((string name, int count) in Anchors)
            {
                if (!GarrisonBuilder.IsNumbers(anchors[name], count))
                {
                    problem = $"anchor '{name}' must be {count} numbers";
                    return false;
                }
                if (count != 6 || GarrisonBuilder.IsBox(GarrisonBuilder.Numbers(anchors[name]))) continue;
                problem = $"anchor '{name}' must run from low to high on each axis";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            foreach (string needed in Needed)
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            var lights = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
            {
                if (!(piece["rocks"] is JArray rocks) || !(piece["lamps"] is JArray lamps))
                {
                    problem = $"piece '{piece["name"]}' needs the lists 'rocks' and 'lamps'";
                    return false;
                }
                foreach (JToken rock in rocks)
                {
                    if (rock is JObject && rock["kit"]?.Type == JTokenType.String && GarrisonBuilder.IsNumbers(rock["position"], 3) && GarrisonBuilder.IsNumbers(rock["rotation"], 4) && GarrisonBuilder.IsNumbers(rock["scale"], 3)) continue;
                    problem = $"piece '{piece["name"]}': a rock needs kit, position, rotation [x, y, z, w] and scale";
                    return false;
                }
                foreach (JToken lamp in lamps)
                {
                    if (lamp is JObject && lamp["name"]?.Type == JTokenType.String && GarrisonBuilder.IsNumbers(lamp["position"], 3) && GarrisonBuilder.IsNumbers(lamp["out"], 3))
                    {
                        lights.Add((string)lamp["name"]);
                        continue;
                    }
                    problem = $"piece '{piece["name"]}': a lamp needs name, position and out [x, y, z]";
                    return false;
                }
                foreach (JToken light in piece["lights"]) lights.Add((string)light["name"]);
            }
            foreach ((string needed, Color _, float _, float _) in Lights)
                if (!lights.Contains(needed))
                {
                    problem = $"no light or lamp '{needed}'";
                    return false;
                }
            if (!TryReadRestricted(parts, seen, out GarrisonBuilder.AreaBox[] restricted, out problem)) return false;
            facts = new Facts { Centre = new Vector2((float)parts["centre"][0], (float)parts["centre"][1]), Anchors = anchors, Restricted = restricted };
            problem = null;
            return true;
        }

        /// <summary>One box for each of the two areas, each in the frame of its building.</summary>
        private static bool TryReadRestricted(JObject parts, HashSet<string> pieces, out GarrisonBuilder.AreaBox[] boxes, out string problem)
        {
            boxes = null;
            if (!(parts["restricted"] is JArray list))
            {
                problem = "no list 'restricted'";
                return false;
            }
            var read = new List<GarrisonBuilder.AreaBox>();
            var areas = new HashSet<string>();
            foreach (JToken token in list)
            {
                if (!(token is JObject entry) || !GarrisonBuilder.IsNumbers(entry["box"], 6) || !GarrisonBuilder.IsBox(GarrisonBuilder.Numbers(entry["box"])) || entry["piece"]?.Type != JTokenType.String
                    || entry["name"]?.Type != JTokenType.String || entry["area"]?.Type != JTokenType.String)
                {
                    problem = "every 'restricted' entry needs area, name, piece and box [x, x, y, y, z, z], low to high";
                    return false;
                }
                var box = new GarrisonBuilder.AreaBox { Area = (string)entry["area"], Name = (string)entry["name"], Piece = (string)entry["piece"], Box = GarrisonBuilder.Numbers(entry["box"]) };
                if (!pieces.Contains(box.Piece))
                {
                    problem = $"restricted box '{box.Name}': no piece '{box.Piece}'";
                    return false;
                }
                if ((box.Area != TREATMENT_AREA && box.Area != TOOLS_AREA) || !areas.Add(box.Area))
                {
                    problem = $"restricted box '{box.Name}' must be the only one of {TREATMENT_AREA} or {TOOLS_AREA}";
                    return false;
                }
                read.Add(box);
            }
            if (areas.Count < 2)
            {
                problem = $"'restricted' must hold a box for {TREATMENT_AREA} and one for {TOOLS_AREA}";
                return false;
            }
            boxes = read.ToArray();
            problem = null;
            return true;
        }

        /// <summary>
        /// Whether a piece (the prefab's or the scene's) was built from these parts: its floors are where they say. In the prefab
        /// (<paramref name="isPrefab"/>) every piece also stands where they say, with their colliders and its meshes. In the
        /// scene a piece may be moved or deleted by hand; only those the place command reads must be there.
        /// </summary>
        private static bool BuiltFrom(Transform pieces, JObject parts, bool isPrefab, out string stale)
        {
            stale = null;
            foreach (JToken piece in parts["pieces"])
            {
                stale = (string)piece["name"];
                Transform holder = pieces.Find(stale);
                if (holder == null)
                {
                    if (isPrefab || System.Array.IndexOf(Needed, stale) >= 0) return false;
                    continue;
                }
                if (isPrefab && !GarrisonBuilder.SamePiece(holder, piece)) return false;
                foreach (JToken walk in piece["walk"])
                {
                    Transform floor = holder.Find((string)walk["name"]);
                    if (floor == null || Vector3.Distance(floor.localPosition, GuardPostBuilder.Vector(walk["centre"])) > 0.01f
                        || Vector3.Distance(floor.localScale, GuardPostBuilder.Vector(walk["size"])) > 0.01f) return false;
                }
            }
            return true;
        }

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Timber Yard Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// The terrain's heights under the plot, on a grid in world x, z. Run after sculpting there, then rerun the
        /// model script and rebuild the prefab: the pieces stand on this ground.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no Area1_Blockout; nothing written.");
                return false;
            }
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {4},\n",
                GRID_MIN_X, GRID_MIN_Z, GRID_STEP, columns, rows));
            text.Append("  \"heights\": [\n");
            float y = terrain.transform.position.y;
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float height = terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + y;
                    text.Append(height.ToString("F3", CultureInfo.InvariantCulture)).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Timber Yard Prefab.");
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Timber Yard Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, material or kit rock, a model object the
        /// parts file names, a malformed parts file or a material that is not a camp material stops before saving, so the
        /// prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (Busy()) return null;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            string problem = "missing or not readable";
            if (parts == null || !TryRead(parts, out _, out problem))   // before the import: the prefab uses the model's meshes
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                Remap();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            var kit = new Dictionary<string, GameObject>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken rock in piece["rocks"])
                {
                    var name = (string)rock["kit"];
                    if (kit.ContainsKey(name)) continue;
                    kit[name] = AssetDatabase.LoadAssetAtPath<GameObject>($"{FortSideEntranceBuilder.ROCK_FOLDER}{name}.prefab");
                    if (kit[name] == null) absent.Add($"{FortSideEntranceBuilder.ROCK_FOLDER}{name}.prefab");
                }
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                int rocks = 0;
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken lamp in piece["lamps"]) GuardPostBuilder.BuildLamp(holder, (JObject)lamp, dayNight, glow);
                    rocks += FortSideEntranceBuilder.BuildRocks(holder, (JArray)piece["rocks"], kit);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (Light light in pieces.GetComponentsInChildren<Light>(true))
                    foreach ((string name, Color color, float intensity, float range) in Lights)
                        if (light.transform.parent.name == name)
                        {
                            light.color = color;
                            light.intensity = intensity;
                            light.range = range;
                            if (name == FIRE) AddEmbers(light.transform.parent, glow);
                        }

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits(SEATED);
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) FightPitBuilder.Restore(edits, SEATED);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles and {rocks} of kit rock)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A low glow in the basket, shown only while the brazier's night light is on.</summary>
        private static void AddEmbers(Transform fire, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Embers";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(fire, false);
            quad.transform.localPosition = new Vector3(0f, -0.27f, 0f);
            quad.transform.localScale = new Vector3(0.4f, 0.3f, 1f);
            var embers = quad.GetComponent<MeshRenderer>();
            embers.sharedMaterial = material;
            embers.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            embers.receiveShadows = false;
            embers.enabled = false;   // lit by ClockNightLight; a disabled renderer also stays out of the bake
            var so = new SerializedObject(fire.GetComponent<ClockNightLight>());
            so.FindProperty("_billboard").objectReferenceValue = quad.transform;
            so.FindProperty("_glowColor").colorValue = EmberGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = embers;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null) return false;
            GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
            return true;
        }

        /// <summary>The library's slots (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/>, which also names this model's own (Ga_* the garrison's, Ty_* its own).</summary>
        private static void Remap()
        {
            var source = AssetImporter.GetAtPath(REMAP_SOURCE) as ModelImporter;
            var target = AssetImporter.GetAtPath(MODEL_PATH) as ModelImporter;
            if (source == null || target == null) return;
            var wanted = new Dictionary<string, Object>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
                if (pair.Key.type == typeof(Material) && pair.Value != null) wanted[pair.Key.name] = pair.Value;
            foreach ((string slot, string material) in Slots)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Material>(material);
                if (asset != null) wanted[slot] = asset;
            }
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = target.GetExternalObjectMap();
            bool changed = false;
            foreach (KeyValuePair<string, Object> pair in wanted)
            {
                var slot = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                if (have.TryGetValue(slot, out Object current) && current == pair.Value) continue;
                target.AddRemap(slot, pair.Value);
                changed = true;
            }
            if (changed) target.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts)
        {
            bool complete = true;
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}'; {PREFAB_PATH} left as it was.");
                        complete = false;
                        continue;
                    }
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab; Tools/World/Build Interior Kit makes the M_Int_ ones).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated yard can stand for the layout's <c>timber-yard</c>: the prefab exists with what it was built
        /// from, the parts file reads, and the layout has the place the model was built for. False, with what is wrong,
        /// otherwise (the tool then builds the graybox yard, sheds and shop).
        /// </summary>
        public static bool CanSeat(Vector2 yardAt, out Facts facts, out string problem)
        {
            facts = default;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Timber Yard Prefab)";
                return false;
            }
            // The prefab outlives what it was built from: without the model or a material it would stand as
            // colliders with nothing drawn.
            var absent = new List<string>();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH) == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            if (absent.Count > 0)
            {
                problem = $"missing: {string.Join(", ", absent)}";
                return false;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            foreach (JToken piece in parts["pieces"])
                foreach (JToken rock in piece["rocks"])
                {
                    string kit = $"{FortSideEntranceBuilder.ROCK_FOLDER}{(string)rock["kit"]}.prefab";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(kit) != null) continue;
                    problem = $"missing: {kit}";
                    return false;
                }
            Transform pieces = prefab.transform.Find(PIECES);
            if (pieces == null || !BuiltFrom(pieces, parts, true, out _))
            {
                problem = $"{PREFAB_PATH} was not built from {PARTS_PATH} (run Tools/World/Build Timber Yard Prefab)";
                return false;
            }
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.Exists(renderer.sharedMaterials, m => m == null))
                {
                    problem = $"{PREFAB_PATH}: '{renderer.name}' has lost a material";
                    return false;
                }
            if (Vector2.Distance(yardAt, facts.Centre) > POSE_TOLERANCE)
            {
                problem = $"the layout has the timber-yard at {yardAt}, the model at {facts.Centre}: change CENTRE in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands the yard where the model was built for. Called again after the saved hand edits are applied: the root's
        /// pose comes from the parts file (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, Facts facts)
        {
            if (root == null) return;
            root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
            root.localScale = Vector3.one;
        }

        /// <summary>A new instance of the prefab under <paramref name="parent"/>, seated.</summary>
        internal static void Instantiate(Transform parent, Facts facts)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH), parent);
            instance.name = ROOT;
            Seat(instance.transform, facts);
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Timber Yard")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Timber Yard Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Settles the hand-owned objects of the yard <b>as it stands in the scene</b>, so after moving a piece by hand, run it
        /// again: one sawyer, his work spot and the log seat follow <c>HewingBlock</c>, the other and his spot
        /// <c>HewingBeam</c>. The first time, the prefab takes the place of the graybox yard under <c>TimberYard</c> (what a
        /// Sites run does too). The two restricted areas (the treatment room always, the tool room 21 to 6, the Company's)
        /// are hand-owned: built only when missing, and only <see cref="ResetAreas"/> rebuilds them. Everything is checked
        /// before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            var found = new Dictionary<string, Transform>();
            void Need(string path)
            {
                GameObject target = GameObject.Find(path);
                if (target == null) missing.Add(path);
                else found[path] = target.transform;
            }
            Need(AREAS);
            Need(SEAT_LOG);
            foreach ((string spot, string npc, string _, string _) in Sawyers)
            {
                Need(spot);
                Need(npc);
            }
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) missing.Add("an active terrain");
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            GameObject parent = GameObject.Find("/Area1_Blockout/" + PARENT);
            Facts facts = default;
            bool first = parent != null && parent.transform.Find(ROOT) == null;
            Transform pieces = null;
            if (first)
            {
                JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
                if (!TryRead(parts, out facts, out string problem) || !Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out problem)) missing.Add(problem);
                else if (!features.TryGetValue(LAYOUT_FEATURE, out JObject yard) || !Area1BlockoutBuilder.HasPosition(yard)) missing.Add($"the layout's '{LAYOUT_FEATURE}'");
                else if (!CanSeat(Area1BlockoutBuilder.Position(yard), out facts, out problem)) missing.Add(problem);
            }
            else pieces = SeatedPieces(missing, out facts);
            SiteInteriors.Check(SiteInteriors.TimberYard, missing);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            if (first)
            {
                foreach (string name in Graybox)
                    if (parent.transform.Find(name) is Transform old && old != null) Object.DestroyImmediate(old.gameObject);
                Instantiate(parent.transform, facts);
                pieces = parent.transform.Find(ROOT + "/" + PIECES);
            }
            foreach ((string spot, string npc, string piece, string anchor) in Sawyers)
            {
                Move(found[spot], pieces.Find(piece), facts.Anchor(anchor), terrain);
                Move(found[npc], pieces.Find(piece), facts.Anchor(anchor), terrain);
            }
            Move(found[SEAT_LOG], pieces.Find(BLOCK), facts.Anchor("seatLog"), terrain);
            string furnished = SiteInteriors.Place(SiteInteriors.TimberYard);
            int built = BuildAreas(found[AREAS], pieces, facts, company, false);
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, $"Timber yard {(first ? "placed over the graybox and " : "")}settled: two sawyers, their spots and the log seat; {furnished}; {built} restricted areas built, " +
                              $"{2 - built} left as they are (hand-owned; Tools/World/Reset Timber Yard Restricted Areas rebuilds them). Rebake and save.");
            return true;
        }

        /// <summary>Rebuilds the two restricted areas round their rooms as they stand, and touches nothing else. Never saves.</summary>
        internal static bool ResetAreas()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            Transform pieces = SeatedPieces(missing, out Facts facts);
            GameObject areas = GameObject.Find(AREAS);
            if (areas == null) missing.Add(AREAS);
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            BuildAreas(areas.transform, pieces, facts, company, true);
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, "The timber yard's two restricted areas rebuilt round their rooms. Save the scene.");
            return true;
        }

        /// <summary>The yard's pieces as they stand in the scene, or null with what is wrong added to <paramref name="missing"/>.</summary>
        private static Transform SeatedPieces(List<string> missing, out Facts facts)
        {
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out string problem))
            {
                missing.Add($"{PARTS_PATH}: {problem}");
                return null;
            }
            GameObject seated = GameObject.Find(SEATED);
            Transform pieces = seated == null ? null : seated.transform.Find(PIECES);
            if (pieces == null)
            {
                missing.Add($"{SEATED}/{PIECES} (switched off? switch it on; otherwise run Tools/World/Build Area 1 Sites)");
                return null;
            }
            Transform root = seated.transform;
            if (Vector3.Distance(root.position, facts.Origin) > POSE_TOLERANCE || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.5f || Vector3.Distance(root.lossyScale, Vector3.one) > 0.001f)
            {
                missing.Add($"{SEATED} at {facts.Origin}, not turned or scaled (move the pieces, not the root)");
                return null;
            }
            if (!BuiltFrom(pieces, parts, false, out string stale))
            {
                missing.Add($"the piece '{stale}' as {PARTS_PATH} has it (deleted by hand? put it back; otherwise run Tools/World/Build Timber Yard Prefab)");
                return null;
            }
            var off = new List<string>();
            foreach (string name in Needed)
                if (!pieces.Find(name).gameObject.activeInHierarchy) off.Add(name);
            if (off.Count == 0) return pieces;
            missing.Add($"{SEATED}/{PIECES}: {string.Join(", ", off)} switched on");
            return null;
        }

        /// <summary>An object to an anchor of a piece's frame (x, y, z, yaw), set down on the terrain there.</summary>
        private static void Move(Transform target, Transform piece, float[] anchor, Terrain terrain)
        {
            Vector3 at = piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2]));
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            target.SetPositionAndRotation(at, Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            EditorUtility.SetDirty(target);
        }

        private static int BuildAreas(Transform areas, Transform pieces, Facts facts, ScriptableObject company, bool reset)
        {
            int built = 0;
            foreach (GarrisonBuilder.AreaBox box in facts.Restricted) built += BuildArea(areas, box, pieces.Find(box.Piece), company, box.Area == TOOLS_AREA, reset);
            return built;
        }

        /// <summary>
        /// A restricted area of one trigger box, the Company's, at all hours or only at night. An existing one is hand-owned
        /// and left alone unless <paramref name="reset"/>. Returns 1 when built.
        /// </summary>
        private static int BuildArea(Transform areas, GarrisonBuilder.AreaBox box, Transform piece, ScriptableObject company, bool atNightOnly, bool reset)
        {
            Transform old = areas.Find(box.Area);
            if (old != null && !reset)
            {
                Transform stands = old.Find(box.Name);
                if (stands == null || Vector3.Distance(stands.position, piece.TransformPoint(box.Centre)) > POSE_TOLERANCE || Quaternion.Angle(stands.rotation, piece.rotation) > 0.5f
                    || !stands.TryGetComponent(out BoxCollider shape) || Vector3.Distance(shape.size, box.Size) > POSE_TOLERANCE)
                    GameLog.Warn(TAG, $"{box.Area} does not fill its room in {box.Piece} any more: move its box, or run Tools/World/Reset Timber Yard Restricted Areas.");
                return 0;
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(box.Area) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.SetPositionAndRotation(piece.position, piece.rotation);
            var part = new GameObject(box.Name) { layer = area.layer };
            part.transform.SetParent(area.transform, false);
            part.transform.localPosition = box.Centre;
            var collider = part.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = box.Size;
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            so.FindProperty("_ownerEntities").arraySize = 0;
            SerializedProperty owners = so.FindProperty("_ownerFactions");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = company;
            so.FindProperty("_useHours").boolValue = atNightOnly;
            so.FindProperty("_startHour").intValue = NIGHT_START;
            so.FindProperty("_endHour").intValue = NIGHT_END;
            so.FindProperty("_legalWhile").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }
    }
}
