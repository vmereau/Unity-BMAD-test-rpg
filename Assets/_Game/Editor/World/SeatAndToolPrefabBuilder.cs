using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.AI;
using Game.Animations;
using Game.Core;
using Game.NPC;
using Game.World;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Builds the routine activity props (spec-npc-activities-seats): the seat prefabs (<see cref="SEAT_FOLDER"/>: a bench and
    /// a log with two places, a stool with one — kit models, one <see cref="Seat"/> per place), the placeholder tools held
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
        private const string WOOD_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_PoleWood.mat";
        private const string IRON_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Iron.mat";

        /// <summary>Root height of the sit clips over their seat surface (hip joint 0.57 m over the feet, ~0.1 m over the seat).</summary>
        public const float SIT_CLIP_SEAT_HEIGHT = 0.47f;
        /// <summary>Approach point, metres in front of the seat surface's centre (clear of the seat for the NavMesh agent).</summary>
        public const float APPROACH_DISTANCE = 0.65f;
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
                BuildSeat("Seat_Log", LOG_MODEL, seatEvent, Vector3.right, new[] { -0.4f, 0.4f }, Vector3.forward),
                BuildSeat("Seat_Stool", STOOL_MODEL, seatEvent, Vector3.forward, new[] { 0f }, Vector3.right),
            };
            GameObject axe = BuildAxe();
            GameObject pickaxe = BuildPickaxe();
            BuildCatalog(axe, pickaxe);
            AssetDatabase.SaveAssets();
            return string.Join("; ", report) + $"; tools {axe.name}, {pickaxe.name}; catalog {CATALOG_PATH}";
        }

        // --- Seats ---

        private static string BuildSeat(string name, string modelPath, GameEventSO_SeatRequest seatEvent, Vector3 facing,
            float[] places, Vector3 along)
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
                MeshRenderer[] outline = instance.GetComponentsInChildren<MeshRenderer>()
                    .Where(r => r.GetComponentInParent<LODGroup>() == null || r.name.EndsWith("LOD0") || !r.name.Contains("_LOD"))
                    .ToArray();
                int layer = LayerMask.NameToLayer("Interactable");
                if (layer < 0) throw new InvalidOperationException("no Interactable layer");

                float top = bounds.max.y;
                for (int i = 0; i < places.Length; i++)
                {
                    string slotName = places.Length == 1 ? "Seat" : (i == 0 ? "Seat_A" : "Seat_B");
                    var slot = new GameObject(slotName) { layer = layer };
                    slot.transform.SetParent(root.transform, false);
                    Vector3 centre = new Vector3(bounds.center.x, 0f, bounds.center.z) + along * places[i];
                    slot.transform.SetLocalPositionAndRotation(centre, Quaternion.LookRotation(facing));

                    // Names unique in the prefab: a repeated name gets new file ids on every rebuild (scene overrides lost).
                    string suffix = places.Length == 1 ? "" : (i == 0 ? "_A" : "_B");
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
                    box.size = new Vector3(places.Length == 1 ? 0.45f : 0.7f, 0.5f, 0.45f);

                    var seat = slot.AddComponent<Seat>();
                    var so = new SerializedObject(seat);
                    so.FindProperty("_approach").objectReferenceValue = approach;
                    so.FindProperty("_sitAnchor").objectReferenceValue = anchor;
                    so.FindProperty("_onSeatRequested").objectReferenceValue = seatEvent;
                    so.FindProperty("_nameTag").stringValue = name.Replace("Seat_", "");
                    so.ApplyModifiedPropertiesWithoutUndo();

                    var highlight = slot.AddComponent<InteractionHighlight>();
                    var hso = new SerializedObject(highlight);
                    SerializedProperty targets = hso.FindProperty("_targets");
                    targets.arraySize = outline.Length;
                    for (int r = 0; r < outline.Length; r++) targets.GetArrayElementAtIndex(r).objectReferenceValue = outline[r];
                    hso.ApplyModifiedPropertiesWithoutUndo();
                }
                string path = $"{SEAT_FOLDER}/{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return $"{name} ({places.Length} place(s), seat top {top:F2} m)";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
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

        private static void BuildCatalog(GameObject axe, GameObject pickaxe)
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
