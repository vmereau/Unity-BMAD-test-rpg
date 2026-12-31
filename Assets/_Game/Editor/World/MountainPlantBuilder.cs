using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.World
{
    /// <summary>
    /// The mountains' own plants (spec-area-1-nordic-mountains): larches gone gold from the forest's firs, and clumps of heather and of
    /// dwarf shrub, as terrain trees and details of the pass. Textures: <c>Pass/Source~/make_plant_textures.py</c>. A material is made
    /// only when missing, so a hand tune stays.
    /// </summary>
    public static class MountainPlantBuilder
    {
        private const string TAG = "[MountainPlantBuilder]";
        private const string PASS = "Assets/_Game/Art/Environment/Pass/", WILDS = "Assets/_Game/Art/Environment/Wilds/", PACK = "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/";
        public const string PLANTS = PASS + "Plants/";
        public static readonly string[] Larches = { "Mountain_Larch_L", "Mountain_Larch_M", "Mountain_Larch_S" }, Clumps = { "Mountain_Heather", "Mountain_Shrub" };

        [MenuItem("Tools/World/Build Area 1 Mountain Plants")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Leave Play first; nothing changed."); return; }
            Material larch = Own("M_Mountain_Larch", "T_Mountain_Larch", WILDS + "Materials/M_Wilds_FirNeedles.mat", new Color(1f, 0.96f, 0.86f));
            Material heather = Own("M_Mountain_Heather", "T_Mountain_Heather", WILDS + "Materials/M_Wilds_Straw.mat", Color.white);
            Material shrub = Own("M_Mountain_Shrub", "T_Mountain_Shrub", WILDS + "Materials/M_Wilds_FernBrown.mat", Color.white);
            if (larch == null || heather == null || shrub == null) return;
            int made = 0;
            foreach ((string name, string fir) in new[] { (Larches[0], "Wood_Fir_L_02"), (Larches[1], "Wood_Fir_M_01"), (Larches[2], "Wood_Fir_S_01") })
            {
                var from = AssetDatabase.LoadAssetAtPath<GameObject>($"{WILDS}Trees/{fir}.prefab");
                if (from == null) { GameLog.Error(TAG, $"{fir} is missing: {name} left out."); continue; }
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(from);
                foreach (MeshRenderer r in tree.GetComponentsInChildren<MeshRenderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name == "M_Wilds_FirNeedles" ? larch : m).ToArray();
                Save(tree, name);
                made++;
            }
            made += Clump(Clumps[0], heather, 11, 0.42f, 0.55f, "SM_HeatherFlower_01", "SM_HeatherFlower_02", "SM_HeatherFlower_06", "SM_HeatherFlower_07");
            made += Clump(Clumps[1], shrub, 2, 0.30f, 0.75f, "SM_Plant_01", "SM_Plant_02", "SM_Plant_04");
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"{made} plants in {PLANTS}.");
        }

        private static Material Own(string name, string texture, string like, Color tint)
        {
            string path = $"{PASS}Materials/{name}.mat", image = $"{PASS}Textures/{texture}.png";
            if (AssetImporter.GetAtPath(image) is not TextureImporter t) { GameLog.Error(TAG, $"{image} is missing (make_plant_textures.py); nothing changed."); return null; }
            if (!t.alphaIsTransparency || !t.mipMapsPreserveCoverage)
            {
                (t.sRGBTexture, t.mipmapEnabled, t.alphaIsTransparency, t.mipMapsPreserveCoverage, t.alphaTestReferenceValue, t.maxTextureSize) = (true, true, true, true, 0.4f, 1024);
                t.SaveAndReimport();
            }
            var own = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (own != null) return own;
            var from = AssetDatabase.LoadAssetAtPath<Material>(like);
            if (from == null) { GameLog.Error(TAG, $"{like} is missing; nothing changed."); return null; }
            own = new Material(from) { name = name };
            own.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(image));
            own.SetColor("_BaseColor", tint);
            // A copy forgets the passes its source leaves out: they cost milliseconds on plants (Editor/World/CLAUDE.md, Undergrowth cost).
            foreach (string pass in new[] { "ShadowCaster", "DepthNormals" }) own.SetShaderPassEnabled(pass, from.GetShaderPassEnabled(pass));
            own.enableInstancing = true;
            AssetDatabase.CreateAsset(own, path);
            return own;
        }

        // One mesh of several of the pack's stems, standing on y 0.
        private static int Clump(string name, Material material, int count, float reach, float size, params string[] stems)
        {
            var random = new System.Random(name.Length * 77);
            float Roll(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var parts = new List<CombineInstance>();
            for (int i = 0; i < count; i++)
            {
                var stem = AssetDatabase.LoadAssetAtPath<GameObject>($"{PACK}{stems[i % stems.Length]}.prefab");
                MeshFilter f = stem != null ? stem.GetComponentInChildren<MeshFilter>() : null;
                if (f == null) { GameLog.Error(TAG, $"{stems[i % stems.Length]} is missing: {name} left out."); return 0; }
                float a = i * 2.4f, away = reach * Mathf.Sqrt((i + 0.3f) / count);
                Matrix4x4 at = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * away, 0f, Mathf.Sin(a) * away), Quaternion.Euler(Roll(-14f, 14f), Roll(0f, 360f), Roll(-14f, 14f)), Vector3.one * size * Roll(0.7f, 1.2f));
                parts.Add(new CombineInstance { mesh = f.sharedMesh, transform = at * f.transform.localToWorldMatrix });
            }
            string path = $"{PLANTS}{name}_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = name + "_Mesh" };
            mesh.Clear();
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Vector3[] v = mesh.vertices;
            float foot = v.Min(p => p.y) + 0.02f;
            for (int i = 0; i < v.Length; i++) v[i].y -= foot;
            mesh.vertices = v;
            mesh.colors = null;
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            material.SetFloat("_Height", mesh.bounds.max.y);
            var clump = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            clump.GetComponent<MeshFilter>().sharedMesh = mesh;
            (clump.GetComponent<MeshRenderer>().sharedMaterial, clump.GetComponent<MeshRenderer>().shadowCastingMode) = (material, ShadowCastingMode.Off);
            Save(clump, name);
            return 1;
        }

        private static void Save(GameObject made, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(made, $"{PLANTS}{name}.prefab");
            Object.DestroyImmediate(made);
        }
    }
}
