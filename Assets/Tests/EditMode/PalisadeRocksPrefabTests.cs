using System;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The kit rocks in the banks under the palisades (Tools/World/Build Palisade Bank Rocks Prefab) against their plan.</summary>
    public class PalisadeRocksPrefabTests
    {
        private const int BUDGET = 60000;   // triangles at full detail (56,582 for 37 rocks on 2026-12-23; the kit's LODs take over within metres)

        private static JObject Plan() => JObject.Parse(File.ReadAllText(PalisadeRocksBuilder.FILE));

        [Test]
        public void Plan_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsTrue(PalisadeRocksBuilder.TryRead(Plan(), out string problem), problem);
            Assert.IsFalse(PalisadeRocksBuilder.TryRead(null, out problem));
            Assert.IsNotNull(problem);
            foreach ((string what, Action<JObject> change) in new (string, Action<JObject>)[]
            {
                ("another version", p => p["version"] = 99), ("no bedding", p => p.Remove("bedding")), ("no groups", p => p.Remove("groups")),
                ("a group without rocks", p => p["groups"][0]["rocks"] = new JArray()), ("one name twice", p => p["groups"][1]["name"] = p["groups"][0]["name"]),
                ("a rock without its kit", p => ((JObject)p["groups"][0]["rocks"][0]).Remove("kit")), ("a rock of no size", p => p["groups"][0]["rocks"][0]["scale"] = 0f),
                ("a flat centre", p => p["groups"][0]["rocks"][0]["centre"] = new JArray(1f, 2f)),
            })
            {
                JObject plan = Plan();
                change(plan);
                Assert.IsFalse(PalisadeRocksBuilder.TryRead(plan, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void Prefab_FollowsThePlan_NotWalkable_WithinItsTriangles()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PalisadeRocksBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{PalisadeRocksBuilder.PREFAB_PATH} is missing: run Tools/World/Build Palisade Bank Rocks Prefab");
            Component modifier = prefab.GetComponent("NavMeshModifier");
            Assert.IsNotNull(modifier);
            using (var fields = new SerializedObject(modifier))
            {
                Assert.IsTrue(fields.FindProperty("m_OverrideArea").boolValue);
                Assert.AreEqual(1, fields.FindProperty("m_Area").intValue, "Not Walkable");
            }
            var groups = (JArray)Plan()["groups"];
            Assert.AreEqual(groups.Count, prefab.transform.childCount);
            long triangles = 0;
            foreach (JToken token in groups)
            {
                Transform group = prefab.transform.Find((string)token["name"]);
                Assert.IsNotNull(group, (string)token["name"]);
                var rocks = (JArray)token["rocks"];
                Assert.AreEqual(rocks.Count, group.childCount, group.name);
                for (int i = 0; i < rocks.Count; i++)
                {
                    var renderer = group.GetChild(i).GetComponentInChildren<MeshRenderer>();
                    Vector3 centre = new Vector3((float)rocks[i]["centre"][0], (float)rocks[i]["centre"][1], (float)rocks[i]["centre"][2]);
                    Assert.Less(Vector3.Distance(renderer.bounds.center, centre), 0.05f, group.GetChild(i).name);
                    StringAssert.DoesNotContain("SM_Rock_06", (string)rocks[i]["kit"], "that rock comes out black");
                    triangles += renderer.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3;
                }
            }
            Assert.Less(triangles, BUDGET);
        }
    }
}
