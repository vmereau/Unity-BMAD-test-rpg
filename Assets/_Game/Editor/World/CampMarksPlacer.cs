using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.World;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Rules = Game.Editor.World.CampMarksRules;

namespace Game.Editor.World
{
    /// <summary>
    /// Paints the camp districts' marks and builds the signpost on the square (spec-camp-district-names-marks-post) and the
    /// landmarks (<see cref="CampLandmarks"/>) under the scene root <see cref="ROOT"/>, from <see cref="CampMarksRules.DATA_FILE"/>. A mark is a thin mesh draped on the
    /// boards its <c>eye</c> looks at, not a URP decal (that renderer feature took the user's GPU down). Data only: every run
    /// rebuilds the root, hand changes are lost.
    /// </summary>
    public static class CampMarksPlacer
    {
        private const string TAG = "[CampMarks]";

        public const string ROOT = "CampMarks";
        public const string FOLDER = "Assets/_Game/Art/Environment/Camp/Marks/";
        private const string POST_WOOD = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_PoleWood.mat";
        private const string BOARD_WOOD = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_HutShell.mat";

        private const string SOOT = "soot ";          // before a mark's name: its dark material
        private const float LIFT = 0.006f;        // paint over the boards
        private const float CELL = 0.035f;
        private const float REACH = 0.4f;         // boards this far in front of or behind the mark's middle are still painted
        private const float MAX_STEP = 0.09f;     // a deeper step inside one cell is a gap, not a board edge
        private const float AROUND = 0.04f;
        private const float MAX_RELIEF = 0.13f;   // from the boards' middle depth to the back of a log's curve
        private const float MIN_COVER = 0.85f;    // less of the mark than this on the wall: refused
        private const float DRAW_DISTANCE = 90f;  // a mark is culled past this, at the LOD bias of the quality level the tool runs in
        private const float CULL_FOV = 60f;
        private const float BOARD_THICKNESS = 0.045f;
        private const float BOARD_TAIL = 0.17f;   // the board's short end behind the post
        private const float POST_FOOT = 0.4f;     // in the ground
        private const int POST_SIDES = 10;
        private const float POST_KEEP_OFF = 0.4f; // square round the pole that the NavMesh leaves out
        private const int NOT_WALKABLE = 1;       // Unity's built-in area
        private const string INTERACTION_CONFIG = "Assets/_Game/Data/Config/InteractionConfig.asset";
        private const string LABEL_FONT = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold SDF.asset";
        private const string LABEL_SHADOW = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold SDF Shadow.mat";
        private const string SIGN_TEXT = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold SDF Sign.mat";
        private const string SIGN_SHADER = "TextMeshPro/Mobile/Distance Field Overlay";
        private const float LABEL_SIZE = 26f;     // 1080p pixels at any distance; an entity's name is about 48 at 5 m
        private static readonly Color LabelColor = new(0.894f, 0.863f, 0.784f);

        public static string TexturePath(string mark) => $"{FOLDER}T_Tally_{mark}.png";
        public static string MaterialPath(string mark) => $"{FOLDER}M_Tally_{mark}.mat";

        /// <summary>The same mark drawn with soot, for the boards white paint is lost on.</summary>
        public static string SootPath(string mark) => $"{FOLDER}M_Tally_{mark}_Soot.mat";

        [MenuItem("Tools/World/Place Area 1 Camp Marks")]
        public static void PlaceMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Leave Play mode first; the scene is unchanged."); return; }
            if (!TryPlace(Terrain.activeTerrain, out string problem)) GameLog.Error(TAG, $"{problem}; the scene is unchanged.");
        }

        public static bool TryPlace(Terrain terrain, out string problem)
        {
            if (terrain == null || terrain.terrainData == null) { problem = "No active terrain"; return false; }
            if (!File.Exists(Rules.DATA_FILE)) { problem = $"{Rules.DATA_FILE} is missing"; return false; }
            if (!Rules.TryParse(File.ReadAllText(Rules.DATA_FILE), out Rules.Data data, out string bad))
            {
                problem = $"{Rules.DATA_FILE}: {bad}";
                return false;
            }
            var postWood = AssetDatabase.LoadAssetAtPath<Material>(POST_WOOD);
            var boardWood = AssetDatabase.LoadAssetAtPath<Material>(BOARD_WOOD);
            if (postWood == null || boardWood == null) { problem = $"{POST_WOOD} or {BOARD_WOOD} is missing"; return false; }
            var config = AssetDatabase.LoadAssetAtPath<InteractionConfigSO>(INTERACTION_CONFIG);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LABEL_FONT);
            var shadow = AssetDatabase.LoadAssetAtPath<Material>(LABEL_SHADOW);
            if (config == null || font == null || shadow == null) { problem = $"{INTERACTION_CONFIG}, {LABEL_FONT} or {LABEL_SHADOW} is missing"; return false; }

            Scene scene = terrain.gameObject.scene;
            List<GameObject> old = scene.GetRootGameObjects().Where(g => g.name == ROOT || g.name.StartsWith(ROOT + " (")).ToList();
            if (old.Count > 1) { problem = $"There are {old.Count} objects named {ROOT}: keep one"; return false; }
            if (!TryMaterials(out Dictionary<string, Material> paint, out problem)) return false;
            foreach (string mark in data.districts.Where(d => data.marks.Any(m => m.soot && m.district == d.id)).Select(d => d.mark).Distinct())
                paint[SOOT + mark] = Soot(mark, paint[mark]);
            if (!CampLandmarks.TryLoad(data, out CampLandmarks.Kit kit, out problem)) return false;
            Material signText = SignTextMaterial(shadow);
            if (signText == null) { problem = $"the shader {SIGN_SHADER} is missing"; return false; }

            var root = new GameObject(ROOT);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var problems = new List<string>();
            var signs = new List<SignNames.Sign>();
            try
            {
                List<Painted> walls = Walls(old.FirstOrDefault());
                foreach (Rules.District district in data.districts)
                {
                    var group = new GameObject(district.name).transform;
                    group.SetParent(root.transform, false);
                    foreach (Rules.Mark mark in data.marks.Where(m => m.district == district.id))
                    {
                        string wrong = Paint(mark, walls, paint[mark.soot ? SOOT + district.mark : district.mark], group, out Pose pose);
                        if (wrong != null) problems.Add($"'{mark.id}' {wrong}");
                        else
                            signs.Add(new SignNames.Sign
                            {
                                name = district.name, from = pose.position, to = pose.position, halfHeight = mark.size * 0.5f, facing = pose.rotation * Vector3.back,
                            });
                    }
                }
                CampLandmarks.Build(data, kit, terrain, walls, root.transform, signs, problems);
                BuildPost(data, terrain, postWood, boardWood, paint, root.transform, signs);
                BuildNames(root, config, font, signText, signs);
            }
            catch (System.Exception e)
            {
                DestroyRoot(root);
                problem = $"the placement failed ({e.Message})";
                return false;
            }
            if (problems.Count > 0)
            {
                DestroyRoot(root);
                problem = string.Join("; ", problems);
                return false;
            }
            if (old.Count == 1) DestroyRoot(old[0]);

            EditorSceneManager.MarkSceneDirty(scene);
            GameLog.Info(TAG, $"{data.marks.Length} marks painted and a signpost with {data.post.boards.Length} boards built, with {data.poles.Length} poles, {data.lines.Length} washing lines, {data.tradeSigns.Length} trade signs and {data.props.Length} props. Hand changes under {ROOT} are replaced on every run: edit {Rules.DATA_FILE} instead. Save the scene.");
            problem = null;
            return true;
        }

        // ---- Paint ----------------------------------------------------------

        internal readonly struct Painted
        {
            public readonly Transform Owner;
            public readonly Mesh Mesh;
            public readonly Bounds Bounds;
            public Painted(Transform owner, Mesh mesh, Bounds bounds) { Owner = owner; Mesh = mesh; Bounds = bounds; }
        }

        private delegate bool RayMesh(Ray ray, Mesh mesh, Matrix4x4 matrix, out RaycastHit hit);
        private static RayMesh _rayMesh;

        /// <summary>What the player sees of the camp: drawn meshes only, the finest LOD, without the terrain and the old marks.</summary>
        private static List<Painted> Walls(GameObject oldRoot)
        {
            var coarse = new HashSet<Renderer>();
            foreach (LODGroup group in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                    foreach (Renderer r in lods[i].renderers)
                        if (r != null && !lods[0].renderers.Contains(r)) coarse.Add(r);
            }
            var walls = new List<Painted>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || coarse.Contains(r) || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                if (oldRoot != null && r.transform.IsChildOf(oldRoot.transform)) continue;
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.transform.root.name == CampDecalPlacer.ROOT) continue;
                walls.Add(new Painted(r.transform, f.sharedMesh, r.bounds));
            }
            return walls;
        }

        internal static bool Hit(List<Painted> walls, Ray ray, float reach, out RaycastHit hit, out Transform owner)
        {
            // Unity's own picking test: it also reads meshes that are not Read/Write enabled, and needs no collider.
            _rayMesh ??= (RayMesh)typeof(HandleUtility).GetMethod("IntersectRayMesh", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .CreateDelegate(typeof(RayMesh));
            hit = default;
            owner = null;
            float best = reach;
            foreach (Painted w in walls)
            {
                if (!w.Bounds.IntersectRay(ray, out float at) || at > best) continue;
                if (!_rayMesh(ray, w.Mesh, w.Owner.localToWorldMatrix, out RaycastHit h) || h.distance > best) continue;
                best = h.distance;
                hit = h;
                owner = w.Owner;
            }
            return owner != null;
        }

        internal static bool Belongs(Transform t, string name)
        {
            for (; t != null; t = t.parent)
                if (t.name == name) return true;
            return false;
        }

        /// <summary>Drapes one mark on the wall its eye looks at. Returns what is wrong, or null.</summary>
        private static string Paint(Rules.Mark mark, List<Painted> walls, Material material, Transform parent, out Pose pose)
        {
            pose = default;
            Vector3 look = mark.Aim - mark.Eye;
            Vector3 flat = new Vector3(look.x, 0f, look.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            // The line may slip through a crack between two boards: try a hand's breadth round it too.
            RaycastHit middle = default;
            Transform owner = null, first = null;
            float reach = look.magnitude + 1f;
            foreach (Vector3 off in new[] { Vector3.zero, side * AROUND, side * -AROUND, Vector3.up * AROUND, Vector3.down * AROUND })
            {
                if (!Hit(walls, new Ray(mark.Eye + off, look.normalized), reach, out RaycastHit h, out Transform o)) continue;
                if (first == null) first = o;
                // The first line that lands counts, unless another lands well before it: then it went through a crack.
                if (!Belongs(o, mark.on) || (owner != null && h.distance > middle.distance - MAX_RELIEF)) continue;
                middle = h;
                owner = o;
            }
            if (owner == null) return first == null ? "looks at nothing" : $"is hidden: '{first.name}' stands before '{mark.on}'";

            // The wall's own direction, from two points either side of the middle: a board's own normal may lean.
            float half = mark.size * 0.4f;
            Vector3 start = middle.point - flat * REACH;
            if (Hit(walls, new Ray(start - side * half, flat), REACH * 3f, out RaycastHit a, out Transform left) &&
                Hit(walls, new Ray(start + side * half, flat), REACH * 3f, out RaycastHit b, out Transform right) &&
                Belongs(left, mark.on) && Belongs(right, mark.on) && Mathf.Abs(a.distance - b.distance) < mark.size * 0.5f)
            {
                Vector3 across = b.point - a.point;
                across.y = 0f;
                side = across.normalized;
                flat = Vector3.Cross(side, Vector3.up);
            }

            List<Painted> near = walls.Where(w => w.Bounds.SqrDistance(middle.point) < (mark.size + REACH) * (mark.size + REACH)).ToList();
            int n = Mathf.CeilToInt(mark.size / CELL), stride = n + 1;
            var vertices = new Vector3[stride * stride];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var depth = new float[vertices.Length];
            for (int j = 0; j <= n; j++)
            {
                for (int i = 0; i <= n; i++)
                {
                    int k = j * stride + i;
                    float u = (float)i / n, v = (float)j / n;
                    Vector3 p = middle.point + side * ((u - 0.5f) * mark.size) + Vector3.up * ((v - 0.5f) * mark.size) - flat * REACH;
                    uvs[k] = new Vector2(u, v);
                    depth[k] = -1f;
                    if (!Hit(near, new Ray(p, flat), REACH * 2f, out RaycastHit h, out Transform o) || !Belongs(o, mark.on)) continue;
                    depth[k] = h.distance;
                    Vector3 outward = Vector3.Dot(h.normal, flat) < -0.2f ? h.normal : -flat;
                    vertices[k] = Quaternion.Inverse(Quaternion.LookRotation(flat)) * (h.point - flat * LIFT - middle.point);
                    normals[k] = Quaternion.Inverse(Quaternion.LookRotation(flat)) * outward.normalized;
                }
            }
            // Whatever lies well behind the boards was seen through a window or a doorway: no paint there.
            float[] found = depth.Where(d => d >= 0f).OrderBy(d => d).ToArray();
            if (found.Length == 0) return $"does not lie on '{mark.on}'";
            float back = found[found.Length / 2] + MAX_RELIEF;
            for (int k = 0; k < depth.Length; k++)
                if (depth[k] > back) depth[k] = -1f;

            var indices = new List<int>(n * n * 6);
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int q = j * stride + i, r = q + 1, s = q + stride, t = s + 1;
                    float min = Mathf.Min(depth[q], depth[r], depth[s], depth[t]), max = Mathf.Max(depth[q], depth[r], depth[s], depth[t]);
                    if (min < 0f || max - min > MAX_STEP) continue;
                    indices.AddRange(new[] { q, s, t, q, t, r });
                }
            }
            float cover = indices.Count / 6f / (n * n);
            if (cover < MIN_COVER) return $"covers only {cover:P0} of its size on '{mark.on}'";

            pose = new Pose(middle.point, Quaternion.LookRotation(flat));
            Drawn(mark.id, parent, pose.position, pose.rotation, NewMesh(mark.id, vertices, normals, uvs, indices), material, false);
            return null;
        }

        // ---- Signpost -------------------------------------------------------

        private static void BuildPost(Rules.Data data, Terrain terrain, Material postWood, Material boardWood, Dictionary<string, Material> paint,
            Transform parent, List<SignNames.Sign> signs)
        {
            Rules.Post post = data.post;
            var at = new Vector3(post.x, 0f, post.z);
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            var root = new GameObject("Signpost").transform;
            root.SetParent(parent, false);
            root.position = at;

            GameObject pole = Drawn("Pole", root, at, Quaternion.identity, PoleMesh(post), postWood, true);
            // Solid for the player, and out of the NavMesh for NPCs: the root is ignored by the bake, and a pole is too thin for it anyway.
            var keepOff = pole.AddComponent<NavMeshModifierVolume>();
            keepOff.area = NOT_WALKABLE;
            keepOff.size = new Vector3(POST_KEEP_OFF, 2f, POST_KEEP_OFF);
            keepOff.center = Vector3.up * 0.9f;
            var body = pole.AddComponent<CapsuleCollider>();
            body.radius = post.radius;
            body.height = post.height + POST_FOOT;
            body.center = new Vector3(0f, (post.height - POST_FOOT) * 0.5f, 0f);

            foreach (Rules.Board b in post.boards)
            {
                // Local +X along the board to its point, +Z its front: nailed on the post's side, so two opposite boards share a height.
                Quaternion turn = Quaternion.Euler(0f, b.yaw - 90f, 0f) * Quaternion.Euler(0f, 0f, b.lean);
                Vector3 middle = at + Vector3.up * b.height + turn * new Vector3(0f, 0f, -(post.radius * 0.8f + BOARD_THICKNESS * 0.5f));
                Transform board = Drawn($"Board_{b.mark}", root, middle, turn, BoardMesh(b, post.boardHeight), boardWood, true).transform;
                signs.Add(new SignNames.Sign
                {
                    name = Rules.NameOf(data, b), from = board.TransformPoint(new Vector3(-BOARD_TAIL, 0f, 0f)),
                    to = board.TransformPoint(new Vector3(b.length, 0f, 0f)), halfHeight = post.boardHeight * 0.5f,
                });
                float size = post.boardHeight * 0.88f, x = (b.length - post.boardHeight * 0.5f) * 0.56f;
                foreach (int face in new[] { -1, 1 })
                    Drawn(face < 0 ? "Mark_Front" : "Mark_Back", board, board.TransformPoint(new Vector3(x, 0f, face * (BOARD_THICKNESS * 0.5f + LIFT * 0.5f))),
                        turn * Quaternion.Euler(0f, face < 0 ? 0f : 180f, 0f), QuadMesh(b.mark, size), paint[b.mark], false);
            }
        }

        /// <summary>The one label that shows the name of the mark or board the player looks at.</summary>
        private static void BuildNames(GameObject root, InteractionConfigSO config, TMP_FontAsset font, Material text, List<SignNames.Sign> signs)
        {
            var go = new GameObject("NameLabel", typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.enabled = false;
            var frame = (RectTransform)go.transform;
            frame.sizeDelta = new Vector2(400f, 40f);
            frame.localScale = Vector3.one * 0.01f;   // SignNames sizes it to the screen
            frame.pivot = new Vector2(0.5f, 0f);

            var line = new GameObject("Text", typeof(RectTransform));
            line.transform.SetParent(frame, false);
            var label = line.AddComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            label.font = font;
            label.fontSharedMaterial = text;
            label.fontSize = LABEL_SIZE;
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 4f;
            label.color = LabelColor;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            root.AddComponent<SignNames>().Init(config, canvas, label, signs.ToArray());
        }

        private static Mesh PoleMesh(Rules.Post post)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            float[] heights = { -POST_FOOT, post.height * 0.5f, post.height - 0.05f, post.height };
            float[] radii = { post.radius * 1.08f, post.radius, post.radius * 0.93f, post.radius * 0.7f };
            for (int j = 0; j < heights.Length; j++)
            {
                for (int i = 0; i <= POST_SIDES; i++)
                {
                    float a = i * Mathf.PI * 2f / POST_SIDES;
                    var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(outward * radii[j] + Vector3.up * heights[j]);
                    n.Add(outward);
                    uv.Add(new Vector2(heights[j], (float)i / POST_SIDES));   // the wood's grain runs along U
                }
            }
            int stride = POST_SIDES + 1;
            for (int j = 0; j < heights.Length - 1; j++)
                for (int i = 0; i < POST_SIDES; i++)
                {
                    int q = j * stride + i;
                    tris.AddRange(new[] { q, q + stride, q + stride + 1, q, q + stride + 1, q + 1 });
                }
            int top = v.Count;
            for (int i = 0; i < POST_SIDES; i++)
            {
                v.Add(v[(heights.Length - 1) * stride + i]);
                n.Add(Vector3.up);
                uv.Add(new Vector2(v[top + i].x, v[top + i].z));
            }
            for (int i = 1; i < POST_SIDES - 1; i++) tris.AddRange(new[] { top, top + i + 1, top + i });
            return NewMesh("Signpost_Pole", v.ToArray(), n.ToArray(), uv.ToArray(), tris);
        }

        /// <summary>A plank with a pointed end, grain (U) along it.</summary>
        private static Mesh BoardMesh(Rules.Board b, float height)
        {
            float h = height * 0.5f, tip = b.length, neck = tip - height * 0.55f, t = BOARD_THICKNESS * 0.5f;
            Vector2[] outline = { new(-BOARD_TAIL, -h * 0.94f), new(-BOARD_TAIL * 0.86f, h), new(neck, h * 0.97f), new(tip, 0f), new(neck, -h) };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            foreach (int face in new[] { -1, 1 })
            {
                int first = v.Count;
                foreach (Vector2 p in outline)
                {
                    v.Add(new Vector3(p.x, p.y, face * t));
                    n.Add(new Vector3(0f, 0f, face));
                    uv.Add(new Vector2(p.x + b.height, p.y + b.height));
                }
                for (int i = 1; i < outline.Length - 1; i++)
                    tris.AddRange(face < 0 ? new[] { first, first + i, first + i + 1 } : new[] { first, first + i + 1, first + i });
            }
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Length], d = (q - p).normalized;
                int first = v.Count;
                foreach ((Vector2 c, float z) in new[] { (p, -t), (q, -t), (q, t), (p, t) })
                {
                    v.Add(new Vector3(c.x, c.y, z));
                    n.Add(new Vector3(-d.y, d.x, 0f));
                    uv.Add(new Vector2(c.x + c.y, z));
                }
                tris.AddRange(new[] { first, first + 3, first + 2, first, first + 2, first + 1 });
            }
            return NewMesh($"Signpost_Board_{b.mark}", v.ToArray(), n.ToArray(), uv.ToArray(), tris);
        }

        private static Mesh QuadMesh(string mark, float size)
        {
            float h = size * 0.5f;
            return NewMesh($"Signpost_Mark_{mark}", new[] { new Vector3(-h, -h), new Vector3(h, -h), new Vector3(-h, h), new Vector3(h, h) },
                Enumerable.Repeat(Vector3.back, 4).ToArray(), new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                new List<int> { 0, 2, 3, 0, 3, 1 });
        }

        // ---- Shared ---------------------------------------------------------

        private static Mesh NewMesh(string name, Vector3[] vertices, Vector3[] normals, Vector2[] uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uvs };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject Drawn(string name, Transform parent, Vector3 at, Quaternion rotation, Mesh mesh, Material material, bool shadows) =>
            Drawn(name, parent, at, rotation, mesh, new[] { material }, shadows);

        internal static GameObject Drawn(string name, Transform parent, Vector3 at, Quaternion rotation, Mesh mesh, Material[] materials, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, rotation);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            if (shadows) return go;   // the signpost and the landmarks are seen from everywhere in the camp

            var lod = go.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(0.01f, new Renderer[] { renderer }) });
            lod.RecalculateBounds();
            float cull = lod.size * QualitySettings.lodBias / (DRAW_DISTANCE * 2f * Mathf.Tan(CULL_FOV * 0.5f * Mathf.Deg2Rad));
            lod.SetLODs(new[] { new LOD(Mathf.Clamp(cull, 0.001f, 0.99f), new Renderer[] { renderer }) });
            return go;
        }

        private static Material Soot(string mark, Material paint)
        {
            var soot = AssetDatabase.LoadAssetAtPath<Material>(SootPath(mark));
            if (soot != null) return soot;
            soot = new Material(paint);
            soot.SetColor("_BaseColor", new Color(0.07f, 0.06f, 0.055f));
            AssetDatabase.CreateAsset(soot, SootPath(mark));
            return soot;
        }

        /// <summary>One alpha-tested URP Lit material a mark. Made when missing, so a hand tune survives; the texture import is set again when its main settings are off.</summary>
        private static bool TryMaterials(out Dictionary<string, Material> paint, out string problem)
        {
            paint = new Dictionary<string, Material>();
            problem = null;
            foreach (string mark in Rules.MarkNames)
            {
                string path = TexturePath(mark);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    problem = $"{path} is missing: run Tools/World/build_tally_marks.py";
                    return false;
                }
                if (!importer.mipMapsPreserveCoverage || !importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.mipMapsPreserveCoverage = true;   // or the paint thins out with distance
                    importer.alphaTestReferenceValue = 0.4f;
                    importer.anisoLevel = 4;
                    importer.maxTextureSize = 512;
                    importer.SaveAndReimport();
                }
                var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(mark));
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", 0.4f);
                    material.SetFloat("_Smoothness", 0.05f);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                    AssetDatabase.CreateAsset(material, MaterialPath(mark));
                }
                paint[mark] = material;
            }
            return true;
        }

        /// <summary>The entity names' face and shadow, drawn over everything: <see cref="SignNames"/> decides what hides a name. Made when missing.</summary>
        private static Material SignTextMaterial(Material shadow)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SIGN_TEXT);
            if (material != null) return material;
            Shader shader = Shader.Find(SIGN_SHADER);
            if (shader == null) return null;
            material = new Material(shadow) { shader = shader };
            AssetDatabase.CreateAsset(material, SIGN_TEXT);
            return material;
        }

        /// <summary>Destroys the root and the meshes it made (they live only in the scene).</summary>
        private static void DestroyRoot(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && !AssetDatabase.Contains(f.sharedMesh)) Object.DestroyImmediate(f.sharedMesh);
            Object.DestroyImmediate(root);
        }
    }
}
