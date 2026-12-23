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
    /// The rock face on the fort's west bank, round the keep's podium and the underkeep's archway: kit rocks only, in four
    /// groups, where <c>west_cliff.py</c> (beside the fort walls' model script) says. The place command stands them in the
    /// scene as the <b>hand-owned</b> <c>Area1_Blockout/FortWestCliff</c>: no tool run replaces it. It stays an instance of the
    /// prefab: a rock or a group moved by hand stays moved, every other rock follows the plan when the prefab is built again. The rocks are built as the side entrance's (<see cref="FortSideEntranceBuilder.BuildRocks"/>).
    /// </summary>
    public static class FortWestCliffBuilder
    {
        private const string TAG = "[FortWestCliffBuilder]";
        public const string PARTS_PATH = "Assets/_Game/Art/Environment/Fort/models/fort walls/FortWestCliff.json";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/FortWalls/FortWestCliff.prefab";
        private const string SCRIPT = "west_cliff.py";
        private const string BLOCKOUT = "/Area1_Blockout";
        internal const string ROOT = "FortWestCliff";
        public const string PIECES = "Pieces";
        internal const int VERSION = 1;

        /// <summary>Checks the parts file. False, with what is wrong, on anything missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            problem = null;
            if (parts == null) problem = $"missing or not JSON (run {SCRIPT})";
            else if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) problem = $"version must be {VERSION}";
            else if (!(parts["pieces"] is JArray pieces) || pieces.Count == 0) problem = "no list 'pieces'";
            else
                foreach (JToken token in pieces)
                {
                    if (!(token is JObject piece) || !IsText(piece["name"]) || !IsVector(piece["position"]) || !(piece["rocks"] is JArray rocks) || rocks.Count == 0)
                    {
                        problem = "every 'pieces' entry needs name, position [x, y, z] and a list rocks with one rock or more";
                        break;
                    }
                    foreach (JToken inner in rocks)
                        if (!(inner is JObject rock) || !IsText(rock["kit"]) || !IsVector(rock["position"]) || !IsVector(rock["scale"])
                            || !(rock["rotation"] is JArray turn) || turn.Count != 4 || !GuardPostBuilder.AllNumbers(turn))
                            problem = $"piece '{piece["name"]}': every rock needs kit, position [x, y, z], rotation [x, y, z, w] and scale [x, y, z]";
                }
            return problem == null;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String && ((string)token).Length > 0;

        private static bool IsVector(JToken token) => token is JArray array && array.Count == 3 && GuardPostBuilder.AllNumbers(array);

        [MenuItem("Tools/World/Build Fort West Cliff Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>Rebuilds the prefab from the rock plan. A bad plan or a missing kit rock leaves the prefab as it was.</summary>
        internal static GameObject Build()
        {
            if (Busy()) return null;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem}; {PREFAB_PATH} left as it was.");
                return null;
            }
            var kit = new Dictionary<string, GameObject>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken rock in piece["rocks"])
                {
                    string name = (string)rock["kit"];
                    if (!kit.ContainsKey(name)) kit[name] = AssetDatabase.LoadAssetAtPath<GameObject>(FortSideEntranceBuilder.ROCK_FOLDER + name + ".prefab");
                    if (kit[name] != null) continue;
                    GameLog.Error(TAG, $"Missing kit rock {FortSideEntranceBuilder.ROCK_FOLDER}{name}.prefab; {PREFAB_PATH} left as it was.");
                    return null;
                }

            var root = new GameObject(ROOT);
            try
            {
                Transform pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                int triangles = 0;
                foreach (JToken piece in parts["pieces"])
                {
                    Transform holder = new GameObject((string)piece["name"]).transform;
                    holder.SetParent(pieces, false);
                    holder.localPosition = GuardPostBuilder.Vector(piece["position"]);
                    triangles += FortSideEntranceBuilder.BuildRocks(holder, (JArray)piece["rocks"], kit);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(PREFAB_PATH));
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({parts.Value<int?>("rockCount")} kit rocks, {triangles} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/World/Place Area 1 Fort West Cliff")]
        private static void PlaceMenu() => Place();

        /// <summary>Stands the rock face in the scene on the world's origin. One already there is hand-owned and left as it stands. Never saves, never bakes.</summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            GameObject blockout = GameObject.Find(BLOCKOUT);
            if (prefab == null || blockout == null)
            {
                GameLog.Error(TAG, $"Missing: {(prefab == null ? PREFAB_PATH + " (run Tools/World/Build Fort West Cliff Prefab)" : BLOCKOUT + " (open StartingTown)")}; nothing changed.");
                return false;
            }
            bool placed = blockout.transform.Find(ROOT) == null;
            if (placed)
            {
                Transform root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, blockout.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                EditorSceneManager.MarkSceneDirty(blockout.scene);
            }
            GameLog.Info(TAG, $"Fort west cliff: {(placed ? "placed. Rebake and save; then the ground (paint, scatter, decals)." : "already there, not touched (rocks moved by hand keep their poses, the others follow the prefab).")}");
            return true;
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null) return false;
            GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
            return true;
        }
    }
}
