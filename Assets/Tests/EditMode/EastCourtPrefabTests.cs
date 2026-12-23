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
    /// The contract the game relies on in the generated east court prefab (Tools/World/Build East Court Prefab), with
    /// every piece where the model script put it (not a hand-moved one): every doorway is high and wide enough and
    /// stands clear, the gateway and the hidden passage are wide enough, the fire and the lantern are night lights,
    /// and every piece is one movable object carrying its own meshes, colliders and lights. Sizes come from the
    /// model's parts file.
    /// </summary>
    public class EastCourtPrefabTests
    {
        private const string PIECES = "Pieces/";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float GATEWAY_WIDTH = 2.5f, PASSAGE_WIDTH = 1.2f;   // EAST_COURT_CONCEPTS.md -> Build brief
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 900f);

        private GameObject _instance;
        private JObject _parts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EastCourtBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{EastCourtBuilder.PREFAB_PATH} is missing: run Tools/World/Build East Court Prefab");
            _parts = Parts();
            Assert.IsTrue(EastCourtBuilder.TryRead(_parts, out _, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(EastCourtBuilder.PARTS_PATH));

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
                        Assert.IsTrue(material != null && SiteInteriors.IsCampOrKit(material.name), $"{name}/{part.name}: camp material");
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
            foreach ((string part, string material) in EastCourtBuilder.PartMaterials)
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
        public void EveryDoorway_IsHighAndWideEnough_AndStandsClear()
        {
            foreach (JToken door in _parts["doors"])
            {
                string where = $"{door["piece"]}/{door["wall"]}";
                float from = (float)door["from"], to = (float)door["to"], head = (float)door["head"];
                Assert.GreaterOrEqual(to - from, DOOR_WIDTH - 0.001f, $"{where}: width");
                Assert.GreaterOrEqual(head, DOOR_HEIGHT, $"{where}: height");
                // the header's box spans the doorway: a capsule-sized box under it must touch no collider of the piece
                Transform piece = Piece((string)door["piece"]);
                Transform header = piece.Find("Colliders/" + (string)door["wall"] + "_Header");
                Assert.IsNotNull(header, $"{where}: header collider");
                var box = header.GetComponent<BoxCollider>();
                Vector3 centre = header.TransformPoint(box.center);
                centre.y = piece.position.y + DOOR_HEIGHT * 0.5f + 0.02f;
                Vector3 half = box.size * 0.5f;
                bool alongX = half.x > half.z;
                var probe = new Vector3(alongX ? DOOR_WIDTH * 0.5f - 0.03f : 0.3f, DOOR_HEIGHT * 0.5f - 0.03f, alongX ? 0.3f : DOOR_WIDTH * 0.5f - 0.03f);
                foreach (Collider hit in Physics.OverlapBox(centre, probe, header.rotation))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger, $"{where}: '{hit.name}' stands in the doorway");
            }
        }

        [Test]
        public void Gateway_And_Passage_AreWideEnough()
        {
            Assert.GreaterOrEqual((float)_parts["gateway"]["to"] - (float)_parts["gateway"]["from"], GATEWAY_WIDTH, "gateway between its stumps");
            Assert.GreaterOrEqual((float)_parts["passage"]["to"] - (float)_parts["passage"]["from"], PASSAGE_WIDTH, "passage between its posts");
            // nothing solid of the court stands in either opening (the tarp is cloth: no collider)
            EastCourtBuilder.TryRead(_parts, out EastCourtBuilder.Facts facts, out _);
            foreach (string name in new[] { "gateway", "passage" })
            {
                float x = (float)_parts[name]["x"], from = (float)_parts[name]["from"], to = (float)_parts[name]["to"];
                Vector3 centre = Away + new Vector3(x - facts.Centre.x, 1.05f, (from + to) * 0.5f - facts.Centre.y);
                foreach (Collider hit in Physics.OverlapBox(centre, new Vector3(0.3f, 1f, (to - from) * 0.5f - 0.03f)))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger, $"{name}: '{hit.name}' stands in it");
            }
        }

        [Test]
        public void Lights_AreNightLights_OffByDay()
        {
            var lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(3, lights.Length, "the fire, the pole's lantern and the sleeping shed's, nothing else");
            foreach (Light light in lights)
            {
                Assert.IsFalse(light.enabled, $"{light.transform.parent.name}: off until dusk");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), $"{light.transform.parent.name}: ClockNightLight");
            }
        }

        [Test]
        public void NothingAPlayerUses_IsModelled_BedsAndDoorsAreTheGamesPrefabs()
        {
            // the shed's beds are goods the place command builds from Bed_FloorPallet; no piece is a door leaf
            int beds = 0;
            foreach (JToken piece in _parts["pieces"])
            {
                StringAssert.DoesNotContain("Door", (string)piece["name"], "a door is the game's door prefab, hung by the place command");
                foreach (JToken good in piece["goods"])
                    if ((string)good["kit"] == "Bed_FloorPallet")
                    {
                        Assert.AreEqual("SleepingShed", (string)piece["name"]);
                        beds++;
                    }
            }
            Assert.AreEqual(3, beds, "three floor beds under the sleeping shed");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab").GetComponent<Bed>());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Doors/Poor small door.prefab").GetComponent<DoorInteractable>());
        }

        [Test]
        public void TryRead_RefusesMalformedPartsFiles_WithoutThrowing()
        {
            var cases = new List<JObject> { null, new JObject() };
            foreach (string field in new[] { "version", "centre", "groundWorldY", "pieces", "doors" })
            {
                JObject broken = Parts();
                broken.Remove(field);
                cases.Add(broken);
            }
            JObject wrong = Parts();
            wrong["version"] = EastCourtBuilder.VERSION + 1;
            cases.Add(wrong);
            JObject door = Parts();
            ((JObject)door["doors"][0]).Remove("head");
            cases.Add(door);
            foreach (JObject broken in cases)
            {
                Assert.IsFalse(EastCourtBuilder.TryRead(broken, out _, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
