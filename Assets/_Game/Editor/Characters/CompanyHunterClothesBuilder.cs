using Game.Combat;
using Game.Core;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the Company hunter clothes (spec-company-hunting-camp) from their fitted canonical-rig FBX
    /// (<c>Tools/Blender/fit_company_hunter.py</c>): baked mesh with the v2 hands, material, equip visual, world pickup, icon
    /// cropped from the concept and the <c>Armor_CompanyHunterClothes</c> item. Idempotent: the item keeps its asset (and
    /// itemId) on a rebuild. Shares its steps with <see cref="CompanyGruntArmorBuilder"/>.
    /// </summary>
    public static class CompanyHunterClothesBuilder
    {
        private const string TAG = "[Characters]";
        public const string Folder = "Assets/_Game/Art/Characters/Humanoids/models/Company/Hunter clothes/";
        public const string VisualPath = "Assets/_Game/Prefabs/Items/Armors/CompanyHunterClothes_Visual.prefab";
        public const string WorldPath = "Assets/_Game/Prefabs/Items/Armors/CompanyHunterClothes_World.prefab";
        public const string ItemPath = "Assets/_Game/Data/Items/Armor_CompanyHunterClothes.asset";
        private const string BaseColorPath = Folder + "T_CompanyHunter_BaseColor.png";
        private const string LeatherPath = "Assets/_Game/Data/Items/Armor_TestArmor.asset";

        /// <summary>Hide and fur over wool: better than the work clothes (3), below the Company's leathers (8).</summary>
        public const int Defense = 5;
        private const int BuyValue = 30, SellValue = 15;

        /// <summary>A little under the gathered wraps: at full width the new wrist came through them.</summary>
        private const float WristScale = .92f;
        /// <summary>Its neck cloth stands higher at the nape than the other outfits' collars (fit script, RIM_BACK).</summary>
        private const float CollarTop = 1.66f;
        private const float Smoothness = .12f;

        [MenuItem("Tools/Characters/Build Company Hunter Clothes")]
        private static void BuildMenu() => GameLog.Info(TAG, Build());

        public static string Build()
        {
            var colours = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath);
            var leather = AssetDatabase.LoadAssetAtPath<ArmorSO>(LeatherPath);
            if (colours == null || leather == null)
                throw new System.InvalidOperationException($"Missing {BaseColorPath} (run Tools/Blender/fit_company_hunter.py) or {LeatherPath}");

            // The fit pins the old hands to the Hand bones exactly, so the graft needs no colour test (the wraps are as brown as skin).
            Mesh mesh = CompanyGruntArmorBuilder.BakeOutfit(Folder + "CompanyHunter_Fitted.fbx", "CompanyHunter_baked",
                Folder + "CompanyHunter_baked.asset", out string[] names, out SkinnedMeshRenderer target, null, WristScale, CollarTop);

            string materialPath = Folder + "M_CompanyHunter.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", colours);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", Smoothness);
            EditorUtility.SetDirty(material);

            GameObject visual = CompanyGruntArmorBuilder.SaveVisual(leather, mesh, material, names, target.rootBone.name,
                "CompanyHunterClothes_Visual", VisualPath);
            var item = AssetDatabase.LoadAssetAtPath<ArmorSO>(ItemPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ArmorSO>();
                AssetDatabase.CreateAsset(item, ItemPath);
            }
            item.itemName = "Hunter's Clothes";
            item.description = "A deerskin jerkin with a fur yoke over green wool, and boots wrapped to the calf. The Company's hunters " +
                               "wear them out all winter.";
            item.maxStacks = 1;
            item.slot = EquipmentSlot.Armor;
            item.defense = DamageDefense.Uniform(Defense);
            item.strengthBonus = item.dexterityBonus = item.enduranceBonus = item.intelligenceBonus = 0;
            item.buyValue = BuyValue;
            item.sellValue = SellValue;
            item.equipVisualPrefab = visual;
            // Jerkin and yoke from the 1:1 concept.
            item.icon = CompanyGruntArmorBuilder.CropIcon(Folder + "hunter clothes front.png", Folder + "CompanyHunter_Icon.png",
                .35f, .42f, .30f, .40f);
            item.worldItemPrefab = CompanyGruntArmorBuilder.SaveWorld(leather, item, mesh, material,
                "CompanyHunterClothes_World", "Folded Hunter's Jerkin", WorldPath, Folder + "CompanyHunter_Pickup.asset");
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
            Game.Editor.Save.ItemCatalogAutoSync.SyncItemCatalog();
            return $"Built Company hunter clothes: {mesh.vertexCount} vertices, {mesh.bindposes.Length} v2 bones " +
                   $"(v2 hands grafted), defense {Defense}, itemId {item.itemId}.";
        }
    }
}
