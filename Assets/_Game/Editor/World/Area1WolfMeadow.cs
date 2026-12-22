using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The wolf meadow's pieces (spec-area-1-wolf-meadow; look: Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md), called by the
    /// Sites run: the den, the old beech, the bones, the farmhand's body and pack, the calf, its hair along the drag mark and the
    /// hilltop cairn, one object per piece under <c>Wilds/WolfMeadow/Pieces</c>, each movable through the Hand Edits window.
    /// The forest, its ground and its undergrowth are the terrain's (<see cref="Area1WoodRules"/>).
    /// </summary>
    public static class Area1WolfMeadow
    {
        private const string TAG = "[Area1WolfMeadow]";
        private const string WILDS_MATERIALS = "Assets/_Game/Art/Environment/Wilds/Materials/";
        private const string HUMANOID = "Assets/_Game/Art/Characters/Humanoids/models/";
        private const float MAX_LEAN = 35f;
        private const float DEN_SLACK = 0.5f;        // how far the ground at the den may be from its floor

        /// <summary>Blender material name → project material.</summary>
        internal static readonly Dictionary<string, string> MATERIALS = new Dictionary<string, string>
        {
            ["Wm_Root"] = WILDS_MATERIALS + "M_Wilds_Root.mat", ["Wm_Earth"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_Earth.mat",
            ["Wm_Dark"] = WILDS_MATERIALS + "M_Wilds_DenDark.mat", ["Wm_Bone"] = WILDS_MATERIALS + "M_Wilds_Bone.mat",
            ["Wm_Hair"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_Linen.mat", ["Wm_Hide"] = WILDS_MATERIALS + "M_Wilds_CalfHide.mat",
            ["Wm_Stone"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_ClutterStone.mat",
            ["Wm_Cloth"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_SackCloth.mat", ["Wm_Strap"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_TarredWood.mat",
            ["Wm_DenEarth"] = WILDS_MATERIALS + "M_Wilds_DenEarth.mat", ["Wm_DenRoot"] = WILDS_MATERIALS + "M_Wilds_DenRoot.mat",
            ["Wm_DenRock"] = WILDS_MATERIALS + "M_Wilds_DenRock.mat", ["Wm_DenStraw"] = WILDS_MATERIALS + "M_Wilds_DenStraw.mat",
            ["Wm_DenBone"] = WILDS_MATERIALS + "M_Wilds_DenBone.mat",
            ["Wh_Rope"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_Rope.mat",
            ["Mb_Clothes"] = HUMANOID + "Company/Worker clothes/M_CompanyWorker.mat", ["Mb_Skin"] = HUMANOID + "base hero v2/M_BaseHeroV2Body.mat",
            ["Mb_Head"] = HUMANOID + "test base hero/M_TestBaseHero.mat", ["Mb_Cap"] = Area1Wilds.CAMP_MATERIALS + "M_Camp_WoolBlanket.mat",
        };

        /// <summary>False, with one error and nothing built, when the parts file or the shared model cannot be used. A missing prefab or own model (body, calf) is named and left out.</summary>
        internal static bool TryBuild(Terrain terrain, Transform site, Area1WoodRules wood)
        {
            var meshes = new Dictionary<string, (Mesh mesh, Material[] materials)>();
            var missing = new List<string>();
            if (!WolfMeadowParts.TryLoad(out WolfMeadowParts parts, out string problem) || !Models(parts, meshes, missing, out problem))
            {
                GameLog.Error(TAG, $"Missing or unusable: {problem}. The meadow's boxes stand in.");
                return false;
            }

            // The den stands at a world height on the floor the terrain run cuts.
            float ground = wood.HasDen ? Area1BlockoutBuilder.Ground(terrain, (wood.DenMin + wood.DenMax) * 0.5f) : float.NaN;
            if (wood.HasDen && Mathf.Abs(ground - wood.DenFloor) > DEN_SLACK)
                GameLog.Warn(TAG, $"The ground at the den is at {ground:F1} m, its floor at {wood.DenFloor:F1} m: the den is buried or floats. Run Tools/World/Build Area 1 Terrain, then Sites again.");

            Transform pieces = Area1Wilds.Group(Area1Wilds.PIECES, site);
            int triangles = 0;
            foreach (WolfMeadowParts.Piece p in parts.Pieces)
            {
                Transform piece = Area1Wilds.Group(p.Name, pieces);
                Pose(piece, p, terrain);
                foreach (WolfMeadowParts.MeshRef m in p.Meshes)
                {
                    if (!meshes.ContainsKey(m.Name)) continue;   // its own model is missing, named below
                    Transform part = Area1Wilds.Group(m.Name, piece);
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[m.Name].mesh;
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = meshes[m.Name].materials;
                    Bake(part.gameObject, m.Bake);
                    if (m.Collider == "box")
                    {
                        var box = part.gameObject.AddComponent<BoxCollider>();
                        box.center = parts.Boxes[m.Name].center;
                        box.size = parts.Boxes[m.Name].size;
                    }
                    else if (m.Collider == "mesh") part.gameObject.AddComponent<MeshCollider>().sharedMesh = meshes[m.Name].mesh;
                    triangles += parts.MeshTriangles[m.Name];
                }
                for (int i = 0; i < p.Props.Count; i++)
                {
                    WolfMeadowParts.Prop prop = p.Props[i];
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + prop.Prefab + ".prefab");
                    if (prefab == null) prefab = Area1Wilds.FindPrefab(prop.Prefab);
                    if (prefab == null) { missing.Add(prop.Prefab); continue; }
                    triangles += Place(prefab, prop, $"{prop.Prefab}_{i:00}", piece);
                }
                if (piece.childCount == 0) Object.DestroyImmediate(piece.gameObject);
            }
            if (missing.Count > 0) GameLog.Error(TAG, $"Missing {string.Join(", ", missing.Distinct())}: left out of the meadow. Restore it and run Sites again before a Hand Edits scan, which would store the gap as a removal.");
            GameLog.Info(TAG, $"Wolf meadow: {pieces.childCount} pieces, {triangles} triangles at the closest detail. Run Tools/World/Place Area 1 Wolf Den next: the body is new, its search outline still points at the old one.");
            return true;
        }

        private static void Pose(Transform piece, WolfMeadowParts.Piece p, Terrain terrain)
        {
            float ground = Area1BlockoutBuilder.Ground(terrain, p.At);
            Quaternion lean = Quaternion.identity;
            if (p.Seat == WolfMeadowParts.Seat.Slope)
            {
                const float REACH = 0.7f;
                float west = Area1BlockoutBuilder.Ground(terrain, p.At + Vector2.left * REACH), east = Area1BlockoutBuilder.Ground(terrain, p.At + Vector2.right * REACH);
                float south = Area1BlockoutBuilder.Ground(terrain, p.At + Vector2.down * REACH), north = Area1BlockoutBuilder.Ground(terrain, p.At + Vector2.up * REACH);
                Vector3 normal = new Vector3(west - east, 2f * REACH, south - north).normalized;
                lean = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), MAX_LEAN);
            }
            piece.SetPositionAndRotation(Area1Wilds.At(p.At, p.Seat == WolfMeadowParts.Seat.Level ? p.Y : ground + p.Y), lean * Quaternion.Euler(0f, p.Yaw, 0f));
        }

        private static int Place(GameObject prefab, WolfMeadowParts.Prop prop, string name, Transform piece)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piece);
            instance.name = name;
            Transform t = instance.transform;
            Quaternion turn = Quaternion.Euler(prop.Euler);
            // Pack rocks have their pivot anywhere: "centred" puts the middle of the mesh at the point instead.
            Vector3 middle = prop.Centred ? turn * (Area1Wilds.PrefabBounds(prefab).center * prop.Scale) : Vector3.zero;
            t.localPosition = prop.At - middle;
            t.localRotation = turn;
            t.localScale = Vector3.one * prop.Scale;
            Collider[] own = instance.GetComponentsInChildren<Collider>();
            if (prop.Collider == "none") foreach (Collider c in own) c.enabled = false;
            else if (prop.Collider == "mesh" && own.Length == 0) Area1Wilds.AddRockCollider(instance);
            Bake(instance, prop.Bake);

            var group = instance.GetComponentInChildren<LODGroup>();
            IEnumerable<Renderer> closest = group != null ? group.GetLODs()[0].renderers : instance.GetComponentsInChildren<Renderer>();
            return closest.Where(r => r != null && r.GetComponent<MeshFilter>() != null).Sum(r => Triangles(r.GetComponent<MeshFilter>().sharedMesh));
        }

        private static int Triangles(Mesh mesh)
        {
            long count = 0;
            for (int i = 0; mesh != null && i < mesh.subMeshCount; i++) count += mesh.GetIndexCount(i);
            return (int)(count / 3);
        }

        private static void Bake(GameObject part, string how)
        {
            var modifier = part.AddComponent<NavMeshModifier>();
            if (how == "ignore") { modifier.ignoreFromBuild = true; return; }
            modifier.overrideArea = true;
            modifier.area = Area1Wilds.NOT_WALKABLE;
        }

        /// <summary>
        /// Every mesh the parts file names, with its project materials. A mesh with its own model that cannot be used is added to
        /// <paramref name="missing"/>; anything missing from the shared model is false, naming the first.
        /// </summary>
        public static bool Models(WolfMeadowParts parts, Dictionary<string, (Mesh mesh, Material[] materials)> meshes, List<string> missing, out string problem,
            System.Func<string, GameObject> load = null)
        {
            problem = null;
            load ??= AssetDatabase.LoadAssetAtPath<GameObject>;
            foreach (string name in parts.Pieces.SelectMany(p => p.Meshes).Select(m => m.Name).Distinct())
            {
                bool own = WolfMeadowParts.OWN_MODELS.TryGetValue(name, out string path);
                if (!own) path = WolfMeadowParts.MODEL;
                string wrong = Read(load(path), path, name, own, out Mesh mesh, out Material[] materials);
                if (wrong == null) meshes[name] = (mesh, materials);
                else if (own) missing.Add(wrong);
                else { problem = wrong; return false; }
            }
            return true;
        }

        /// <summary>What is wrong with the model for this mesh, or null.</summary>
        private static string Read(GameObject model, string path, string name, bool own, out Mesh mesh, out Material[] materials)
        {
            mesh = null;
            materials = null;
            if (model == null) return path;
            Transform part = own ? model.transform : model.transform.Find(name);   // a model of one object has it as its root
            var filter = part != null ? part.GetComponentInChildren<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null) return $"{path} (object {name})";
            var found = new List<Material>();
            foreach (Material m in filter.GetComponent<MeshRenderer>().sharedMaterials)
            {
                string file = null;
                if (m != null) MATERIALS.TryGetValue(m.name, out file);
                Material project = file != null ? AssetDatabase.LoadAssetAtPath<Material>(file) : null;
                if (project == null) return $"material {file ?? "(none mapped)"} for '{(m != null ? m.name : "none")}' of {path} ({name})";
                found.Add(project);
            }
            mesh = filter.sharedMesh;
            materials = found.ToArray();
            return null;
        }
    }
}
