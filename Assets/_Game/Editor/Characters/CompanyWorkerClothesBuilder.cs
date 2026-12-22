using Game.Combat;
using Game.Core;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the Company worker clothes (spec-company-worker-clothes) from their fitted canonical-rig FBX
    /// (<c>Tools/Blender/fit_company_worker.py</c>): baked mesh with the v2 hands, material, equip visual, world pickup,
    /// icon cropped from the concept and the <c>Armor_CompanyWorkClothes</c> item. Idempotent: the item keeps its asset
    /// (and itemId) on a rebuild. Shares the bake / visual / pickup steps with <see cref="CompanyGruntArmorBuilder"/>.
    /// </summary>
    public static class CompanyWorkerClothesBuilder
    {
        private const string TAG = "[Characters]";
        public const string Folder = "Assets/_Game/Art/Characters/Humanoids/models/Company/Worker clothes/";
        public const string VisualPath = "Assets/_Game/Prefabs/Items/Armors/CompanyWorkerClothes_Visual.prefab";
        public const string WorldPath = "Assets/_Game/Prefabs/Items/Armors/CompanyWorkerClothes_World.prefab";
        public const string ItemPath = "Assets/_Game/Data/Items/Armor_CompanyWorkClothes.asset";
        private const string BaseColorPath = Folder + "T_CompanyWorker_BaseColor.png";
        private const string NormalPath = Folder + "T_CompanyWorker_Normal.png";

        /// <summary>Minimal defense: below every other worn armor (Company grunt 8, Reinforced Work Clothes 8).</summary>
        public const int Defense = 3;

        /// <summary>Linen is about .12 on this texture, hand skin about .25 (as fit_company_worker.py, SKIN_SATURATION).</summary>
        private const float SkinSaturation = .19f;
        /// <summary>The sleeve is tight behind the cuff: the new wrist came through it at full width.</summary>
        private const float WristScale = .78f;

        private static bool IsSkin(Texture2D colours, Vector2 uv)
        {
            Color.RGBToHSV(colours.GetPixelBilinear(uv.x, uv.y), out _, out float saturation, out _);
            return saturation > SkinSaturation;
        }

        [MenuItem("Tools/Characters/Build Company Worker Clothes")]
        private static void BuildMenu() => GameLog.Info(TAG, Build());

        public static string Build()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath) == null || AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath) == null)
                throw new System.InvalidOperationException(
                    $"Missing {BaseColorPath} or {NormalPath}: run fit_company_worker.export_textures() in Blender first");
            var colours = new Texture2D(2, 2);
            Mesh mesh;
            string[] names;
            SkinnedMeshRenderer target;
            try
            {
                colours.LoadImage(System.IO.File.ReadAllBytes(BaseColorPath)); // from disk: the imported texture is not readable
                mesh = CompanyGruntArmorBuilder.BakeOutfit(Folder + "CompanyWorker_Fitted.fbx", "CompanyWorker_baked",
                    Folder + "CompanyWorker_baked.asset", out names, out target, uv => IsSkin(colours, uv), WristScale);
            }
            finally { Object.DestroyImmediate(colours); }

            var normalImporter = (TextureImporter)AssetImporter.GetAtPath(NormalPath);
            if (normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }
            string materialPath = Folder + "M_CompanyWorker.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            material.SetFloat("_BumpScale", .65f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", .1f); // rough linen and wool
            EditorUtility.SetDirty(material);

            var leather = AssetDatabase.LoadAssetAtPath<ArmorSO>("Assets/_Game/Data/Items/Armor_TestArmor.asset");
            var visual = CompanyGruntArmorBuilder.SaveVisual(leather, mesh, material, names, target.rootBone.name,
                "CompanyWorkerClothes_Visual", VisualPath);
            var item = AssetDatabase.LoadAssetAtPath<ArmorSO>(ItemPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ArmorSO>();
                AssetDatabase.CreateAsset(item, ItemPath);
            }
            item.itemName = "Company Work Clothes";
            item.description = "The undyed linen shirt, wool trousers and ankle boots the Company hands every worker it ships " +
                               "in. They keep off the wind, and little else.";
            item.maxStacks = 1;
            item.slot = EquipmentSlot.Armor;
            item.defense = DamageDefense.Uniform(Defense);
            item.strengthBonus = item.dexterityBonus = item.enduranceBonus = item.intelligenceBonus = 0;
            item.buyValue = 10;
            item.sellValue = 5;
            item.equipVisualPrefab = visual;
            // Shirt and belt from the supplied 1379x752 concept (same framing as the grunt concept).
            item.icon = CompanyGruntArmorBuilder.CropIcon(Folder + "worker clothes front.png", Folder + "CompanyWorker_Icon.png",
                .405f, .405f, .20f, .43f);
            item.worldItemPrefab = CompanyGruntArmorBuilder.SaveWorld(leather, item, mesh, material,
                "CompanyWorkerClothes_World", "Folded Work Shirt", WorldPath, Folder + "CompanyWorker_Pickup.asset");
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
            Game.Editor.Save.ItemCatalogAutoSync.SyncItemCatalog();
            return $"Built Company worker clothes: {mesh.vertexCount} vertices, {mesh.bindposes.Length} v2 bones " +
                   $"(v2 hands grafted), defense {Defense}, itemId {item.itemId}.";
        }
    }
}
