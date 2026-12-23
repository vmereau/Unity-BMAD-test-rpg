using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 fort side entrance: the cliff under the fort's north wall clad in kit rocks, the treadwheel crane
    /// on its landing stage, the wall hoist, the dressed foot path, the sentry lean-to and the drop zone. The prefab
    /// is built round the Blender model (<c>Art/Environment/Fort/models/fort side entrance</c>) and its parts file,
    /// which also says where every kit rock goes; the place command stands it in the scene as the hand-owned
    /// <c>Area1_Blockout/FortSideEntrance</c>. It is a set of <b>pieces</b> under <c>Pieces</c> (the crane, the stage,
    /// each rock group...), each with its meshes, colliders, lights and rocks as children, so a piece moved by hand
    /// takes them along. The root stands on the world's origin: a piece's position is its world position.
    /// Look: <c>Art/Environment/Camp/FORT_SIDE_ENTRANCE_CONCEPTS.md</c>.
    /// </summary>
    public static class FortSideEntranceBuilder
    {
        private const string TAG = "[FortSideEntranceBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/FortSideEntrance/FortSideEntrance.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Fort/models/fort side entrance/";
        private const string MODEL_PATH = MODEL_FOLDER + "FortSideEntrance.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "FortSideEntrance.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/fort_side_ground.json";
        private const string SCRIPT = "build_fort_side_entrance.py";
        internal const string ROCK_FOLDER = "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/";
        private const string DRESSED_SLOT = "Fs_Dressed";
        private const string DRESSED = "Assets/_Game/Art/Environment/Fort/Materials/M_Fort_Dressed.mat";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        internal const string PIECES = "Pieces";
        internal const string ROCKS = "Rocks";
        internal const int VERSION = 1;
        private const int NOT_WALKABLE = 1;
        // The capture the model's script reads: the cliff, the path's slope and the yard under the jib.
        private const float GRID_MIN_X = 4f, GRID_MAX_X = 48f, GRID_MIN_Z = -40f, GRID_MAX_Z = -12f, GRID_STEP = 0.5f;
        private static readonly string[] BoxLists = { "walk", "colliders", "notWalkable" };
        private static readonly (string name, int count)[] Anchors =
        {
            ("stage", 5), ("craneTop", 1), ("jibTip", 3), ("parapetTop", 1), ("wallHoist", 3), ("dropZone", 2),
        };

        // Scene objects the place command edits (an authoring command, not a builder, so found by rooted path).
        private const string BLOCKOUT = "/Area1_Blockout";
        internal const string ROOT = "FortSideEntrance";
        private const string OLD_HOISTS = "/Area1_Blockout/WorkshopYard/Hoists";

        /// <summary>True while the generated prefab exists: Sites then builds no graybox hoists.</summary>
        internal static bool Stands => AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) != null;

        /// <summary>What the tests and the place command need from the parts file.</summary>
        public struct Facts
        {
            public JObject Anchors;
            /// <summary>The foot path and the way onto the stage: world x, z.</summary>
            public Vector2[] Path;
            public int Rocks;

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
        }

        /// <summary>Reads a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!(anchors["path"] is JArray path) || path.Count < 2)
            {
                problem = "anchor 'path' must be a list of [x, z]";
                return false;
            }
            var points = new Vector2[path.Count];
            for (int i = 0; i < points.Length; i++)
            {
                if (!(path[i] is JArray p) || p.Count != 2 || !GuardPostBuilder.AllNumbers(p))
                {
                    problem = "anchor 'path' must be a list of [x, z]";
                    return false;
                }
                points[i] = new Vector2((float)p[0], (float)p[1]);
            }
            if (!(parts["pieces"] is JArray pieces) || pieces.Count == 0)
            {
                problem = "no list 'pieces'";
                return false;
            }
            var seen = new HashSet<string>();
            int rocks = 0;
            foreach (JToken token in pieces)
            {
                if (!(token is JObject piece) || !IsText(piece["name"]) || !IsVector(piece["position"]) || !GuardPostBuilder.IsNumber(piece["yaw"])
                    || !(piece["meshes"] is JArray meshes) || !(piece["lanterns"] is JArray) || !(piece["lights"] is JArray) || !(piece["goods"] is JArray)
                    || !(piece["rocks"] is JArray stones))
                {
                    problem = "every 'pieces' entry needs name, position, yaw and the lists meshes, walk, colliders, notWalkable, lanterns, lights, goods and rocks";
                    return false;
                }
                string name = (string)piece["name"];
                if (!seen.Add(name))
                {
                    problem = $"two pieces are called '{name}'";
                    return false;
                }
                if (meshes.Count == 0 && stones.Count == 0)
                {
                    problem = $"piece '{name}' has neither meshes nor rocks";
                    return false;
                }
                foreach (JToken inner in meshes)
                    if (!(inner is JObject mesh) || !IsText(mesh["object"]) || !IsText(mesh["part"]) || !IsText(mesh["nav"]))
                    {
                        problem = $"piece '{name}': every mesh needs object, part and nav";
                        return false;
                    }
                foreach (string list in BoxLists)
                {
                    if (!(piece[list] is JArray boxes))
                    {
                        problem = $"piece '{name}': no list '{list}'";
                        return false;
                    }
                    foreach (JToken inner in boxes)
                        if (!(inner is JObject box) || !IsText(box["name"]) || !IsVector(box["centre"]) || !IsVector(box["size"]) || !IsVector(box["euler"]))
                        {
                            problem = $"piece '{name}': every '{list}' entry needs name, centre, size and euler [x, y, z]";
                            return false;
                        }
                }
                foreach (JToken inner in piece["lanterns"])
                    if (!(inner is JObject point) || !IsText(point["name"]) || !IsVector(point["position"]) || !IsVector(point["out"]))
                    {
                        problem = $"piece '{name}': every lantern needs name, position and out [x, y, z]";
                        return false;
                    }
                foreach (JToken inner in piece["lights"])
                    if (!(inner is JObject point) || !IsText(point["name"]) || !IsVector(point["position"]))
                    {
                        problem = $"piece '{name}': every light needs name and position [x, y, z]";
                        return false;
                    }
                foreach (JToken inner in stones)
                {
                    if (!(inner is JObject rock) || !IsText(rock["kit"]) || !IsVector(rock["position"]) || !IsVector(rock["scale"])
                        || !(rock["rotation"] is JArray turn) || turn.Count != 4 || !GuardPostBuilder.AllNumbers(turn))
                    {
                        problem = $"piece '{name}': every rock needs kit, position [x, y, z], rotation [x, y, z, w] and scale [x, y, z]";
                        return false;
                    }
                    rocks++;
                }
            }
            facts = new Facts { Anchors = anchors, Path = points, Rocks = rocks };
            problem = null;
            return true;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String;

        private static bool IsVector(JToken token) => token is JArray array && array.Count == 3 && GuardPostBuilder.AllNumbers(array);

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Fort Side Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// World heights of the terrain over the cliff, the path's slope and the yard's edge on a grid: the model's
        /// posts and risers stand on it and the rock plan is worked out from it. Run after sculpting there, then
        /// rerun the model script.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no active terrain; nothing written.");
                return false;
            }
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(Invariant($"  \"minX\": {GRID_MIN_X}, \"minZ\": {GRID_MIN_Z}, \"step\": {GRID_STEP}, \"columns\": {columns}, \"rows\": {rows},\n"));
            text.Append("  \"heights\": [\n");
            float corner = terrain.transform.position.y;
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float height = terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + corner;
                    text.Append(Invariant($"{height:F3}")).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(GROUND_PATH));
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} × {rows} points). Rerun {SCRIPT}.");
            return true;
        }

        private static string Invariant(System.FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Fort Side Entrance Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, kit rock, material or parts field
        /// stops before saving, so the prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                GuardPostBuilder.Remap(MODEL_PATH);
                RemapDressed();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (AssetDatabase.LoadAssetAtPath<Material>(DRESSED) == null) absent.Add($"{DRESSED} (run Tools/World/Build Fort Materials)");
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryRead(parts, out Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }
            var kit = new Dictionary<string, GameObject>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken rock in piece["rocks"])
                {
                    string name = (string)rock["kit"];
                    if (kit.ContainsKey(name)) continue;
                    kit[name] = AssetDatabase.LoadAssetAtPath<GameObject>(ROCK_FOLDER + name + ".prefab");
                    if (kit[name] == null) absent.Add(ROCK_FOLDER + name + ".prefab");
                }
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing kit rock(s): {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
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
                int triangles = 0;
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    triangles += BuildRocks(pieces.Find((string)piece["name"]), (JArray)piece["rocks"], kit);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved)
                    GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces; model {parts.Value<int?>("total")} triangles, " +
                                      $"{facts.Rocks} kit rocks {triangles} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// A piece's kit rocks, each a kit prefab instance under <c>Rocks</c> at the pose the parts file gives (the
        /// piece's frame), with the kit's own material and collider. Not Walkable for the bake: no island on a rock's
        /// top, and the path beside it is cut to the rock's foot. Returns their triangles.
        /// </summary>
        internal static int BuildRocks(Transform piece, JArray rocks, Dictionary<string, GameObject> kit)
        {
            if (rocks.Count == 0) return 0;
            var holder = new GameObject(ROCKS).transform;
            holder.SetParent(piece, false);
            var modifier = holder.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NOT_WALKABLE;
            int triangles = 0;
            for (int i = 0; i < rocks.Count; i++)
            {
                JToken rock = rocks[i];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(kit[(string)rock["kit"]], holder);
                instance.name = $"{(string)rock["kit"]}_{i:00}";
                JToken turn = rock["rotation"];
                instance.transform.localPosition = GuardPostBuilder.Vector(rock["position"]);
                instance.transform.localRotation = new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]);
                instance.transform.localScale = GuardPostBuilder.Vector(rock["scale"]);
                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh != null) triangles += (int)(filter.sharedMesh.GetIndexCount(0) / 3);
            }
            return triangles;
        }

        /// <summary>The model's dressed-stone slot points at the fort's dressed stone.</summary>
        private static void RemapDressed()
        {
            if (!(AssetImporter.GetAtPath(MODEL_PATH) is ModelImporter importer)) return;
            var wanted = AssetDatabase.LoadAssetAtPath<Material>(DRESSED);
            var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), DRESSED_SLOT);
            if (wanted == null || (importer.GetExternalObjectMap().TryGetValue(key, out Object current) && current == wanted)) return;
            importer.AddRemap(key, wanted);
            importer.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp or fort materials. Checked before anything is built.</summary>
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
                        if (material != null && (material.name.StartsWith("M_Camp_") || material.name.StartsWith("M_Fort_"))) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* / M_Fort_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Fort Side Entrance")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab in the scene as the hand-owned <c>Area1_Blockout/FortSideEntrance</c> (on the world's
        /// origin) and removes the graybox <c>WorkshopYard/Hoists</c> it replaces. A root that is already there is
        /// left as it is: it is an instance of the prefab, so a rebuilt prefab reaches it on its own, and a piece
        /// moved, turned or switched off by hand keeps that change. Everything is checked before anything changes;
        /// it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Fort Side Entrance Prefab)");
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out _, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            GameObject blockout = GameObject.Find(BLOCKOUT);
            if (blockout == null) missing.Add(BLOCKOUT);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            Transform root = blockout.transform.Find(ROOT);
            bool placed = root == null;
            if (placed)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, blockout.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else if (PrefabUtility.GetCorrespondingObjectFromSource(root.gameObject) != prefab)
            {
                GameLog.Error(TAG, $"{BLOCKOUT}/{ROOT} is not an instance of {PREFAB_PATH}: delete it to have it placed again; nothing changed.");
                return false;
            }
            GameObject hoists = GameObject.Find(OLD_HOISTS);
            if (hoists != null) Object.DestroyImmediate(hoists);
            EditorSceneManager.MarkSceneDirty(blockout.scene);
            GameLog.Info(TAG, $"Fort side entrance: {(placed ? "placed" : "already there, left as it stands (hand-moved pieces keep their poses)")}" +
                              $"{(hoists != null ? ", the graybox hoists removed" : "")}. Rebake and save; then the ground (paint, scatter, decals).");
            return true;
        }
    }
}
