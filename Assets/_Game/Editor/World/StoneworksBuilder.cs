using System.Collections.Generic;
using System.IO;
using Game.AI;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 Stoneworks yard inside the quarry opening: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/stoneworks</c>). The yard is a set of <b>pieces</b> (the masons' lodge, the
    /// sharpening lean-to, each stack of blocks, the saw, the loading bank, the derrick, each hut, the fire corner,
    /// the weighing beam, the tool store, the tally hut and board, the ox pen's rails, shelter, store and trough...),
    /// each one object under <c>Pieces</c> with its meshes, walk surfaces, colliders, Not Walkable volumes, lights
    /// and bed as children: a piece moved or switched off by hand takes all of them along, and the Hand Edits window
    /// keeps the move through a Sites run. The root's frame is the world's, its origin at the layout's
    /// <c>stone-lodge</c> on world y 0. Look: <c>Art/Environment/Camp/STONEWORKS_CONCEPTS.md</c>.
    /// </summary>
    public static class StoneworksBuilder
    {
        private const string TAG = "[StoneworksBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Stoneworks/Stoneworks.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/stoneworks/";
        private const string MODEL_PATH = MODEL_FOLDER + "Stoneworks.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "Stoneworks.json";
        private const string SCRIPT = "build_stoneworks.py";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab";
        internal const string BED = "FloorBed";
        internal const string PIECES = "Pieces";
        internal const string LODGE = "Lodge";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private static readonly string[] MaterialPrefixes = { "M_Camp_", "M_Fort_", InteriorKitBuilder.MATERIAL_PREFIX };

        /// <summary>
        /// The library's slots this model uses for something else: the pale shingle slot is the dressed stone the
        /// yard cuts for the fort, the cloth slot is straw. Every other slot is the warehouse's.
        /// </summary>
        internal static readonly (string slot, string material)[] Slots =
        {
            ("Wh_ShinglePale", "Assets/_Game/Art/Environment/Fort/Materials/M_Fort_DressedNew.mat"),
            ("Wh_Tarp", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Straw.mat"),
        };

        private static readonly (string name, int count)[] Anchors =
        {
            ("lodgeDoorWest", 4), ("lodgeDoorBay", 4), ("lodgeRoom", 5), ("lodgeRidgeWorldY", 1), ("pen", 5), ("ox0", 2), ("ox1", 2),
        };

        /// <summary>What the parts file says about where the yard stands.</summary>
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

        /// <summary>Reads the yard's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            if (!seen.Contains(LODGE))
            {
                problem = $"no piece '{LODGE}'";
                return false;
            }
            foreach (JToken piece in parts["pieces"])
            {
                if (!(piece["beds"] is JArray beds))
                {
                    problem = $"piece '{piece["name"]}' has no 'beds'";
                    return false;
                }
                foreach (JToken bed in beds)
                {
                    if (bed is JObject && bed["position"] is JArray at && at.Count == 3 && GuardPostBuilder.AllNumbers(at) && GuardPostBuilder.IsNumber(bed["yaw"])) continue;
                    problem = $"a bed of piece '{piece["name"]}' must have 'position' [x, y, z] and 'yaw'";
                    return false;
                }
            }
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), Anchors = anchors };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Stoneworks Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp or fort material stops before saving, so
        /// the prefab (and the scene instance that follows it) is left as it was.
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
                Remap();
                SiteInteriors.RemapInside(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var bed = AssetDatabase.LoadAssetAtPath<GameObject>(BED_PATH);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (bed == null) absent.Add(BED_PATH);
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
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

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                int beds = 0;
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken point in piece["beds"])
                    {
                        // The game's floor bed: a place to sleep with no solid collider, out of the bake by its own modifier.
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(bed, holder);
                        instance.name = BED;
                        instance.transform.localPosition = GuardPostBuilder.Vector(point["position"]);
                        instance.transform.localRotation = Quaternion.Euler(0f, (float)point["yaw"], 0f);
                        beds++;
                    }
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
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {beds} beds, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The model's materials (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/>.</summary>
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
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
            {
                if (pair.Key.type != typeof(Material) || pair.Value == null) continue;
                Object wanted = own.TryGetValue(pair.Key.name, out Material mine) ? mine : pair.Value;
                if (have.TryGetValue(pair.Key, out Object current) && current == wanted) continue;
                target.AddRemap(pair.Key, wanted);
                changed = true;
            }
            if (changed) target.SaveAndReimport();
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
                        if (material != null && System.Array.Exists(MaterialPrefixes, prefix => material.name.StartsWith(prefix))) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to {string.Join("* / ", MaterialPrefixes)}* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated yard can stand at the layout's <c>stone-lodge</c>: the prefab exists, the parts file
        /// reads, and the layout has the place the model was built for. False, with what is wrong, otherwise (the
        /// tool then builds the graybox yard).
        /// </summary>
        internal static bool CanSeat(Vector2 layoutAt, out Facts facts, out string problem)
        {
            facts = default;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Stoneworks Prefab)";
                return false;
            }
            // The prefab outlives what it was built from: without the model or a material it would stand as
            // colliders with nothing drawn, so the graybox yard is built instead.
            var absent = new List<string>();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH) == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            if (absent.Count > 0)
            {
                problem = $"missing: {string.Join(", ", absent)}";
                return false;
            }
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out facts, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            if (Vector2.Distance(layoutAt, facts.Centre) > POSE_TOLERANCE)
            {
                problem = $"the layout's stone-lodge stands at {layoutAt}, the model at {facts.Centre}: change CENTRE in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands a prefab instance where the model was built for. Called again after the saved hand edits are
        /// applied: the root's pose comes from the parts file, never from an edit saved for the old graybox yard
        /// (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, Facts facts) => root.SetPositionAndRotation(facts.Origin, Quaternion.identity);

        /// <summary>The masons who sleep in the row (spec-camp-worker-roster): the hut piece and the worker's scene object.</summary>
        internal static readonly (string hut, string worker)[] Masons =
        {
            ("Hut_0", "CampWorker_Quarry4"),
            ("Hut_1", "CampWorker_Quarry5"),
        };

        // Beside the pallet's -X side, facing it, and where a sleeper's root lies: the poses every floor bed slept in uses.
        private static readonly Vector3 ApproachAt = new Vector3(-0.95f, 0.03f, 0f);
        /// <summary>A sleeper's root under a floor bed (its mattress top is 0.13 m up; the sleep clip lies 0.94 m over the root).</summary>
        internal static readonly Vector3 FloorSleepAt = new Vector3(0.2f, -0.82f, 0f);

        /// <summary>
        /// Gives each mason his hut's floor bed: the two points an NPC needs on it, and the bed of the Sleep blocks in
        /// his routine. A Sites run replaces the whole yard and with it the beds the routines pointed at, so it calls
        /// this for the yard it leaves in the scene (never for a comparison build, whose beds are thrown away).
        /// </summary>
        internal static void SettleMasons(Transform root)
        {
            var routines = Object.FindObjectsByType<NpcRoutine>(FindObjectsInactive.Include);
            foreach ((string hut, string worker) in Masons)
            {
                Transform place = root.Find($"{PIECES}/{hut}/{BED}");
                NpcRoutine routine = System.Array.Find(routines, r => r.name == worker && r.gameObject.scene == root.gameObject.scene);
                if (place == null || !place.TryGetComponent(out Bed bed) || routine == null)
                {
                    GameLog.Warn(TAG, $"{worker} has no bed: {(routine == null ? "he is not in the scene" : $"no {PIECES}/{hut}/{BED}")}.");
                    continue;
                }
                var points = new SerializedObject(bed);
                points.FindProperty("_npcApproach").objectReferenceValue = Point(place, "NpcApproach", ApproachAt, 90f);
                points.FindProperty("_npcSleepAnchor").objectReferenceValue = Point(place, "NpcSleepAnchor", FloorSleepAt, 270f);
                points.ApplyModifiedPropertiesWithoutUndo();

                var day = new SerializedObject(routine);
                SerializedProperty blocks = day.FindProperty("_blocks");
                for (int i = 0; i < blocks.arraySize; i++)
                {
                    SerializedProperty block = blocks.GetArrayElementAtIndex(i);
                    if (block.FindPropertyRelative("activity").intValue == (int)NpcActivity.Sleep)
                        block.FindPropertyRelative("bed").objectReferenceValue = bed;
                }
                day.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>The bed's child of that name, added at the pose when missing (a point moved by hand keeps its place).</summary>
        private static Transform Point(Transform bed, string name, Vector3 at, float yaw)
        {
            Transform point = bed.Find(name);
            if (point != null) return point;
            point = new GameObject(name).transform;
            point.SetParent(bed, false);
            point.localPosition = at;
            point.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return point;
        }
    }
}
