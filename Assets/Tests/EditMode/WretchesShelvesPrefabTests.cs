using System.Collections.Generic;
using System.IO;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The contract the game relies on in the generated Wretches' Shelves prefab (Tools/World/Build Wretches Shelves
    /// Prefab), with every piece where the model script put it (not a hand-moved one): every piece is one movable
    /// object carrying its own meshes, colliders and lights, the burrow's mouth stands clear, the fire and the lamp
    /// are night lights, the beds are the game's own, and a malformed parts file is refused. Sizes come from the
    /// model's parts file.
    /// </summary>
    public class WretchesShelvesPrefabTests
    {
        private const string PIECES = "Pieces/";
        // WRETCHES_SHELVES_CONCEPTS.md -> Build brief: the deck's underside limits the mouth to under the camp's 2.1 m
        private const float MOUTH_HEIGHT = 1.8f, MOUTH_WIDTH = 1f;
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private JObject _parts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WretchesShelvesBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{WretchesShelvesBuilder.PREFAB_PATH} is missing: run Tools/World/Build Wretches Shelves Prefab");
            _parts = Parts();
            Assert.IsTrue(WretchesShelvesBuilder.TryRead(_parts, out _, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(WretchesShelvesBuilder.PARTS_PATH));

        private Transform Piece(string name)
        {
            Transform piece = _instance.transform.Find(PIECES + name);
            Assert.IsNotNull(piece, $"the prefab has no piece '{name}'");
            return piece;
        }

        private static Vector3 V(JToken a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_WithItsOwnChildren()
        {
            Assert.AreEqual(((JArray)_parts["pieces"]).Count, _instance.transform.Find("Pieces").childCount, "one object per piece, nothing else");
            foreach (JToken token in _parts["pieces"])
            {
                string name = (string)token["name"];
                Transform piece = Piece(name);
                Assert.Less(Vector3.Distance(piece.localPosition, V(token["position"])), 0.001f, $"{name}: position");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(piece.localEulerAngles.y, (float)token["yaw"])), 0.01f, $"{name}: yaw");
                foreach (JToken mesh in token["meshes"])
                {
                    Transform part = piece.Find((string)mesh["part"]);
                    Assert.IsNotNull(part, $"{name}: mesh '{mesh["part"]}'");
                    Assert.IsNotNull(part.GetComponent<MeshRenderer>(), $"{name}/{part.name}: renderer");
                    // the test assembly does not reference Unity.AI.Navigation: read the modifier's serialized fields
                    Component modifier = part.GetComponent("NavMeshModifier");
                    SerializedObject so = modifier == null ? null : new SerializedObject(modifier);
                    switch ((string)mesh["nav"])
                    {
                        case "notWalkable":
                            Assert.IsTrue(so != null && so.FindProperty("m_OverrideArea").boolValue && so.FindProperty("m_Area").intValue == 1, $"{name}/{part.name}: Not Walkable");
                            break;
                        case "ignore":
                            Assert.IsTrue(so != null && so.FindProperty("m_IgnoreFromBuild").boolValue, $"{name}/{part.name}: left out of the bake");
                            break;
                        default:
                            Assert.IsNull(modifier, $"{name}/{part.name}: baked as it is");
                            break;
                    }
                    foreach (Material material in part.GetComponent<MeshRenderer>().sharedMaterials)
                        Assert.IsTrue(material != null && material.name.StartsWith("M_Camp_"), $"{name}/{part.name}: camp material");
                }
                int colliders = ((JArray)token["colliders"]).Count;
                Transform holder = piece.Find("Colliders");
                Assert.AreEqual(colliders, holder == null ? 0 : holder.childCount, $"{name}: colliders");
                int volumes = ((JArray)token["notWalkable"]).Count;
                Transform nav = piece.Find("NavMesh");
                Assert.AreEqual(volumes, nav == null ? 0 : nav.childCount, $"{name}: Not Walkable volumes");
                foreach (JToken light in token["lights"]) Assert.IsNotNull(piece.Find((string)light["name"]), $"{name}: light '{light["name"]}'");
                foreach (JToken lantern in token["lanterns"]) Assert.IsNotNull(piece.Find((string)lantern["name"]), $"{name}: lantern '{lantern["name"]}'");
            }
        }

        [Test]
        public void PartMaterials_AreOnTheirParts()
        {
            foreach ((string part, string material) in WretchesShelvesBuilder.PartMaterials)
            {
                int found = 0;
                foreach (JToken token in _parts["pieces"])
                {
                    Transform mesh = Piece((string)token["name"]).Find(part);
                    if (mesh == null) continue;
                    found++;
                    foreach (Material used in mesh.GetComponent<MeshRenderer>().sharedMaterials) Assert.AreEqual(material, used.name, $"{token["name"]}/{part}");
                }
                Assert.Greater(found, 0, $"no piece has a part '{part}'");
            }
        }

        [Test]
        public void TheWaysUp_AndTheDeck_HaveWalkBoxes()
        {
            foreach (string name in new[] { "Shelf_West", "Shelf_North", "LogStair", "PlankRamp", "Perch", "Burrow" })
                Assert.Greater(Piece(name).GetComponentsInChildren<BoxCollider>().Length, 0, $"{name}: a box to walk on");
        }

        [Test]
        public void BurrowMouth_StandsClear()
        {
            Transform burrow = Piece("Burrow");
            // a person-sized box just inside the sill, in the burrow's frame (+z into the bank)
            Vector3 centre = burrow.TransformPoint(new Vector3(0f, 0.03f + MOUTH_HEIGHT * 0.5f, 0.4f));
            foreach (Collider hit in Physics.OverlapBox(centre, new Vector3(MOUTH_WIDTH * 0.5f, MOUTH_HEIGHT * 0.5f, 0.3f), burrow.rotation))
                Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger, $"'{hit.name}' stands in the burrow's mouth");
        }

        [Test]
        public void Lights_AreNightLights_OffByDay()
        {
            var lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(2, lights.Length, "the fire and the lamp at the shelf's corner, nothing else");
            foreach (Light light in lights)
            {
                Assert.IsFalse(light.enabled, $"{light.transform.parent.name}: off until dusk");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), $"{light.transform.parent.name}: ClockNightLight");
            }
        }

        [Test]
        public void Beds_AreTheGamesFloorBed_FiveOfThem()
        {
            int beds = 0;
            foreach (JToken piece in _parts["pieces"])
                foreach (JToken good in piece["goods"])
                    if ((string)good["kit"] == "Bed_FloorPallet") beds++;
            Assert.AreEqual(5, beds, "three bays under the shelf, the open hovel, the lean-to");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab").GetComponent<Bed>());
        }

        [Test]
        public void Triangles_StayUnderTheBudget()
        {
            Assert.LessOrEqual((int)_parts["total"], 40000, "spec-area-1-wretches-shelves: under 40,000 triangles");
        }

        [Test]
        public void BankDrift_IsTheLargestDifferenceAlongTheRim_AndInfiniteForAnotherGrid()
        {
            var rim = new[,] { { 1f, 1f, 1f }, { 1f, 9f, 1f }, { 1f, 1f, 1f } };
            var sunk = (float[,])rim.Clone();
            sunk[1, 1] = -3f;   // a corner inside the hole, sunk by the place command
            Assert.AreEqual(0f, WretchesShelvesBuilder.BankDrift(rim, sunk));
            var fitted = new[,] { { 1f, 2f }, { 3f, 4f } };
            Assert.AreEqual(0f, WretchesShelvesBuilder.BankDrift(fitted, (float[,])fitted.Clone()));
            Assert.AreEqual(0.5f, WretchesShelvesBuilder.BankDrift(fitted, new[,] { { 1f, 2.1f }, { 2.5f, 4f } }), 1e-5f);
            Assert.IsTrue(float.IsPositiveInfinity(WretchesShelvesBuilder.BankDrift(fitted, new float[2, 3])));
            Assert.IsTrue(float.IsPositiveInfinity(WretchesShelvesBuilder.BankDrift(fitted, null)));
        }

        [Test]
        public void CutBurrowHole_OpensOnlyTheHolesCells()
        {
            Assert.IsTrue(WretchesShelvesBuilder.TryRead(_parts, out WretchesShelvesBuilder.Facts facts, out _));
            var holes = new bool[1024, 1024];
            for (int z = 0; z < 1024; z++)
                for (int x = 0; x < 1024; x++)
                    holes[z, x] = true;
            Assert.IsTrue(WretchesShelvesBuilder.CutBurrowHole(holes, new Vector2(-500f, -500f), 1000f));
            int open = 0;
            for (int z = 0; z < 1024; z++)
                for (int x = 0; x < 1024; x++)
                    if (!holes[z, x]) open++;
            Assert.AreEqual((facts.BankHeights.GetLength(0) - 1) * (facts.BankHeights.GetLength(1) - 1), open, "the cells the model was fitted to");
        }

        [Test]
        public void TryRead_RefusesMalformedPartsFiles_WithoutThrowing()
        {
            var cases = new List<JObject> { null, new JObject() };
            foreach (string field in new[] { "version", "centre", "groundWorldY", "pieces", "hole", "bank" })
            {
                JObject broken = Parts();
                broken.Remove(field);
                cases.Add(broken);
            }
            JObject wrong = Parts();
            wrong["version"] = WretchesShelvesBuilder.VERSION + 1;
            cases.Add(wrong);
            JObject ragged = Parts();
            ((JArray)ragged["bank"]["heights"][0]).RemoveAt(0);
            cases.Add(ragged);
            foreach (JObject broken in cases)
            {
                Assert.IsFalse(WretchesShelvesBuilder.TryRead(broken, out _, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
