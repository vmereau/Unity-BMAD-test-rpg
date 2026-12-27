using System.Collections.Generic;
using Game.Core;
using Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Dresses a <see cref="Ladder"/> in its <see cref="LadderSkinSO"/> (spec-generic-ladders-skins): the mesh for its height
    /// (one saved asset per skin and height, shared), the two colliders and the outline. Used by the site builders
    /// (<c>CampGatesBuilder.BuildLadder</c>), the ladder's Inspector (pick another skin or height) and the menus below.
    /// Idempotent.
    /// </summary>
    public static class LadderVisualBuilder
    {
        private const string TAG = "[LadderVisualBuilder]";
        public const string VISUAL = "Visual";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Ladders/Ladder.prefab";
        private const string SKIN_FOLDER = "Assets/_Game/Data/World/Ladders/";
        public const string PALISADE_SKIN = SKIN_FOLDER + "LadderSkin_PalisadeLog.asset";
        public const string HUT_SKIN = SKIN_FOLDER + "LadderSkin_HutWood.asset";
        public const string IRON_SKIN = SKIN_FOLDER + "LadderSkin_Iron.asset";
        private const string CONFIG_PATH = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string EVENT_PATH = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const float PREFAB_HEIGHT = 4f;
        private const int INTERACTABLE_LAYER = 8;
        private const float FOOT_SINK = 0.03f; // stringers stand a little into the floor
        private const int STRINGER_SIDES = 8, RUNG_SIDES = 8;
        private const float RING_EVERY = 1.2f;

        /// <summary>
        /// Colliders, mesh and outline for the ladder's height and skin. Without a skin only the colliders follow, and a
        /// mesh made for an earlier skin is hidden. <paramref name="halfWidth"/> is used only without a skin.
        /// Without <paramref name="save"/> (a hand-edit scan) no asset is written: a saved mesh is used as it is, a new one stays in memory.
        /// </summary>
        internal static void Fit(Ladder ladder, float halfWidth = 0.3f, bool save = true)
        {
            LadderSkinSO skin = ladder.Skin;
            FitColliders(ladder, skin != null ? skin.HalfWidth : halfWidth);

            Transform visual = ladder.transform.Find(VISUAL);
            if (skin == null)
            {
                if (visual != null) visual.gameObject.SetActive(false);
                return;
            }
            if (skin.Stringer.material == null || skin.Rung.material == null)
                GameLog.Warn(TAG, $"{skin.name}: a material is missing");
            if (visual == null)
            {
                visual = new GameObject(VISUAL, typeof(MeshFilter), typeof(MeshRenderer), typeof(NavMeshModifier)).transform;
                visual.SetParent(ladder.transform, false);
                visual.GetComponent<NavMeshModifier>().ignoreFromBuild = true; // rungs and stringers would cut the floor behind it
            }
            visual.gameObject.SetActive(true);
            visual.GetComponent<MeshFilter>().sharedMesh = MeshFor(skin, ladder.Height, save);
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { skin.Stringer.material, skin.Rung.material };
            Outline(ladder.gameObject, renderer);
        }

        /// <summary>The outline of a ladder follows <paramref name="renderer"/>.</summary>
        internal static void Outline(GameObject ladder, Renderer renderer)
        {
            InteractionHighlight highlight = ladder.TryGetComponent(out InteractionHighlight h) ? h : ladder.AddComponent<InteractionHighlight>();
            var serialized = new SerializedObject(highlight);
            SerializedProperty targets = serialized.FindProperty("_targets");
            targets.arraySize = 1;
            targets.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // A solid slab where the rungs are (stops a walker and the interaction ray) and a trigger between the stringers above
        // the deck, so the ladder is found from up there too.
        private static void FitColliders(Ladder ladder, float half)
        {
            BoxCollider rungs = null, above = null;
            foreach (BoxCollider box in ladder.GetComponents<BoxCollider>())
                if (box.isTrigger) above = above != null ? above : box;
                else rungs = rungs != null ? rungs : box;
            if (rungs == null) rungs = ladder.gameObject.AddComponent<BoxCollider>();
            if (above == null) above = ladder.gameObject.AddComponent<BoxCollider>();
            float height = ladder.Height;
            rungs.center = new Vector3(0f, (height - 0.1f) * 0.5f, 0f);
            rungs.size = new Vector3(half * 2f + 0.08f, height - 0.1f, 0.08f);
            above.isTrigger = true;
            above.center = new Vector3(0f, height + 0.5f, 0f);
            above.size = new Vector3(half * 2f + 0.08f, 1f, 0.12f);
        }

        // ---------------------------------------------------------------------------------- mesh

        internal static string MeshName(LadderSkinSO skin, float height) =>
            $"Ladder_{skin.name.Replace("LadderSkin_", "")}_{Mathf.RoundToInt(height * 1000f)}";

        private static Mesh MeshFor(LadderSkinSO skin, float height, bool save)
        {
            if (save) return CampClothMesh.Save(Build(skin, height), MeshName(skin, height));
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(CampClothMesh.FOLDER + MeshName(skin, height) + ".asset");
            return saved != null ? saved : Build(skin, height);
        }

        /// <summary>The ladder in its own space: floor at y 0, rungs along x at z 0. Submesh 0 the stringers, 1 the rungs.</summary>
        public static Mesh Build(LadderSkinSO skin, float height)
        {
            // Same skin and height, same ladder: the seed may not come from string.GetHashCode, which changes per run.
            int seed = Mathf.RoundToInt(height * 1000f);
            foreach (char c in skin.name) seed = unchecked(seed * 31 + c);
            var random = new System.Random(seed);
            float Vary() => ((float)random.NextDouble() * 2f - 1f) * skin.Irregularity;

            var shape = new Shape();
            LadderSkinSO.Bar stringer = skin.Stringer, rung = skin.Rung;
            float top = height + skin.AboveDeck;
            int rings = 1 + Mathf.Max(1, Mathf.CeilToInt((top + FOOT_SINK) / RING_EVERY));
            foreach (float side in new[] { -1f, 1f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i < rings; i++)
                {
                    float y = Mathf.Lerp(-FOOT_SINK, top, i / (rings - 1f));
                    path.Add(new Vector3(side * skin.HalfWidth + Vary(), y, Vary()));
                }
                shape.Add(path, stringer, Vector3.right, STRINGER_SIDES, 0, (float)random.NextDouble());
            }

            int count = LadderRules.RungCount(height);
            for (int i = 0; i < count; i++)
            {
                // The top of every rung is at the same height whatever its thickness: that is where soles and palms go.
                float y = LadderRules.RungHeight(height, i) + LadderRules.RUNG_TOP - rung.thickness * 0.5f;
                float reach = skin.HalfWidth + skin.RungOverhang;
                var path = new List<Vector3> { new Vector3(-reach + Vary(), y, 0f), new Vector3(reach + Vary(), y, 0f) };
                shape.Add(path, rung, Vector3.up, RUNG_SIDES, 1, (float)random.NextDouble());
            }
            return shape.ToMesh(MeshName(skin, height));
        }

        /// <summary>Bars swept along a path, with flat ends.</summary>
        private sealed class Shape
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int>[] _triangles = { new List<int>(), new List<int>() };

            /// <param name="thicknessAxis">The way the bar's thickness is measured; its depth is across both.</param>
            public void Add(List<Vector3> path, LadderSkinSO.Bar bar, Vector3 thicknessAxis, int sides, int submesh, float shift)
            {
                Vector3 along = (path[path.Count - 1] - path[0]).normalized;
                Vector3 across = Vector3.Cross(along, thicknessAxis).normalized;
                Vector3 up = Vector3.Cross(across, along).normalized;
                bool round = bar.shape == LadderBarShape.Round;
                float halfUp = bar.thickness * 0.5f, halfAcross = bar.Depth * 0.5f;

                // Outline of the section, and per edge the normals at its two ends (a round bar shares them: smooth).
                int n = round ? sides : 4;
                var corners = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float angle = round ? i * Mathf.PI * 2f / n : 0f;
                    corners[i] = round
                        ? up * (Mathf.Cos(angle) * halfUp) + across * (Mathf.Sin(angle) * halfAcross)
                        : up * (i == 0 || i == 3 ? halfUp : -halfUp) + across * (i < 2 ? -halfAcross : halfAcross);
                }

                float length = 0f, total = 0f;
                for (int r = 1; r < path.Count; r++) total += Vector3.Distance(path[r - 1], path[r]);
                for (int r = 1; r < path.Count; r++)
                {
                    float next = length + Vector3.Distance(path[r - 1], path[r]);
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        Vector3 face = ((corners[i] + corners[j]) * 0.5f).normalized;
                        if (!round) face = Vector3.ProjectOnPlane(face, corners[j] - corners[i]).normalized;
                        Vector3 normalI = round ? corners[i].normalized : face, normalJ = round ? corners[j].normalized : face;
                        int at = _vertices.Count;
                        Vertex(path[r - 1] + corners[i], normalI, Uv(bar, length, total, shift, i / (float)n));
                        Vertex(path[r - 1] + corners[j], normalJ, Uv(bar, length, total, shift, (i + 1f) / n));
                        Vertex(path[r] + corners[j], normalJ, Uv(bar, next, total, shift, (i + 1f) / n));
                        Vertex(path[r] + corners[i], normalI, Uv(bar, next, total, shift, i / (float)n));
                        Quad(submesh, at, face);
                    }
                    length = next;
                }
                Cap(path[0], corners, -along, bar, submesh);
                Cap(path[path.Count - 1], corners, along, bar, submesh);
            }

            private static Vector2 Uv(LadderSkinSO.Bar bar, float metres, float total, float shift, float round) => new Vector2(
                bar.metresPerTile > 0f ? shift + metres / bar.metresPerTile : bar.uvPatch.x + bar.uvPatch.width * metres / total,
                bar.uvPatch.y + bar.uvPatch.height * round);

            private void Cap(Vector3 centre, Vector3[] corners, Vector3 normal, LadderSkinSO.Bar bar, int submesh)
            {
                int at = _vertices.Count;
                Vector2 middle = bar.uvPatch.center;
                foreach (Vector3 corner in corners)
                    Vertex(centre + corner, normal, middle + new Vector2(corner.x + corner.y, corner.z) * 0.2f);
                for (int i = 1; i < corners.Length - 1; i++) Triangle(submesh, at, at + i, at + i + 1, normal);
            }

            private void Vertex(Vector3 position, Vector3 normal, Vector2 uv)
            {
                _vertices.Add(position);
                _normals.Add(normal);
                _uvs.Add(uv);
            }

            private void Quad(int submesh, int at, Vector3 normal)
            {
                Triangle(submesh, at, at + 1, at + 2, normal);
                Triangle(submesh, at, at + 2, at + 3, normal);
            }

            private void Triangle(int submesh, int a, int b, int c, Vector3 normal)
            {
                bool facing = Vector3.Dot(Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]), normal) >= 0f;
                _triangles[submesh].AddRange(facing ? new[] { a, b, c } : new[] { a, c, b });
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, subMeshCount = 2 };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                for (int i = 0; i < 2; i++) mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ---------------------------------------------------------------------------------- menus

        /// <summary>The ladder to drop in a scene: set its height and skin in the Inspector.</summary>
        [MenuItem("Tools/World/Ladders/Build Ladder Prefab")]
        internal static void BuildPrefab()
        {
            var config = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(CONFIG_PATH);
            var request = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(EVENT_PATH);
            var skin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(HUT_SKIN);
            if (config == null || request == null || skin == null)
            {
                GameLog.Error(TAG, $"Missing {CONFIG_PATH}, {EVENT_PATH} or {HUT_SKIN}; nothing changed.");
                return;
            }
            var root = new GameObject("Ladder") { layer = INTERACTABLE_LAYER };
            try
            {
                Fit(Add(root, PREFAB_HEIGHT, skin, config, request));
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PREFAB_PATH));
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
                GameLog.Info(TAG, $"Saved {PREFAB_PATH}.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>After a change to a skin asset: every ladder of the open scenes gets its mesh again.</summary>
        [MenuItem("Tools/World/Ladders/Refit Ladders In Open Scenes")]
        private static void RefitOpenScenes()
        {
            int fitted = 0;
            foreach (Ladder ladder in Object.FindObjectsByType<Ladder>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ladder.Skin == null) continue;
                Fit(ladder);
                EditorUtility.SetDirty(ladder.gameObject);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ladder.gameObject.scene);
                fitted++;
            }
            GameLog.Info(TAG, $"Refitted {fitted} ladder(s).");
        }

        /// <summary>A wired <see cref="Ladder"/> on <paramref name="root"/>.</summary>
        internal static Ladder Add(GameObject root, float height, LadderSkinSO skin, LadderConfigSO config, GameEventSO_LadderRequest request)
        {
            var ladder = root.AddComponent<Ladder>();
            var serialized = new SerializedObject(ladder);
            serialized.FindProperty("_height").floatValue = height;
            serialized.FindProperty("_skin").objectReferenceValue = skin;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_onLadderRequested").objectReferenceValue = request;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return ladder;
        }
    }

    /// <summary>A new height or skin picked in the Inspector dresses the ladder at once.</summary>
    [CustomEditor(typeof(Ladder))]
    internal class LadderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var ladder = (Ladder)target;
            float height = ladder.Height;
            LadderSkinSO skin = ladder.Skin;
            DrawDefaultInspector();

            bool editable = !EditorUtility.IsPersistent(ladder) && !Application.isPlaying;
            bool changed = !Mathf.Approximately(height, ladder.Height) || skin != ladder.Skin;
            using (new EditorGUI.DisabledScope(!editable || ladder.Skin == null))
                changed |= GUILayout.Button("Refit mesh and colliders");
            if (EditorUtility.IsPersistent(ladder))
                EditorGUILayout.HelpBox("Open the prefab to change the skin or the height.", MessageType.Info);
            if (!changed || !editable) return;

            Undo.RegisterFullObjectHierarchyUndo(ladder.gameObject, "Fit ladder");
            LadderVisualBuilder.Fit(ladder);
            EditorUtility.SetDirty(ladder.gameObject);
        }
    }
}
