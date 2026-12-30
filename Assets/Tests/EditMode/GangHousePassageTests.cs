using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// The rocky way from the wilderness gate to the gang house's balcony (spec-gang-house-balcony-passage), read from StartingTown:
    /// the open end of the balcony, room between the house and the palisade, a fence still closed from the gate to the lake and out
    /// of a jump's reach, and no rock down in the smuggling tunnel. The jumps themselves were tried in the scene, not here.
    /// </summary>
    public class GangHousePassageTests
    {
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";
        private const string LAYOUT = "docs/World/Areas/area-001/layout.json";
        private const float WALL_FACE = 4.55f;      // local x of the chimney end's outer face, base included
        private const float WATER = -2f;
        private Scene _scene;
        private Transform _house;
        private Transform[] _panels;
        private Transform _passage;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenPreviewScene(SCENE);
            _house = Find("Area1_Blockout/GangHouse");
            _panels = Find("Area1_Blockout/CampEdge/gang-fence").Cast<Transform>().OrderBy(p => p.name).ToArray();
            _passage = Find("Camp/GangHouse/BalconyPassage");
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        private Transform Find(string path)
        {
            string[] parts = path.Split(new[] { '/' }, 2);
            Transform found = _scene.GetRootGameObjects().Where(r => r.name == parts[0]).Select(r => r.transform.Find(parts[1])).FirstOrDefault(t => t != null);
            Assert.IsNotNull(found, path);
            return found;
        }

        private static float Top(Transform panel) => panel.position.y + panel.lossyScale.y * 0.5f;

        private static IEnumerable<Vector3> Corners(BoxCollider box)
        {
            foreach (float x in new[] { -0.5f, 0.5f })
                foreach (float y in new[] { -0.5f, 0.5f })
                    foreach (float z in new[] { -0.5f, 0.5f })
                        yield return box.transform.TransformPoint(box.center + Vector3.Scale(box.size, new Vector3(x, y, z)));
        }

        [Test]
        public void Balcony_IsOpenOnThePalisadeSide_AndRailedElsewhere()
        {
            float[] ends = _house.GetComponentsInChildren<BoxCollider>(true).Where(b => b.name == "BalconyRail_End")
                .Select(b => _house.InverseTransformPoint(b.bounds.center).x).ToArray();
            Assert.AreEqual(1, ends.Length, "one end rail");
            Assert.Less(ends[0], 0f, "the rail left is the one away from the palisade");
            Assert.AreEqual(1, _house.GetComponentsInChildren<BoxCollider>(true).Count(b => b.name == "BalconyRail"), "the front rail stays");
        }

        [Test]
        public void Palisade_LeavesRoomToWalk_BesideTheHouse()
        {
            foreach (Transform panel in _panels)
                foreach (Vector3 corner in Corners(panel.GetComponent<BoxCollider>()).Select(_house.InverseTransformPoint))
                    if (corner.z > -4.5f && corner.z < 3f) Assert.Greater(corner.x - WALL_FACE, 1.2f, $"{panel.name} at local z {corner.z:F1}");
        }

        [Test]
        public void Palisade_IsClosed_FromTheGateIntoTheLake()
        {
            Assert.AreEqual(8, _panels.Length);
            for (int i = 1; i < _panels.Length; i++)
            {
                Vector3 end = _panels[i - 1].TransformPoint(0f, 0f, 0.5f), start = _panels[i].TransformPoint(0f, 0f, -0.5f);
                Assert.GreaterOrEqual(Vector3.Dot(end - start, _panels[i].forward), 0f, $"{_panels[i - 1].name} and {_panels[i].name} overlap");
                Assert.Less(Mathf.Abs(Vector3.Dot(end - start, _panels[i].right)), 0.3f, $"{_panels[i - 1].name} and {_panels[i].name} meet");
            }
            Terrain terrain = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Terrain>()).Single(t => t.name == "Terrain_StartingArea");
            foreach (Transform panel in _panels)
                for (float along = -0.5f; along <= 0.5f; along += 0.1f)
                {
                    Vector3 foot = panel.TransformPoint(0f, -0.5f, along);
                    Assert.Less(foot.y, terrain.SampleHeight(foot) + terrain.transform.position.y, $"{panel.name} stands off the ground");
                }
            Assert.Less(Vector2.Distance(Flat(_panels[0].TransformPoint(0f, 0f, -0.5f)), Flat(GatePost())), 0.8f, "the first panel meets the gate's post");
            Vector3 last = _panels[^1].position;
            Assert.Less(_panels[^1].position.y - _panels[^1].lossyScale.y * 0.5f, WATER - 0.8f, $"the last panel stands in the lake at {last}");
        }

        private Vector3 GatePost() => Find("Area1_Blockout/WildernessGate").GetComponentsInChildren<BoxCollider>(true)
            .Single(b => b.name == "Post_North").bounds.center;

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        [Test]
        public void Palisade_IsHigherThanAJump_FromTheBalconysRail()
        {
            JObject fence = JObject.Parse(File.ReadAllText(LAYOUT))["features"].Cast<JObject>().Single(f => (string)f["id"] == "gang-fence");
            var least = (JArray)fence["leastTops"];
            Assert.AreEqual(_panels.Length, least.Count, "one height per panel");

            float reach = _house.GetComponentsInChildren<BoxCollider>(true).Single(b => b.name == "BalconyRail").bounds.max.y + PalisadeFootRules.STANDABLE_UNDER_TOP;
            for (int i = 0; i < _panels.Length; i++)
            {
                if (least[i].Type != JTokenType.Null) Assert.GreaterOrEqual(Top(_panels[i]), (float)least[i] - 0.01f, $"{_panels[i].name}: rebuild the gang fence");
                Assert.Greater(Top(_panels[i]), reach, _panels[i].name);
            }
        }

        [Test]
        public void Steps_ClimbToTheBalcony_AndNoRockIsAJumpFromAPanelsTop()
        {
            var top = new Dictionary<string, float>();
            foreach (Transform rock in _passage)
            {
                Bounds bounds = rock.GetComponentsInChildren<Collider>().Select(c => c.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                top[rock.name] = bounds.max.y;
                foreach (Transform panel in _panels)
                {
                    Vector3 near = panel.GetComponent<BoxCollider>().ClosestPoint(bounds.center);
                    if (Vector2.Distance(Flat(near), Flat(bounds.center)) < 4f) Assert.Greater(Top(panel) - bounds.max.y, PalisadeFootRules.STANDABLE_UNDER_TOP, $"{rock.name} under {panel.name}");
                }
            }
            float balcony = _house.position.y, last = top["Step_Lower"];
            Assert.Less(balcony - last, 1.2f, "one jump from the lowest step to the balcony");
            Assert.Less(Mathf.Abs(top["Step_Middle"] - last), 1.2f, "from step to step");
            Assert.Less(Mathf.Abs(top["Step_Upper"] - top["Step_Middle"]), 1.2f, "from step to step");
        }

        [Test]
        public void Rocks_AreVisible_AndStayAboveTheTunnel()
        {
            BoxCollider[] roofs = _house.GetComponentsInChildren<BoxCollider>(true).Where(b => b.name.StartsWith("TunnelRoof")).ToArray();
            Assert.IsNotEmpty(roofs);
            Collider[] rocks = _passage.GetComponentsInChildren<Collider>(true);
            Assert.IsNotEmpty(rocks);
            foreach (Collider rock in rocks)
            {
                Transform piece = rock.transform;
                while (piece.parent != _passage) piece = piece.parent;
                Assert.IsTrue(piece.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled), $"{piece.name} blocks the way unseen");
                foreach (Vector3 vertex in ((MeshCollider)rock).sharedMesh.vertices.Select(rock.transform.TransformPoint))
                    foreach (BoxCollider roof in roofs)
                    {
                        Vector3 local = roof.transform.InverseTransformPoint(vertex) - roof.center;
                        if (Mathf.Abs(local.x) > roof.size.x * 0.5f || Mathf.Abs(local.z) > roof.size.z * 0.5f) continue;
                        Assert.Greater(local.y, roof.size.y * 0.5f, $"{piece.name} reaches into the tunnel at {vertex}");
                    }
            }
        }
    }
}
