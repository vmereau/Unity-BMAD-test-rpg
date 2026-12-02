using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Clutter = Game.Editor.World.CampClutterRules;
using Decals = Game.Editor.World.CampDecalRules;
using Ground = Game.Editor.World.CampGroundRules;

namespace Game.Editor.World
{
    /// <summary>
    /// Places the camp ground decals (spec-area-1-camp-ground-decals): decal meshes under the scene root
    /// <see cref="ROOT"/>, from the <c>decals</c> block of <c>camp-ground.json</c> through <see cref="CampDecalRules"/>.
    /// Each decal is a thin mesh draped on the terrain (a grid of <c>cell</c> metres, <c>lift</c> metres over the ground)
    /// with a blended <c>Game/GroundMark</c> material (URP Lit's forward pass), not a URP DecalProjector: the Decal renderer feature took the GPU down on the
    /// user's Radeon (D3D12 device loss, with or without decal layers). The material draws right after the terrain and
    /// before every other opaque, without writing depth, so anything lying on the ground (however thin) and the grass
    /// draw over it: only the ground is marked, and the interaction outline is untouched. Cells outside the zones'
    /// window or over a terrain hole are left out. Data only: every run rebuilds the root, hand changes are lost.
    /// </summary>
    public static class CampDecalPlacer
    {
        private const string TAG = "[CampDecals]";

        public const string ROOT = "CampGroundDecals";
        private const string TERRAIN_ASSET = "Assets/_Game/Art/Terrain/StartingTownTerrain.asset";
        private const float CULL_FOV = 60f;   // the field of view the LOD cull height is worked out for (the game camera's)
        private static readonly string[] GroupNames = { "Ruts", "Prints", "Puddles", "Ash" };

        [MenuItem("Tools/World/Place Area 1 Camp Decals")]
        public static void PlaceMenu()
        {
            if (EditorApplication.isPlaying) { GameLog.Error(TAG, "Leave play mode first; nothing changed."); return; }
            if (!TryPlace(Terrain.activeTerrain, out string problem)) GameLog.Error(TAG, $"{problem}; nothing changed.");
        }

        public static bool TryPlace(Terrain terrain, out string problem)
        {
            problem = null;
            if (terrain == null || terrain.terrainData == null) { problem = "No active terrain"; return false; }
            if (AssetDatabase.GetAssetPath(terrain.terrainData) != TERRAIN_ASSET) { problem = $"The active terrain is not {TERRAIN_ASSET}"; return false; }
            var collider = terrain.GetComponent<TerrainCollider>();
            if (collider == null || !collider.enabled) { problem = "The terrain has no enabled TerrainCollider: terrain holes can't be found"; return false; }

            string file = CampGroundPainter.DATA_FILE;
            if (!File.Exists(file)) { problem = $"{file} is missing"; return false; }
            string json = File.ReadAllText(file);
            if (!Ground.TryParse(json, out Ground.Data ground, out string p1)) { problem = $"{file}: {p1}"; return false; }
            // The clutter block is only needed for the ash rings' anchors: a broken one is reported only when it matters.
            if (!Clutter.TryParse(json, out Clutter.Data clutter, out string clutterProblem)) clutter = null;
            if (!Decals.TryParse(json, ground, clutter, out Decals.Data data, out string p2))
            {
                problem = clutter == null ? $"{file}: {p2} (the clutter block: {clutterProblem})" : $"{file}: {p2}";
                return false;
            }

            var materials = new Material[Decals.KindNames.Length];
            for (int k = 0; k < materials.Length; k++)
            {
                materials[k] = AssetDatabase.LoadAssetAtPath<Material>(CampDecalTextures.MaterialPath((Decals.Kind)k));
                if (materials[k] == null || materials[k].GetTexture("_BaseMap") == null)
                {
                    problem = $"{CampDecalTextures.MaterialPath((Decals.Kind)k)} is missing or has no base map: run Tools/World/Build Camp Decal Textures";
                    return false;
                }
            }

            List<Transform> roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => t.name == ROOT || t.name.StartsWith(ROOT + " (")).ToList();   // a Ctrl+D copy would draw every decal twice
            if (roots.Count > 1) { problem = $"There are {roots.Count} objects named {ROOT}: keep one"; return false; }
            GameObject old = roots.Count == 1 ? roots[0].gameObject : null;
            if (old != null && (old.transform.parent != null || old.scene != terrain.gameObject.scene || old.name != ROOT))
            { problem = $"{ROOT} must stay a root object of the terrain's scene, named exactly {ROOT}"; return false; }

            var missing = new List<string>();
            List<Decals.Placement> placements = Decals.LinePlacements(data, ground)
                .Concat(Decals.SpotPlacements(data, ground))
                .Concat(Decals.AnchorPlacements(data, clutter, FindAnchors(data, clutter), missing))
                .ToList();
            foreach (string id in missing) GameLog.Warn(TAG, $"Anchor '{id}' not found in the scene; its {Decals.KindNames[(int)data.AnchorKind]} is skipped.");
            string twice = placements.GroupBy(d => d.Id).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
            if (twice != null) { problem = $"two decals got the id '{twice}': two spots at the same place?"; return false; }
            if (placements.Count > Decals.MAX_DECALS) { problem = $"{placements.Count} decals; at most {Decals.MAX_DECALS}"; return false; }

            ZoneWindow(ground, out Vector2 min, out Vector2 max);
            var root = new GameObject(ROOT);
            int placed = 0, skipped = 0, triangles = 0;
            try
            {
                SceneManager.MoveGameObjectToScene(root, terrain.gameObject.scene);
                root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;   // marks on the ground, not walls
                var groups = new Transform[GroupNames.Length];
                foreach (Decals.Placement d in placements)
                {
                    int k = (int)d.Kind;
                    if (groups[k] == null)
                    {
                        groups[k] = new GameObject(GroupNames[k]).transform;
                        groups[k].SetParent(root.transform, false);
                    }
                    int built = Build(terrain, collider, d, data, materials[k], groups[k], min, max);
                    if (built == 0) { GameLog.Warn(TAG, $"'{d.Id}' lies outside the camp ground zones or over a terrain hole; skipped."); skipped++; continue; }
                    triangles += built;
                    placed++;
                }
            }
            catch (System.Exception e)
            {
                DestroyRoot(root);
                problem = $"the placement failed ({e.Message})";
                return false;
            }
            if (old != null) DestroyRoot(old);

            EditorSceneManager.MarkSceneDirty(root.scene);

            var perKind = placements.GroupBy(d => d.Kind).OrderBy(g => g.Key).Select(g => $"{Decals.KindNames[(int)g.Key]} {g.Count()}");
            GameLog.Info(TAG, $"Placed {placed} decals ({string.Join(", ", perKind)} proposed, {triangles} triangles), {skipped} skipped. Hand changes under {ROOT} are replaced on every run: edit {file} instead. Save the scene.");
            return true;
        }

        /// <summary>
        /// One decal: a grid of about <c>cell</c> metres over its rectangle, each vertex <c>lift</c> metres over the
        /// terrain with the terrain's normal, UVs across (U) and along (V) the rectangle through its uvScale / uvBias.
        /// A cell with a corner outside the zones' window, or a corner or its middle over a terrain hole, is left out.
        /// Culled past <c>drawDistance</c> by a one-level LOD group. Returns its triangle count; with none left, nothing
        /// is built and 0 is returned.
        /// </summary>
        private static int Build(Terrain terrain, TerrainCollider collider, Decals.Placement d, Decals.Data data, Material material,
            Transform parent, Vector2 min, Vector2 max)
        {
            float groundY = GroundY(terrain, d.Center);
            float yaw = d.Yaw * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            var across = new Vector2(along.y, -along.x);
            var centre = new Vector3(d.Center.x, groundY, d.Center.y);
            Quaternion rotation = Quaternion.Euler(0f, d.Yaw, 0f);   // local +Z along, +X across
            Quaternion toLocal = Quaternion.Inverse(rotation);

            int nx = Mathf.Max(1, Mathf.CeilToInt(d.Size.x / data.Cell - 1e-4f));
            int ny = Mathf.Max(1, Mathf.CeilToInt(d.Size.y / data.Cell - 1e-4f));
            int stride = nx + 1, count = stride * (ny + 1);
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var off = new bool[count];   // outside the window or over a hole
            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float u = (float)i / nx, v = (float)j / ny;
                    Vector2 p = d.Center + across * ((u - 0.5f) * d.Size.x) + along * ((v - 0.5f) * d.Size.y);
                    float y = GroundY(terrain, p);
                    int k = j * stride + i;
                    vertices[k] = toLocal * (new Vector3(p.x, y + data.Lift, p.y) - centre);
                    normals[k] = toLocal * Normal(terrain, p);
                    uvs[k] = new Vector2(u * d.UvScale.x + d.UvBias.x, v * d.UvScale.y + d.UvBias.y);
                    off[k] = p.x < min.x || p.y < min.y || p.x > max.x || p.y > max.y || OverHole(collider, p, y);
                }
            }
            var indices = new List<int>(nx * ny * 6);
            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = j * stride + i, b = a + 1, c = a + stride, e = c + 1;
                    if (off[a] || off[b] || off[c] || off[e]) continue;
                    // A hole cell (about 1 m) can fall between four solid corners: test the cell's middle too.
                    Vector2 mid = d.Center + across * (((i + 0.5f) / nx - 0.5f) * d.Size.x) + along * (((j + 0.5f) / ny - 0.5f) * d.Size.y);
                    if (OverHole(collider, mid, GroundY(terrain, mid))) continue;
                    indices.AddRange(new[] { a, c, e, a, e, b });   // clockwise seen from above: faces up
                }
            }

            if (indices.Count == 0) return 0;

            var mesh = new Mesh { name = d.Id };
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;   // a big square on a fine cell
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var go = new GameObject(d.Id);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(centre, rotation);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            // The group's size comes from its renderers: assign them, measure, then set the cull height from that size.
            // The LOD bias stretches every LOD distance, so it is folded in: the cull lands at drawDistance on this
            // quality level (PC: bias 2).
            var lod = go.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(0.01f, new Renderer[] { renderer }) });
            lod.RecalculateBounds();
            float cullHeight = lod.size * QualitySettings.lodBias / (data.DrawDistance * 2f * Mathf.Tan(CULL_FOV * 0.5f * Mathf.Deg2Rad));
            lod.SetLODs(new[] { new LOD(Mathf.Clamp(cullHeight, 0.001f, 0.99f), new Renderer[] { renderer }) });
            return indices.Count / 3;
        }

        private static Dictionary<string, Decals.AnchorSpot> FindAnchors(Decals.Data data, Clutter.Data clutter)
        {
            var found = new Dictionary<string, Decals.AnchorSpot>();
            if (clutter == null) return found;
            foreach (Clutter.Anchor anchor in clutter.Anchors.Where(a => data.AnchorRecipes.Contains(a.Recipe)))
            {
                GameObject go = GameObject.Find(anchor.Path);
                if (go == null) continue;
                CampClutterScatter.Footprint(go.transform, out Vector2 center, out float footprint);
                found[anchor.Id] = new Decals.AnchorSpot(center, footprint);
            }
            return found;
        }

        /// <summary>The zones' outer window: every zone with its blend band.</summary>
        private static void ZoneWindow(Ground.Data ground, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            foreach (Ground.Zone z in ground.Zones)
            {
                min = Vector2.Min(min, z.Min - Vector2.one * z.Edge);
                max = Vector2.Max(max, z.Max + Vector2.one * z.Edge);
            }
        }

        /// <summary>A terrain hole (a cellar's) or off the terrain: SampleHeight still answers there, the collider doesn't.</summary>
        private static bool OverHole(TerrainCollider collider, Vector2 p, float ground) =>
            !collider.Raycast(new Ray(new Vector3(p.x, ground + 1f, p.y), Vector3.down), out _, 2f);

        /// <summary>Destroys a decals root and the meshes it made (they live only in the scene, not in an asset).</summary>
        private static void DestroyRoot(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = f.sharedMesh;
                if (mesh != null && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
            }
            Object.DestroyImmediate(root);
        }

        private static float GroundY(Terrain terrain, Vector2 p) =>
            terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

        private static Vector3 Normal(Terrain terrain, Vector2 p)
        {
            Vector3 o = terrain.transform.position, size = terrain.terrainData.size;
            return terrain.terrainData.GetInterpolatedNormal((p.x - o.x) / size.x, (p.y - o.z) / size.z);
        }
    }
}
