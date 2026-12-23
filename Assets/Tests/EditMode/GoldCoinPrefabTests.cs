using Game.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The gold pickup (spec-gold-coin-model): a true-size coin lying on the bottom of a much larger pickup box.</summary>
    public class GoldCoinPrefabTests
    {
        private const string PREFAB = "Assets/_Game/Prefabs/Items/Item_Gold.prefab";
        private const string ART = "Assets/_Game/Art/Items/Gold/";
        private const int INTERACTABLE_LAYER = 8;

        private GameObject _prefab;
        private BoxCollider _box;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            Assert.IsNotNull(_prefab);
            _box = _prefab.GetComponent<BoxCollider>();
            Assert.IsNotNull(_box);
        }

        [Test]
        public void TheCoin_IsTheSizeOfACoin()
        {
            Vector3 size = CoinBounds().size;
            Assert.That(size.x, Is.InRange(0.04f, 0.05f));
            Assert.That(size.z, Is.InRange(0.04f, 0.05f));
            Assert.That(size.y, Is.InRange(0.002f, 0.006f), "lies flat");
        }

        [Test]
        public void TheCoin_LiesOnTheBottomOfThePickupBox()
        {
            Bounds coin = CoinBounds();
            Assert.AreEqual(_box.center.y - _box.size.y / 2f, coin.min.y, 0.0005f);
            Assert.AreEqual(_box.center.x, coin.center.x, 0.002f);
            Assert.AreEqual(_box.center.z, coin.center.z, 0.002f);
        }

        [Test]
        public void ThePickup_IsMuchLargerThanTheCoin_AndStillAPickup()
        {
            Assert.GreaterOrEqual(_box.size.x, 0.12f);
            Assert.GreaterOrEqual(_box.size.z, 0.12f);
            Assert.AreEqual(INTERACTABLE_LAYER, _prefab.layer);
            var body = _prefab.GetComponent<Rigidbody>();
            Assert.IsNotNull(body);
            const RigidbodyConstraints upright = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Assert.AreEqual(upright, body.constraints & upright, "a coin that lands upside down would hang on its box");
            Assert.IsNotNull(_prefab.GetComponent<ItemPickup>());
        }

        [Test]
        public void TheMaterial_HasTheStruckFaces()
        {
            var material = _prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(ART + "GoldCoin_BaseColor.png", AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")));
            string normal = AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap"));
            Assert.AreEqual(ART + "GoldCoin_Normal.png", normal);
            Assert.AreEqual(TextureImporterType.NormalMap, ((TextureImporter)AssetImporter.GetAtPath(normal)).textureType);
            Assert.IsTrue(material.IsKeywordEnabled("_NORMALMAP"));
        }

        // In the prefab's own space.
        private Bounds CoinBounds()
        {
            var filters = _prefab.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(1, filters.Length, "one pickup is one gold: one coin");
            Mesh mesh = filters[0].sharedMesh;
            Assert.IsNotNull(mesh);
            Matrix4x4 toRoot = _prefab.transform.worldToLocalMatrix * filters[0].transform.localToWorldMatrix;
            var bounds = new Bounds(toRoot.MultiplyPoint3x4(mesh.vertices[0]), Vector3.zero);
            foreach (Vector3 vertex in mesh.vertices) bounds.Encapsulate(toRoot.MultiplyPoint3x4(vertex));
            return bounds;
        }
    }
}
