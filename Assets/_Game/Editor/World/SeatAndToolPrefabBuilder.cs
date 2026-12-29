using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.AI;
using Game.Animations;
using Game.Core;
using Game.NPC;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Builds the routine activity props (spec-npc-activities-seats): the seat prefabs (<see cref="SEAT_FOLDER"/>: a bench and
    /// a log with two places, a stool with one, and the interior kit's bench, chair, stool and settle; one <see cref="Seat"/>
    /// per place), the placeholder tools held
    /// while working (<see cref="TOOL_FOLDER"/>: the kit axe, a script-built pickaxe), the <c>OnSeatRequested</c> event and
    /// the <see cref="NpcActivityCatalogSO"/> asset (filled once, when it has no work entry). Idempotent: every prefab is
    /// rebuilt in place (GUIDs kept).
    /// </summary>
    public static class SeatAndToolPrefabBuilder
    {
        private const string TAG = "[SeatAndToolPrefabBuilder]";
        public const string SEAT_FOLDER = "Assets/_Game/Prefabs/World/Seats";
        public const string TOOL_FOLDER = "Assets/_Game/Prefabs/World/Tools";
        public const string MESH_FOLDER = "Assets/_Game/Art/Environment/Camp/models/tools";
        public const string EVENT_PATH = "Assets/_Game/Data/Events/OnSeatRequested.asset";
        public const string CATALOG_PATH = "Assets/_Game/Data/Config/NpcActivityCatalog.asset";

        private const string BENCH_MODEL = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Bench.prefab";
        private const string STOOL_MODEL = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Stool_Short.prefab";
        private const string LOG_MODEL = "Assets/Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/SM_Log_Wide_B.prefab";
        private const string AXE_MODEL = "Assets/Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/SM_Axe_01.prefab";
        private const string AXE_VISUAL = "Assets/_Game/Prefabs/Items/Weapons/Swords/Axe/Axe_Visual.prefab";
        private const string BASKET_MODEL = "Assets/Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/SM_WickedBasket_01a.prefab";
        private const string SHEAF_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Sheaf.mat";
        private const string WHEAT_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Wheat.mat";
        private const string WOOD_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_PoleWood.mat";
        private const string IRON_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Iron.mat";

        /// <summary>
        /// Height over the root of the seat the sit clips are made for. Measured in Play on the player and three workers
        /// (2026-12-23): the clothed underside is 0.333 m over the root, 3 cm more is what a seat presses in.
        /// </summary>
        public const float SIT_CLIP_SEAT_HEIGHT = 0.36f;
        /// <summary>
        /// Seat surface of every prefab here: the clips' legs only reach the floor from about 0.36 m, so a higher model is
        /// lowered to this (the log sinks into the ground, the others get shorter).
        /// </summary>
        public const float SEAT_TOP = 0.385f;
        /// <summary>The lower tier of the East Court's lining over the sunk square's floor: <c>SEAT</c> in build_groundworks.py.</summary>
        public const float LEDGE = 0.36f;
        /// <summary>Approach point, metres in front of the seat surface's centre (clear of the seat for the NavMesh agent).</summary>
        public const float APPROACH_DISTANCE = 0.65f;
        /// <summary>Approach behind a table bench: the middle of the 0.88 m aisle between two rows of tables set 2.5 m apart.</summary>
        public const float BEHIND_DISTANCE = 0.57f;
        /// <summary>Approach beside a chair or a stool.</summary>
        public const float BESIDE_DISTANCE = 0.62f;
        private const float BENCH_END = 1.5f; // past the end of the 2.16 m table bench
        private static readonly Vector4 IronUv = new Vector4(0.04f, 0.17f, 0.42f, 0.055f); // T_Iron's plain patch

        [MenuItem("Tools/World/Build Seat And Tool Prefabs")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        public static string Build()
        {
            EnsureFolder(SEAT_FOLDER);
            EnsureFolder(TOOL_FOLDER);
            EnsureFolder(MESH_FOLDER);
            var seatEvent = LoadOrCreate<GameEventSO_SeatRequest>(EVENT_PATH);
            var report = new List<string>
            {
                // Bench and log: long axis local Z, sitters face +X.
                BuildSeat("Seat_Bench", BENCH_MODEL, seatEvent, Vector3.right, new[] { -0.5f, 0.5f }, Vector3.forward),
                BuildSeat("Seat_Log", LOG_MODEL, seatEvent, Vector3.right, new[] { -0.4f, 0.4f }, Vector3.forward, sunk: true),
                BuildSeat("Seat_Stool", STOOL_MODEL, seatEvent, Vector3.forward, new[] { 0f }, Vector3.right),
                // The interior kit's: sitters face +Z, places and solid boxes from InteriorKit.json.
                BuildKitSeat("Seat_TableBench", "Bench_Table", "Bench", seatEvent, SeatSide.Behind),
                BuildKitSeat("Seat_TableBench_Wall", "Bench_Table", "Bench", seatEvent, SeatSide.Ends),
                BuildKitSeat("Seat_Chair", "Chair", "Chair", seatEvent, SeatSide.Right),
                BuildKitSeat("Seat_KitStool", "Stool", "Stool", seatEvent, SeatSide.Behind),
                BuildKitSeat("Seat_Settle", "Settle", "Settle", seatEvent, SeatSide.Front),
                BuildLedgeSeat("Seat_PitLedge", seatEvent),
            };
            GameObject axe = BuildAxe();
            GameObject pickaxe = BuildPickaxe();
            GameObject basket = BuildHarvestBasket();
            BuildCatalog(axe, pickaxe, basket);
            BuildMeals();
            AssetDatabase.SaveAssets();
            return string.Join("; ", report) + $"; tools {axe.name}, {pickaxe.name}, {basket.name}; catalog {CATALOG_PATH}";
        }

        // --- Seats ---

        private static string BuildSeat(string name, string modelPath, GameEventSO_SeatRequest seatEvent, Vector3 facing,
            float[] places, Vector3 along, bool sunk = false)
        {
            var model = Load<GameObject>(modelPath);
            var root = new GameObject(name);
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                instance.name = "Model";
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
                if (sunk) instance.transform.localPosition += Vector3.down * (bounds.max.y - SEAT_TOP);
                else instance.transform.localScale = Vector3.Scale(instance.transform.localScale, new Vector3(1f, SEAT_TOP / bounds.max.y, 1f));
                MeshRenderer[] outline = instance.GetComponentsInChildren<MeshRenderer>()
                    .Where(r => r.GetComponentInParent<LODGroup>() == null || r.name.EndsWith("LOD0") || !r.name.Contains("_LOD"))
                    .ToArray();
                const float top = SEAT_TOP;
                for (int i = 0; i < places.Length; i++)
                {
                    Vector3 centre = new Vector3(bounds.center.x, 0f, bounds.center.z) + along * places[i];
                    AddPlace(root.transform, Suffix(i, places.Length), centre, Quaternion.LookRotation(facing), top,
                        places.Length == 1 ? 0.45f : 0.7f, seatEvent, name.Replace("Seat_", ""), outline);
                }
                string path = $"{SEAT_FOLDER}/{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return $"{name} ({places.Length} place(s), seat top {top:F2} m)";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // Names unique in the prefab: a repeated name gets new file ids on every rebuild (scene overrides lost).
        private static string Suffix(int place, int places) => places == 1 ? "" : "_" + (char)('A' + place);

        private static void AddPlace(Transform root, string suffix, Vector3 centre, Quaternion rotation, float top, float width,
            GameEventSO_SeatRequest seatEvent, string nameTag, IReadOnlyList<Renderer> outline)
        {
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer < 0) throw new InvalidOperationException("no Interactable layer");
            var slot = new GameObject("Seat" + suffix) { layer = layer };
            slot.transform.SetParent(root, false);
            slot.transform.SetLocalPositionAndRotation(centre, rotation);

            var anchor = new GameObject("SitAnchor" + suffix).transform;
            anchor.SetParent(slot.transform, false);
            anchor.localPosition = new Vector3(0f, top - SIT_CLIP_SEAT_HEIGHT, 0f);
            var approach = new GameObject("Approach" + suffix).transform;
            approach.SetParent(slot.transform, false);
            approach.localPosition = new Vector3(0f, 0f, APPROACH_DISTANCE);

            // Trigger over the seat, above the model's own collider: the interaction ray meets it first.
            var box = slot.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, top + 0.15f, 0f);
            box.size = new Vector3(width, 0.5f, 0.45f);

            var so = new SerializedObject(slot.AddComponent<Seat>());
            so.FindProperty("_approach").objectReferenceValue = approach;
            so.FindProperty("_sitAnchor").objectReferenceValue = anchor;
            so.FindProperty("_onSeatRequested").objectReferenceValue = seatEvent;
            so.FindProperty("_nameTag").stringValue = nameTag;
            so.ApplyModifiedPropertiesWithoutUndo();

            var hso = new SerializedObject(slot.AddComponent<InteractionHighlight>());
            SerializedProperty targets = hso.FindProperty("_targets");
            targets.arraySize = outline.Count;
            for (int r = 0; r < outline.Count; r++) targets.GetArrayElementAtIndex(r).objectReferenceValue = outline[r];
            hso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// One place on the edge of the East Court's sunk square: two worn boards laid on the lining's lower tier, which is
        /// <see cref="LEDGE"/> over the floor (build_groundworks.py, SEAT). Root on the floor under the seat, sitter faces +Z.
        /// No collider of its own: the lining's box carries whoever stands there.
        /// </summary>
        private static string BuildLedgeSeat(string name, GameEventSO_SeatRequest seatEvent)
        {
            string path = $"{MESH_FOLDER}/PitLedgeBoards_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            BuildLedgeMesh(mesh);
            EditorUtility.SetDirty(mesh);
            var root = new GameObject(name);
            try
            {
                var boards = new GameObject("Boards");
                boards.transform.SetParent(root.transform, false);
                boards.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = boards.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Load<Material>($"Assets/_Game/Art/Environment/Camp/Materials/{DistrictWoods.Woods[DistrictWoods.EAST_COURT].board}.mat");
                AddPlace(root.transform, "", Vector3.zero, Quaternion.identity, SEAT_TOP, 0.7f, seatEvent, "Bench", new Renderer[] { renderer });
                PrefabUtility.SaveAsPrefabAsset(root, $"{SEAT_FOLDER}/{name}.prefab");
                return $"{name} (1 place, seat top {SEAT_TOP:F3} m)";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // The camp's wood holds ten planks per tile in V, 2 m per tile along the grain (U): one board, one plank.
        private static void BuildLedgeMesh(Mesh mesh)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float length, float v, float wide)   // a-b along the grain, clockwise from outside
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                uvs.AddRange(new[] { new Vector2(u, v), new Vector2(u + length, v), new Vector2(u + length, v + wide), new Vector2(u, v + wide) });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            foreach ((float x0, float x1, float z0, float z1, int plank, float shift) in new[] { (-0.39f, 0.37f, -0.165f, -0.008f, 3, 0.2f), (-0.36f, 0.4f, 0.006f, 0.17f, 7, 0.55f) })
            {
                const float low = LEDGE - 0.005f, top = SEAT_TOP;
                float v = plank * 0.1f + 0.015f, length = (x1 - x0) * 0.5f;
                Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
                Quad(P(x1, top, z0), P(x0, top, z0), P(x0, top, z1), P(x1, top, z1), shift, length, v, 0.07f);
                Quad(P(x1, low, z1), P(x1, top, z1), P(x0, top, z1), P(x0, low, z1), shift, 0.02f, v, 0.07f);
                Quad(P(x0, low, z0), P(x0, top, z0), P(x1, top, z0), P(x1, low, z0), shift, 0.02f, v, 0.07f);
                Quad(P(x1, low, z0), P(x1, top, z0), P(x1, top, z1), P(x1, low, z1), shift, 0.02f, v, 0.07f);
                Quad(P(x0, low, z1), P(x0, top, z1), P(x0, top, z0), P(x0, low, z0), shift, 0.02f, v, 0.07f);
            }
            mesh.Clear();
            mesh.name = "PitLedgeBoards_Mesh";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        private static string BuildKitSeat(string name, string model, string nameTag, GameEventSO_SeatRequest seatEvent, SeatSide side)
        {
            JObject part = InteriorKitBuilder.Part(model) ?? throw new InvalidOperationException($"no '{model}' in the interior kit");
            var root = new GameObject(name);
            try
            {
                Transform instance = InteriorKitBuilder.AddModel(root.transform, model, part);
                var outline = instance.GetComponentsInChildren<MeshRenderer>();
                var seats = (JArray)part["seats"];
                const float top = SEAT_TOP;
                float lower = SEAT_TOP / InteriorKitBuilder.Vector(seats[0]["seatTop"]).y;
                instance.localScale = Vector3.Scale(instance.localScale, new Vector3(1f, lower, 1f));
                foreach (BoxCollider box in root.GetComponents<BoxCollider>())
                {
                    box.center = Vector3.Scale(box.center, new Vector3(1f, lower, 1f));
                    box.size = Vector3.Scale(box.size, new Vector3(1f, lower, 1f));
                }
                for (int i = 0; i < seats.Count; i++)
                {
                    Vector3 at = InteriorKitBuilder.Vector(seats[i]["seatTop"]);
                    AddPlace(root.transform, Suffix(i, seats.Count), new Vector3(at.x, 0f, at.z), Quaternion.Euler(0f, (float)seats[i]["yaw"], 0f), top,
                        seats.Count == 1 ? 0.45f : 0.68f, seatEvent, nameTag, outline);
                }
                SetApproach(root.transform, side);
                PrefabUtility.SaveAsPrefabAsset(root, $"{SEAT_FOLDER}/{name}.prefab");
                return $"{name} ({seats.Count} place(s), seat top {top:F2} m, approach {side})";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// Puts the approach of every place of a seat prefab (or an instance of one) on <paramref name="side"/> of its sitter:
        /// where he stands before sitting down and after getting up. It has to be free floor on the NavMesh: a bench against a
        /// wall takes <see cref="SeatSide.Ends"/>, a chair drawn up to a table a side.
        /// </summary>
        public static void SetApproach(Transform seatRoot, SeatSide side)
        {
            foreach (Seat seat in seatRoot.GetComponentsInChildren<Seat>(true))
            {
                Transform slot = seat.transform;
                Vector3 inRoot = seatRoot.InverseTransformPoint(slot.position);
                Vector3 local = side switch
                {
                    SeatSide.Behind => new Vector3(0f, 0f, -BEHIND_DISTANCE),
                    SeatSide.Left => new Vector3(-BESIDE_DISTANCE, 0f, 0f),
                    SeatSide.Right => new Vector3(BESIDE_DISTANCE, 0f, 0f),
                    SeatSide.Ends => new Vector3((inRoot.x > 0.1f ? 1f : -1f) * BENCH_END - inRoot.x, 0f, 0f),
                    _ => new Vector3(0f, 0f, APPROACH_DISTANCE),
                };
                seat.Approach.localPosition = local;
                if (PrefabUtility.IsPartOfPrefabInstance(seat.Approach)) PrefabUtility.RecordPrefabInstancePropertyModifications(seat.Approach);
            }
        }

        // --- Tools (weapon frame: grip at the origin of Mesh, haft +Y, head / edge +Z; Drawn = the axe's pose in the socket) ---

        private static (Vector3 position, Quaternion rotation) AxeDrawnPose()
        {
            Transform drawn = Load<GameObject>(AXE_VISUAL).transform.Find("Drawn")
                              ?? throw new InvalidOperationException($"no Drawn in {AXE_VISUAL}");
            return (drawn.localPosition, drawn.localRotation);
        }

        private static GameObject BuildAxe()
        {
            var source = Load<GameObject>(AXE_MODEL);
            MeshRenderer lod0 = source.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name.EndsWith("LOD0"))
                                ?? throw new InvalidOperationException($"no LOD0 in {AXE_MODEL}");
            return SaveTool("Tool_Axe", new Vector3(0f, -0.08f, 0f), lod0.GetComponent<MeshFilter>().sharedMesh, lod0.sharedMaterials);
        }

        private static GameObject BuildPickaxe()
        {
            string meshPath = $"{MESH_FOLDER}/Pickaxe_Mesh.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            BuildPickaxeMesh(mesh);
            EditorUtility.SetDirty(mesh);
            var materials = new[] { Load<Material>(WOOD_MATERIAL), Load<Material>(IRON_MATERIAL) };
            return SaveTool("Tool_Pickaxe", Vector3.zero, mesh, materials);
        }

        private static GameObject SaveTool(string name, Vector3 meshOffset, Mesh mesh, Material[] materials)
        {
            (Vector3 position, Quaternion rotation) = AxeDrawnPose();
            var root = new GameObject(name);
            try
            {
                var drawn = new GameObject("Drawn").transform;
                drawn.SetParent(root.transform, false);
                drawn.SetLocalPositionAndRotation(position, rotation);
                var meshGo = new GameObject("Mesh");
                meshGo.transform.SetParent(drawn, false);
                meshGo.transform.localPosition = meshOffset;
                meshGo.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = meshGo.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                return PrefabUtility.SaveAsPrefabAsset(root, $"{TOOL_FOLDER}/{name}.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// The harvest basket's pose on the hips bone, fitted on "work harvest pick ground": it stands on the raised left thigh,
        /// inside the left hand, where the right hand lets the crop go.
        /// </summary>
        public static readonly Vector3 BasketOnHips = new Vector3(-0.288f, 0.227f, 0.361f);
        public static readonly Vector3 BasketOnHipsEuler = new Vector3(13.9f, 284.9f, 20.2f);

        // The kit's oval basket (long axis X, origin 0.055 m under its rim) with cut wheat in it.
        private static GameObject BuildHarvestBasket()
        {
            string meshPath = $"{MESH_FOLDER}/HarvestCrop_Mesh.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            BuildCropMesh(mesh);
            EditorUtility.SetDirty(mesh);
            MeshRenderer source = Load<GameObject>(BASKET_MODEL).GetComponentInChildren<MeshRenderer>();
            var root = new GameObject("Tool_HarvestBasket");
            try
            {
                void Part(string name, Mesh shape, Material[] materials)
                {
                    var part = new GameObject(name);
                    part.transform.SetParent(root.transform, false);
                    part.AddComponent<MeshFilter>().sharedMesh = shape;
                    part.AddComponent<MeshRenderer>().sharedMaterials = materials;
                }
                Part("Basket", source.GetComponent<MeshFilter>().sharedMesh, source.sharedMaterials);
                Part("Crop", mesh, new[] { Load<Material>(SHEAF_MATERIAL), Load<Material>(WHEAT_MATERIAL) });
                return PrefabUtility.SaveAsPrefabAsset(root, $"{TOOL_FOLDER}/{root.name}.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // Submesh 0: a low mound of straw that closes the basket. Submesh 1: cards of cut wheat laid along it, their ears over
        // one end. Card normals point up, or each one lights on its own.
        private static void BuildCropMesh(Mesh mesh)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var straw = new List<int>();
            var ears = new List<int>();
            const int sides = 14;
            vertices.Add(new Vector3(0f, 0.035f, 0f));
            normals.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.7f));
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                vertices.Add(new Vector3(Mathf.Cos(a) * 0.165f, 0.005f, Mathf.Sin(a) * 0.11f));
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.16f, 0.7f + Mathf.Sin(a) * 0.1f));
                if (i > 0) straw.AddRange(new[] { 0, i + 1, i });
            }
            var random = new System.Random(5);
            float Range(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (int i = 0; i < 9; i++)
            {
                Quaternion turn = Quaternion.Euler(Range(-35f, 35f), Range(-16f, 16f), Range(4f, 15f)); // roll, fan, ears up
                Vector3 butt = new Vector3(-0.15f, Range(0.0f, 0.02f), Range(-0.05f, 0.05f));
                float length = Range(0.3f, 0.37f), half = Range(0.05f, 0.07f), u = Range(0f, 1f);
                int n = vertices.Count;
                vertices.Add(butt + turn * new Vector3(0f, 0f, -half));
                vertices.Add(butt + turn * new Vector3(0f, 0f, half));
                vertices.Add(butt + turn * new Vector3(length, 0f, half * 1.2f));
                vertices.Add(butt + turn * new Vector3(length, 0f, -half * 1.2f));
                uvs.Add(new Vector2(u, 0.6f));
                uvs.Add(new Vector2(u + 0.16f, 0.6f));
                uvs.Add(new Vector2(u + 0.16f, 0.965f));
                uvs.Add(new Vector2(u, 0.965f));
                for (int k = 0; k < 4; k++) normals.Add(Vector3.up);
                ears.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            mesh.Clear();
            mesh.name = "HarvestCrop_Mesh";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(straw, 0);
            mesh.SetTriangles(ears, 1);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        // Low-poly pickaxe: an eight-sided ash haft (submesh 0, wood box UV 1 m / tile) and an iron head (submesh 1, every UV
        // inside the iron atlas' plain patch): a pointed pick toward +Z, a short chisel toward -Z, a socket round the haft.
        internal static void BuildPickaxeMesh(Mesh mesh)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var wood = new List<int>();
            var iron = new List<int>();

            // Haft: y -0.10 → 0.74, radius 0.017 (grip at the origin, near the butt).
            const int sides = 8;
            const float radius = 0.017f, bottom = -0.10f, haftTop = 0.74f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                float u0 = a0 * radius, u1 = a1 * radius;
                AddQuad(vertices, normals, uvs, wood, Vector3.up * 0.3f,
                    p0 + Vector3.up * bottom, p1 + Vector3.up * bottom, p1 + Vector3.up * haftTop, p0 + Vector3.up * haftTop,
                    new Vector2(u0, bottom), new Vector2(u1, bottom), new Vector2(u1, haftTop), new Vector2(u0, haftTop));
            }
            for (int i = 0; i < sides; i++) // end caps
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                AddTriangle(vertices, normals, uvs, wood, Vector3.up * 0.3f,
                    Vector3.up * bottom, p0 + Vector3.up * bottom, p1 + Vector3.up * bottom, WoodUv);
                AddTriangle(vertices, normals, uvs, wood, Vector3.up * 0.3f,
                    Vector3.up * haftTop, p1 + Vector3.up * haftTop, p0 + Vector3.up * haftTop, WoodUv);
            }

            // Head, centred on the haft at y 0.68.
            const float headY = 0.68f;
            AddFrustum(vertices, normals, uvs, iron, new Vector3(0f, headY, -0.035f), new Vector2(0.026f, 0.03f),
                new Vector3(0f, headY, 0.035f), new Vector2(0.026f, 0.03f));                            // socket
            AddFrustum(vertices, normals, uvs, iron, new Vector3(0f, headY, 0.035f), new Vector2(0.02f, 0.024f),
                new Vector3(0f, headY - 0.05f, 0.27f), new Vector2(0.004f, 0.004f));                      // pick, curving down
            AddFrustum(vertices, normals, uvs, iron, new Vector3(0f, headY, -0.035f), new Vector2(0.02f, 0.024f),
                new Vector3(0f, headY - 0.03f, -0.19f), new Vector2(0.022f, 0.004f));                     // chisel

            mesh.Clear();
            mesh.name = "Pickaxe_Mesh";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(wood, 0);
            mesh.SetTriangles(iron, 1);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        private static Vector2 WoodUv(Vector3 p) => new Vector2(p.x + p.z, p.y);

        private static Vector2 IronUvOf(Vector3 p)
        {
            // Planar over the head's own extent, squeezed into the plain patch of the iron atlas.
            float u = Mathf.InverseLerp(-0.2f, 0.28f, p.z + p.x);
            float v = Mathf.InverseLerp(0.6f, 0.72f, p.y);
            return new Vector2(IronUv.x + u * IronUv.z, IronUv.y + v * IronUv.w);
        }

        // A box tapered from a base rectangle to a tip rectangle (half sizes x across, y up), both square to local Z.
        private static void AddFrustum(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris,
            Vector3 baseCentre, Vector2 baseHalf, Vector3 tipCentre, Vector2 tipHalf)
        {
            Vector3[] b =
            {
                baseCentre + new Vector3(-baseHalf.x, -baseHalf.y, 0f), baseCentre + new Vector3(baseHalf.x, -baseHalf.y, 0f),
                baseCentre + new Vector3(baseHalf.x, baseHalf.y, 0f), baseCentre + new Vector3(-baseHalf.x, baseHalf.y, 0f),
            };
            Vector3[] t =
            {
                tipCentre + new Vector3(-tipHalf.x, -tipHalf.y, 0f), tipCentre + new Vector3(tipHalf.x, -tipHalf.y, 0f),
                tipCentre + new Vector3(tipHalf.x, tipHalf.y, 0f), tipCentre + new Vector3(-tipHalf.x, tipHalf.y, 0f),
            };
            Vector3 inside = (baseCentre + tipCentre) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                AddQuadIron(v, n, uv, tris, inside, b[i], b[j], t[j], t[i]);
            }
            AddQuadIron(v, n, uv, tris, inside, b[3], b[2], b[1], b[0]);
            AddQuadIron(v, n, uv, tris, inside, t[0], t[1], t[2], t[3]);
        }

        private static void AddQuadIron(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris, Vector3 inside,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
            AddQuad(v, n, uv, tris, inside, a, b, c, d, IronUvOf(a), IronUvOf(b), IronUvOf(c), IronUvOf(d));

        // Quad a-b-c-d (planar), flat normal, wound so it faces away from <inside> (a point inside the solid; radial for the
        // haft, whose axis is Y).
        private static void AddQuad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris, Vector3 inside,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 centre = (a + b + c + d) * 0.25f;
            Vector3 away = centre - inside;
            Vector3 normal = Vector3.Cross(c - a, b - a).normalized; // Unity's normal of the triangle (a, c, b)
            bool flip = Vector3.Dot(normal, away) < 0f;
            if (flip) normal = -normal;
            int start = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            for (int i = 0; i < 4; i++) n.Add(normal);
            if (flip)
            {
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }
            else
            {
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
            }
        }

        private static void AddTriangle(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris, Vector3 inside,
            Vector3 a, Vector3 b, Vector3 c, Func<Vector3, Vector2> uvOf)
        {
            Vector3 away = (a + b + c) / 3f - inside;
            Vector3 normal = Vector3.Cross(c - a, b - a).normalized;
            bool flip = Vector3.Dot(normal, away) < 0f;
            if (flip) normal = -normal;
            int start = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(uvOf(a)); uv.Add(uvOf(b)); uv.Add(uvOf(c));
            for (int i = 0; i < 3; i++) n.Add(normal);
            if (flip) { tris.Add(start); tris.Add(start + 1); tris.Add(start + 2); }
            else { tris.Add(start); tris.Add(start + 2); tris.Add(start + 1); }
        }

        // --- Catalog ---

        private static void BuildCatalog(GameObject axe, GameObject pickaxe, GameObject basket)
        {
            var catalog = LoadOrCreate<NpcActivityCatalogSO>(CATALOG_PATH);
            // First fill only: the catalog is hand-tunable data (clips, props, gestures), a rerun must not undo edits.
            if (catalog.work != null && catalog.work.Length > 0) return;
            catalog.work = new[]
            {
                new NpcActivityCatalogSO.WorkEntry
                {
                    kind = NpcWorkKind.Chop, stateName = "Activity_work chop wood", heldProp = axe, grip = HandPose.OneHandGrip,
                },
                new NpcActivityCatalogSO.WorkEntry
                {
                    kind = NpcWorkKind.Mine, stateName = "Activity_work pickaxe mining", heldProp = pickaxe,
                    grip = HandPose.OneHandGrip,
                },
                new NpcActivityCatalogSO.WorkEntry
                {
                    kind = NpcWorkKind.Harvest, stateName = "Activity_work harvest pick ground", heldProp = null,
                    grip = HandPose.Relaxed,
                    wornProp = basket, wornBone = HumanBodyBones.Hips, wornPosition = BasketOnHips, wornEuler = BasketOnHipsEuler,
                },
            };
            catalog.speakerGestures = new[]
            {
                "Gesture_explain conversation", "Gesture_explain question", "Gesture_explain two hands",
                "Gesture_neutral hands forward", "Gesture_neutral one hand", "Gesture_warm happy hand",
            };
            catalog.listenerGestures = new[] { "Gesture_neutral nod", "Gesture_neutral acknowledge" };
            catalog.sitTalkState = "Activity_sit talking 1";
            EditorUtility.SetDirty(catalog);
        }

        // First fill only, like the work entries. Poses in the hand come from seated_eating_clips.py (it prints them), in the
        // prefabs' own frames; on the table each place keeps to 0.26 m either side and 0.65 m ahead, short of the man opposite.
        private static void BuildMeals()
        {
            var catalog = LoadOrCreate<NpcActivityCatalogSO>(CATALOG_PATH);
            if (catalog.eatCourses != null && catalog.eatCourses.Length > 0) return;
            NpcActivityCatalogSO.MealItem Item(string prefab, Vector3 held, Quaternion rotation, Vector3 table, float yaw, bool onTable = true) =>
                new NpcActivityCatalogSO.MealItem
                {
                    prefab = Load<GameObject>($"{InteriorKitBuilder.STATIC_FOLDER}{prefab}.prefab"),
                    heldPosition = held, heldRotation = rotation, onTable = onTable, tablePosition = table, tableEuler = new Vector3(0f, yaw, 0f),
                };
            catalog.mealItems = new[]
            {
                Item("Meal_Bowl", Vector3.zero, Quaternion.identity, new Vector3(0.03f, 0f, 0.6f), 0f),
                Item("Meal_Spoon", new Vector3(0.010f, 0.170f, 0.124f), new Quaternion(-0.2164f, 0.2644f, 0.3361f, 0.8777f), Vector3.zero, 0f, false),
                Item("Meal_BreadChunk", new Vector3(-0.034f, 0.118f, 0.050f), new Quaternion(-0.3170f, 0.6118f, 0.6842f, -0.2389f), new Vector3(-0.17f, 0.02f, 0.59f), 35f),
                Item("Meal_Mug", new Vector3(0.060f, 0.098f, 0.069f), new Quaternion(-0.4874f, 0.5123f, 0.5123f, 0.4874f), new Vector3(0.2f, 0f, 0.58f), 30f),
            };
            const int bowl = 0, spoon = 1, bread = 2, mug = 3;
            catalog.eatCourses = new[]
            {
                new NpcActivityCatalogSO.EatCourse { stateName = "Activity_sit eat bowl", loopSeconds = 13f, loops = new Vector2Int(2, 4), heldItem = spoon, nearItem = bowl, nearPosition = new Vector3(-0.025f, 0f, 0.475f), needsTable = true },
                new NpcActivityCatalogSO.EatCourse { stateName = "Activity_sit eat bread", loopSeconds = 11f, loops = new Vector2Int(1, 3), heldItem = bread },
                new NpcActivityCatalogSO.EatCourse { stateName = "Activity_sit drink mug", loopSeconds = 10f, loops = new Vector2Int(1, 2), heldItem = mug },
            };
            EditorUtility.SetDirty(catalog);
        }

        // --- Helpers ---

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is { } asset ? asset : throw new InvalidOperationException($"nothing at {path}");

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
