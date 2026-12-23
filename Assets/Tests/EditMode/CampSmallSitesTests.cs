using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    public class CampSmallSitesTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        private Transform Box(string name, Transform parent, Vector3 at, Vector3 size)
        {
            Transform box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            box.name = name;
            box.SetParent(parent, false);
            box.localPosition = at;
            box.localScale = size;
            return box;
        }

        private Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        [Test]
        public void Model_HasEveryPiece_OnProjectMaterials()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CampSmallSites.MODEL_PATH);
            Assert.IsNotNull(model);
            foreach (string piece in CampSmallSites.Pieces())
            {
                Transform part = model.transform.Find(piece);
                Assert.IsNotNull(part, piece);
                foreach (Material material in part.GetComponent<MeshRenderer>().sharedMaterials)
                    StringAssert.StartsWith("Assets/_Game/Art/", AssetDatabase.GetAssetPath(material), $"{piece} {material}");
            }
        }

        [Test]
        public void Finish_KeepsTheBoxAndItsCollider_AndReplacesItsLook()
        {
            _root = new GameObject("Area1_Blockout");
            Transform rails = Group("RampRail", Group("CampEdge", _root.transform));
            Transform post = Box("Post_01_A", rails, new Vector3(0f, 0.35f, 0f), new Vector3(0.14f, 1.5f, 0.14f));
            Transform bar = Box("Bar_01", rails, new Vector3(0f, 1.05f, 3f), new Vector3(0.08f, 0.08f, 6f));

            CampSmallSites.Finish(_root.transform);
            CampSmallSites.Finish(_root.transform);

            foreach (Transform box in new[] { post, bar })
            {
                Assert.IsFalse(box.GetComponent<Renderer>().enabled, box.name);
                Assert.IsNotNull(box.GetComponent<Collider>(), box.name);
            }
            Assert.AreEqual(1, post.childCount);
            Assert.AreEqual(2, bar.childCount, "a 6 m bar takes two 3 m pieces");
            Bounds bounds = bar.GetChild(0).GetComponent<Renderer>().bounds;
            bounds.Encapsulate(bar.GetChild(1).GetComponent<Renderer>().bounds);
            Assert.AreEqual(6f, bounds.size.z, 0.4f);
            Assert.Less(bounds.size.y, 0.2f);
            Assert.AreEqual(1.1f, post.GetChild(0).GetComponent<Renderer>().bounds.max.y, 0.1f);
        }

        [Test]
        public void Snapshot_LeavesTheFinishedLookOut()
        {
            _root = new GameObject("Area1_Blockout");
            Transform rails = Group("RampRail", Group("CampEdge", _root.transform));
            Box("Bar_01", rails, Vector3.zero, new Vector3(0.08f, 0.08f, 3f));
            Transform top = _root.transform.Find("CampEdge");
            int before = Area1HandEdits.Snapshot(_root.transform, new[] { top }).Count;

            CampSmallSites.Finish(_root.transform);

            Assert.AreEqual(before, Area1HandEdits.Snapshot(_root.transform, new[] { top }).Count);
            Assert.IsTrue(rails.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith(CampSmallSites.PREFIX)));
        }
    }
}
