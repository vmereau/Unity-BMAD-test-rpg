using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 fight pit and the spots round it (the lined ring, its gateway, the fighters' corner, the betting table,
    /// the cheap side's log seats, the washing place, the crowd's fire, the lookout): the dig that widens the pit's floor,
    /// the capture of the ground its model is fitted to, the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/fight pit</c>) and the command that puts it under the hand-owned
    /// <c>Area1_Blockout/FightPit</c>. It is a set of <b>pieces</b>, each one object under <c>Pieces</c> with its meshes,
    /// walk surfaces, colliders, Not Walkable volumes and lights. The root's frame is the world's. Look:
    /// <c>Art/Environment/Camp/FIGHT_PIT_CONCEPTS.md</c>.
    /// </summary>
    public static class FightPitBuilder
    {
        private const string TAG = "[FightPitBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/FightPit/FightPit.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/fight pit/";
        private const string MODEL_PATH = MODEL_FOLDER + "FightPit.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "FightPit.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/fight_pit_ground.json";
        private const string SCRIPT = "build_fight_pit.py";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string MATERIAL_PREFIX = "M_Camp_";
        private static readonly Color FlameGlow = new Color(2.2f, 0.95f, 0.3f, 1f);
        internal const string PIECES = "Pieces";
        internal const int VERSION = 1;

        /// <summary>The model's own material slots, beside the warehouse library's (<c>Wh_*</c>).</summary>
        private static readonly (string slot, string material)[] OwnMaterials =
        {
            ("Fp_Canvas", "M_Camp_Tarp"), ("Fp_Patch", "M_Camp_SackCloth"), ("Fp_Rag", "M_Camp_RustCloth"), ("Fp_Linen", "M_Camp_Linen"),
            ("Fp_Ash", "M_Camp_Ash"), ("Fp_Charcoal", "M_Camp_Charcoal"),
        };

        private static readonly (string name, int count)[] Anchors = { ("floor", 4), ("gate", 4), ("ledge", 3) };

        // The ground the model is fitted to: the pit, the lakeside, the east crest, the washing shelf and the lookout.
        private const float GRID_MIN_X = 40f, GRID_MAX_X = 75f, GRID_MIN_Z = 14f, GRID_MAX_Z = 48f, GRID_STEP = 0.5f;

        // The dig: terrain samples round the pit's centre go down to the floor. The south rocks and the way in keep their ground.
        public static readonly Vector2 Centre = new Vector2(52.5f, 24f);
        public const float FLOOR_Y = -0.83f, DIG_RADIUS = 7.18f, WAY_IN_HALF = 2.3f;
        internal const float ROCKS_FROM = 222f, ROCKS_TO = 326f;   // degrees, counter-clockwise from east

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        internal const string PARENT = "/Area1_Blockout/FightPit";
        internal const string ROOT = "Ring";
        private const string CAMP = "/Camp";
        private const string CAMP_GROUP = "FightPit";
        private static readonly string[] Graybox =
        {
            PARENT + "/Rock_00", PARENT + "/Rock_01", PARENT + "/Rock_02", PARENT + "/Rock_03", PARENT + "/Rock_09", PARENT + "/Rock_10",
            PARENT + "/Rock_11", PARENT + "/Rock_12", PARENT + "/Rock_13", PARENT + "/GapPost_L", PARENT + "/GapPost_R",
            "/Camp/Lakeside/SM_Outskirts_CuttedWoodTrunk (1)", "/Camp/Lakeside/SM_RockStone_01c", "/Camp/Lakeside/SM_RockBench_UV",
            "/SM_Barricade_Var5 (2)", "/SM_Barricade_Var5 (5)",
        };

        /// <summary>What the parts file says about where the pit stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin.</summary>
            public Vector2 Centre;
            public JObject Anchors;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
        }

        /// <summary>Reads the pit's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
                if (anchors[name] is JArray values && values.Count == count && GuardPostBuilder.AllNumbers(values)) continue;
                problem = $"anchor '{name}' must be {count} numbers";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out _, out problem)) return false;
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), Anchors = anchors };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- ground

        /// <summary>The height a terrain sample at world (x, z) is dug to, from its height now: never raised.</summary>
        public static float Dug(float x, float z, float height)
        {
            float dx = x - Centre.x, dz = z - Centre.y;
            if (dx * dx + dz * dz > DIG_RADIUS * DIG_RADIUS) return height;
            if (dz > 0f && Mathf.Abs(dx) < WAY_IN_HALF) return height;
            float angle = Mathf.Repeat(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg, 360f);
            if (angle > ROCKS_FROM && angle < ROCKS_TO) return height;
            return Mathf.Min(height, FLOOR_Y);
        }

        [MenuItem("Tools/World/Dig Area 1 Fight Pit")]
        private static void DigMenu() => Dig();

        /// <summary>
        /// Widens the pit's floor on the live terrain. It only lowers samples to the floor, so a second run changes
        /// nothing. Refuses while the terrain has heights that were never captured. Afterwards: Capture Area 1 Terrain Sculpt.
        /// </summary>
        internal static bool Dig()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Refuse("Leave Play mode first");
            Terrain terrain = Area1Terrain.Valley;
            if (terrain == null || GameObject.Find(PARENT) == null) return Refuse($"Open StartingTown first: no terrain or no {PARENT}");
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] all = data.GetHeights(0, 0, resolution, resolution);
            Vector3 corner = terrain.transform.position, size = data.size;
            float step = size.x / (resolution - 1);
            int x0 = Mathf.FloorToInt((Centre.x - DIG_RADIUS - corner.x) / step), z0 = Mathf.FloorToInt((Centre.y - DIG_RADIUS - corner.z) / step);
            int count = Mathf.CeilToInt(DIG_RADIUS * 2f / step) + 2;
            var heights = new float[count, count];
            int changed = 0;
            for (int j = 0; j < count; j++)
                for (int i = 0; i < count; i++)
                {
                    float old = all[z0 + j, x0 + i] * size.y + corner.y;
                    float height = Dug(corner.x + (x0 + i) * step, corner.z + (z0 + j) * step, old);
                    heights[j, i] = all[z0 + j, x0 + i];
                    if (old - height < 0.02f) continue;   // stored heights are 16-bit: about a centimetre
                    heights[j, i] = (height - corner.y) / size.y;
                    changed++;
                }
            bool captured = Area1TerrainSculpt.TryLoad(out Area1TerrainSculpt sculpt) && Area1TerrainBuilder.HeightHash(all) == sculpt.BuiltHash;
            if (changed == 0)
            {
                GameLog.Info(TAG, "The pit is already dug; nothing changed.");
                if (!captured) GameLog.Warn(TAG, "The terrain has heights that were never captured: run Tools/World/Capture Area 1 Terrain Sculpt.");
                return true;
            }
            if (!captured)
                return Refuse("The terrain has heights that were never captured: run Tools/World/Capture Area 1 Terrain Sculpt first");
            data.SetHeights(x0, z0, heights);
            EditorUtility.SetDirty(data);
            GameLog.Info(TAG, $"Fight pit: {changed} height samples dug to y {FLOOR_Y}. Run Tools/World/Capture Area 1 Terrain Sculpt, then Capture Fight Pit Ground.");
            return true;
        }

        [MenuItem("Tools/World/Capture Fight Pit Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>The terrain round the pit on a grid in world x, z. Run after the dig and after any sculpting there, then rerun the model script.</summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Area1Terrain.Valley;
            if (terrain == null || GameObject.Find(PARENT) == null) return Refuse($"Open StartingTown first: no terrain or no {PARENT}");
            if (!IsDug(terrain)) return Refuse("The pit is not dug yet: run Tools/World/Dig Area 1 Fight Pit first");
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder("{\n");
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {4},\n  \"heights\": [\n",
                GRID_MIN_X, GRID_MIN_Z, GRID_STEP, columns, rows));
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float height = terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + terrain.transform.position.y;
                    text.Append(height.ToString("F3", CultureInfo.InvariantCulture)).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(GROUND_PATH));
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Fight Pit Prefab.");
            return true;
        }

        private static float Height(Terrain terrain, float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

        private static bool IsDug(Terrain terrain) => Height(terrain, Centre.x - 6f, Centre.y) <= FLOOR_Y + 0.1f;

        /// <summary>Names of the pieces whose ground has moved by more than 0.1 m since the capture the model was fitted to.</summary>
        private static List<string> MovedGround(Terrain terrain, Vector3 origin)
        {
            var moved = new List<string>();
            JObject ground = GuardPostBuilder.ReadParts(GROUND_PATH), parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!(ground?["heights"] is JArray rows)) return moved;
            foreach (JToken piece in parts["pieces"])
            {
                // the capture's own grid point nearest the piece, so no interpolation is involved
                int column = Mathf.RoundToInt((origin.x + (float)piece["position"][0] - GRID_MIN_X) / GRID_STEP);
                int row = Mathf.RoundToInt((origin.z + (float)piece["position"][2] - GRID_MIN_Z) / GRID_STEP);
                if (row < 0 || row >= rows.Count || column < 0 || column >= ((JArray)rows[row]).Count) continue;
                float now = Height(terrain, GRID_MIN_X + column * GRID_STEP, GRID_MIN_Z + row * GRID_STEP);
                if (Mathf.Abs(now - (float)rows[row][column]) > 0.1f) moved.Add((string)piece["name"]);
            }
            return moved;
        }

        private static bool Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return false;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Fight Pit Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. Anything missing or malformed, or a material that is
        /// not a camp material, stops before saving: the prefab and its scene instance stay as they were.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Refuse("Leave Play mode and close Prefab Mode first");
                return null;
            }
            var absent = new List<string>();
            foreach ((_, string material) in OwnMaterials)
                if (AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat") == null) absent.Add(MATERIALS + material + ".mat");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            if (!File.Exists(MODEL_PATH)) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryRead(parts, out _, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }
            // after the checks above: a refused build must not touch the model's import settings either
            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            GuardPostBuilder.Remap(MODEL_PATH);
            RemapOwn();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null)
            {
                GameLog.Error(TAG, $"{MODEL_PATH} did not import; {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts)) return null;
                Transform pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, null);
                    Transform built = pieces.Find((string)piece["name"]);
                    foreach (JToken light in piece["lights"]) AddFlame(built.Find((string)light["name"]), glow);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, Pose> edits = HandEdits($"{PARENT}/{ROOT}");
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) Restore(edits, $"{PARENT}/{ROOT}");
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Where a part of the scene instance was put by hand, in its parent's frame.</summary>
        internal struct Pose
        {
            public Vector3 Position, Scale;
            public Quaternion Rotation;
            public bool Active;
        }

        /// <summary>
        /// The parts of the scene instance at <paramref name="root"/> that differ from the prefab, by path. Saving the prefab again can drop such
        /// overrides without a word: Unity renumbers objects that share a name, and every piece has a "Props".
        /// </summary>
        internal static Dictionary<string, Pose> HandEdits(string root, string holder = PIECES)
        {
            var edits = new Dictionary<string, Pose>();
            GameObject instance = GameObject.Find(root);
            Transform pieces = instance == null ? null : instance.transform.Find(holder);
            if (pieces == null) return edits;
            foreach (Transform part in pieces.GetComponentsInChildren<Transform>(true))
            {
                Transform source = PrefabUtility.GetCorrespondingObjectFromSource(part);
                if (part == pieces || source == null) continue;
                if (part.localPosition == source.localPosition && part.localRotation == source.localRotation && part.localScale == source.localScale
                    && part.gameObject.activeSelf == source.gameObject.activeSelf) continue;
                edits[AnimationUtility.CalculateTransformPath(part, pieces)] = new Pose
                {
                    Position = part.localPosition, Rotation = part.localRotation, Scale = part.localScale, Active = part.gameObject.activeSelf,
                };
            }
            return edits;
        }

        internal static void Restore(Dictionary<string, Pose> edits, string root, string holder = PIECES)
        {
            if (edits.Count == 0) return;
            Transform pieces = GameObject.Find(root).transform.Find(holder);
            foreach (KeyValuePair<string, Pose> edit in edits)
            {
                Transform part = pieces.Find(edit.Key);
                if (part == null)
                {
                    GameLog.Warn(TAG, $"'{edit.Key}' was moved by hand and is no longer in the model; its edit is lost.");
                    continue;
                }
                part.localPosition = edit.Value.Position;
                part.localRotation = edit.Value.Rotation;
                part.localScale = edit.Value.Scale;
                part.gameObject.SetActive(edit.Value.Active);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, $"{edits.Count} hand-moved part(s) put back in the scene; save it.");
        }

        /// <summary>A flame over the coals, shown only while the fire's night light is on (it would hang there unlit by day).</summary>
        private static void AddFlame(Transform fire, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Flame";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(fire, false);
            quad.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            quad.transform.localScale = new Vector3(0.34f, 0.42f, 1f);
            var flame = quad.GetComponent<MeshRenderer>();
            flame.sharedMaterial = material;
            flame.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flame.receiveShadows = false;
            flame.enabled = false;
            var so = new SerializedObject(fire.GetComponent<ClockNightLight>());
            so.FindProperty("_billboard").objectReferenceValue = quad.transform;
            so.FindProperty("_glowColor").colorValue = FlameGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = flame;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RemapOwn()
        {
            if (!(AssetImporter.GetAtPath(MODEL_PATH) is ModelImporter importer)) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string material) in OwnMaterials)
            {
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (wanted == null || (have.TryGetValue(key, out Object current) && current == wanted)) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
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
                        if (material != null && material.name.StartsWith(MATERIAL_PREFIX)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to {MATERIAL_PREFIX}* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Fight Pit")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// When no instance stands under <c>FightPit</c>: removes the graybox the pit replaces and adds the prefab instance
        /// (an instance already there is left alone: its pieces are the user's to move). Refuses before the dig.
        /// Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            var missing = new List<string>();
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            GameObject parent = GameObject.Find(PARENT), camp = GameObject.Find(CAMP);
            Terrain terrain = Area1Terrain.Valley;
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Fight Pit Prefab)");
            if (parent == null) missing.Add(PARENT);
            if (camp == null) missing.Add(CAMP);
            if (terrain == null) missing.Add("an active terrain");
            if (missing.Count > 0) return Refuse($"Open StartingTown first. Missing: {string.Join("; ", missing)}");
            if (!IsDug(terrain))
                return Refuse("The pit is not dug yet: run Tools/World/Dig Area 1 Fight Pit first");

            Transform root = parent.transform.Find(ROOT);
            bool placed = root == null;
            var removed = new List<string>();
            if (placed)
            {
                List<string> moved = MovedGround(terrain, facts.Origin);
                if (moved.Count > 0)
                    GameLog.Warn(TAG, $"The ground has moved since the model was fitted, so these float or sink: {string.Join(", ", moved)}. Run Capture Fight Pit Ground, {SCRIPT}, Build Fight Pit Prefab.");
                // first run only: later, an object with one of these names is the user's own
                foreach (string path in Graybox)
                {
                    GameObject old = GameObject.Find(path);
                    if (old == null) continue;
                    Object.DestroyImmediate(old);
                    removed.Add(path);
                }
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
                // recorded as overrides, or the next prefab import puts the prefab's own name and pose back
                PrefabUtility.RecordPrefabInstancePropertyModifications(root.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            }
            if (camp.transform.Find(CAMP_GROUP) == null) new GameObject(CAMP_GROUP).transform.SetParent(camp.transform, false);   // the user's own props
            EditorSceneManager.MarkSceneDirty(parent.scene);
            GameLog.Info(TAG, $"Fight pit: graybox removed: {(removed.Count == 0 ? "none" : string.Join(", ", removed))}; the prefab {(placed ? "placed" : "left as it stands")}. Rebake and save; then the ground (paint, scatter, decals).");
            return true;
        }
    }
}
