using System.Collections.Generic;
using Game.Core;
using Game.Editor;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Camp trade goods built from kit props (spec-camp-trade-goods): data, icons, world prefabs, catalog.</summary>
    public class TradeGoodsTests
    {
        private const string ITEMS = "Assets/_Game/Data/Items/";
        private const string ICONS = "Assets/_Game/Art/UI/Items/";

        private static readonly string[] CampGoods =
        {
            "WoodenBowl", "WoodenSpoon", "ClayCup", "TinMug", "TallowCandle", "ClayJug", "EmptyBottle",
            "PewterGoblet", "SilverPlate", "Inkpot", "BrassScales", "OldLedger",
        };

        private static ItemSO Load(string name) => AssetDatabase.LoadAssetAtPath<ItemSO>($"{ITEMS}Item_{name}.asset");

        [Test]
        public void CampGoods_AreTradeGoods_WithSanePrices([ValueSource(nameof(CampGoods))] string name)
        {
            ItemSO item = Load(name);
            Assert.IsNotNull(item, name);
            Assert.IsTrue(item.isTradeGood, name);
            Assert.IsFalse(item.isQuestItem || item.isIngredient || item.isCraftingMaterial, name);
            Assert.AreEqual(typeof(ItemSO), item.GetType(), $"{name} must be a plain ItemSO");
            Assert.Greater(item.sellValue, 0, name);
            Assert.Less(item.sellValue, item.buyValue, $"{name}: sell must stay under buy");
            Assert.GreaterOrEqual(item.maxStacks, 5, $"{name}: small goods stack");
            Assert.IsFalse(string.IsNullOrWhiteSpace(item.description), name);
        }

        [Test]
        public void CampGoods_HaveTheirOwnRenderedIcon([ValueSource(nameof(CampGoods))] string name)
        {
            ItemSO item = Load(name);
            Assert.IsNotNull(item.icon, name);
            Assert.AreEqual($"{ICONS}Item_{name}_Icon.png", AssetDatabase.GetAssetPath(item.icon), name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(item.icon));
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, name);
            Assert.AreEqual(256, importer.maxTextureSize, name);
        }

        [Test]
        public void CampGoods_WorldPrefab_MeetsPickupContract([ValueSource(nameof(CampGoods))] string name)
        {
            ItemSO item = Load(name);
            GameObject prefab = item.worldItemPrefab;
            Assert.IsNotNull(prefab, name);
            Assert.AreEqual(LayerMask.NameToLayer("Interactable"), prefab.layer, name);
            Assert.IsTrue(prefab.TryGetComponent(out ItemPickup pickup), name);
            Assert.AreSame(item, new SerializedObject(pickup).FindProperty("_item").objectReferenceValue, name);
            Assert.IsTrue(prefab.TryGetComponent(out Rigidbody _), name);
            Assert.IsTrue(prefab.TryGetComponent(out BoxCollider box), name);
            Assert.Greater(box.size.x * box.size.y * box.size.z, 0f, name);
            Assert.IsTrue(prefab.TryGetComponent(out InteractionHighlight _), name);
            Transform model = prefab.transform.Find("Model");
            Assert.IsNotNull(model, name);
            Assert.IsNotEmpty(model.GetComponentsInChildren<MeshRenderer>(), name);
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>(), $"{name}: kit colliders must not ride on the pickup");
            Assert.IsNull(prefab.GetComponentInChildren<LODGroup>(), name);
        }

        [Test]
        public void CampGoods_AreInTheItemCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogSO>(ITEMS + "ItemCatalog.asset");
            Assert.IsNotNull(catalog);
            foreach (string name in CampGoods)
                Assert.AreSame(Load(name), catalog.FindById(Load(name).itemId), name);
        }

        [Test]
        public void SelectKitRenderers_WithLodGroup_TakesLod0Only()
        {
            var root = new GameObject("Kit");
            try
            {
                MeshRenderer lod0 = Part(root, "Kit_LOD0"), lod1 = Part(root, "Kit_LOD1");
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.5f, new Renderer[] { lod0 }), new LOD(0.1f, new Renderer[] { lod1 }) });

                List<Renderer> picked = ItemAssetBuilder.SelectKitRenderers(root);

                Assert.That(picked, Is.EqualTo(new Renderer[] { lod0 }));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SelectKitRenderers_WithoutLodGroup_SkipsParticlesAndEmptyFilters()
        {
            var root = new GameObject("Kit");
            try
            {
                MeshRenderer body = Part(root, "Body");
                var empty = new GameObject("Empty");
                empty.transform.SetParent(root.transform);
                empty.AddComponent<MeshFilter>();
                empty.AddComponent<MeshRenderer>();
                var fx = new GameObject("Flame");
                fx.transform.SetParent(root.transform);
                fx.AddComponent<ParticleSystem>();

                List<Renderer> picked = ItemAssetBuilder.SelectKitRenderers(root);

                Assert.That(picked, Is.EqualTo(new Renderer[] { body }));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static MeshRenderer Part(GameObject root, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform);
            return go.GetComponent<MeshRenderer>();
        }
    }
}
