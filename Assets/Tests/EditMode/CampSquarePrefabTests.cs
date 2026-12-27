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
    /// The contract the game relies on in the generated camp square prefab (Tools/World/Build Camp Square Prefab), with every
    /// piece where the model script put it: the steps lead onto a level deck, the inner gate and the East Court's gateway are
    /// clear, the places people stand stay free, nothing solid is out of sight, the lights are night lights, every piece is one
    /// movable object, and a malformed parts file is refused whole. The prefab's root stands at the world's origin, so the
    /// positions below are the scene's.
    /// </summary>
    public class CampSquarePrefabTests
    {
        private const int BUDGET = 40000;                          // spec-area-1-camp-square
        private const float DECK = 1.55f;                          // the graybox stage's height: the arrival scene plays on it
        // Far from anything a loaded scene holds, so only the prefab's own colliders answer the overlap tests.
        private static readonly Vector3 Away = new Vector3(600f, 3000f, 900f);

        // Where people stand or walk (scene spots and waypoints: x, floor's height, z).
        private static readonly (string spot, Vector3 at)[] Spots =
        {
            ("WardenStageSpot", new Vector3(1.0f, DECK, 23.6f)), ("TamStageSpot", new Vector3(-0.1f, DECK, 24.8f)),
            ("WatchSpot", new Vector3(-9.5f, 0.05f, 25f)), ("WP_2_Square", new Vector3(-4f, DECK, 22f)),
            ("the shelter", new Vector3(8.2f, 0.1f, 6.3f)), ("RacketGuard", new Vector3(5.5f, 0.05f, 6.5f)),
        };

        private static readonly string[] Fires = { "Stage/Basket_SW", "Stage/Basket_SE", "Stage/Basket_NW", "Stage/Basket_NE", "GateTorch/Torch", "FireBasket/Fire" };

        private GameObject _instance;

        [TearDown]
        public void TearDown()
        {
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        // Unity.AI.Navigation is not referenced by this assembly: read the modifier's properties by name.
        private static T Read<T>(Component component, string property) => (T)component.GetType().GetProperty(property).GetValue(component);

        private static JObject Parts() => JObject.Parse(File.ReadAllText(CampSquareBuilder.PARTS_PATH));

        private Transform Pieces()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CampSquareBuilder.PREFAB_PATH);
            Assert.IsNotNull(prefab, "run Tools/World/Build Camp Square Prefab");
            _instance = Object.Instantiate(prefab, Away, Quaternion.identity);
            _instance.hideFlags = HideFlags.DontSave; // never saved into the open scene if a run is cut short
            Physics.SyncTransforms();
            Transform pieces = _instance.transform.Find(CampSquareBuilder.PIECES);
            Assert.IsNotNull(pieces);
            Assert.AreEqual(1, _instance.transform.childCount, "everything is under Pieces");
            return pieces;
        }

        private void AssertClear(Collider[] hits, string what)
        {
            foreach (Collider hit in hits)
                if (hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger)
                    Assert.Fail($"{what}: '{hit.transform.parent?.parent?.name}/{hit.name}' is in the way");
        }

        [Test]
        public void PartsFile_IsRead_AndAMalformedOneIsRefusedWithoutAThrow()
        {
            Assert.IsTrue(CampSquareBuilder.TryRead(Parts(), out string problem), problem);
            Assert.IsFalse(CampSquareBuilder.TryRead(null, out string none));
            Assert.IsNotNull(none);
            var edits = new (string what, System.Action<JObject> change)[]
            {
                ("version", p => p["version"] = 99),
                ("no version", p => p.Remove("version")),
                ("no pieces", p => p.Remove("pieces")),
                ("empty pieces", p => p["pieces"] = new JArray()),
                ("piece position", p => p["pieces"][0]["position"] = new JArray(1, 2)),
                ("piece yaw", p => p["pieces"][0]["yaw"] = "east"),
                ("mesh without nav", p => ((JObject)p["pieces"][0]["meshes"][0]).Remove("nav")),
                ("collider without size", p => ((JObject)p["pieces"][0]["colliders"][0]).Remove("size")),
                ("light without position", p => p["pieces"][0]["lights"] = new JArray(new JObject { ["name"] = "Torch" })),
                ("goods", p => p["pieces"][0]["goods"] = new JArray(new JObject { ["name"] = "Crate" })),
                ("lanterns", p => p["pieces"][0]["lanterns"] = new JArray(new JObject { ["name"] = "Lantern" })),
            };
            foreach ((string what, System.Action<JObject> change) in edits)
            {
                JObject broken = Parts();
                change(broken);
                Assert.IsFalse(CampSquareBuilder.TryRead(broken, out string why), what);
                Assert.IsNotNull(why, what);
            }
        }

        [Test]
        public void TheSteps_LeadOntoALevelDeck_WithNothingInTheWay()
        {
            Pieces();
            Vector3 up = Vector3.up;
            const float x = -1.7f;
            float last = 0f;
            for (float z = 19.75f; z <= 22f; z += 0.1f)            // from the lowest tread onto the deck
            {
                Vector3 from = Away + new Vector3(x, 3f, z);
                Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit floor, 4f, ~0, QueryTriggerInteraction.Ignore), $"no floor at z {z:F1}");
                float y = floor.point.y - Away.y;
                Assert.LessOrEqual(Vector3.Angle(floor.normal, up), 45f, $"z {z:F1}: too steep to walk");
                Assert.Less(y - last, 0.3f + (z < 19.8f ? 1f : 0f), $"z {z:F1}: a step higher than the player climbs");
                last = y;
                foreach (float side in new[] { -0.6f, 0f, 0.6f })
                {
                    Vector3 at = floor.point + Vector3.right * side;
                    AssertClear(Physics.OverlapCapsule(at + up * 0.75f, at + up * 1.5f, 0.3f), $"the steps at z {z:F1}");
                }
            }
            foreach (float dx in new[] { -2.4f, 0f, 2.4f })
                foreach (float dz in new[] { -2.4f, -0.5f, 2.2f })
                {
                    Assert.IsTrue(Physics.Raycast(Away + new Vector3(x + dx, DECK + 0.3f, 24.05f + dz), Vector3.down, out RaycastHit floor, 1f, ~0, QueryTriggerInteraction.Ignore));
                    Assert.AreEqual(DECK, floor.point.y - Away.y, 0.02f, $"the deck at {dx}, {dz}");
                }
        }

        [Test]
        public void TheGateways_AreClear_ForCartsAndPeople()
        {
            Pieces();
            // The inner gate: 5.4 m between the fender stones and between the leaves folded back, 4.4 m high.
            AssertClear(Physics.OverlapBox(Away + new Vector3(0f, 2.45f, 7.5f), new Vector3(2.7f, 1.9f, 3f)), "the inner gate");
            // The way into the East Court, between its two posts: Flag_3 has always stood in it, the road passes north of the pole.
            AssertClear(Physics.OverlapBox(Away + new Vector3(8.9f, 1.8f, 20.5f), new Vector3(1.2f, 1.3f, 1f)), "the East Court's gateway");
        }

        [Test]
        public void ThePlacesPeopleStand_StayFree()
        {
            Pieces();
            foreach ((string spot, Vector3 at) in Spots)
                AssertClear(Physics.OverlapCapsule(Away + at + Vector3.up * 0.45f, Away + at + Vector3.up * 1.6f, 0.3f), spot);
        }

        [Test]
        public void EveryCollider_LiesOnSomethingSeen()
        {
            Transform pieces = Pieces();
            foreach (Transform piece in pieces)
            {
                var renderers = new List<Renderer>(piece.GetComponentsInChildren<Renderer>());
                Assert.IsNotEmpty(renderers, piece.name);
                if (piece.name == "Steps") renderers.AddRange(pieces.Find("Stage").GetComponentsInChildren<Renderer>()); // their slope ends inside the deck's edge
                Bounds seen = default;
                bool any = false;
                foreach (Renderer renderer in renderers)
                {
                    if (renderer is ParticleSystemRenderer) continue;
                    if (any) seen.Encapsulate(renderer.bounds);
                    else seen = renderer.bounds;
                    any = true;
                }
                seen.Expand(0.3f);
                foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
                    Assert.IsTrue(seen.Contains(collider.bounds.min) && seen.Contains(collider.bounds.max), $"{piece.name}/{collider.name} reaches past what is drawn");
            }
        }

        [Test]
        public void Lights_AreNightLights_OffByDefault_EachWithItsPiece()
        {
            Transform pieces = Pieces();
            foreach (string path in Fires)
            {
                Transform fire = pieces.Find(path.Split('/')[0]);
                Assert.IsNotNull(fire, path);
                bool found = false;
                foreach (Transform child in fire.GetComponentsInChildren<Transform>(true)) found |= child.name == path.Split('/')[1];
                Assert.IsTrue(found, path);
            }
            Light[] lights = _instance.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(Fires.Length, lights.Length, "no other light");
            foreach (Light light in lights)
            {
                Assert.IsFalse(light.enabled, light.transform.parent.name + ": ClockNightLight switches it on at dusk");
                Assert.IsNotNull(light.GetComponentInParent<ClockNightLight>(), light.transform.parent.name);
            }
        }

        [Test]
        public void EveryPiece_StandsWhereThePartsFileSays_AndCarriesItsOwnMeshesAndColliders()
        {
            Transform pieces = Pieces();
            var listed = (JArray)Parts()["pieces"];
            Assert.AreEqual(listed.Count, pieces.childCount);
            foreach (JToken token in listed)
            {
                var name = (string)token["name"];
                Transform piece = pieces.Find(name);
                Assert.IsNotNull(piece, name);
                Assert.Less(Vector3.Distance(new Vector3((float)token["position"][0], (float)token["position"][1], (float)token["position"][2]), piece.localPosition), 0.001f, name + " position");
                Assert.AreEqual(0f, Mathf.DeltaAngle((float)token["yaw"], piece.localEulerAngles.y), 0.01f, name + " yaw");
                foreach (JToken mesh in token["meshes"])
                {
                    var part = (string)mesh["part"];
                    Transform model = piece.Find(part);
                    Assert.IsNotNull(model, $"{name} has no mesh '{part}'");
                    Assert.AreEqual(Vector3.zero, model.localPosition, $"{name}/{part}: modelled round the piece's own origin");
                    if (part == "Banner")
                        Assert.AreEqual("M_Camp_FlagCloth", model.GetComponentInChildren<Renderer>().sharedMaterial.name, name + ": the Company's red cloth");
                    Component modifier = model.GetComponent("NavMeshModifier");
                    if ((string)mesh["nav"] == "walk")
                    {
                        Assert.IsNull(modifier, $"{name}/{part} is walked on");
                        continue;
                    }
                    Assert.IsNotNull(modifier, $"{name}/{part}: meets the bake as Not Walkable or left out");
                    if ((string)mesh["nav"] == "ignore") Assert.IsTrue(Read<bool>(modifier, "ignoreFromBuild"), $"{name}/{part}");
                    else Assert.IsTrue(Read<bool>(modifier, "overrideArea") && Read<int>(modifier, "area") == 1, $"{name}/{part} is Not Walkable");
                }
                Transform holder = piece.Find("Colliders");
                Assert.AreEqual(((JArray)token["colliders"]).Count + ((JArray)token["walk"]).Count, piece.GetComponentsInChildren<Collider>(true).Length, name + " colliders");
                if (((JArray)token["colliders"]).Count > 0) Assert.IsNotNull(holder, name);
                Transform navmesh = piece.Find("NavMesh");
                Assert.AreEqual(((JArray)token["notWalkable"]).Count, navmesh == null ? 0 : navmesh.childCount, name + " Not Walkable volumes");
                foreach (JToken box in token["colliders"])
                    foreach (JToken side in box["size"]) Assert.Greater((float)side, 0.01f, name + "/" + box["name"] + " has a side of no thickness");
            }
        }

        [Test]
        public void TheSquare_StaysInsideItsTriangleBudget()
        {
            JObject parts = Parts();
            Assert.LessOrEqual((int)parts["total"], BUDGET);
            int sum = 0;
            foreach (JProperty mesh in ((JObject)parts["triangles"]).Properties()) sum += (int)mesh.Value;
            Assert.AreEqual((int)parts["total"], sum);
        }

        [TestCase("InnerGate", true)]
        [TestCase("InnerGate/GuardHut/Roof", true)]
        [TestCase("CampCentre/Stage/Post", true)]
        [TestCase("CampCentre/Flag_4/Cloth", true)]
        [TestCase("CampCentre/Flag_InnerGate_West", true)]
        [TestCase("CampCentre/Flag_Warehouse/Pole", false)]
        [TestCase("CampCentre", false)]
        [TestCase("InnerGateway", false)]
        public void Sites_LeavesOutWhatTheSquareReplaced_AndKeepsTheRest(string path, bool replaced)
        {
            Assert.IsTrue(CampSquareBuilder.Stands, "the prefab exists, so Sites builds no graybox square");
            Assert.AreEqual(replaced, CampSquareBuilder.Replaces(path));
        }
    }
}
