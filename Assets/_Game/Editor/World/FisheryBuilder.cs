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
    /// The Area 1 docks fishery: the prefab built round the Blender model (<c>Art/Environment/Camp/models/fishery</c>),
    /// the capture of the beach's ground the model is fitted to, and the command that readies the hand-owned objects
    /// round it. The fishery is a set of <b>pieces</b> (the smokehouse, the salting lean-to, the cart shed, each
    /// drying rack, the gutting station, the net racks, the skiffs, the pier, the float...), each one object under
    /// <c>Pieces</c> with its meshes, walk surfaces, colliders, Not Walkable volumes and lights as children: a piece
    /// moved or switched off by hand takes all of them along, and the Hand Edits window keeps the move through a
    /// Sites run. The root's frame is the world's, its origin at the layout's <c>staging-yard</c> on world y 0 (the
    /// quay's deck). Look: <c>Art/Environment/Camp/FISHERY_CONCEPTS.md</c>.
    /// </summary>
    public static class FisheryBuilder
    {
        private const string TAG = "[FisheryBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Fishery/Fishery.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/fishery/";
        private const string MODEL_PATH = MODEL_FOLDER + "Fishery.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "Fishery.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/fishery_ground.json";
        private const string SCRIPT = "build_fishery.py";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string MATERIAL_PREFIX = "M_Camp_";
        internal const string PIECES = "Pieces";
        internal const string SMOKEHOUSE = "Smokehouse";
        internal const string PIER = "Pier";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private static readonly (string name, int count)[] Anchors =
        {
            ("smokeDoor", 4), ("smokeRoom", 5), ("smokeFloorWorldY", 1), ("smokeRidgeWorldY", 1), ("leanto", 5), ("shed", 5), ("keelUpTopWorldY", 1),
            ("waypoint0", 3), ("waypoint1", 3), ("waypoint2", 3), ("pier", 3), ("stage", 4), ("finger", 4), ("head", 4), ("stairFoot", 4),
            ("float", 5), ("boat", 3), ("pierArea", 6),
        };

        // The ground the model is fitted to: the beach and the riverbed under the pier, world x, z.
        private const float GRID_MIN_X = -43f, GRID_MAX_X = 10f, GRID_MIN_Z = 56f, GRID_MAX_Z = 81f, GRID_STEP = 0.5f;

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string YARD = "/Area1_Blockout/StagingYard";
        private const string DOCKS = "/Area1_Blockout/Docks";
        private const string OLD_DECK_PREFIX = "SM_WoodPlatformFloorKit";   // the hand-built kit pier the generated one replaces
        private const string ROUTE = "/NpcPatrolRoutes/DockGuard";
        private static readonly string[] Waypoints = { "WP_0_Shore", "WP_1_WestTip", "WP_2_EastTip" };
        private const float WAYPOINT_LIFT = 0.09f;                          // as they stood over the old deck
        private const string AREA = "/RestrictedAreas/RA_Docks";
        internal const string AREA_BOX = "RA fishery pier";
        private const string OLD_AREA_BOX = "RA pier";

        /// <summary>What the parts file says about where the fishery stands and what the scene needs from it.</summary>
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

        /// <summary>Reads the fishery's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            foreach (string needed in new[] { SMOKEHOUSE, PIER })
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), Anchors = anchors };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Fishery Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// The terrain's heights under the beach and the pier, on a grid in world x, z. Run after sculpting there,
        /// then rerun the model script and rebuild the prefab: every piece stands on this ground.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find(YARD) == null)
            {
                GameLog.Error(TAG, $"Open StartingTown first: no terrain or no {YARD}; nothing written.");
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
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Fishery Prefab.");
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Fishery Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp material stops before saving, so the
        /// prefab (and the scene instance that follows it) is left as it was.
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
                foreach (JToken piece in parts["pieces"]) GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, null);
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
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

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated fishery can stand at the layout's <c>staging-yard</c>: the prefab exists, the parts
        /// file reads, and the layout has the place the model was built for. False, with what is wrong, otherwise
        /// (the tool then builds the graybox yard and the old deck's floors).
        /// </summary>
        internal static bool CanSeat(Vector2 layoutAt, out Facts facts, out string problem)
        {
            facts = default;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Fishery Prefab)";
                return false;
            }
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out facts, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            if (Vector2.Distance(layoutAt, facts.Centre) > POSE_TOLERANCE)
            {
                problem = $"the layout's staging-yard stands at {layoutAt}, the model at {facts.Centre}: change CENTRE in {SCRIPT} and rebuild, or move the layout back";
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

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Fishery")]
        private static void PlaceMenu() => Place(false);

        [MenuItem("Tools/World/Reset Fishery Pier Restricted Area")]
        private static void ResetAreaMenu() => Place(true);

        /// <summary>
        /// Readies the hand-owned objects round the fishery <b>as it stands in the scene</b>: removes the hand-built
        /// kit pier under <c>Docks</c> (the <c>Pier</c> piece replaces it), and drops the Dock Guard's three pier
        /// waypoints onto the new deck (the <c>Pier</c> piece's frame: after moving the pier by hand, run it again).
        /// The pier's box of <c>RestrictedAreas/RA_Docks</c> is hand-owned: <c>RA fishery pier</c> is built from the
        /// script's box only when it does not exist, or when <paramref name="resetArea"/> asks for it, and the old
        /// <c>RA pier</c> box is removed. Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place(bool resetArea = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            GameObject seated = GameObject.Find(YARD), docks = GameObject.Find(DOCKS), route = GameObject.Find(ROUTE), area = GameObject.Find(AREA);
            Transform pier = null;
            if (seated == null) missing.Add(YARD);
            else if (problem == null && (!PrefabUtility.IsPartOfPrefabInstance(seated) || Vector3.Distance(seated.transform.position, facts.Origin) > POSE_TOLERANCE))
                missing.Add($"{YARD} is not the generated fishery at {facts.Origin} (run Tools/World/Build Area 1 Sites first)");
            else
            {
                pier = seated.transform.Find(PIECES + "/" + PIER);
                if (pier == null) missing.Add($"{YARD}/{PIECES}/{PIER}");
            }
            if (docks == null) missing.Add(DOCKS);
            if (area == null) missing.Add(AREA);
            var points = new Transform[Waypoints.Length];
            if (route == null) missing.Add(ROUTE);
            else
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = route.transform.Find(Waypoints[i]);
                    if (points[i] == null) missing.Add($"{ROUTE}/{Waypoints[i]}");
                }
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            int removed = 0;
            for (int i = docks.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = docks.transform.GetChild(i);
                if (!child.name.StartsWith(OLD_DECK_PREFIX)) continue;
                Object.DestroyImmediate(child.gameObject);
                removed++;
            }
            for (int i = 0; i < points.Length; i++)
            {
                float[] at = facts.Anchor($"waypoint{i}");   // in the pier's frame
                points[i].position = pier.TransformPoint(new Vector3(at[0], at[1], at[2])) + Vector3.up * WAYPOINT_LIFT;
                EditorUtility.SetDirty(points[i]);
            }
            bool built = area.transform.Find(AREA_BOX) == null || resetArea;
            if (built) BuildAreaBox(area.transform, facts);
            Transform oldBox = area.transform.Find(OLD_AREA_BOX);
            if (oldBox != null) Object.DestroyImmediate(oldBox.gameObject);
            EditorSceneManager.MarkSceneDirty(area.scene);
            GameLog.Info(TAG, $"Fishery: {removed} old deck piece(s) removed, the Dock Guard's {points.Length} pier waypoints on the new deck, " +
                              (built ? $"{AREA_BOX} built from the script's box" : $"{AREA_BOX} left as it is (hand-owned; Tools/World/Reset Fishery Pier Restricted Area rebuilds it)") +
                              $"{(oldBox != null ? $", the old '{OLD_AREA_BOX}' box removed" : "")}. Rebake and save.");
            return true;
        }

        /// <summary>One more trigger box under the docks' restricted area, over the pier and the float (an area's shape is every box under it).</summary>
        private static void BuildAreaBox(Transform area, Facts facts)
        {
            Transform old = area.Find(AREA_BOX);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            float[] b = facts.Anchor("pierArea");   // min x, max x, min z, max z, bottom, top
            var box = new GameObject(AREA_BOX) { layer = area.gameObject.layer };
            box.transform.SetParent(area, false);
            box.transform.SetPositionAndRotation(new Vector3((b[0] + b[1]) * 0.5f, (b[4] + b[5]) * 0.5f, (b[2] + b[3]) * 0.5f), Quaternion.identity);
            var collider = box.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            Vector3 scale = box.transform.lossyScale;
            collider.size = new Vector3((b[1] - b[0]) / scale.x, (b[5] - b[4]) / scale.y, (b[3] - b[2]) / scale.z);
        }
    }
}
