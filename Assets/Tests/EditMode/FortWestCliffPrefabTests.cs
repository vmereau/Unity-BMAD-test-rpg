using System.Collections.Generic;
using System.IO;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The rock face on the fort's west bank (Tools/World/Build Fort West Cliff Prefab): every rock stands under its group
    /// where the plan put it, Not Walkable, within the agreed triangles, and none reaches into the archway, the keep's rooms,
    /// the road or onto the bailey. The plan is what is tested, not a rock moved by hand in the scene.
    /// </summary>
    public class FortWestCliffPrefabTests
    {
        private const int BUDGET = 40000;   // triangles (agreed on 2026-12-22)
        // World x from, to, y from, to, z from, to: no point of a rock lies inside.
        private static readonly (string name, float[] box)[] Clear =
        {
            ("archway and threshold", new[] { -9f, -1.7f, 0.3f, 3.9f, -41.3f, -38.7f }), ("passage", new[] { -1.7f, 1.2f, 0.3f, 2.75f, -40.9f, -39.1f }),
            ("dungeon", new[] { 1.2f, 8.2f, 0.3f, 3.9f, -43.5f, -36.5f }), ("keep", new[] { -2.2f, 3.8f, 0f, 30f, -34f, -28f }),
            ("the block's front, the guard's place", new[] { -9f, -3.25f, 0.3f, 4.3f, -41.4f, -37.4f }), ("the way in from the road", new[] { -9f, -5.2f, 0.3f, 8f, -43f, -37f }), ("road", new[] { -9f, -6.2f, 0.2f, 20f, -70f, -20f }),
            ("fort gate's leaf", new[] { -4.7f, -4.1f, 0.6f, 4.9f, -50.6f, -47.7f }), ("fort road", new[] { -9f, -2.6f, 2f, 20f, -62f, -52f }),
            ("bailey", new[] { 0.2f, 20f, 10.05f, 20f, -62f, -35.5f }),
        };

        private static JObject Parts() => JObject.Parse(File.ReadAllText(FortWestCliffBuilder.PARTS_PATH));

        private static GameObject Prefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FortWestCliffBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{FortWestCliffBuilder.PREFAB_PATH} is missing: run Tools/World/Build Fort West Cliff Prefab");
            return prefab;
        }

        [Test]
        public void Plan_Reads_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsTrue(FortWestCliffBuilder.TryRead(Parts(), out string problem), problem);
            Assert.IsFalse(FortWestCliffBuilder.TryRead(null, out problem));
            Assert.IsNotNull(problem);
            foreach ((string what, System.Action<JObject> change) in new (string, System.Action<JObject>)[]
            {
                ("another version", p => p["version"] = 99), ("no pieces", p => p.Remove("pieces")),
                ("a group without rocks", p => p["pieces"][0]["rocks"] = new JArray()),
                ("a rock without its kit", p => ((JObject)p["pieces"][0]["rocks"][0]).Remove("kit")),
                ("a rock turned by three numbers", p => p["pieces"][0]["rocks"][0]["rotation"] = new JArray(0f, 0f, 1f)),
            })
            {
                JObject parts = Parts();
                change(parts);
                Assert.IsFalse(FortWestCliffBuilder.TryRead(parts, out problem), what);
                Assert.IsNotNull(problem, what);
            }
        }

        [Test]
        public void EveryRock_StandsUnderItsGroup_NotWalkable()
        {
            Transform pieces = Prefab().transform.Find(FortWestCliffBuilder.PIECES);
            var listed = (JArray)Parts()["pieces"];
            Assert.AreEqual(listed.Count, pieces.childCount);
            foreach (JToken token in listed)
            {
                Transform group = pieces.Find((string)token["name"]);
                Assert.IsNotNull(group, (string)token["name"]);
                Assert.Less(Vector3.Distance(Vector(token["position"]), group.localPosition), 0.001f, group.name);
                Transform rocks = group.Find("Rocks");
                Component modifier = rocks.GetComponent("NavMeshModifier");   // the test assembly does not reference Unity.AI.Navigation
                Assert.IsNotNull(modifier, group.name);
                Assert.AreEqual(1, new SerializedObject(modifier).FindProperty("m_Area").intValue, group.name + " is Not Walkable");
                var plan = (JArray)token["rocks"];
                Assert.AreEqual(plan.Count, rocks.childCount, group.name);
                for (int i = 0; i < plan.Count; i++)
                {
                    Transform rock = rocks.GetChild(i);
                    JToken turn = plan[i]["rotation"];
                    Assert.Less(Vector3.Distance(Vector(plan[i]["position"]), rock.localPosition), 0.001f, $"{group.name} rock {i}");
                    Assert.Less(Quaternion.Angle(new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]).normalized, rock.localRotation), 0.5f, $"{group.name} rock {i}'s turn");
                    Assert.Less(Vector3.Distance(Vector(plan[i]["scale"]), rock.localScale), 0.001f, $"{group.name} rock {i}'s scale");
                    Assert.AreEqual((string)plan[i]["kit"], PrefabUtility.GetCorrespondingObjectFromOriginalSource(rock.gameObject).name, $"{group.name} rock {i}'s kit");
                }
            }
        }

        [Test]
        public void TheRocks_StayInTheirTriangles()
        {
            var triangles = 0;
            foreach (MeshFilter filter in Prefab().GetComponentsInChildren<MeshFilter>(true)) triangles += (int)(filter.sharedMesh.GetIndexCount(0) / 3);
            Assert.LessOrEqual(triangles, BUDGET);
            Assert.AreEqual((int)Parts()["rockTriangles"], triangles, "the planner's own count");
        }

        [Test]
        public void NoRock_ReachesIntoTheArchway_TheRooms_TheRoad_OrOntoTheBailey()
        {
            foreach (MeshFilter filter in Prefab().GetComponentsInChildren<MeshFilter>(true))
                foreach (Vector3 point in Surface(filter.sharedMesh))
                {
                    Vector3 p = filter.transform.TransformPoint(point);   // the prefab's root is the world's origin
                    foreach ((string name, float[] b) in Clear)
                        if (p.x > b[0] && p.x < b[1] && p.y > b[2] && p.y < b[3] && p.z > b[4] && p.z < b[5])
                            Assert.Fail($"{filter.transform.parent.name}/{filter.name} at {filter.transform.position} reaches into: {name}");
                }
        }

        /// <summary>Every triangle's corners, edge middles and centre: closer than the thinnest clear box is wide.</summary>
        private static IEnumerable<Vector3> Surface(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            int[] corners = mesh.triangles;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = vertices[corners[i]], b = vertices[corners[i + 1]], c = vertices[corners[i + 2]];
                yield return a;
                yield return b;
                yield return c;
                yield return (a + b) * 0.5f;
                yield return (b + c) * 0.5f;
                yield return (c + a) * 0.5f;
                yield return (a + b + c) / 3f;
            }
        }

        private static Vector3 Vector(JToken v) => new Vector3((float)v[0], (float)v[1], (float)v[2]);
    }
}
