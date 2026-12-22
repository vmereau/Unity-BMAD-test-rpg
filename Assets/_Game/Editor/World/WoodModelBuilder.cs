using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Makes the forest's own terrain tree and undergrowth prefabs from Felling.fbx (written by build_felling.py, the only source of
    /// the sizes; spec-area-1-design-felling-black-firs): stump, log, brush pile, root plate, needle floor, and the three marked
    /// firs, which are variants of <c>Wood_Fir_L_01</c> with a mark laid on its bark. Safe to run again: a prefab keeps its guid.
    /// An existing material is left as it is, so its colours can be tuned by hand.
    /// </summary>
    public static class WoodModelBuilder
    {
        private const string TAG = "[WoodModelBuilder]";
        public const string MODEL = "Assets/_Game/Art/Environment/Wilds/models/felling/Felling.fbx";
        private const string WILDS = "Assets/_Game/Art/Environment/Wilds/";
        private const string FIR = "Wood_Fir_L_01";

        /// <summary>Blender material → this project's; the last three are made here when missing.</summary>
        private static readonly Dictionary<string, string> MATERIALS = new Dictionary<string, string>
        {
            ["Fl_Bark"] = WILDS + "Materials/M_Wilds_FirBark.mat", ["Fl_Root"] = WILDS + "Materials/M_Wilds_Root.mat",
            ["Fl_Soil"] = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Earth.mat", ["Fl_Iron"] = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Iron.mat",
            ["Fl_Cut"] = WILDS + "Materials/M_Wilds_CutWood.mat", ["Fl_Needles"] = WILDS + "Materials/M_Wilds_CutBranch.mat", ["Fl_Floor"] = WILDS + "Materials/M_Wilds_Needles.mat",
        };

        private readonly struct Solid
        {
            public readonly Vector3 Centre; public readonly float Radius, Height; public readonly int Along;
            public Solid(float x, float y, float z, float radius, float height, int along) { Centre = new Vector3(x, y, z); Radius = radius; Height = height; Along = along; }
        }

        /// <summary>Mesh, prefab, the screen heights where it turns to its far mesh and disappears, and its capsules (0 x, 1 y, 2 z), which stay inside what is seen.</summary>
        private static readonly (string mesh, string prefab, float near, float gone, Solid[] solids)[] Pieces =
        {
            ("Stump", "Wood_Stump_Fresh", 0.11f, 0.012f, new[] { new Solid(0f, 0.15f, 0f, 0.36f, 0.95f, 1) }),
            ("Log", "Wood_Log_Felled", 0.33f, 0.055f, new[] { new Solid(0f, 0.2f, 0f, 0.27f, 5.6f, 0) }),
            ("Brush", "Wood_Brush_01", 0.17f, 0.03f, new[] { new Solid(0f, 0.2f, 0f, 0.62f, 2.3f, 0) }),
            ("RootPlate", "Wood_RootPlate_01", 0.26f, 0.035f, new[]
            {
                new Solid(0.1f, 1.0f, 0f, 0.42f, 2.4f, 1), new Solid(0.1f, 0.95f, 0.6f, 0.35f, 1.9f, 1), new Solid(0.1f, 0.95f, -0.6f, 0.35f, 1.9f, 1),
                new Solid(1.2f, 0.75f, 0.02f, 0.33f, 2.1f, 0), new Solid(2.8f, 0.42f, 0.05f, 0.27f, 1.9f, 0),
            }),
        };

        private static readonly (string mesh, string prefab)[] Marks = { ("Blaze", "Wood_Fir_Marked"), ("Notch", "Wood_Fir_HalfFelled"), ("Claws", "Wood_Fir_Clawed") };

        [MenuItem("Tools/World/Build Area 1 Wood Models")]
        public static void Build()
        {
            if (Application.isPlaying) { GameLog.Error(TAG, "Stop Play first."); return; }
            if (AssetImporter.GetAtPath(MODEL) is not ModelImporter importer) { GameLog.Error(TAG, $"{MODEL} is missing: run build_felling.py in Blender."); return; }
            Texture("T_Wilds_CutWood_D", false);
            Texture("T_Wilds_Needles_D", true);
            Make("Fl_Cut", "M_Wilds_FirBark", "T_Wilds_CutWood_D", Color.white, m => { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.SetFloat("_Smoothness", 0.08f); });
            Make("Fl_Needles", "M_Wilds_FirNeedles", null, new Color(0.60f, 0.50f, 0.34f), null);
            Make("Fl_Floor", "M_Wilds_LeafLitter", "T_Wilds_Needles_D", new Color(0.86f, 0.80f, 0.74f), m => { m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Smoothness", 0.12f); });
            Texture("T_Wilds_Smoke", true, false);   // blended, not cut out
            MakeSmoke();
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            Dictionary<string, MeshRenderer> meshes = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL).GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name);
            int made = 0;
            foreach ((string mesh, string prefab, float near, float gone, Solid[] solids) in Pieces)
                if (Has(meshes, prefab, mesh + "_LOD0", mesh + "_LOD1") && Save(Piece(meshes, mesh, prefab, near, gone, solids), Area1WoodPlanter.TREES + prefab)) made++;
            var fir = AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + FIR + ".prefab");
            if (fir == null) GameLog.Error(TAG, $"{FIR}.prefab is missing: the marked firs are left out.");
            else
                foreach ((string mesh, string prefab) in Marks)
                    if (Has(meshes, prefab, mesh + "_LOD0", mesh + "_LOD1") && Save(Marked(fir, meshes, mesh, prefab), Area1WoodPlanter.TREES + prefab)) made++;
            if (Has(meshes, "Under_Needles", "Needles"))
            {
                GameObject floor = Drawn(meshes["Needles"], "Under_Needles", null);
                floor.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (Save(floor, Area1WoodPlanter.DETAILS + "Under_Needles")) made++;
            }
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"{made} of {Pieces.Length + Marks.Length + 1} prefabs made from {MODEL}.");
        }

        private static bool Has(Dictionary<string, MeshRenderer> meshes, string prefab, params string[] names)
        {
            string[] missing = names.Where(n => !meshes.ContainsKey(n)).ToArray();
            if (missing.Length > 0) GameLog.Error(TAG, $"{prefab}: {MODEL} has no mesh '{string.Join("', '", missing)}': left out.");
            return missing.Length == 0;
        }

        private static GameObject Piece(Dictionary<string, MeshRenderer> meshes, string mesh, string prefab, float near, float gone, Solid[] solids)
        {
            var root = new GameObject(prefab);
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(near, new Renderer[] { Drawn(meshes[mesh + "_LOD0"], mesh + "_LOD0", root.transform).GetComponent<MeshRenderer>() }),
                new LOD(gone, new Renderer[] { Drawn(meshes[mesh + "_LOD1"], mesh + "_LOD1", root.transform).GetComponent<MeshRenderer>() }),
            });
            group.RecalculateBounds();
            foreach (Solid s in solids)
            {
                var c = root.AddComponent<CapsuleCollider>();
                c.center = s.Centre; c.radius = s.Radius; c.height = s.Height; c.direction = s.Along;
            }
            return root;
        }

        /// <summary>The fir with a mark: its near mesh on the fir's nearest detail level, its plain one on the next; further off nobody sees it.</summary>
        private static GameObject Marked(GameObject fir, Dictionary<string, MeshRenderer> meshes, string mesh, string prefab)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(fir);
            root.name = prefab;
            var group = root.GetComponent<LODGroup>();
            LOD[] lods = group.GetLODs();
            for (int i = 0; i < 2 && i < lods.Length; i++)
                lods[i].renderers = lods[i].renderers.Append(Drawn(meshes[$"{mesh}_LOD{i}"], $"{mesh}_LOD{i}", root.transform).GetComponent<MeshRenderer>()).ToArray();
            group.SetLODs(lods);
            return root;
        }

        private static GameObject Drawn(MeshRenderer source, string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = source.sharedMaterials.Select(m =>
            {
                Material own = m != null && MATERIALS.TryGetValue(m.name, out string path) ? AssetDatabase.LoadAssetAtPath<Material>(path) : null;
                if (own == null) GameLog.Error(TAG, $"{name}: no material for '{(m != null ? m.name : "none")}'.");
                return own;
            }).ToArray();
            return go;
        }

        private static bool Save(GameObject made, string path)
        {
            try { PrefabUtility.SaveAsPrefabAsset(made, path + ".prefab", out bool ok); return ok; }
            finally { UnityEngine.Object.DestroyImmediate(made); }
        }

        private static void Texture(string name, bool alpha, bool cutOut = true)
        {
            if (AssetImporter.GetAtPath(WILDS + "Textures/" + name + ".png") is not TextureImporter t) { GameLog.Error(TAG, $"{name}.png is missing: run make_felling_textures.py."); return; }
            t.sRGBTexture = true; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = 1024;
            t.wrapMode = TextureWrapMode.Clamp;
            t.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = alpha;
            t.mipMapsPreserveCoverage = alpha && cutOut;
            t.alphaTestReferenceValue = 0.4f;
            t.SaveAndReimport();
        }

        private static void MakeSmoke()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(Area1BlackFirs.SMOKE) != null) return;
            Shader shader = Shader.Find("Game/Smoke");   // lit from every side, and dark at night
            if (shader == null) { GameLog.Error(TAG, $"Game/Smoke is missing: {Area1BlackFirs.SMOKE} not made."); return; }
            var puff = AssetDatabase.LoadAssetAtPath<Texture2D>(WILDS + "Textures/T_Wilds_Smoke.png");
            if (puff == null) return;   // named by Texture; a material made without it would never be made again
            var made = new Material(shader);
            made.SetTexture("_BaseMap", puff);
            made.SetColor("_BaseColor", new Color(0.9f, 0.97f, 1.06f));   // the valley's sun is yellow; smoke is not
            AssetDatabase.CreateAsset(made, Area1BlackFirs.SMOKE);
        }

        private static void Make(string slot, string from, string texture, Color tint, Action<Material> rest)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(MATERIALS[slot]) != null) return;
            var source = AssetDatabase.LoadAssetAtPath<Material>(WILDS + "Materials/" + from + ".mat");
            if (source == null) { GameLog.Error(TAG, $"{from}.mat is missing: {MATERIALS[slot]} not made."); return; }
            Texture2D map = texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(WILDS + "Textures/" + texture + ".png");
            if (texture != null && map == null) return;   // named by Texture; a material made without it would never be made again
            var made = new Material(source);
            for (int i = 0; i < made.passCount; i++)   // a copy does not take the source's switched-off passes along
                if (!source.GetShaderPassEnabled(made.GetPassName(i))) made.SetShaderPassEnabled(made.GetPassName(i), false);
            made.SetColor("_BaseColor", tint);
            if (texture != null)
            {
                made.SetTexture("_BaseMap", map);
                if (made.HasProperty("_MainTex")) made.SetTexture("_MainTex", map);
            }
            rest?.Invoke(made);
            AssetDatabase.CreateAsset(made, MATERIALS[slot]);
        }
    }
}
