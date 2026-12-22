using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Rung rule, skins and generated ladder meshes (spec-generic-ladders-skins).</summary>
    public class LadderSkinTests
    {
        private static readonly string[] Skins =
            { LadderVisualBuilder.PALISADE_SKIN, LadderVisualBuilder.HUT_SKIN, LadderVisualBuilder.IRON_SKIN };

        [TestCase(7.795f, 31, 0.2f)]  // arrival gate, south tower
        [TestCase(8.775f, 35, 0.2f)]  // north tower
        [TestCase(4.12f, 16, 0.2f)]   // garrison
        [TestCase(2.94f, 11, 0.245f)] // forge
        [TestCase(4f, 15, 0.325f)]
        public void Rungs_CountDownFromTheDeck(float height, int count, float lowest)
        {
            Assert.AreEqual(count, LadderRules.RungCount(height));
            Assert.AreEqual(height - 0.245f, LadderRules.RungHeight(height, 0), 0.001f);
            Assert.AreEqual(lowest, LadderRules.RungHeight(height, count - 1), 0.001f);
        }

        [Test]
        public void NoRungLowerThanTheLowestAllowed()
        {
            for (float height = 1f; height < 10f; height += 0.037f)
            {
                float lowest = LadderRules.RungHeight(height, LadderRules.RungCount(height) - 1);
                Assert.GreaterOrEqual(lowest, LadderRules.LOWEST_RUNG - 0.001f, $"height {height}");
                Assert.Less(lowest, LadderRules.LOWEST_RUNG + LadderRules.RUNG_SPACING, $"height {height}");
            }
        }

        [Test]
        public void RungSpacing_IsHalfAClimbLoop()
        {
            var config = AssetDatabase.LoadAssetAtPath<LadderConfigSO>("Assets/_Game/Data/Config/LadderConfig.asset");
            Assert.AreEqual(config.loopHeight * 0.5f, LadderRules.RUNG_SPACING, 0.0005f);
        }

        [TestCaseSource(nameof(Skins))]
        public void Skin_HasItsMaterials_AndItsRungsWhereTheHandsGo(string path)
        {
            var skin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(path);
            Assert.IsNotNull(skin, path);
            Assert.IsNotNull(skin.Stringer.material, path);
            Assert.IsNotNull(skin.Rung.material, path);

            const float height = 2.94f;
            Mesh mesh = LadderVisualBuilder.Build(skin, height);
            try
            {
                Vector3[] vertices = mesh.vertices;
                var tops = new SortedSet<int>(); // millimetres
                foreach (int i in mesh.GetTriangles(1))
                    if (mesh.normals[i].y > 0.99f) tops.Add(Mathf.RoundToInt(vertices[i].y * 1000f));
                int[] expected = Enumerable.Range(0, LadderRules.RungCount(height))
                    .Select(i => Mathf.RoundToInt((LadderRules.RungHeight(height, i) + LadderRules.RUNG_TOP) * 1000f)).OrderBy(v => v).ToArray();
                CollectionAssert.AreEqual(expected, tops.ToArray(), path);
                Assert.AreEqual(height + skin.AboveDeck, mesh.bounds.max.y, 0.001f);
                Assert.Less(mesh.triangles.Length / 3, 1500, "triangles");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void EveryFaceLooksOutward()
        {
            Mesh mesh = LadderVisualBuilder.Build(AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.IRON_SKIN), 3f);
            try
            {
                Vector3[] v = mesh.vertices, n = mesh.normals;
                int[] t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    Assert.Greater(face.magnitude, 0f, "degenerate triangle");
                    Assert.Greater(Vector3.Dot(face.normalized, n[t[i]]), 0.5f);
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
