using System;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Makes the Old Beeches' three terrain trees (<c>Wood_OldBeech_A/B/C</c>) from OldBeeches.fbx, written by
    /// build_old_beeches.py, and what stands and lies among them (<see cref="Finds"/>) from BeechFinds.fbx and its colliders'
    /// file, written by build_beech_finds.py (spec-area-1-design-old-beeches). Bark and detail materials are the ones
    /// <c>Wood_Beech_XL_01</c> wears; leaves, trunk moss and split wood get their own, made here when missing and left alone
    /// after that. Safe to run again: a prefab keeps its guid.
    /// </summary>
    public static class OldBeechBuilder
    {
        private const string TAG = "[OldBeechBuilder]";
        private const string WILDS = "Assets/_Game/Art/Environment/Wilds/";
        public const string MODEL = WILDS + "models/old beeches/OldBeeches.fbx";
        public const string FINDS = WILDS + "models/old beeches/BeechFinds.fbx", FINDS_SOLIDS = WILDS + "models/old beeches/BeechFinds.json";
        private const string MOSS = WILDS + "Materials/M_Wilds_TrunkMoss.mat", MOSS_MAP = WILDS + "Textures/T_Wilds_TrunkMoss_D.png", MOSS_BUMPS = WILDS + "Textures/T_Wilds_TrunkMoss_N.png";
        private const string SPLIT = WILDS + "Materials/M_Wilds_SplitWood.mat", SPLIT_FROM = CAMP + "M_Camp_RoughWood.mat", CAMP = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string LEAVES = WILDS + "Materials/M_Wilds_BeechOld.mat", LEAF_MAP = WILDS + "Textures/T_Wilds_BeechOld_D.png", LEAVES_FROM = WILDS + "Materials/M_Wilds_BeechAutumn.mat";
        private const string BARK_FROM = "Wood_Beech_XL_01";

        /// <summary>The screen heights where each detail level ends, as on the pack's own beeches; the last one is where the tree goes.</summary>
        private static readonly float[] FIVE = { 0.85f, 0.45f, 0.22f, 0.1f, 0.012f }, FOUR = { 0.7f, 0.35f, 0.15f, 0.012f };

        /// <summary>Heights of the two capsules that hold the trunk, from the ground.</summary>
        private static readonly (float from, float to)[] Solids = { (-0.3f, 4f), (3.5f, 11f) };

        /// <summary>Mesh in BeechFinds.fbx, its prefab, the screen heights where its detail levels end, and the ball that stops a walker (0: the colliders' file says).</summary>
        private static readonly (string mesh, string prefab, float[] ends, float ball)[] Finds =
        {
            ("FallenGiant", "Wood_FallenGiant", new[] { 0.4f, 0.15f, 0.02f }, 0f), ("SplitBeech", "Wood_SplitBeech", FIVE, 0f),
            ("MossyBoulder", "Wood_Boulder_Mossy", new[] { 0.25f, 0.09f, 0.01f }, 1.85f),
            ("SnareSet", "Wood_Snare_Set", new[] { 0.02f }, 0f), ("SnareEmpty", "Wood_Snare_Empty", new[] { 0.02f }, 0f), ("SnareGone", "Wood_Snare_Gone", new[] { 0.02f }, 0f),
        };

        [MenuItem("Tools/World/Build Area 1 Old Beeches")]
        public static void Build()
        {
            if (Application.isPlaying) { GameLog.Error(TAG, "Stop Play first."); return; }
            if (AssetImporter.GetAtPath(MODEL) is not ModelImporter importer) { GameLog.Error(TAG, $"{MODEL} is missing: run build_old_beeches.py in Blender."); return; }
            var worn = AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + BARK_FROM + ".prefab");
            if (worn == null) { GameLog.Error(TAG, $"{BARK_FROM}.prefab is missing: no bark to take from it."); return; }
            Material leaves = Leaves();
            if (leaves == null) return;
            Material moss = Moss(), split = Split();
            if (moss == null || split == null) return;
            Import(importer);

            Material[] pack = worn.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
            Material Wear(Material imported, string where) => Own(imported, leaves, moss, split, pack, where);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL);
            int made = 0;
            foreach (string kind in new[] { "A", "B", "C" })
            {
                MeshRenderer[] levels = model.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith($"OldBeech_{kind}_LOD")).OrderBy(r => r.name).ToArray();
                float[] ends = levels.Length == FIVE.Length ? FIVE : FOUR;
                if (levels.Length != ends.Length) { GameLog.Error(TAG, $"Wood_OldBeech_{kind}: {levels.Length} detail levels in {MODEL}: left out."); continue; }
                if (Save(Tree($"Wood_OldBeech_{kind}", levels, ends, Wear))) made++;
            }
            GameLog.Info(TAG, $"{made} of 3 trees made from {MODEL}, {BuildFinds(Wear)} of {Finds.Length} finds from {FINDS}.");
            AssetDatabase.SaveAssets();
        }

        private static int BuildFinds(Func<Material, string, Material> wear)
        {
            if (AssetImporter.GetAtPath(FINDS) is not ModelImporter importer || !File.Exists(FINDS_SOLIDS)) { GameLog.Error(TAG, $"{FINDS} or its .json is missing: run build_beech_finds.py in Blender."); return 0; }
            Import(importer);
            var solids = (JObject)JObject.Parse(File.ReadAllText(FINDS_SOLIDS))["solids"];
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FINDS);
            int made = 0;
            foreach ((string mesh, string prefab, float[] ends, float ball) in Finds)
            {
                MeshRenderer[] levels = model.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith(mesh + "_LOD")).OrderBy(r => r.name).ToArray();
                if (levels.Length != ends.Length) { GameLog.Error(TAG, $"{prefab}: {levels.Length} detail levels in {FINDS}, not {ends.Length}: left out."); continue; }
                if ((prefab == "Wood_FallenGiant" || prefab == "Wood_SplitBeech") && !(solids?[mesh] is JArray { Count: > 0 })) { GameLog.Error(TAG, $"{prefab}: no colliders for '{mesh}' in {FINDS_SOLIDS}: left out, or one would walk through it."); continue; }
                GameObject root = Levels(prefab, levels, ends, wear);
                if (ball > 0f) root.AddComponent<SphereCollider>().radius = ball;
                try
                {
                    foreach (JToken solid in solids?[mesh] ?? new JArray())
                    {
                        Vector3 a = Point(solid["a"]), b = Point(solid["b"]);
                        float r = (float)solid["r"];
                        var holder = new GameObject("Solid").transform;
                        holder.SetParent(root.transform, false);
                        holder.SetLocalPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a));
                        var c = holder.gameObject.AddComponent<CapsuleCollider>();
                        c.radius = r;
                        c.height = Vector3.Distance(a, b) + 2f * r;
                    }
                }
                catch (Exception e) { GameLog.Error(TAG, $"{prefab}: a collider in {FINDS_SOLIDS} can't be read ({e.Message}): left out."); UnityEngine.Object.DestroyImmediate(root); continue; }
                if (Save(root)) made++;
            }
            return made;
        }

        private static Vector3 Point(JToken p) => new Vector3((float)p[0], (float)p[1], (float)p[2]);

        private static void Import(ModelImporter importer)
        {
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
        }

        private static GameObject Levels(string name, MeshRenderer[] levels, float[] ends, Func<Material, string, Material> wear)
        {
            var root = new GameObject(name);
            var lods = new LOD[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var go = new GameObject($"{name}_LOD{i}");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = levels[i].GetComponent<MeshFilter>().sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = levels[i].sharedMaterials.Select(m => wear(m, go.name)).ToArray();
                lods[i] = new LOD(ends[i], new Renderer[] { r });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            return root;
        }

        private static GameObject Tree(string name, MeshRenderer[] levels, float[] ends, Func<Material, string, Material> wear)
        {
            GameObject root = Levels(name, levels, ends, wear);
            Vector3[] bark = Points(levels[0].GetComponent<MeshFilter>().sharedMesh);
            foreach ((float from, float to) in Solids)
            {
                Vector3[] ring = bark.Where(p => p.y > Mathf.Max(from, 1.5f) && p.y < to && new Vector2(p.x, p.z).magnitude < 2f).ToArray();
                if (ring.Length == 0) { GameLog.Error(TAG, $"{name}: no trunk between {from} and {to} m: no collider there."); continue; }
                Vector3 mid = new Vector3(ring.Average(p => p.x), (from + to) * 0.5f, ring.Average(p => p.z));
                var c = root.AddComponent<CapsuleCollider>();
                c.center = mid;
                c.height = to - from;
                c.radius = Mathf.Clamp(ring.Average(p => new Vector2(p.x - mid.x, p.z - mid.z).magnitude), 0.2f, 0.6f);
            }
            return root;
        }

        private static Material Own(Material imported, Material leaves, Material moss, Material split, Material[] pack, string where)
        {
            string name = imported != null ? imported.name : "";
            if (name.Contains("Atlas")) return leaves;
            if (name.StartsWith("OB_Moss")) return moss;
            if (name.StartsWith("OB_Split")) return split;
            string shared = name.StartsWith("Fl_Soil") ? CAMP + "M_Camp_Earth.mat" : name.StartsWith("Fl_Root") ? WILDS + "Materials/M_Wilds_Root.mat"
                : name.StartsWith("Ob_Stake") ? CAMP + "M_Camp_PoleWood.mat" : name.StartsWith("Ob_Cord") ? CAMP + "M_Camp_Rope.mat"
                : name.StartsWith("Ob_Dark") ? WILDS + "Materials/M_Wilds_DenDark.mat" : null;
            if (shared != null || name.Contains("Rocks"))
            {
                Material found = shared != null ? AssetDatabase.LoadAssetAtPath<Material>(shared)
                    : AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + "Wood_Boulder_A.prefab")?.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                if (found == null) GameLog.Error(TAG, $"{where}: no material for '{name}'.");
                return found;
            }
            string part = name.Contains("Bark") ? "Bark" : name.Contains("Detail") ? "Detail" : null;
            if (part == null) { GameLog.Error(TAG, $"{where}: unknown material '{name}': add it to Own()."); return null; }
            Material own = pack.FirstOrDefault(m => m.name.Contains(part));
            if (own == null) GameLog.Error(TAG, $"{where}: {BARK_FROM} wears no '{part}' material.");
            return own;
        }

        private static Vector3[] Points(Mesh mesh)
        {
            using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(points);
            return points.ToArray();
        }

        private static Material Leaves()
        {
            var own = AssetDatabase.LoadAssetAtPath<Material>(LEAVES);
            if (own != null) return own;
            if (AssetImporter.GetAtPath(LEAF_MAP) is not TextureImporter map) { GameLog.Error(TAG, $"{LEAF_MAP} is missing: run make_wood_textures.py."); return null; }
            var like = AssetDatabase.LoadAssetAtPath<Material>(LEAVES_FROM);
            if (like == null || AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(like.GetTexture("_BaseMap"))) is not TextureImporter model) { GameLog.Error(TAG, $"{LEAVES_FROM} is missing or has no texture."); return null; }
            string guid = AssetDatabase.AssetPathToGUID(LEAF_MAP);
            EditorUtility.CopySerialized(model, map);   // the same import settings as the other beech leaves
            map.SaveAndReimport();
            if (AssetDatabase.AssetPathToGUID(LEAF_MAP) != guid || !AssetDatabase.CopyAsset(LEAVES_FROM, LEAVES)) { GameLog.Error(TAG, $"{LEAVES} could not be made."); return null; }
            own = AssetDatabase.LoadAssetAtPath<Material>(LEAVES);
            own.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LEAF_MAP));
            EditorUtility.SetDirty(own);
            AssetDatabase.SaveAssetIfDirty(own);   // now: a later run finds it and leaves it alone
            return own;
        }

        /// <summary>The moss that climbs a trunk or lies on a log: cut out by its texture, lit on its own bumps.</summary>
        private static Material Moss()
        {
            var own = AssetDatabase.LoadAssetAtPath<Material>(MOSS);
            if (own != null) return own;
            if (AssetImporter.GetAtPath(MOSS_MAP) is not TextureImporter map || AssetImporter.GetAtPath(MOSS_BUMPS) is not TextureImporter bumps)
            { GameLog.Error(TAG, $"{MOSS_MAP} or {MOSS_BUMPS} is missing: run make_wood_textures.py."); return null; }
            map.alphaIsTransparency = map.mipMapsPreserveCoverage = true;
            map.alphaTestReferenceValue = 0.45f;
            bumps.textureType = TextureImporterType.NormalMap;
            foreach (TextureImporter t in new[] { map, bumps })
            {
                t.maxTextureSize = 1024;
                t.anisoLevel = 4;
                t.wrapModeU = TextureWrapMode.Repeat;   // round the trunk
                t.wrapModeV = TextureWrapMode.Clamp;    // up it
                t.SaveAndReimport();
            }
            own = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            own.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MOSS_MAP));
            own.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MOSS_BUMPS));
            own.EnableKeyword("_NORMALMAP");
            own.SetFloat("_AlphaClip", 1f);
            own.EnableKeyword("_ALPHATEST_ON");
            own.SetFloat("_Cutoff", 0.45f);
            own.SetFloat("_Smoothness", 0.06f);
            own.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            own.enableInstancing = true;
            AssetDatabase.CreateAsset(own, MOSS);
            return own;
        }

        /// <summary>Old split wood, silver and blackened: the camp's rough boards, darker.</summary>
        private static Material Split()
        {
            var own = AssetDatabase.LoadAssetAtPath<Material>(SPLIT);
            if (own != null) return own;
            if (!AssetDatabase.CopyAsset(SPLIT_FROM, SPLIT)) { GameLog.Error(TAG, $"{SPLIT_FROM} is missing: no split wood."); return null; }
            own = AssetDatabase.LoadAssetAtPath<Material>(SPLIT);
            own.SetColor("_BaseColor", new Color(0.46f, 0.43f, 0.40f));
            EditorUtility.SetDirty(own);
            AssetDatabase.SaveAssetIfDirty(own);
            return own;
        }

        /// <summary>Writes the prefab, unless a part has no material: the prefab from before then stays.</summary>
        private static bool Save(GameObject made)
        {
            try { if (made.GetComponentsInChildren<MeshRenderer>().Any(r => r.sharedMaterials.Any(m => m == null))) return false; PrefabUtility.SaveAsPrefabAsset(made, Area1WoodPlanter.TREES + made.name + ".prefab", out bool ok); return ok; }
            finally { UnityEngine.Object.DestroyImmediate(made); }
        }
    }
}
