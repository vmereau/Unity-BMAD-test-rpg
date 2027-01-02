using System.Collections.Generic;
using System.IO;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The structures of the mountain pass west of the valley (spec-area-1-design-mountain-pass): the Company's stone bridge and its gate,
    /// the natural rock arch and the broken ledge that lead to the ruins (<see cref="PassRuinsBuilder"/>) and the road's dry stone walls. The prefab is built
    /// from the Blender model (<c>Art/Environment/Pass/models</c>), and the place command stands it as the scene root <c>MountainPass</c> and
    /// opens the terrain where the parts file lists <c>holes</c> (none today). The root and its pieces are unturned, the root at the world's origin. Contract:
    /// <c>Prefabs/World/MountainPass/CLAUDE.md</c>.
    /// </summary>
    public static class MountainPassBuilder
    {
        private const string TAG = "[MountainPassBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/MountainPass/MountainPass.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Pass/models/";
        private const string MODEL_PATH = MODEL_FOLDER + "MountainPass.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "MountainPass.json";
        private const string SCRIPT = "build_mountain_pass.py";
        private const string FORT = "Assets/_Game/Art/Environment/Fort/Materials/", CAVE = "Assets/_Game/Art/Environment/Cave/Materials/", CAMP = "Assets/_Game/Art/Environment/Camp/Materials/",
                             PASS = "Assets/_Game/Art/Environment/Pass/Materials/";
        internal const string ROOT = "MountainPass", PIECES = "Pieces";
        /// <summary>The part of a piece that is only met, never seen: closed boxes and ramps, one mesh collider.</summary>
        private const string SOLID = "Solid";
        public const int VERSION = 1;

        /// <summary>The model's slots and the materials they wear. The two rocks are the pass's own; the others belong to the fort, the cave and the camp.</summary>
        internal static readonly (string slot, string material)[] SlotMaterials =
        {
            ("Ps_Masonry", FORT + "M_Fort_Masonry.mat"), ("Ps_Dressed", FORT + "M_Fort_Dressed.mat"), ("Ps_Ancient", FORT + "M_Fort_Ancient.mat"),
            ("Ps_Worn", FORT + "M_Fort_AncientWorn.mat"), ("Ps_Cracked", FORT + "M_Fort_DungeonStone.mat"), ("Ps_Cut", CAVE + "M_Cave_CutStone.mat"),
            ("Ps_Dark", FORT + "M_Fort_Dark.mat"), ("Ps_Rubble", CAMP + "M_Camp_Rubble.mat"), ("Ps_Wood", CAMP + "M_Camp_HutShell.mat"),
            ("Ps_Frame", CAMP + "M_Camp_HutShellDark.mat"), ("Ps_Iron", CAMP + "M_Camp_Iron.mat"),
            ("Ps_Rock", PASS + "M_Pass_Rock.mat"), ("Ps_RockFresh", PASS + "M_Pass_RockFresh.mat"),
        };

        // ------------------------------------------------------------------------------------ parts file

        /// <summary>Checks the parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            if (parts == null) { problem = "no parts file"; return false; }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) { problem = $"'version' must be {VERSION}"; return false; }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> pieces, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
                foreach (string list in new[] { "goods", "lights", "lanterns" })
                    if (piece[list] is JArray { Count: > 0 }) { problem = $"piece '{(string)piece["name"]}': this builder does not build '{list}'"; return false; }
            if (!TryReadHoles(parts, out problem)) return false;
            if (!(parts["leaves"] is JArray { Count: > 0 } leaves)) { problem = "no list 'leaves'"; return false; }
            foreach (JToken token in leaves)
                if (!(token is JObject leaf) || !IsText(leaf["piece"]) || !pieces.Contains((string)leaf["piece"]) || !IsText(leaf["name"]) || !IsText(leaf["object"])
                    || !IsNumbers(leaf["hinge"], 3) || !GuardPostBuilder.IsNumber(leaf["closedYaw"]) || !GuardPostBuilder.IsNumber(leaf["openYaw"])
                    || !(leaf["collider"] is JObject box) || !IsNumbers(box["centre"], 3) || !IsNumbers(box["size"], 3) || !IsNumbers(box["euler"], 3))
                {
                    problem = "every 'leaves' entry needs an existing piece, name, object, hinge, closedYaw, openYaw and a collider with centre, size and euler";
                    return false;
                }
            problem = null;
            return true;
        }

        private static bool TryReadHoles(JObject parts, out string problem)
        {
            problem = "no list 'holes'";
            if (!(parts["holes"] is JArray holes)) return false;
            problem = "every 'holes' entry needs x and z from, x and z to and the height a bake sinks it to";
            foreach (JToken hole in holes)
                if (!IsNumbers(hole, 5)) return false;
            problem = null;
            return true;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String;

        private static bool IsNumbers(JToken token, int count)
        {
            if (!(token is JArray list) || list.Count != count) return false;
            foreach (JToken value in list)
                if (!GuardPostBuilder.IsNumber(value)) return false;
            return true;
        }

        // ------------------------------------------------------------------------------------ prefab

        [MenuItem("Tools/World/Build Mountain Pass Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. Anything missing or malformed stops before saving, so the prefab (and the
        /// scene instance that follows it) is left as it was. A rebuild renumbers the prefab: run what points into it again after
        /// (<c>PassOpeningPlacer</c>: gates and loose rock).
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");

            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            string absent = Remap(MODEL_PATH, SlotMaterials);
            if (absent != null) return Refuse($"{absent} is missing");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null) return Refuse($"{MODEL_PATH} did not import");

            var root = new GameObject(ROOT);
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                string wrong = ModelProblem(source.transform, parts);
                if (wrong != null) return Refuse(wrong);
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, null, null, null, null);   // no lantern, light or banner
                    Transform solid = pieces.Find((string)piece["name"]).Find(SOLID);
                    if (solid != null) MakeCollider(solid.gameObject);
                }
                foreach (JToken leaf in parts["leaves"]) BuildLeaf(pieces.Find((string)leaf["piece"]), source.transform, leaf);
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = Path.GetDirectoryName(PREFAB_PATH);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits($"/{ROOT}");
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (!saved) return Refuse($"Could not save {PREFAB_PATH}");
                FightPitBuilder.Restore(edits, $"/{ROOT}");
                GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {((JArray)parts["leaves"]).Count} leaves, {parts.Value<int?>("total")} triangles)");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Turns a piece's body from a drawn mesh into its collider.</summary>
        internal static void MakeCollider(GameObject solid)
        {
            var filter = solid.GetComponent<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            Object.DestroyImmediate(solid.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(filter);
            solid.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>
        /// A gate's leaf under its piece, shut and unturned, its pivot on its hinge: turning it by <c>openYaw</c> opens it. No bake sees it
        /// (a shut leaf would cut the road for everybody for good).
        /// </summary>
        private static void BuildLeaf(Transform piece, Transform model, JToken leaf)
        {
            Transform mesh = model.Find((string)leaf["object"]);
            mesh.SetParent(piece, false);
            mesh.name = (string)leaf["name"];
            mesh.SetPositionAndRotation(GuardPostBuilder.Vector(leaf["hinge"]), Quaternion.Euler(0f, (float)leaf["closedYaw"], 0f));
            mesh.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            JToken box = leaf["collider"];
            var body = new GameObject("Body").transform;   // the boards run across the world's axes: a child turns the box with them
            body.SetParent(mesh, false);
            body.localPosition = GuardPostBuilder.Vector(box["centre"]);
            body.localRotation = Quaternion.Euler(GuardPostBuilder.Vector(box["euler"]));
            body.gameObject.AddComponent<BoxCollider>().size = GuardPostBuilder.Vector(box["size"]);
        }

        /// <summary>Puts the materials on the model's slots. The path of the first material that does not exist, or null.</summary>
        internal static string Remap(string modelPath, IEnumerable<(string slot, string path)> slots)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer)) return modelPath;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string path) in slots)
            {
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (wanted == null) return path;
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (have.TryGetValue(key, out Object current) && current == wanted) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
            return null;
        }

        /// <summary>The first mesh the parts file names that the model lacks or that wears a material of the FBX's own, or null.</summary>
        private static string ModelProblem(Transform model, JObject parts)
        {
            var names = new List<string>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"]) names.Add((string)mesh["object"]);
            foreach (JToken leaf in parts["leaves"]) names.Add((string)leaf["object"]);
            foreach (string name in names)
            {
                Transform part = model.Find(name);
                if (part == null || !part.TryGetComponent(out MeshRenderer renderer)) return $"'{MODEL_PATH}' has no object '{name}' (run {SCRIPT})";
                foreach (Material material in renderer.sharedMaterials)
                    if (material == null || AssetDatabase.GetAssetPath(material) == MODEL_PATH) return $"'{name}' has a slot without a material here (SlotMaterials)";
            }
            return null;
        }

        // ------------------------------------------------------------------------------------ terrain holes

        /// <summary>
        /// Opens the parts file's holes (none today) in a holes array a terrain run is about to write for <c>Terrain_MountainPass</c>. False, with
        /// nothing changed, when the parts file is missing or malformed: the ground then stays solid until the place command runs.
        /// </summary>
        public static bool CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return false;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (run {SCRIPT}); the pass's holes are not cut.");
                return false;
            }
            FortKeepBuilder.Open(holes, terrainMin, size, (JArray)parts["holes"]);
            return true;
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Mountain Pass")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab as the scene root <see cref="ROOT"/> beside the pass's terrain when it is not there yet, and opens the terrain
        /// where the parts file lists holes, on every run (a run of <c>Build Mountain Pass Ground</c> fills it again). Never saves, never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) return Refuse($"{PREFAB_PATH} is missing (run Tools/World/Build Mountain Pass Prefab)");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            Terrain terrain = Area1Terrain.Pass;
            if (terrain == null) return Refuse($"Open StartingTown first: no {Area1Terrain.PASS} (Tools/World/Build Mountain Pass Ground makes it)");
            var holes = (JArray)parts["holes"];
            if (!FortKeepBuilder.HolesFit(terrain, holes, SCRIPT, out problem)) return Refuse(problem);

            GameObject standing = GameObject.Find($"/{ROOT}");
            if (standing == null)
            {
                Transform root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            }
            else if (standing.transform.position != Vector3.zero || standing.transform.rotation != Quaternion.identity)
                GameLog.Warn(TAG, $"{ROOT} does not stand at the world's origin, unturned: it no longer fits the ground.");
            (int opened, int sunk) = FortKeepBuilder.CutSceneHoles(terrain, holes);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            GameLog.Info(TAG, $"{ROOT} {(standing == null ? "placed" : "already stands, left as it is")}; {opened} terrain cell(s) opened, {sunk} corner(s) sunk. Rebake and save.");
            return true;
        }

        /// <summary>Logs why nothing was done. Null, which Unity also reads as false for the command that returns a bool.</summary>
        private static GameObject Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return null;
        }
    }
}
