using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.World
{
    /// <summary>
    /// The crags and boulders over the mountains' terrain (spec-area-1-nordic-mountains): a prefab per rock of <c>Crags.fbx</c>
    /// (<c>build_crags.py</c>), then the scene root <c>MountainCrags</c>, tool-owned and replaced whole, from the poses of
    /// <c>pass-crags.json</c> (<c>Tools/World/pass_crags.py</c>). Contract: <c>Editor/World/CLAUDE.md</c>, Mountains.
    /// </summary>
    public static class Area1Crags
    {
        private const string TAG = "[Area1Crags]";
        public const string ROOT = "MountainCrags", PLAN = "docs/World/Areas/area-001/pass-crags.json";
        private const string MODELS = "Assets/_Game/Art/Environment/Pass/models/crags/", FBX = MODELS + "Crags.fbx", SIZES = MODELS + "Crags.json";
        private const string STONE = "Assets/_Game/Art/Environment/Pass/Materials/M_Pass_Rock.mat", PREFABS = "Assets/_Game/Prefabs/World/Crags/";
        private static readonly float[] Levels = { 0.16f, 0.045f, 0.004f };       // share of the screen's height down to which each level is drawn

        [MenuItem("Tools/World/Build Area 1 Crag Prefabs")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Leave Play first; nothing changed."); return; }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
            var stone = AssetDatabase.LoadAssetAtPath<Material>(STONE);
            if (model == null || stone == null || !File.Exists(SIZES)) { GameLog.Error(TAG, $"{FBX}, {SIZES} or {STONE} is missing; nothing changed."); return; }
            if (AssetImporter.GetAtPath(FBX) is ModelImporter importer && (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation))
            {
                (importer.materialImportMode, importer.importAnimation, importer.animationType) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.None);
                importer.SaveAndReimport();
                model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
            }
            Directory.CreateDirectory(PREFABS);
            int count = 0;
            foreach (JProperty rock in ((JObject)JObject.Parse(File.ReadAllText(SIZES))["rocks"]).Properties())
            {
                Mesh[] meshes = Levels.Select((_, i) => model.transform.Find($"{rock.Name}_LOD{i}")?.GetComponent<MeshFilter>().sharedMesh).ToArray();
                if (meshes.Any(m => m == null)) { GameLog.Error(TAG, $"{FBX} has no {rock.Name}; left out."); continue; }
                var root = new GameObject(rock.Name);
                var lods = new LOD[meshes.Length];
                for (int i = 0; i < meshes.Length; i++)
                {
                    var part = new GameObject($"LOD{i}", typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(root.transform, false);
                    part.GetComponent<MeshFilter>().sharedMesh = meshes[i];
                    var drawn = part.GetComponent<MeshRenderer>();
                    drawn.sharedMaterial = stone;
                    lods[i] = new LOD(Levels[i], new Renderer[] { drawn });
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                root.AddComponent<MeshCollider>().sharedMesh = meshes[1];
                root.AddComponent<NavMeshModifier>();
                PrefabUtility.SaveAsPrefabAsset(root, $"{PREFABS}{rock.Name}.prefab");
                Object.DestroyImmediate(root);
                count++;
            }
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"{count} rock prefabs in {PREFABS}.");
        }

        [MenuItem("Tools/World/Place Area 1 Crags")]
        public static void Place()
        {
            Terrain valley = Area1Terrain.Valley;
            if (EditorApplication.isPlayingOrWillChangePlaymode || valley == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            string path = Area1TerrainSculpt.PathOf(PLAN);
            if (!File.Exists(path)) { GameLog.Error(TAG, $"{PLAN} is missing; nothing changed."); return; }
            var rocks = (JArray)JObject.Parse(File.ReadAllText(path))["rocks"];
            Dictionary<string, GameObject> kit = rocks.Select(r => (string)r["rock"]).Distinct().ToDictionary(n => n, n => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS}{n}.prefab"));
            string[] missing = kit.Where(k => k.Value == null).Select(k => k.Key).ToArray();
            if (missing.Length > 0) { GameLog.Error(TAG, $"No prefab for {string.Join(", ", missing)} (run Build Area 1 Crag Prefabs); nothing changed."); return; }

            var root = new GameObject(ROOT);
            EditorSceneManager.MoveGameObjectToScene(root, valley.gameObject.scene);
            var sets = new Dictionary<string, Transform>();
            int blocked = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable"), n = 0;
            try
            {
                foreach (JToken r in rocks) Lay(r);
            }
            catch (System.Exception e)
            {
                Object.DestroyImmediate(root);
                GameLog.Error(TAG, $"Rock {n} of {PLAN}: {e.Message}; nothing changed.");
                return;
            }
            void Lay(JToken r)
            {
                string set = (string)r["set"];
                if (!sets.TryGetValue(set, out Transform parent))
                {
                    parent = sets[set] = new GameObject(set).transform;
                    parent.SetParent(root.transform, false);
                }
                var t = ((GameObject)PrefabUtility.InstantiatePrefab(kit[(string)r["rock"]], parent)).transform;
                t.name = $"{(string)r["rock"]}_{n++:000}";
                t.SetPositionAndRotation(Vector(r["position"]), new Quaternion((float)r["rotation"][0], (float)r["rotation"][1], (float)r["rotation"][2], (float)r["rotation"][3]));
                t.localScale = Vector(r["scale"]);
                bool solid = (bool)r["solid"];
                t.GetComponent<MeshCollider>().enabled = solid;
                var bake = t.GetComponent<NavMeshModifier>();
                if (solid) (bake.overrideArea, bake.area) = (true, blocked);
                else bake.ignoreFromBuild = true;
            }
            foreach (GameObject old in valley.gameObject.scene.GetRootGameObjects().Where(o => o.name == ROOT && o != root).ToArray()) Object.DestroyImmediate(old);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"{n} rocks: {string.Join(", ", sets.Select(s => $"{s.Key} {s.Value.childCount}"))}.");
        }

        private static Vector3 Vector(JToken t) => new((float)t[0], (float)t[1], (float)t[2]);
    }
}
