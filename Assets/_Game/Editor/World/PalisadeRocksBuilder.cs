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
    /// The outcrops bedded in the steep banks under the palisades: Medieval Docks rocks in groups, from
    /// <see cref="FILE"/>, as one prefab. The place command stands it in the scene as the <b>hand-owned</b>
    /// <c>Environment/Rocks/PalisadeBanks</c>, which no tool replaces: a rock moved by hand stays moved, the others follow
    /// the plan when the prefab is built again. The earth and the skin of the banks are <see cref="PalisadeFootBuilder"/>'s.
    /// </summary>
    public static class PalisadeRocksBuilder
    {
        private const string TAG = "[PalisadeRocksBuilder]";
        public const string FILE = "docs/World/Areas/area-001/palisade-rocks.json";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/PalisadeBanks/PalisadeBankRocks.prefab";
        private const string KIT = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/";
        private const string HOLDER = "/Environment/Rocks";
        internal const string ROOT = "PalisadeBanks";
        private const int VERSION = 1, NOT_WALKABLE = 1;

        /// <summary>Checks the plan. False, with what is wrong, on anything missing or malformed.</summary>
        public static bool TryRead(JObject plan, out string problem)
        {
            problem = null;
            if (plan == null) { problem = "missing or not JSON"; return false; }
            if (!GuardPostBuilder.IsNumber(plan["version"]) || (int)plan["version"] != VERSION) { problem = $"version must be {VERSION}"; return false; }
            if (!IsList(plan["bedding"], 3)) { problem = "bedding must be [x, y, z], the way up out of the rock's beds"; return false; }
            if (!(plan["groups"] is JArray groups) || groups.Count == 0) { problem = "no list 'groups'"; return false; }
            var names = new HashSet<string>();
            foreach (JToken token in groups)
            {
                if (!(token is JObject group) || !(group["rocks"] is JArray rocks) || rocks.Count == 0 || string.IsNullOrEmpty((string)group["name"]) || !names.Add((string)group["name"]))
                {
                    problem = "every group needs a name of its own and one rock or more";
                    return false;
                }
                foreach (JToken rock in rocks)
                    if (string.IsNullOrEmpty((string)rock["kit"]) || !IsList(rock["centre"], 3) || !IsList(rock["lean"], 2)
                        || !GuardPostBuilder.IsNumber(rock["yaw"]) || !GuardPostBuilder.IsNumber(rock["scale"]) || (float)rock["scale"] <= 0f)
                    {
                        problem = $"group '{group["name"]}': every rock needs kit, centre [x, y, z], yaw, lean [x, z] and a scale above 0";
                        return false;
                    }
            }
            return true;
        }

        private static bool IsList(JToken token, int count) => token is JArray array && array.Count == count && GuardPostBuilder.AllNumbers(array);

        [MenuItem("Tools/World/Build Palisade Bank Rocks Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>Rebuilds the prefab from the plan. A bad plan or a missing kit rock leaves it as it was.</summary>
        internal static GameObject Build()
        {
            if (Busy()) return null;
            JObject plan = GuardPostBuilder.ReadParts(Path.Combine(Path.GetDirectoryName(Application.dataPath), FILE));
            if (!TryRead(plan, out string problem)) { GameLog.Error(TAG, $"{FILE}: {problem}; {PREFAB_PATH} left as it was."); return null; }
            var kit = new Dictionary<string, GameObject>();
            foreach (JToken rock in plan.SelectTokens("groups[*].rocks[*]"))
            {
                string name = (string)rock["kit"];
                if (!kit.ContainsKey(name)) kit[name] = AssetDatabase.LoadAssetAtPath<GameObject>(KIT + name + ".prefab");
                if (kit[name] != null) continue;
                GameLog.Error(TAG, $"Missing kit rock {KIT}{name}.prefab; {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(ROOT);
            try
            {
                var modifier = root.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NOT_WALKABLE;
                Quaternion bedding = Quaternion.FromToRotation(Vector3.up, GuardPostBuilder.Vector(plan["bedding"]).normalized);
                int count = 0, triangles = 0;
                foreach (JToken group in plan["groups"])
                {
                    Transform holder = new GameObject((string)group["name"]).transform;
                    holder.SetParent(root.transform, false);
                    var rocks = (JArray)group["rocks"];
                    holder.localPosition = GuardPostBuilder.Vector(rocks[0]["centre"]);   // a group turns about its big rock
                    for (int i = 0; i < rocks.Count; i++)
                    {
                        JToken rock = rocks[i];
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(kit[(string)rock["kit"]], holder);
                        instance.name = $"{(string)rock["kit"]}_{i:00}";
                        Transform t = instance.transform;
                        t.localScale *= (float)rock["scale"];
                        t.rotation = bedding * Quaternion.Euler((float)rock["lean"][0], (float)rock["yaw"], (float)rock["lean"][1]);
                        t.position += GuardPostBuilder.Vector(rock["centre"]) - Middle(instance);
                        GameObjectUtility.SetStaticEditorFlags(instance, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                        count++;
                        triangles += (int)(First(instance).GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(PREFAB_PATH));
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({count} rocks, {triangles} triangles at full detail)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static MeshRenderer First(GameObject rock) => rock.GetComponentInChildren<MeshRenderer>();

        /// <summary>The middle of a kit rock as it stands: the kit's pivots lie anywhere.</summary>
        private static Vector3 Middle(GameObject rock) => First(rock).bounds.center;

        [MenuItem("Tools/World/Place Area 1 Palisade Bank Rocks")]
        private static void PlaceMenu() => Place();

        /// <summary>Stands the rocks in the scene. A root already there is hand-owned and left as it stands. Never saves, never bakes.</summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            GameObject holder = GameObject.Find(HOLDER);
            if (prefab == null || holder == null)
            {
                GameLog.Error(TAG, $"Missing: {(prefab == null ? PREFAB_PATH + " (run Tools/World/Build Palisade Bank Rocks Prefab)" : HOLDER + " (open StartingTown)")}; nothing changed.");
                return false;
            }
            bool placed = holder.transform.Find(ROOT) == null;
            if (placed)
            {
                Transform root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                EditorSceneManager.MarkSceneDirty(holder.scene);
            }
            GameLog.Info(TAG, $"Palisade bank rocks: {(placed ? "placed. Rebake and save." : "already there, not touched (rocks moved by hand keep their poses, the others follow the prefab).")}");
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
