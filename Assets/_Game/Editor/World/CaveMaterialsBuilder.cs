using System.Collections.Generic;
using System.IO;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// <c>Tools/World/Build Cave Materials</c>: the spider cave's own materials under
    /// <c>Art/Environment/Cave/Materials</c> (names: <see cref="Area1Wilds.CaveMaterialNames"/>). Rock and floor take
    /// the CaveOfHiddenTomb pack's tileable textures when the pack is installed (placeholders: the pack is not in the
    /// repository), cut stone, inscription and web the textures of <c>Source~/make_cave_textures.py</c>. A material is
    /// made only when missing, so a hand tune survives; delete one to have it rebuilt.
    /// </summary>
    public static class CaveMaterialsBuilder
    {
        private const string TAG = "[CaveMaterialsBuilder]";
        private const string PACK = "Assets/Hivemind/CaveOfHiddenTomb";
        private const string TEXTURES = "Assets/_Game/Art/Environment/Cave/Textures/";
        private const string LIT = "Universal Render Pipeline/Lit";

        [MenuItem("Tools/World/Build Cave Materials")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                GameLog.Error(TAG, "not in Play mode: nothing built.");
                return;
            }
            Shader lit = Shader.Find(LIT);
            if (lit == null)
            {
                GameLog.Error(TAG, $"shader '{LIT}' not found: nothing built.");
                return;
            }
            string folder = Area1Wilds.MATERIAL_FOLDER.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder))))
            {
                GameLog.Error(TAG, $"folder '{folder}' can't be made: nothing built.");
                return;
            }
            SetNormalMap(TEXTURES + "T_Cave_CutStone_N.png");
            SetAlpha(TEXTURES + "T_Cave_Web.png");

            int made = 0;
            var absent = new List<string>();
            Texture2D Own(string name)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURES + name + ".png");
                if (texture == null) absent.Add(name);
                return texture;
            }
            var missing = new List<string>();
            void Make(string key, Color colour, Texture2D map, Texture2D normal, float smoothness, float normalScale = 1f, bool cutout = false, bool needsMap = false)
            {
                if (needsMap && map == null) return;   // made once and never touched again: don't make it untextured
                string path = Area1Wilds.MATERIAL_FOLDER + Area1Wilds.CaveMaterialNames[key] + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
                var material = new Material(lit) { name = Area1Wilds.CaveMaterialNames[key] };
                material.SetColor("_BaseColor", colour);
                if (map != null) material.SetTexture("_BaseMap", map);
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", normalScale);
                    material.EnableKeyword("_NORMALMAP");
                }
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", 0f);
                if (cutout)   // an alpha-blended sheet, drawn on both sides by its own mesh
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_BlendModePreserveSpecular", 0f);   // on, URP lights the sheet where alpha is 0
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.SetFloat("_SpecularHighlights", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                AssetDatabase.CreateAsset(material, path);
                made++;
            }
            Texture2D Pack(string name)
            {
                if (AssetDatabase.IsValidFolder(PACK))
                    foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { PACK }))
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guid);
                        if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    }
                missing.Add(name);
                return null;
            }

            Texture2D rock = Pack("T_MineWall_BC"), soil = Pack("T_Soil_BC");
            Make("rock", rock != null ? new Color(0.74f, 0.71f, 0.66f) : new Color(0.42f, 0.40f, 0.37f), rock, Pack("T_MineWall_N"), 0.22f);
            Make("floor", soil != null ? new Color(0.62f, 0.60f, 0.57f) : new Color(0.33f, 0.31f, 0.28f), soil, Pack("T_Soil_N"), 0.3f);
            Make("water", new Color(0.10f, 0.14f, 0.15f), null, null, 0.92f);
            Make("cut", new Color(0.84f, 0.85f, 0.87f), Own("T_Cave_CutStone"), Own("T_Cave_CutStone_N"), 0.28f, 0.6f, needsMap: true);
            Make("inscription", new Color(0.9f, 0.92f, 0.9f), Own("T_Cave_Inscription"), Own("T_Cave_CutStone_N"), 0.2f, 0.6f, needsMap: true);
            Make("web", new Color(0.8f, 0.8f, 0.76f), Own("T_Cave_Web"), null, 0.05f, 1f, cutout: true, needsMap: true);
            Make("silk", new Color(0.66f, 0.64f, 0.56f), null, null, 0.15f);
            AssetDatabase.SaveAssets();
            if (absent.Count > 0)
                GameLog.Error(TAG, $"texture '{absent[0]}' not found under {TEXTURES} (run Source~/make_cave_textures.py): its materials were not made.");
            if (missing.Count > 0)
                GameLog.Warn(TAG, $"pack texture '{missing[0]}' not found under {PACK}: rock and floor are plain colours (delete them and rerun once the pack is installed).");
            GameLog.Info(TAG, $"{made} cave material(s) made under {folder}; existing ones left as they are.");
        }

        private static void SetNormalMap(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType == TextureImporterType.NormalMap) return;
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        private static void SetAlpha(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || (importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp)) return;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
