using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.AI;
using Game.Core;
using Game.NPC;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Rainer's forge and the Company store round one court: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/forge store</c>) and the command that settles the two men in it. The prefab is a
    /// set of <b>pieces</b>, each one object under <c>Pieces</c>: <c>Range</c> (workshop, Rainer's room, the cart passage
    /// with the loft, the store with its back room and porch, both ladders) and the yard's pieces (anvil stump,
    /// workbench, grindstone, charcoal bunker, iron rack, mending heap, ox stall, trough, goods). A piece moved by hand
    /// takes its meshes, colliders and lights along, and the Hand Edits window keeps the move through a Sites run.
    /// <see cref="Area1SitesBuilder"/> seats it as <c>TimberYard/ForgeStore</c>. The root's frame is the world's, its
    /// origin at the layout's <c>forge</c> on world y 0. Look: <c>Art/Environment/Camp/FORGE_STORE_CONCEPTS.md</c>.
    /// </summary>
    public static class ForgeStoreBuilder
    {
        private const string TAG = "[ForgeStoreBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/ForgeStore/ForgeStore.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/forge store/";
        private const string MODEL_PATH = MODEL_FOLDER + "ForgeStore.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "ForgeStore.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/forge_store_ground.json";
        private const string SCRIPT = "build_forge_store.py";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string HEARTH = "HearthEmbers";
        private const float WORK_START = 6f, WORK_END = 21f;   // Rainer's hours at the anvil

        /// <summary>The candles, dimmer than the guard post's fire light: both stand near a wall.</summary>
        private static readonly (string name, Color color, float intensity)[] SmallLights =
        {
            ("EdricCandle", new Color(1f, 0.6f, 0.32f), 2.5f), ("StoreCandle", new Color(1f, 0.6f, 0.32f), 3.5f), ("ShopCandle", new Color(1f, 0.6f, 0.32f), 3f),
            ("ForgeLantern", new Color(1f, 0.6f, 0.29f), 3f),
        };
        private static readonly string[] LightNames = { HEARTH, "EdricCandle", "StoreCandle", "ShopCandle" };
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        internal const string ROOT = "ForgeStore";      // a child of TimberYard, beside the sheds that stay
        internal const string PIECES = "Pieces";
        internal const string RANGE = "Range";
        internal const string STUMP = "AnvilStump";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = -31f, GRID_MAX_X = -2f, GRID_MIN_Z = -11f, GRID_MAX_Z = 4f, GRID_STEP = 0.5f;

        /// <summary>The library's slots this model uses for something else: the earth slot is cinders and charcoal, the cloth slot sackcloth.</summary>
        internal static readonly (string slot, string material)[] Slots = SiteInteriors.WithInside(
            ("Wh_Earth", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Charcoal.mat"),
            ("Wh_Tarp", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_SackCloth.mat"),
            ("Fs_Straw", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_StrawPale.mat"));

        /// <summary>Points are x, y, z, yaw; rooms and doorways x, x, y, y, z, z. The first two are in the stump's frame, <c>storeFeature</c> is world x, z, the others are in the range's frame.</summary>
        private static readonly (string name, int count)[] Anchors =
        {
            ("anvil", 4), ("edricDay", 4),
            ("edricBed", 4), ("edricNight", 4), ("storekeeperDay", 4), ("storekeeperBed", 4), ("storekeeperNight", 4),
            ("chest", 4), ("lockedChest", 4), ("scales", 4), ("shopFloor", 3),
            ("roomEdric", 6), ("roomBack", 6), ("roomShop", 6), ("roomLoft", 6),
            ("doorEdric", 6), ("doorShop", 6), ("doorBack", 6), ("doorLoft", 6), ("storeFeature", 2),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string SEATED = "/Area1_Blockout/TimberYard/" + ROOT;
        private const string FORGE_GROUP = "/Camp/Forge";
        private const string STORE_GROUP = "/Camp/CompanyYard";
        private const string ANVIL = FORGE_GROUP + "/SmithingStation_Anvil";
        private const string CHEST = STORE_GROUP + "/Chest";
        private const string LOCKED_CHEST = STORE_GROUP + "/Locked Chest";
        private const string SCALES = "/Camp/TradeGoods/CompanyStore/Storekeeper_BrassScales";
        private const string EDRIC = "/NPCs/Company/Blacksmith";
        private const string STOREKEEPER = "/NPCs/Company/Storekeeper";
        private const string EDRIC_NIGHT = "/NpcRoutineSpots/Spot_Blacksmith_Night";
        private const string STOREKEEPER_NIGHT = "/NpcRoutineSpots/Spot_Storekeeper_Night";
        private const string AREAS = "/RestrictedAreas";
        private const string EDRIC_ENTITY = "Assets/_Game/Data/NPCs/BlackSmith/NPC_Blacksmith.asset";
        private const string STOREKEEPER_ENTITY = "Assets/_Game/Data/NPCs/Storekeeper/NPC_Storekeeper.asset";
        private const string BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_WorkerPallet.prefab";
        internal const string EDRIC_BED = "EdricBed";
        internal const string STOREKEEPER_BED = "StorekeeperBed";
        internal const string EDRIC_AREA = "RA_EdricRoom";
        internal const string BACK_AREA = "RA_StoreBackRoom";
        internal const string SHOP_AREA = "RA_CompanyShop";
        private const int NIGHT_START = 21, NIGHT_END = 6;

        private const string DECOR = "/Decor";

        /// <summary>The old forge's kit pieces and the old store front: removed only where they stood, so another prop of the same name is left alone.</summary>
        private static readonly (string group, string name, float x, float z)[] OldProps =
        {
            (FORGE_GROUP, "SM_WoodBench_01a", -27.2f, -4.6f), (FORGE_GROUP, "SM_Chimney_Segment", -25.52f, -5.05f),
            (DECOR, "SM_benchA_a1", -3.5f, -1.2f), (DECOR, "SM_barrelOpenedA_a1", -5f, 1f), (DECOR, "SM_chairA_a1", -6.35f, 3.79f), (DECOR, "SM_tableA_a1", -3.5f, 1.5f),
        };

        /// <summary>What the parts file says about where the range stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin: the layout's <c>forge</c>.</summary>
            public Vector2 Centre;
            public JObject Anchors;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);

            /// <summary>World x, z of the layout's <c>company-store</c>, which the same prefab covers.</summary>
            public Vector2 Store
            {
                get
                {
                    float[] at = Anchor("storeFeature");
                    return new Vector2(at[0], at[1]);
                }
            }

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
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
            if (!(parts["centre"] is JArray centre) || centre.Count != 2 || !GuardPostBuilder.AllNumbers(centre))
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
                if (!(anchors[name] is JArray values) || values.Count != count || !GuardPostBuilder.AllNumbers(values))
                {
                    problem = $"anchor '{name}' must be {count} numbers";
                    return false;
                }
                if (count != 6 || ((float)values[1] > (float)values[0] && (float)values[3] > (float)values[2] && (float)values[5] > (float)values[4])) continue;
                problem = $"anchor '{name}' must run from low to high on each axis";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            foreach (string needed in new[] { RANGE, STUMP })
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            foreach (JToken piece in parts["pieces"])
            {
                if (!(piece["ladders"] is JArray ladders))
                {
                    problem = $"piece '{piece["name"]}' has no 'ladders'";
                    return false;
                }
                foreach (JToken ladder in ladders)
                {
                    if (ladder is JObject && HasPart(piece, ladder["mesh"]) && ladder["name"]?.Type == JTokenType.String && ladder["mesh"]?.Type == JTokenType.String
                        && ladder["position"] is JArray at && at.Count == 3 && GuardPostBuilder.AllNumbers(at)
                        && GuardPostBuilder.IsNumber(ladder["yaw"]) && GuardPostBuilder.IsNumber(ladder["height"]) && GuardPostBuilder.IsNumber(ladder["half"])
                        && (float)ladder["height"] >= 1f && (float)ladder["half"] > 0f) continue;
                    problem = $"piece '{piece["name"]}': a ladder needs name, one of the piece's meshes, position, yaw, height and half";
                    return false;
                }
            }
            var lights = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
                if ((string)piece["name"] == RANGE)
                    foreach (JToken light in piece["lights"]) lights.Add((string)light["name"]);
            foreach (string needed in LightNames)
                if (!lights.Contains(needed))
                {
                    problem = $"no light '{needed}' in '{RANGE}'";
                    return false;
                }
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), Anchors = anchors };
            problem = null;
            return true;
        }

        private static bool HasPart(JToken piece, JToken mesh)
        {
            if (mesh?.Type != JTokenType.String) return false;
            foreach (JToken entry in piece["meshes"])
                if ((string)entry["part"] == (string)mesh) return true;
            return false;
        }

        /// <summary>
        /// Whether a range (the prefab's or the scene's) was built from these parts: its floors are where they say. A parts
        /// file newer than the prefab would settle beds and men on floors that are not there.
        /// </summary>
        private static bool BuiltFrom(Transform range, JObject parts)
        {
            foreach (JToken piece in parts["pieces"])
            {
                if ((string)piece["name"] != RANGE) continue;
                foreach (JToken walk in piece["walk"])
                {
                    Transform floor = range.Find((string)walk["name"]);
                    if (floor == null || Vector3.Distance(floor.localPosition, Vector(walk["centre"])) > 0.01f || Vector3.Distance(floor.localScale, Vector(walk["size"])) > 0.01f) return false;
                }
            }
            return true;
        }

        private static Vector3 Vector(JToken xyz) => new Vector3((float)xyz[0], (float)xyz[1], (float)xyz[2]);

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Forge Store Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// The terrain's heights under the plot, on a grid in world x, z. Run after sculpting there, then rerun the
        /// model script and rebuild the prefab: the yard's pieces stand on this ground.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout/TimberYard") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no TimberYard; nothing written.");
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
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Forge Store Prefab.");
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Forge Store Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp material stops before saving, so the prefab
        /// (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (parts != null && !TryRead(parts, out _, out string problem))   // before the import: the prefab uses the model's meshes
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
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var ladderSkin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.HUT_SKIN);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (ladderConfig == null) absent.Add(LADDER_CONFIG);
            if (ladderEvent == null) absent.Add(LADDER_EVENT);
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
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
                int ladders = 0;
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken ladder in piece["ladders"])
                    {
                        CampGatesBuilder.BuildLadder(holder, (JObject)ladder, ladderConfig, ladderEvent, ladderSkin);
                        ladders++;
                    }
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (Light light in pieces.GetComponentsInChildren<Light>(true))
                    foreach ((string name, Color color, float intensity) in SmallLights)
                        if (light.transform.parent.name == name) { light.color = color; light.intensity = intensity; }
                BuildHearth(pieces, glow);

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
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {ladders} ladders, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The hearth's night light becomes a fire that burns in the working hours and is banked to embers after them.</summary>
        private static void BuildHearth(Transform pieces, Material glowMaterial)
        {
            Transform holder = pieces.Find(RANGE + "/" + HEARTH);   // TryRead made sure of it
            Object.DestroyImmediate(holder.GetComponent<ClockNightLight>());
            var light = holder.GetComponentInChildren<Light>(true);
            light.range = 9f;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glow";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(holder, false);
            quad.transform.localPosition = new Vector3(0f, -0.1f, 0.13f);   // just over the coals, tilted toward whoever stands at the anvil
            quad.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            quad.transform.localScale = new Vector3(1.7f, 0.85f, 1f);
            var glow = quad.GetComponent<MeshRenderer>();
            glow.sharedMaterial = glowMaterial;
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            glow.enabled = false;   // lit by ClockHearth; a disabled renderer also stays out of the bake

            var so = new SerializedObject(holder.gameObject.AddComponent<ClockHearth>());
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_glow").objectReferenceValue = glow;
            so.FindProperty("_startHour").floatValue = WORK_START;
            so.FindProperty("_endHour").floatValue = WORK_END;
            so.FindProperty("_fireColor").colorValue = new Color(1f, 0.55f, 0.26f);
            so.FindProperty("_fireIntensity").floatValue = 10f;
            so.FindProperty("_fireGlow").colorValue = new Color(2.2f, 0.85f, 0.25f, 1f);
            so.FindProperty("_emberColor").colorValue = new Color(1f, 0.38f, 0.14f);
            so.FindProperty("_emberIntensity").floatValue = 4.5f;
            so.FindProperty("_emberGlow").colorValue = new Color(0.8f, 0.2f, 0.05f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The model's materials (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/>.</summary>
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
        /// Whether the generated range can stand for the layout's <c>forge</c> and <c>company-store</c>: the prefab
        /// exists with what it was built from, the parts file reads, and the layout has both places the model was
        /// built for. False, with what is wrong, otherwise (the tool then builds the two graybox houses).
        /// </summary>
        public static bool CanSeat(Vector2 forgeAt, Vector2 storeAt, out Facts facts, out string problem)
        {
            facts = default;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Forge Store Prefab)";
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
            Transform prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH).transform;
            Transform range = prefab.Find(PIECES + "/" + RANGE);
            if (range == null || !BuiltFrom(range, parts))
            {
                problem = $"{PREFAB_PATH} was not built from {PARTS_PATH} (run Tools/World/Build Forge Store Prefab)";
                return false;
            }
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.Exists(renderer.sharedMaterials, m => m == null))
                {
                    problem = $"{PREFAB_PATH}: '{renderer.name}' has lost a material";
                    return false;
                }
            if (Vector2.Distance(forgeAt, facts.Centre) > POSE_TOLERANCE || Vector2.Distance(storeAt, facts.Store) > POSE_TOLERANCE)
            {
                problem = $"the layout has the forge at {forgeAt} and the company-store at {storeAt}, the model at {facts.Centre} and {facts.Store}: " +
                          $"change CENTRE / STORE_FEATURE in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands the range where the model was built for. Called again after the saved hand edits are applied: the
        /// root's pose comes from the parts file (the pieces under it are what a hand edit moves).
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

        [MenuItem("Tools/World/Place Forge And Store")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Forge And Store Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Settles the hand-owned objects in the range <b>as it stands in the scene</b>, so after moving <c>Range</c> or
        /// <c>AnvilStump</c> by hand, run it again: the anvil and Rainer's day spot follow the stump; the scales, both
        /// chests, both beds, both men's night spots and the Storekeeper's day spot follow the range. Their night blocks
        /// become sleep in those beds. Removes the old forge's and store front's kit props. The restricted areas (Rainer's
        /// room; the back room and the loft; the shop, 21 to 6) are hand-owned: built only when missing, and only
        /// <see cref="ResetAreas"/> rebuilds them. Everything is checked before anything changes; it never saves and never
        /// bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            Transform range = SeatedRange(missing, out Facts facts);
            Transform stump = range == null ? null : range.parent.Find(STUMP);
            if (range != null && (stump == null || !stump.gameObject.activeInHierarchy)) missing.Add($"{SEATED}/{PIECES}/{STUMP} (gone or switched off)");
            var found = new Dictionary<string, Transform>();
            foreach (string path in new[] { FORGE_GROUP, STORE_GROUP, ANVIL, CHEST, LOCKED_CHEST, SCALES, EDRIC, STOREKEEPER, EDRIC_NIGHT, STOREKEEPER_NIGHT, AREAS })
            {
                GameObject target = GameObject.Find(path);
                if (target == null) missing.Add(path);
                else found[path] = target.transform;
            }
            var edric = AssetDatabase.LoadAssetAtPath<NPCEntity>(EDRIC_ENTITY);
            var storekeeper = AssetDatabase.LoadAssetAtPath<NPCEntity>(STOREKEEPER_ENTITY);
            var bedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BED_PATH);
            if (edric == null) missing.Add(EDRIC_ENTITY);
            if (storekeeper == null) missing.Add(STOREKEEPER_ENTITY);
            if (bedPrefab == null || !bedPrefab.TryGetComponent(out Bed _)) missing.Add($"{BED_PATH} with a Bed");
            foreach ((string group, string name) in new[] { (FORGE_GROUP, EDRIC_BED), (STORE_GROUP, STOREKEEPER_BED) })
                if (found.TryGetValue(group, out Transform holder) && holder.Find(name) is Transform bed && bed != null && (!bed.gameObject.activeInHierarchy || !bed.TryGetComponent(out Bed _)))
                    missing.Add($"a Bed on {group}/{name}, switched on");
            foreach (string npc in new[] { EDRIC, STOREKEEPER })
                if (found.TryGetValue(npc, out Transform man) && NightBlock(man) == null) missing.Add($"a routine block starting at {NIGHT_START} on {npc}");
            SiteInteriors.Check(SiteInteriors.ForgeStore, missing);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            Move(found[ANVIL], stump, facts.Anchor("anvil"));
            Move(found[EDRIC], stump, facts.Anchor("edricDay"));
            Move(found[EDRIC_NIGHT], range, facts.Anchor("edricNight"));
            Move(found[STOREKEEPER], range, facts.Anchor("storekeeperDay"));
            Move(found[STOREKEEPER_NIGHT], range, facts.Anchor("storekeeperNight"));
            Move(found[CHEST], range, facts.Anchor("chest"));
            Move(found[LOCKED_CHEST], range, facts.Anchor("lockedChest"));
            HomeYardOwners.SetOwner(found[LOCKED_CHEST].gameObject, storekeeper);
            // Same objects, ids and contents, drawn as the Company's chests: the long side along the wall, the lid toward the shop.
            foreach (string chest in new[] { CHEST, LOCKED_CHEST }) ContainerPlacer.Reskin(found[chest], "Chest_Company", -90f);
            Move(found[SCALES], range, facts.Anchor("scales"));

            Bed edricBed = SettleBed(found[FORGE_GROUP], EDRIC_BED, "Rainer's bed", bedPrefab, range, facts.Anchor("edricBed"), edric, approachOnPlusZ: false);
            Bed storekeeperBed = SettleBed(found[STORE_GROUP], STOREKEEPER_BED, "Storekeeper's bed", bedPrefab, range, facts.Anchor("storekeeperBed"), storekeeper, approachOnPlusZ: true);
            SleepAtNight(found[EDRIC], edricBed);
            SleepAtNight(found[STOREKEEPER], storekeeperBed);

            int removed = 0;
            foreach (string path in new[] { FORGE_GROUP, DECOR })
            {
                GameObject group = GameObject.Find(path);
                if (group == null) continue;
                for (int i = group.transform.childCount - 1; i >= 0; i--)   // several props share a name: the place tells them apart
                {
                    Transform old = group.transform.GetChild(i);
                    if (!System.Array.Exists(OldProps, o => o.group == path && o.name == old.name && new Vector2(old.position.x - o.x, old.position.z - o.z).magnitude < 0.5f)) continue;
                    Object.DestroyImmediate(old.gameObject);
                    removed++;
                }
            }

            string furnished = SiteInteriors.Place(SiteInteriors.ForgeStore);
            int built = BuildAreas(found[AREAS], range, facts, edric, storekeeper, false);
            EditorSceneManager.MarkSceneDirty(range.gameObject.scene);
            GameLog.Info(TAG, $"Forge and store settled: anvil, chests, scales, beds and both men's spots; {removed} old props removed; {furnished}; {built} restricted areas built, " +
                              $"{3 - built} left as they are (hand-owned; Tools/World/Reset Forge And Store Restricted Areas rebuilds them). Rebake and save.");
            return true;
        }

        /// <summary>Rebuilds the three restricted areas round the range as it stands, and touches nothing else. Never saves.</summary>
        internal static bool ResetAreas()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            Transform range = SeatedRange(missing, out Facts facts);
            GameObject areas = GameObject.Find(AREAS);
            var edric = AssetDatabase.LoadAssetAtPath<NPCEntity>(EDRIC_ENTITY);
            var storekeeper = AssetDatabase.LoadAssetAtPath<NPCEntity>(STOREKEEPER_ENTITY);
            if (areas == null) missing.Add(AREAS);
            if (edric == null) missing.Add(EDRIC_ENTITY);
            if (storekeeper == null) missing.Add(STOREKEEPER_ENTITY);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            BuildAreas(areas.transform, range, facts, edric, storekeeper, true);
            EditorSceneManager.MarkSceneDirty(range.gameObject.scene);
            GameLog.Info(TAG, "The forge's and the store's three restricted areas rebuilt; save the scene.");
            return true;
        }

        /// <summary>The range as it stands in the scene, or null with what is wrong added to <paramref name="missing"/>.</summary>
        private static Transform SeatedRange(List<string> missing, out Facts facts)
        {
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out string problem))
            {
                missing.Add($"{PARTS_PATH}: {problem}");
                return null;
            }
            GameObject seated = GameObject.Find(SEATED);
            if (seated == null)
            {
                missing.Add($"{SEATED} (run Tools/World/Build Area 1 Sites first)");
                return null;
            }
            Transform root = seated.transform;
            if (Vector3.Distance(root.position, facts.Origin) > POSE_TOLERANCE || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.5f || Vector3.Distance(root.lossyScale, Vector3.one) > 0.001f)
            {
                missing.Add($"{SEATED} at {facts.Origin}, not turned or scaled (move the pieces, not the root)");
                return null;
            }
            Transform range = root.Find(PIECES + "/" + RANGE);
            if (range == null || !range.gameObject.activeInHierarchy)
            {
                missing.Add($"{SEATED}/{PIECES}/{RANGE} (gone or switched off)");
                return null;
            }
            if (BuiltFrom(range, parts)) return range;
            missing.Add($"a range built from {PARTS_PATH} (run Tools/World/Build Forge Store Prefab)");
            return null;
        }

        private static int BuildAreas(Transform areas, Transform range, Facts facts, NPCEntity edric, NPCEntity storekeeper, bool reset)
        {
            int built = BuildArea(areas, EDRIC_AREA, edric, range, false, reset, facts.Anchor("roomEdric"));
            built += BuildArea(areas, BACK_AREA, storekeeper, range, false, reset, facts.Anchor("roomBack"), facts.Anchor("roomLoft"), facts.Anchor("doorLoft"));
            return built + BuildArea(areas, SHOP_AREA, storekeeper, range, true, reset, facts.Anchor("roomShop"));
        }

        /// <summary>An object to an anchor of a piece's frame: x, y, z, yaw.</summary>
        private static void Move(Transform target, Transform piece, float[] anchor)
        {
            target.SetPositionAndRotation(piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2])), Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            EditorUtility.SetDirty(target);
        }

        /// <summary>One owned bed under its hand-owned group, its owner getting in from the room's open side.</summary>
        private static Bed SettleBed(Transform group, string name, string nameTag, GameObject prefab, Transform piece, float[] anchor, NPCEntity owner, bool approachOnPlusZ)
        {
            Transform bed = group.Find(name);
            if (bed == null)
            {
                bed = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, group)).transform;
                bed.name = name;
            }
            Move(bed, piece, anchor);
            return HomeYardOwners.WireBed(bed, nameTag, owner, approachOnPlusZ);
        }

        /// <summary>The routine block that starts at 21; null when there is none.</summary>
        private static SerializedProperty NightBlock(Transform npc)
        {
            if (!npc.TryGetComponent(out NpcRoutine routine)) return null;
            SerializedProperty blocks = new SerializedObject(routine).FindProperty("_blocks");
            for (int i = 0; i < blocks.arraySize; i++)
                if (blocks.GetArrayElementAtIndex(i).FindPropertyRelative("startHour").intValue == NIGHT_START) return blocks.GetArrayElementAtIndex(i);
            return null;
        }

        private static void SleepAtNight(Transform npc, Bed bed)
        {
            SerializedProperty block = NightBlock(npc);
            block.FindPropertyRelative("activity").enumValueIndex = (int)NpcActivity.Sleep;
            block.FindPropertyRelative("bed").objectReferenceValue = bed;
            block.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A restricted area of trigger boxes given in the range's frame. An existing one is hand-owned and left alone
        /// unless <paramref name="reset"/>. Returns 1 when it was built.
        /// </summary>
        private static int BuildArea(Transform areas, string name, NPCEntity owner, Transform range, bool atNightOnly, bool reset, params float[][] boxes)
        {
            Transform old = areas.Find(name);
            if (old != null && !reset)
            {
                if (Vector3.Distance(old.position, range.position) > POSE_TOLERANCE || Quaternion.Angle(old.rotation, range.rotation) > 0.5f)
                    GameLog.Warn(TAG, $"{name} does not stand with the range any more: move its boxes, or run Tools/World/Reset Forge And Store Restricted Areas.");
                return 0;
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.SetPositionAndRotation(range.position, range.rotation);
            for (int i = 0; i < boxes.Length; i++)
            {
                float[] b = boxes[i];   // x, x, y, y, z, z
                var part = new GameObject($"Box_{i}") { layer = area.layer };
                part.transform.SetParent(area.transform, false);
                part.transform.localPosition = new Vector3((b[0] + b[1]) * 0.5f, (b[2] + b[3]) * 0.5f, (b[4] + b[5]) * 0.5f);
                var collider = part.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(b[1] - b[0], b[3] - b[2], b[5] - b[4]);
            }
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            SerializedProperty owners = so.FindProperty("_ownerEntities");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = owner;
            so.FindProperty("_ownerFactions").arraySize = 0;
            so.FindProperty("_useHours").boolValue = atNightOnly;
            so.FindProperty("_startHour").intValue = NIGHT_START;
            so.FindProperty("_endHour").intValue = NIGHT_END;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }
    }
}
