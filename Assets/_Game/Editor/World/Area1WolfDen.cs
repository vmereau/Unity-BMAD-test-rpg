using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Editor.World
{
    /// <summary>
    /// Opens the wolf den in the scene (spec-wolf-den-interior): the terrain cells over its passage, and the wolves' way in. The
    /// project's NavMesh is baked for an agent 1.8 m tall and the passage is 1.4 m high, so the burrow has a small NavMesh of its
    /// own, for the same agent type but as tall as a wolf, in the area <see cref="AREA"/> only wolves may enter, with a link at
    /// the mouth. Both stand in the hand-owned <see cref="ROOT"/>, which no Sites run touches. The model and the pieces are
    /// <see cref="Area1WolfMeadow"/>'s, the body's loot and the quest trigger are the scene's own.
    /// </summary>
    public static class Area1WolfDen
    {
        private const string TAG = "[Area1WolfDen]";
        public const string AREA = "Burrow";
        public const string ROOT = "Environment/WolfDenNavMesh";
        public const string DATA = "Assets/_Game/Scenes/StartingTown/NavMesh-WolfDen.asset";
        private const string DEN = "Area1_Blockout/Wilds/WolfMeadow/Pieces/Den";
        private const string SHELL = "DenBurrow";
        private const string BODY = "Area1_Blockout/Wilds/WolfMeadow/Pieces/Body", SEARCH = "Quests/WolvesAtTheFarm/FarmhandBody";
        private const string TERRAIN = "Terrain_StartingArea";
        private const float WOLF_HEIGHT = 1.2f, WOLF_CLIMB = 0.3f, VOXEL = 0.08f;

        // In the den's frame (metres, floor at y 0).
        private static readonly Bounds REACH = new Bounds(new Vector3(6.2f, 2f, -0.8f), new Vector3(10.8f, 5f, 5.6f));   // from the mouth's front to the back wall
        private static readonly Bounds THRESHOLD = new Bounds(new Vector3(2f, -0.1f, -0.2f), new Vector3(2.4f, 0.2f, 3f));  // the trodden ground under the slab
        private static readonly Bounds ROOF = new Bounds(new Vector3(6.2f, 5.35f, -0.8f), new Vector3(12f, 8f, 8f));       // nothing up there is a floor
        private static readonly Vector3 LINK_OUT = new Vector3(-0.4f, 0f, -0.2f), LINK_IN = new Vector3(1.4f, 0f, -0.3f), CHAMBER = new Vector3(8.6f, 0f, -1f);
        private const float LINK_WIDTH = 1.6f;

        [MenuItem("Tools/World/Place Area 1 Wolf Den")]
        private static void PlaceMenu() => Place();

        /// <summary>Cuts the den's hole in the live terrain, bakes the burrow's NavMesh and links it to the shelf. Safe to run again; it never saves the scene. It only opens terrain cells: after moving or shrinking the hole in wilds.json, the old cells close with a terrain run. The hole is cut last, once wolves can walk in.</summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Refuse("leave Play mode first");
            var warnings = new List<string>();
            if (!Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, warnings)) return Refuse(problem);
            Area1WoodRules wood = rules.TheWood;
            if (wood == null || !wood.HasDen || !wood.HasDenHole) return Refuse(warnings.FirstOrDefault(w => w.Contains("den")) ?? "wilds.json has no den with a hole");
            int area = NavMesh.GetAreaFromName(AREA);
            if (area < 0) return Refuse($"NavMesh area '{AREA}' is missing from ProjectSettings/NavMeshAreas");
            GameObject ground = GameObject.Find(TERRAIN), den = GameObject.Find(DEN), environment = GameObject.Find("Environment");
            if (ground == null || environment == null) return Refuse("open StartingTown first");
            Transform shell = den != null ? den.transform.Find(SHELL) : null;
            if (shell == null || !shell.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return Refuse($"{DEN}/{SHELL} is not in the scene: run Tools/World/Build Area 1 Sites");

            var terrain = ground.GetComponent<Terrain>();
            RectInt cells = HoleCells(terrain, wood);
            if (cells.width <= 0 || cells.height <= 0) return Refuse("den.hole in wilds.json covers no terrain cell");
            NavMeshData data = Bake(den.transform, shell, area);
            Link(environment.transform, den.transform, data, area);
            if (!Walkable(den.transform, area)) return Refuse("wolves find no way from the mouth to the chamber: the shell's floor is not walkable. The terrain is untouched, the burrow's NavMesh is not");
            int opened = CutHole(terrain, cells);
            Outline();
            EditorSceneManager.MarkSceneDirty(ground.scene);
            GameLog.Info(TAG, $"Wolf den: {opened} terrain cell(s) opened, wolves can walk from the mouth to the chamber. Save the scene.");
            return true;
        }

        private static bool Refuse(string problem)
        {
            GameLog.Error(TAG, $"Wolf den not placed: {problem}.");
            return false;
        }

        /// <summary>The body's search box is the scene's own, the body itself is rebuilt by Sites: its outline is pointed at the new one.</summary>
        private static void Outline()
        {
            GameObject search = GameObject.Find(SEARCH), body = GameObject.Find(BODY);
            Renderer model = body != null ? body.GetComponentInChildren<Renderer>() : null;
            if (search == null || model == null || !search.TryGetComponent(out InteractionHighlight highlight))
            {
                GameLog.Warn(TAG, $"{SEARCH} or {BODY} is missing: searching the body shows no outline.");
                return;
            }
            var so = new SerializedObject(highlight);
            SerializedProperty targets = so.FindProperty("_targets");
            targets.arraySize = 1;
            targets.GetArrayElementAtIndex(0).objectReferenceValue = model;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The baked result, not the bake's input: a way over the burrow's own area from inside the mouth to the chamber's middle.</summary>
        private static bool Walkable(Transform den, int area)
        {
            int burrow = 1 << area;
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(den.TransformPoint(LINK_IN), out NavMeshHit mouth, 0.5f, burrow)
                && NavMesh.SamplePosition(den.TransformPoint(CHAMBER), out NavMeshHit chamber, 0.5f, burrow)
                && NavMesh.CalculatePath(mouth.position, chamber.position, burrow, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static RectInt HoleCells(Terrain terrain, Area1WoodRules wood)
        {
            Vector3 corner = terrain.transform.position;
            return wood.DenHoleCells(new Vector2(corner.x, corner.z), terrain.terrainData.size.x, terrain.terrainData.holesResolution);
        }

        private static int CutHole(Terrain terrain, RectInt cells)
        {
            TerrainData data = terrain.terrainData;
            int opened = data.GetHoles(cells.xMin, cells.yMin, cells.width, cells.height).Cast<bool>().Count(solid => solid);
            if (opened == 0) return 0;
            data.SetHoles(cells.xMin, cells.yMin, new bool[cells.height, cells.width]);   // all false: open
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            return opened;
        }

        private static NavMeshData Bake(Transform den, Transform shell, int area)
        {
            var sources = new List<NavMeshBuildSource>();
            void Box(Bounds box, int kind, NavMeshBuildSourceShape shape) => sources.Add(new NavMeshBuildSource
            { shape = shape, area = kind, size = box.size, transform = den.localToWorldMatrix * Matrix4x4.Translate(box.center) });
            Box(THRESHOLD, area, NavMeshBuildSourceShape.Box);
            Box(ROOF, Area1Wilds.NOT_WALKABLE, NavMeshBuildSourceShape.ModifierBox);
            foreach (MeshCollider part in den.GetComponentsInChildren<MeshCollider>())
                if (part.sharedMesh != null)
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh, sourceObject = part.sharedMesh, transform = part.transform.localToWorldMatrix,
                        area = part.transform == shell ? area : Area1Wilds.NOT_WALKABLE,
                    });

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);   // Humanoid, the project's only agent type
            settings.agentHeight = WOLF_HEIGHT;
            settings.agentClimb = WOLF_CLIMB;
            settings.overrideVoxelSize = true;
            settings.voxelSize = VOXEL;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(DATA);
            if (data == null)
            {
                data = new NavMeshData(settings.agentTypeID) { name = "NavMesh-WolfDen" };
                AssetDatabase.CreateAsset(data, DATA);
            }
            data.position = den.position;
            data.rotation = den.rotation;
            NavMeshBuilder.UpdateNavMeshData(data, settings, sources, REACH);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }

        private static void Link(Transform environment, Transform den, NavMeshData data, int area)
        {
            string name = ROOT.Substring(ROOT.LastIndexOf('/') + 1);
            Transform root = environment.Find(name);
            if (root == null) root = Area1Wilds.Group(name, environment);
            root.SetPositionAndRotation(den.position, den.rotation);

            NavMeshSurface surface = root.TryGetComponent(out NavMeshSurface s) ? s : root.gameObject.AddComponent<NavMeshSurface>();
            surface.enabled = false;   // the instance in memory still holds the data as it was
            surface.agentTypeID = 0;
            surface.defaultArea = area;
            surface.collectObjects = CollectObjects.Children;   // it has none: only this command bakes it
            surface.navMeshData = data;
            surface.enabled = true;

            NavMeshLink link = root.TryGetComponent(out NavMeshLink l) ? l : root.gameObject.AddComponent<NavMeshLink>();
            link.agentTypeID = 0;
            link.area = area;
            link.bidirectional = true;
            link.width = LINK_WIDTH;
            link.startPoint = LINK_OUT;
            link.endPoint = LINK_IN;
            link.UpdateLink();
            EditorUtility.SetDirty(surface);
            EditorUtility.SetDirty(link);
        }
    }
}
