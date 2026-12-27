using System.Collections.Generic;
using System.IO;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The timber on the edges of the camp's ground shapes (<see cref="CampRelief"/>): the prefab built round the Blender
    /// model (<c>Art/Environment/Camp/models/groundworks</c>) and the command that stands it in the hand-owned
    /// <c>TentCamp</c>. Pieces are named after their district (today the East Court's sunk square: linings, corner cribs,
    /// stairs), each with its meshes, colliders and Not Walkable volumes. The model script reads the ground shapes itself,
    /// so the timber fits them; the root stands unturned at the world's origin. Contract: <c>Prefabs/World/Groundworks/CLAUDE.md</c>.
    /// </summary>
    public static class GroundworksBuilder
    {
        private const string TAG = "[GroundworksBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Groundworks/Groundworks.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/groundworks/";
        private const string MODEL_PATH = MODEL_FOLDER + "Groundworks.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "Groundworks.json";
        private const string SCRIPT = "build_groundworks.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        internal const string PIECES = "Pieces";
        internal const string PARENT = "/Area1_Blockout/TentCamp", ROOT = "Groundworks";
        public const int VERSION = 1;

        /// <summary>The library's wood slots, as in the huts.</summary>
        private static readonly (string slot, string material)[] SlotMaterials = { ("Wh_Wood", "M_Camp_HutShell"), ("Wh_Frame", "M_Camp_HutShellDark") };

        /// <summary>Round logs take the frame wood of their piece's district, whatever slot the script modelled them on.</summary>
        public const string LOGS = "Logs";

        /// <summary>Checks the parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            if (parts == null) { problem = "no parts file"; return false; }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) { problem = $"'version' must be {VERSION}"; return false; }
            if (!(parts["stairs"] is JArray stairs)) { problem = "no list 'stairs'"; return false; }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> pieces, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
                foreach (string list in new[] { "goods", "lights", "lanterns" })
                    if (piece[list] is JArray { Count: > 0 }) { problem = $"piece '{(string)piece["name"]}': this builder does not build '{list}'"; return false; }
            foreach (JToken token in stairs)
                if (!(token is JObject stair) || stair["piece"]?.Type != JTokenType.String || !pieces.Contains((string)stair["piece"])
                    || !GuardPostBuilder.IsNumber(stair["width"]) || !GuardPostBuilder.IsNumber(stair["rise"]) || !GuardPostBuilder.IsNumber(stair["run"]))
                {
                    problem = "every 'stairs' entry needs an existing piece, width, rise and run";
                    return false;
                }
            problem = null;
            return true;
        }

        [MenuItem("Tools/World/Build Groundworks Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. Anything missing or malformed stops before saving, so the
        /// prefab (and the scene instance that follows it) is left as it was. No scene object may point into the prefab: a rebuild renumbers it.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");
            foreach (JToken piece in parts["pieces"])
                if (DistrictWoods.OfPiece((string)piece["name"]) == null) return Refuse($"{PARTS_PATH}: piece '{(string)piece["name"]}' does not begin with a district (DistrictWoods.OfPiece)");

            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            GuardPostBuilder.Remap(MODEL_PATH);
            RemapWood(MODEL_PATH);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null) return Refuse($"{MODEL_PATH} did not import");

            var root = new GameObject(ROOT);
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                string wrong = ModelProblem(source.transform, parts, MODEL_PATH);
                if (wrong != null) return Refuse(wrong);
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, null, null, null, null);   // no lantern, light or banner
                    Transform built = pieces.Find((string)piece["name"]), round = built.Find(LOGS);
                    string district = DistrictWoods.OfPiece(built.name);
                    DistrictWoods.Dress(built, district);
                    if (round == null) continue;
                    var renderer = round.GetComponent<MeshRenderer>();
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++) materials[i] = DistrictWoods.Load(DistrictWoods.For(district, DistrictWoods.FRAME));
                    renderer.sharedMaterials = materials;
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = Path.GetDirectoryName(PREFAB_PATH);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits($"{PARENT}/{ROOT}");
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (!saved) return Refuse($"Could not save {PREFAB_PATH}");
                FightPitBuilder.Restore(edits, $"{PARENT}/{ROOT}");
                GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Sets the library's two wood slots of a model to the common hut wood.</summary>
        internal static void RemapWood(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string material) in SlotMaterials)
            {
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (wanted == null || (have.TryGetValue(key, out Object current) && current == wanted)) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>The first mesh the parts file names that the model lacks or that is not on a camp material, or null.</summary>
        internal static string ModelProblem(Transform model, JObject parts, string modelPath)
        {
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer)) return $"'{modelPath}' has no object '{name}'";
                    foreach (Material material in renderer.sharedMaterials)
                        if (material == null || !SiteInteriors.IsCampOrKit(material.name)) return $"'{name}' has a material that is not a camp material";
                }
            return null;
        }

        [MenuItem("Tools/World/Place Area 1 Groundworks")]
        private static void PlaceMenu() => Place();

        /// <summary>Stands the prefab under <see cref="PARENT"/> when it is not there yet; an instance already there is left as it is. Never saves, never bakes.</summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) return Refuse($"{PREFAB_PATH} is missing (run Tools/World/Build Groundworks Prefab)");
            GameObject parent = GameObject.Find(PARENT);
            if (parent == null) return Refuse($"Open StartingTown first: no {PARENT}");
            if (parent.transform.Find(ROOT) != null)
            {
                GameLog.Info(TAG, $"{PARENT}/{ROOT} already stands; left as it is.");
                return true;
            }
            if (!CampRelief.IsDug(Terrain.activeTerrain, out string problem)) return Refuse(problem);
            Transform root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform)).transform;
            root.name = ROOT;
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            EditorSceneManager.MarkSceneDirty(parent.scene);
            GameLog.Info(TAG, $"{PARENT}/{ROOT} placed. Rebake, then the ground (paint, scatter, decals), and save.");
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
