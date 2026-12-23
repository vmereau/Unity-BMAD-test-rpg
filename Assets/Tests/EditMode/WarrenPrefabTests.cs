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
    /// The contract the game relies on in the generated Warren prefab (Tools/World/Build Warren Prefab), with every
    /// piece where the model script put it (not a hand-moved one): every doorway is high and wide enough and stands
    /// clear, the upper level's floors are at one height with stairs a player can climb, the three lights are night
    /// lights, the beds are the game's floor beds, and every piece is one movable object carrying its own meshes,
    /// walk boxes, colliders and lights. Sizes come from the model's parts file.
    /// </summary>
    public class WarrenPrefabTests
    {
        private const string PIECES = "Pieces/";
        private const float DOOR_HEIGHT = 2.1f, DOOR_WIDTH = 1f;   // STARTING_TOWN.md -> Camp centre
        private const float CLEAR_UNDER = 1.95f;                   // Editor/World/CLAUDE.md -> NavMesh bake
        private const float MAX_STAIR_PITCH = 40f;                 // the player's slope limit is 45
        private const int BEDS = 9;                                // WARREN_CONCEPTS.md -> Build brief
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(0f, 5000f, 1300f);

        private GameObject _instance;
        private JObject _parts;
        private WarrenBuilder.Facts _facts;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WarrenBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, $"{WarrenBuilder.PREFAB_PATH} is missing: run Tools/World/Build Warren Prefab");
            _parts = Parts();
            Assert.IsTrue(WarrenBuilder.TryRead(_parts, out _facts, out string problem), problem);
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private static JObject Parts() => JObject.Parse(File.ReadAllText(WarrenBuilder.PARTS_PATH));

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
            Assert.AreEqual(1, _instance.transform.childCount, "the root holds Pieces and nothing else");
            foreach (JToken token in _parts["pieces"])
            {
                string name = (string)token["name"];
                Transform piece = Piece(name);
                Assert.Less(Vector3.Distance(piece.localPosition, V(token["position"])), 0.001f, $"{name}: position");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(piece.localEulerAngles.y, (float)token["yaw"])), 0.01f, $"{name}: yaw");
                var names = new HashSet<string>();
                foreach (Transform child in piece) Assert.IsTrue(names.Add(child.name), $"{name}: two children are called '{child.name}'");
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
                foreach (JToken walk in token["walk"])
                {
                    Transform box = piece.Find((string)walk["name"]);
                    Assert.IsNotNull(box, $"{name}: walk box '{walk["name"]}'");
                    Assert.IsNotNull(box.GetComponent<BoxCollider>(), $"{name}/{box.name}: collider");
                }
                int colliders = ((JArray)token["colliders"]).Count;
                Transform holder = piece.Find("Colliders");
                Assert.AreEqual(colliders, holder == null ? 0 : holder.childCount, $"{name}: colliders");
                if (holder != null)
                {
                    var solid = new HashSet<string>();
                    foreach (Transform child in holder) Assert.IsTrue(solid.Add(child.name), $"{name}: two colliders are called '{child.name}'");
                }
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
            foreach ((string part, string material) in WarrenBuilder.PartMaterials)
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
            Assert.AreEqual(8, ((JArray)_parts["doors"]).Count, "three gallery huts, the loft house's three, the stilt hut's two");
            var seen = new Dictionary<string, int>();
            foreach (JToken door in _parts["doors"])
            {
                string where = $"{door["piece"]}/{door["wall"]}";
                // two doorways in one wall name: the script numbers the second header _2
                seen[where] = seen.TryGetValue(where, out int nth) ? nth + 1 : 1;
                string suffix = seen[where] > 1 ? "_" + seen[where] : "";
                float from = (float)door["from"], to = (float)door["to"], head = (float)door["head"];
                Assert.GreaterOrEqual(to - from, DOOR_WIDTH - 0.001f, $"{where}: width");
                Assert.GreaterOrEqual(head, DOOR_HEIGHT, $"{where}: height");
                // the header's box spans the doorway: a capsule-sized box under it must touch no solid collider of the piece
                Transform piece = Piece((string)door["piece"]);
                Transform header = piece.Find("Colliders/" + (string)door["wall"] + "_Header" + suffix);
                Assert.IsNotNull(header, $"{where}: header collider");
                var box = header.GetComponent<BoxCollider>();
                Vector3 centre = header.TransformPoint(box.center);
                centre.y -= box.size.y * 0.5f + DOOR_HEIGHT * 0.5f - 0.02f;   // from the header's underside down
                Vector3 half = box.size * 0.5f;
                bool alongX = half.x > half.z;
                var probe = new Vector3(alongX ? DOOR_WIDTH * 0.5f - 0.03f : 0.3f, DOOR_HEIGHT * 0.5f - 0.12f, alongX ? 0.3f : DOOR_WIDTH * 0.5f - 0.03f);
                foreach (Collider hit in Physics.OverlapBox(centre, probe, header.rotation))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger && hit.transform.parent.name == "Colliders",
                        $"{where}: '{hit.name}' stands in the doorway");
            }
        }

        [Test]
        public void UpperLevel_IsOneFloor_WithStairsAPlayerCanClimb()
        {
            float deck = _facts.DeckWorldY - _facts.GroundWorldY;
            Assert.GreaterOrEqual(deck - 0.3f, CLEAR_UNDER, "under the decks' beams");
            int stairs = 0;
            foreach (JToken token in _parts["pieces"])
                foreach (JToken walk in token["walk"])
                {
                    Vector3 euler = V(walk["euler"]), centre = V(walk["centre"]), size = V(walk["size"]);
                    float pitch = Mathf.Max(Mathf.Abs(euler.x), Mathf.Abs(euler.z));
                    string where = $"{token["name"]}/{walk["name"]}";
                    if (pitch > 0.01f)
                    {
                        stairs++;
                        Assert.LessOrEqual(pitch, MAX_STAIR_PITCH, $"{where}: pitch");
                        Assert.GreaterOrEqual(Mathf.Min(size.x, size.z), 1.2f - 0.001f, $"{where}: width");
                        continue;
                    }
                    float top = (float)token["position"][1] + centre.y + size.y * 0.5f;
                    bool lookout = (string)token["name"] == "Lookout";
                    Assert.Less(Mathf.Abs(top - (lookout ? _facts.LookoutWorldY - _facts.GroundWorldY : deck)), 0.02f, $"{where}: floor height");
                }
            Assert.AreEqual(3, stairs, "the log stair, the lookout's steps, the plank stair");
        }

        [Test]
        public void Lights_AreNightLights_OffByDay()
        {
            var lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(3, lights.Length, "the court fire, the still's firebox and the bridge lantern, nothing else");
            foreach (Light light in lights)
            {
                Assert.IsFalse(light.enabled, $"{light.transform.parent.name}: off until dusk");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), $"{light.transform.parent.name}: ClockNightLight");
            }
        }

        [Test]
        public void NothingAPlayerUses_IsModelled_BedsAreTheGamesFloorBed()
        {
            int beds = 0;
            foreach (JToken piece in _parts["pieces"])
                foreach (JToken good in piece["goods"])
                    if ((string)good["kit"] == "Bed_FloorPallet")
                        beds++;
            Assert.AreEqual(BEDS, beds, "three under the gallery, two under the stilt hut, three in the shed, one under the lean-to");
            Assert.AreEqual(BEDS, _facts.Beds);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab").GetComponent<Bed>());
            Assert.IsEmpty(_instance.GetComponentsInChildren<Bed>(true), "the prefab holds no bed: the place command adds them as goods");
        }

        [Test]
        public void Budget_IsUnderSixtyThousandTriangles()
        {
            Assert.LessOrEqual((int)_parts["total"], 60000, "spec-area-1-warren: Ask First over 60,000");
        }

        [Test]
        public void TryRead_RefusesMalformedPartsFiles_WithoutThrowing()
        {
            var cases = new List<JObject> { null, new JObject() };
            foreach (string field in new[] { "version", "centre", "groundWorldY", "pieces", "deckWorldY", "lookoutWorldY", "beds" })
            {
                JObject broken = Parts();
                broken.Remove(field);
                cases.Add(broken);
            }
            JObject wrong = Parts();
            wrong["version"] = WarrenBuilder.VERSION + 1;
            cases.Add(wrong);
            JObject piece = Parts();
            ((JObject)piece["pieces"][0]).Remove("yaw");
            cases.Add(piece);
            foreach (JObject broken in cases)
            {
                Assert.IsFalse(WarrenBuilder.TryRead(broken, out _, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
