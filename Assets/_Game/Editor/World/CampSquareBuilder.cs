using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 camp square: the stage with its steps, pillory, chain post and banner, the seven Company flags, the inner
    /// gate with its leaves and guard's corner, the log wall towards the East Court and the goods along it, as one prefab
    /// built round a Blender model (<c>Art/Environment/Camp/models/camp square</c>). Each piece is one object under
    /// <c>Pieces</c> with its meshes, colliders, Not Walkable volumes and lights as children, so a piece moved by hand takes
    /// all of them along. The root stands unturned at the world's origin: a piece's pose in the prefab is its pose in the
    /// scene. The model is fitted to a capture of the ground (<see cref="CaptureGround"/>). Look:
    /// <c>Art/Environment/Camp/SQUARE_CONCEPTS.md</c>; pipeline: <c>Prefabs/World/CampSquare/CLAUDE.md</c>.
    /// </summary>
    public static class CampSquareBuilder
    {
        private const string TAG = "[CampSquareBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/CampSquare/CampSquare.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/camp square/";
        private const string MODEL_PATH = MODEL_FOLDER + "CampSquare.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "CampSquare.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/camp_square_ground.json";
        private const string SCRIPT = "build_camp_square.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string FLAG = MATERIALS + "M_Camp_FlagCloth.mat";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        internal const string PIECES = "Pieces", ROOT = "CampSquare";
        public const int VERSION = 1;

        private const string AREA = "/Area1_Blockout", INNER_FENCE = "/Camp/InnerFence", WALL_RUN = "/Camp/WallRun", STAGE_HOLDER = "/Camp/CampCentre", DECOR = "/Decor";
        private const string STAGE_KIT = "StageKit", GATE_SIDE = "SM_Gate_Side_C", CART = "SM_Cart_02", UNOPENED = "SM_Wall_A (1)", OLD_BARREL = "SM_barrelOpenedA_a1";
        private static readonly Vector2 OldBarrelAt = new Vector2(6.82f, 6.45f);   // stood where the guard's shelter is now
        private const float OLD_BARREL_REACH = 0.6f;

        /// <summary>What Sites used to build where the square stands now, under the area root. The warehouse's flag is not among them.</summary>
        internal static readonly string[] Graybox =
        {
            "InnerGate", "CampCentre/Stage", "CampCentre/Flag_0", "CampCentre/Flag_1", "CampCentre/Flag_2", "CampCentre/Flag_3", "CampCentre/Flag_4",
            "CampCentre/Flag_InnerGate_West", "CampCentre/Flag_InnerGate_East",
        };

        /// <summary>The kit pieces of <c>Camp/WallRun</c> the wall and the goods replace. The cart stays: its load lies on it.</summary>
        private static readonly string[] OldWall =
        {
            "SM_Wall_B", "SM_Wall_B (1)", "SM_Wall_C", "SM_Wall_C (1)", "SM_Wall_C (2)", "SM_Wall_C (3)", "SM_Wall_C (4)",
            "SM_Wall_A", "SM_Wall_A (3)", "SM_Wall_A (4)", "SM_Wall_A (5)", "SM_Wall_A (6)", "SM_Crate_02", "SM_crateLogs", "SM_Barrel_01",
        };

        /// <summary>True while the generated prefab exists: Sites then builds no graybox stage, flags (but the warehouse's) or inner gate.</summary>
        internal static bool Stands => AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) != null;

        /// <summary>True for an object of the replaced graybox or a child of one; <paramref name="path"/> is under the area root, as in the hand edits.</summary>
        internal static bool Replaces(string path) =>
            path != null && Graybox.Any(old => path == old || path.StartsWith(old + "/", System.StringComparison.Ordinal));

        // The ground the model stands on: world x, z of the first sample, samples along each, and the step.
        private const float GRID_X = -12f, GRID_Z = 3f, GRID_STEP = 0.5f;
        private const int GRID_COUNT_X = 57, GRID_COUNT_Z = 63;

        /// <summary>The library's slots this model uses for something else: the cart's sheet, bark, and freshly cut wood.</summary>
        internal static readonly (string slot, string material)[] Slots =
        {
            ("Wh_Tarp", MATERIALS + "M_Camp_Tarp.mat"), ("Wh_Earth", MATERIALS + "M_Camp_BarkSlab.mat"), ("Wh_ShinglePale", MATERIALS + "M_Camp_NewLog.mat"),
        };

        /// <summary>Checks the parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            if (parts == null) { problem = "no parts file"; return false; }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) { problem = $"'version' must be {VERSION}"; return false; }
            if (!GuardPostBuilder.TryReadPieces(parts, out _, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
                foreach (string list in new[] { "goods", "lanterns" })
                    if (piece[list] is JArray { Count: > 0 }) { problem = $"piece '{(string)piece["name"]}': this builder does not build '{list}'"; return false; }
            return true;
        }

        [MenuItem("Tools/World/Capture Camp Square Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// Writes the ground of the square (world heights on a grid) for the Blender script, which fits posts, skirt, wall and
        /// goods to it. Rerun it, then the script and the prefab, after that ground changes. Reads the terrain only.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return Refuse("No active terrain: open StartingTown first");
            var rows = new JArray();
            for (int i = 0; i < GRID_COUNT_X; i++)
            {
                var row = new JArray();
                for (int j = 0; j < GRID_COUNT_Z; j++)
                    row.Add(System.Math.Round(Area1BlockoutBuilder.Ground(terrain, new Vector2(GRID_X + i * GRID_STEP, GRID_Z + j * GRID_STEP)), 3));
                rows.Add(row);
            }
            var data = new JObject
            {
                ["_about"] = "Written by Tools/World/Capture Camp Square Ground: heights[i][j] is the world height of the ground at x = x0 + i * step, " +
                             "z = z0 + j * step. Read by build_camp_square.py.",
                ["x0"] = GRID_X, ["z0"] = GRID_Z, ["step"] = GRID_STEP, ["heights"] = rows,
            };
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(GROUND_PATH)));
            File.WriteAllText(Path.GetFullPath(GROUND_PATH), data.ToString(Newtonsoft.Json.Formatting.None));
            GameLog.Info(TAG, $"Captured the square's ground to {GROUND_PATH}. Run {SCRIPT}, then Tools/World/Build Camp Square Prefab.");
            return true;
        }

        [MenuItem("Tools/World/Build Camp Square Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. Anything missing or malformed stops before saving, so the
        /// prefab is left as it was. Touches no scene.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");
            var flag = AssetDatabase.LoadAssetAtPath<Material>(FLAG);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            if (flag == null || dayNight == null) return Refuse($"Missing: {(flag == null ? FLAG : DAY_NIGHT)}");

            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            CampGatesBuilder.Remap(MODEL_PATH, Slots);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null) return Refuse($"{MODEL_PATH} did not import");

            var root = new GameObject(ROOT);
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                string wrong = GroundworksBuilder.ModelProblem(source.transform, parts, MODEL_PATH);
                if (wrong != null) return Refuse(wrong);
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, null, dayNight, null, flag);
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = Path.GetDirectoryName(PREFAB_PATH);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (!saved) return Refuse($"Could not save {PREFAB_PATH}");
                GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/World/Place Area 1 Camp Square")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab in the scene as the hand-owned <c>Area1_Blockout/CampSquare</c> (on the world's origin) and removes
        /// what it replaces: the graybox of Sites (<see cref="Graybox"/>) and, the first time only, the kit deck, gate posts,
        /// log wall, crates and barrels placed by hand there. A root that is already there is left as it is: it is an instance
        /// of the prefab, so a rebuilt prefab reaches it on its own, and a piece moved by hand keeps that change. Everything is
        /// checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) return Refuse($"{PREFAB_PATH} is missing (run Tools/World/Build Camp Square Prefab)");
            GameObject area = GameObject.Find(AREA), wallRun = GameObject.Find(WALL_RUN);
            if (area == null || wallRun == null) return Refuse($"Open StartingTown first: no {(area == null ? AREA : WALL_RUN)}");

            Transform root = area.transform.Find(ROOT);
            bool stood = root == null;
            if (stood && wallRun.transform.Find(UNOPENED) != null)
                return Refuse($"{WALL_RUN}/{UNOPENED} still closes the East Court's gateway (run Tools/World/Place Area 1 East Court)");

            int removed = 0;
            foreach (string path in Graybox) removed += Remove(area.transform.Find(path));
            if (stood)
            {
                GameObject stage = GameObject.Find(STAGE_HOLDER), fence = GameObject.Find(INNER_FENCE), decor = GameObject.Find(DECOR);
                if (stage != null) removed += Remove(stage.transform.Find(STAGE_KIT));
                if (fence != null)
                    foreach (Transform side in fence.transform.Cast<Transform>().Where(t => t.name == GATE_SIDE).ToList()) removed += Remove(side);
                foreach (string name in OldWall) removed += Remove(wallRun.transform.Find(name));
                if (decor != null)
                    foreach (Transform barrel in decor.transform.Cast<Transform>().Where(IsOldBarrel).ToList()) removed += Remove(barrel);
                foreach (GameObject holder in new[] { stage, fence })
                    if (holder != null && holder.transform.childCount == 0) Object.DestroyImmediate(holder);
                if (wallRun.transform.Find(CART) == null) GameLog.Warn(TAG, $"{WALL_RUN}/{CART} not found: CartCover, its load, hangs over nothing.");

                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, area.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            }
            if (stood || removed > 0) EditorSceneManager.MarkSceneDirty(area.scene);
            GameLog.Info(TAG, $"Camp square: {removed} replaced objects removed, {AREA}/{ROOT} {(stood ? "stood" : "left where it stands")}. " +
                              "Run Place Area 1 Camp Marks, rebake, then the ground (paint, scatter, decals), and save.");
            return true;
        }

        private static bool IsOldBarrel(Transform t) =>
            t.name == OLD_BARREL && Vector2.Distance(new Vector2(t.position.x, t.position.z), OldBarrelAt) < OLD_BARREL_REACH;

        private static int Remove(Transform old)
        {
            if (old == null) return 0;
            Object.DestroyImmediate(old.gameObject);
            return 1;
        }

        /// <summary>Logs why nothing was done. Null, which Unity also reads as false for the command that returns a bool.</summary>
        private static GameObject Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return null;
        }
    }
}
