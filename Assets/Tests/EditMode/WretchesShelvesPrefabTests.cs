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
    /// object carrying its own meshes, colliders and lights, the burrow's mouth and every doorway stand clear, the
    /// fire and the lamp are night lights, the beds are the game's own, the terrain holes are the cells the model was
    /// fitted to, and a malformed parts file is refused. Sizes come from the model's parts file.
    /// </summary>
    public class WretchesShelvesPrefabTests
    {
        private const string PIECES = "Pieces/";
        // WRETCHES_SHELVES_CONCEPTS.md -> Build brief: the deck's underside limits the mouth to under the camp's 2.1 m
        private const float MOUTH_HEIGHT = 1.8f, MOUTH_WIDTH = 1f;
        // Camp rule: a doorway is 1 m wide and 2.1 m high. Tested a little inside both, so a board's ragged end does not fail it.
        private const float DOOR_HEIGHT = 2f, DOOR_WIDTH = 0.9f;
        private static readonly Vector2 TerrainMin = new Vector2(-500f, -500f);
        private const float TERRAIN_SIZE = 1000f;
        private const int HOLE_MAP = 1024;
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
            foreach (string name in new[] { "Shelf_West", "Shelf_North", "LogStair", "PlankRamp", "Perch", "Burrow", "Bank_West" })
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
        public void EveryRoomAndHovel_HasADoorwayThatStandsClear_AndOneBed()
        {
            int rooms = 0;
            foreach (JToken token in _parts["pieces"])
            {
                string name = (string)token["name"];
                if (!name.StartsWith("ShelfRoom_") && !name.StartsWith("Hovel_")) continue;
                rooms++;
                Assert.IsTrue(token["door"] is JArray door && door.Count == 3, $"{name}: 'door' (the middle of its sill, the piece's frame)");
                Transform piece = Piece(name);
                // a person-sized box through the wall's thickness, from 5 cm over the sill
                Vector3 centre = piece.TransformPoint(V(token["door"]) + Vector3.up * (0.05f + DOOR_HEIGHT * 0.5f));
                foreach (Collider hit in Physics.OverlapBox(centre, new Vector3(DOOR_WIDTH * 0.5f, DOOR_HEIGHT * 0.5f, 0.3f), piece.rotation))
                    Assert.IsFalse(hit.transform.IsChildOf(_instance.transform) && !hit.isTrigger, $"{name}: '{hit.transform.parent.parent.name}/{hit.name}' stands in the doorway");
                Assert.AreEqual(1, Beds(token), $"{name}: one floor bed inside");
            }
            Assert.AreEqual(8, rooms, "four rooms on the shelf, four hovels in the yard");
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

        private static int Beds(JToken piece)
        {
            int beds = 0;
            foreach (JToken good in piece["goods"])
                if ((string)good["kit"] == "Bed_FloorPallet") beds++;
            return beds;
        }

        [Test]
        public void Beds_AreTheGamesFloorBed_Fourteen()
        {
            int beds = 0, alcoves = 0;
            foreach (JToken piece in _parts["pieces"])
            {
                beds += Beds(piece);
                string name = (string)piece["name"];
                if (name.StartsWith("Alcove_"))
                {
                    alcoves++;
                    Assert.AreEqual(1, Beds(piece), $"{name}: one bed");
                }
                if (name == "Burrow") Assert.AreEqual(2, Beds(piece), "the burrow sleeps two");
            }
            Assert.AreEqual(3, alcoves, "three alcoves under the west arm");
            Assert.AreEqual(14, beds, "four rooms, three alcoves, two in the burrow, four hovels, the lean-to");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab").GetComponent<Bed>());
        }

        [Test]
        public void Triangles_StayUnderTheBudget()
        {
            Assert.LessOrEqual((int)_parts["total"], 40000, "spec-area-1-wretches-shelves-rooms: under 40,000 triangles");
        }

        [Test]
        public void BankDrift_ComparesTheRimOfTheHoles_AndIsInfiniteForAnotherGrid()
        {
            // a block of 2 x 2 hole cells in a window of 3 x 2 cells: one inner corner, eight on the rim, three that touch no hole
            var cells = new HashSet<Vector2Int> { new Vector2Int(10, 20), new Vector2Int(11, 20), new Vector2Int(10, 21), new Vector2Int(11, 21) };
            var window = new RectInt(10, 20, 3, 2);
            Assert.IsTrue(WretchesShelvesBuilder.IsInner(cells, 11, 21));
            Assert.IsTrue(WretchesShelvesBuilder.IsRim(cells, 10, 20) && WretchesShelvesBuilder.IsRim(cells, 12, 21) && WretchesShelvesBuilder.IsRim(cells, 11, 22));
            Assert.IsFalse(WretchesShelvesBuilder.IsRim(cells, 11, 21) || WretchesShelvesBuilder.IsRim(cells, 13, 21));
            var fitted = new float[3, 4];
            var now = (float[,])fitted.Clone();
            now[1, 1] = -3f;    // the inner corner, sunk by the place command
            now[1, 3] = 2f;     // ground the holes do not touch
            Assert.AreEqual(0f, WretchesShelvesBuilder.BankDrift(fitted, now, cells, window));
            now[2, 1] = 0.5f;   // a corner on the rim
            Assert.AreEqual(0.5f, WretchesShelvesBuilder.BankDrift(fitted, now, cells, window), 1e-5f);
            Assert.IsTrue(float.IsPositiveInfinity(WretchesShelvesBuilder.BankDrift(fitted, new float[3, 3], cells, window)));
            Assert.IsTrue(float.IsPositiveInfinity(WretchesShelvesBuilder.BankDrift(fitted, null, cells, window)));
            Assert.IsTrue(float.IsPositiveInfinity(WretchesShelvesBuilder.BankDrift(fitted, now, cells, new RectInt(10, 20, 2, 2))));
        }

        [Test]
        public void Overlaps_TellsACellUnderATurnedPanel()
        {
            var cell = new Rect(0f, 0f, 1f, 1f);
            // a panel 0.6 m thick and 3.5 m long, turned 45 degrees: its long side passes 0.1 m beyond the cell's corner, then through it
            Vector2 away = new Vector2(1f, 1f) + new Vector2(0.7071f, 0.7071f) * 0.4f;
            Assert.IsFalse(WretchesShelvesBuilder.Overlaps(cell, away, new Vector2(3.5f, 0.6f), 45f));
            Vector2 over = new Vector2(1f, 1f) + new Vector2(0.7071f, 0.7071f) * 0.2f;
            Assert.IsTrue(WretchesShelvesBuilder.Overlaps(cell, over, new Vector2(3.5f, 0.6f), 45f));
            Assert.IsTrue(WretchesShelvesBuilder.Overlaps(cell, new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.1f), 30f), "a box inside the cell");
            Assert.IsFalse(WretchesShelvesBuilder.Overlaps(cell, new Vector2(3f, 0.5f), new Vector2(0.6f, 3.5f), 0f));
        }

        [Test]
        public void TheHoles_AreTheCellsTheModelWasFittedTo_AndCutHolesOpensOnlyThem()
        {
            Assert.IsTrue(WretchesShelvesBuilder.TryRead(_parts, out WretchesShelvesBuilder.Facts facts, out _));
            HashSet<Vector2Int> cells = WretchesShelvesBuilder.Cells(facts.Holes, TerrainMin, TERRAIN_SIZE, HOLE_MAP);
            Assert.AreEqual(WretchesShelvesBuilder.Cells(WretchesShelvesBuilder.Holes, TerrainMin, TERRAIN_SIZE, HOLE_MAP), cells, "the parts file's holes are the builder's: capture the ground and rerun the script");
            Assert.AreEqual(21, cells.Count, "nine along the west bank, twelve in the north bank");
            RectInt window = WretchesShelvesBuilder.Window(cells);
            Assert.AreEqual(window.height + 1, facts.BankHeights.GetLength(0), "the captured window's rows");
            Assert.AreEqual(window.width + 1, facts.BankHeights.GetLength(1), "the captured window's columns");

            var holes = new bool[HOLE_MAP, HOLE_MAP];
            for (int z = 0; z < HOLE_MAP; z++)
                for (int x = 0; x < HOLE_MAP; x++)
                    holes[z, x] = true;
            Assert.IsTrue(WretchesShelvesBuilder.CutHoles(holes, TerrainMin, TERRAIN_SIZE));
            int open = 0;
            for (int z = 0; z < HOLE_MAP; z++)
                for (int x = 0; x < HOLE_MAP; x++)
                    if (!holes[z, x])
                    {
                        open++;
                        Assert.IsTrue(cells.Contains(new Vector2Int(x, z)), $"cell {x}, {z} is no hole of the model's");
                    }
            Assert.AreEqual(cells.Count, open);
        }

        [Test]
        public void TryRead_RefusesMalformedPartsFiles_WithoutThrowing()
        {
            var cases = new List<JObject> { null, new JObject() };
            foreach (string field in new[] { "version", "centre", "groundWorldY", "pieces", "holes", "bank" })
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
            JObject flat = Parts();
            ((JArray)flat["holes"][0])[2] = flat["holes"][0][0];   // a hole with no width
            cases.Add(flat);
            JObject none = Parts();
            ((JArray)none["holes"]).Clear();
            cases.Add(none);
            foreach (JObject broken in cases)
            {
                Assert.IsFalse(WretchesShelvesBuilder.TryRead(broken, out _, out string problem));
                Assert.IsNotEmpty(problem);
            }
        }
    }
}
