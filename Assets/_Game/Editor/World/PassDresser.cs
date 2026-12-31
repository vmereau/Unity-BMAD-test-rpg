using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.World
{
    /// <summary>
    /// Dresses the mountain pass's sites (rocks at the cliffs' feet, the night camp's awning, driftwood in the gorge) from
    /// <c>pass-dressing.json</c> into the <b>hand-owned</b> root <c>PassDressing/&lt;Site&gt;/&lt;piece&gt;</c>. A run only adds the pieces that
    /// are missing: what stands was maybe moved by hand and is left alone. A piece deleted by hand comes back: switch it off instead.
    /// To lay one site again, delete its object first. Never saves, never bakes.
    /// </summary>
    public static class PassDresser
    {
        private const string TAG = "[PassDresser]", ROOT = "PassDressing";
        public const string FILE = "docs/World/Areas/area-001/pass-dressing.json";
        public const string ROCKS = "docs/World/Areas/area-001/pass-camp-rocks.json";     // written by Tools/World/pass_camp_rocks.py
        private const string MATERIALS = "Assets/_Game/Art/Environment/Pass/Materials/";
        private const string KIT_STONE = "M_RockMossy_02";
        private const string SLABS = "Assets/_Game/Art/Environment/Pass/models/slabs/PassSlabs.fbx";     // the kit's rocks with fewer triangles
        private const string TREES = "Assets/_Game/Art/Environment/Wilds/Trees/", CLUTTER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const float PERSON = 0.75f;     // metres kept free round every spot, seat and bed approach of the opening
        private const float LOW = 0.35f;        // lower than this a piece throws no shadow

        private static Area1PassGround _pass;
        private static List<Vector2> _people;
        private static List<string> _warnings;
        private static int _added, _kept;

        [MenuItem("Tools/World/Place Pass Dressing")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            if (Area1Terrain.Pass == null || Area1Terrain.Valley == null) { GameLog.Error(TAG, "Needs StartingTown with the pass's terrain; nothing changed."); return; }
            if (!Area1PassGround.TryLoad(out _pass, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }
            JObject data, rocks;
            string file = FILE;
            try
            {
                data = JObject.Parse(File.ReadAllText(file));
                rocks = JObject.Parse(File.ReadAllText(file = ROCKS));
            }
            catch (System.Exception e) when (e is IOException || e is Newtonsoft.Json.JsonException) { GameLog.Error(TAG, $"{file}: {e.Message}; nothing changed."); return; }
            if (data["sites"] is not JArray || rocks["pieces"] is not JArray) { GameLog.Error(TAG, $"{FILE} has no 'sites' or {ROCKS} no 'pieces'; nothing changed."); return; }

            Scene scene = Area1Terrain.Pass.gameObject.scene;
            _people = People(scene);
            _warnings = new List<string>();
            (_added, _kept) = (0, 0);
            Transform root = Group(null, ROOT, Vector3.zero, scene);
            foreach (JObject site in data["sites"].OfType<JObject>())
            {
                var at = (JArray)site["at"];
                Transform holder = Group(root, (string)site["name"], Ground((float)at[0], (float)at[1]), scene);
                IEnumerable<JToken> pieces = site["pieces"];
                if ((bool?)site["rocks"] ?? false) pieces = pieces.Concat(rocks["pieces"]);
                foreach (JObject entry in pieces.OfType<JObject>())
                {
                    try { Entry(holder, entry); }
                    catch (System.Exception e) { _warnings.Add($"{holder.name}/{(string)entry["name"]}: {e.GetType().Name} {e.Message}"); }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            foreach (string warning in _warnings) GameLog.Warn(TAG, warning);
            GameLog.Info(TAG, $"Done: {_added} piece(s) added, {_kept} kept, {_warnings.Count} warning(s). Bake the NavMesh and save.");
        }

        // One entry of the file: a single prop, or a rule that gives several (row, heap, ring), or a group of parts that moves as one.
        private static void Entry(Transform holder, JObject e)
        {
            string name = (string)e["name"], kind = (string)e["kind"] ?? "prop";
            if (kind == "cliff") { if (Missing(holder, name)) Cliff(holder, name, e); return; }
            if (kind != "group" && kind != "row" && kind != "heap" && kind != "ring") { if (Missing(holder, name)) One(holder, name, kind, e); return; }
            if (!Missing(holder, name)) return;
            var at = (JArray)e["at"];
            Transform group = Group(holder, name, Ground((float)at[0], (float)at[1]), holder.gameObject.scene);
            if (kind == "group")
            {
                foreach (JObject part in e["parts"].OfType<JObject>()) One(group, (string)part["name"], (string)part["kind"] ?? "prop", part);
                return;
            }
            var rng = new System.Random((int?)e["seed"] ?? name.GetHashCodeStable());
            string[] kits = e["kits"].Select(k => (string)k).ToArray();
            var scale = (JArray)e["scale"];
            float sink = (float?)e["sink"] ?? 0.25f;
            bool solid = (bool?)e["solid"] ?? false, road = (bool?)e["road"] ?? false, steep = (bool?)e["steep"] ?? false;
            int n = 0;
            void Stone(Vector2 p, float lift)
            {
                string kit = kits[rng.Next(kits.Length)];
                float size = Mathf.Lerp((float)scale[0], (float)scale[1], Mathf.Pow((float)rng.NextDouble(), 1.6f)), yaw = (float)rng.NextDouble() * 360f;
                float tilt = kit.StartsWith("SM_Small_Rock") || kit.StartsWith("Clutter_Stone") ? ((float)rng.NextDouble() - 0.5f) * 30f : 0f;    // a patch lies flat
                if (!steep && Normal(p).y < 0.74f) return;
                if (!road && _pass.WayDistance(p) < size * 0.6f + 0.2f) return;
                if (_people.Any(q => (q - p).magnitude < PERSON + size * 0.6f)) return;
                Stand(group, $"{name}_{n++:00}", kit, p, yaw, Vector3.one * size, new Vector3(tilt, 0f, 0f), sink, lift, solid, true, (int?)e["lod"] ?? 0);
            }

            if (kind == "row")
            {
                // Stones laid end to end along a line, in courses: a dry wall, a parapet, an edging.
                Vector2[] line = e["points"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
                float step = (float)e["step"], gap = (float?)e["gap"] ?? 0f, course = (float?)e["course"] ?? 0.2f, off = (float?)e["off"] ?? 0.08f;
                int courses = (int?)e["courses"] ?? 1;
                for (int c = 0; c < courses; c++)
                    for (int i = 1; i < line.Length; i++)
                    {
                        Vector2 way = line[i] - line[i - 1], side = new Vector2(-way.y, way.x).normalized;
                        for (float d = c % 2 * step * 0.5f; d <= way.magnitude - c * step * 0.5f; d += step)
                        {
                            float jump = ((float)rng.NextDouble() - 0.5f) * step * 0.3f, aside = ((float)rng.NextDouble() - 0.5f) * 2f * off;
                            if (rng.NextDouble() >= gap) Stone(line[i - 1] + way.normalized * (d + jump) + side * aside, c * course);
                        }
                    }
                return;
            }
            float reach = (float)e["radius"];
            int count = (int)e["count"];
            if (kind == "ring")
            {
                for (int i = 0; i < count; i++)
                {
                    float a = (i + (float)rng.NextDouble() * 0.4f) / count * Mathf.PI * 2f;
                    Stone(new Vector2((float)at[0], (float)at[1]) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach, 0f);
                }
                return;
            }
            float along = (float?)e["length"] ?? 0f, turn = ((float?)e["yaw"] ?? 0f) * Mathf.Deg2Rad;
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * reach, l = ((float)rng.NextDouble() - 0.5f) * along;
                Stone(new Vector2((float)at[0], (float)at[1]) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * l, 0f);
            }
        }

        private static void One(Transform parent, string name, string kind, JObject e)
        {
            switch (kind)
            {
                case "sheet":
                {
                    Vector3[] c = e["corners"].Select(Point).ToArray();
                    HomeYardDresser.Cloth(parent, name, CampClothMesh.Sheet("Pass_" + name, Local(c[0]), Local(c[1]), Local(c[2]), Local(c[3]), (float?)e["sag"] ?? 0.2f, (int?)e["seed"] ?? 1, (int?)e["patches"] ?? 2), true);
                    break;
                }
                case "rope":
                    HomeYardDresser.Cloth(parent, name, CampClothMesh.Rope("Pass_" + name, Local(Point(e["from"])), Local(Point(e["to"])), (float?)e["sag"] ?? 0.05f, 0.012f), false);
                    break;
                case "pole":
                {
                    var at = (JArray)e["at"];
                    float height = (float)e["height"];
                    HomeYardDresser.Pole(parent, Local(Ground((float)at[0], (float)at[1]) + Vector3.down * 0.15f), height + 0.15f, name);
                    break;
                }
                case "prop":
                {
                    var at = (JArray)e["at"];
                    var p = new Vector2((float)at[0], (float)at[1]);
                    Vector3 scale = e["scale"] is JArray s ? new Vector3((float)s[0], (float)s[1], (float)s[2]) : Vector3.one * ((float?)e["scale"] ?? 1f);
                    Vector3 tilt = e["tilt"] is JArray t ? new Vector3((float)t[0], 0f, (float)t[1]) : Vector3.zero;
                    bool solid = (bool?)e["solid"] ?? false;
                    Transform made = Stand(parent, name, (string)e["kit"], p, (float?)e["yaw"] ?? 0f, scale, tilt, (float?)e["sink"] ?? 0f, (float?)e["lift"] ?? 0f, solid, (bool?)e["lean"] ?? false, (int?)e["lod"] ?? 0);
                    if (made != null && e["base"] != null) made.position += Vector3.up * ((float)e["base"] - Bounds(made).min.y);
                    if (made == null || !solid) return;
                    Bounds b = Bounds(made);
                    if (_people.Any(q => b.SqrDistance(new Vector3(q.x, Mathf.Clamp(0f, b.min.y, b.max.y), q.y)) < 0.3f * 0.3f)) _warnings.Add($"{parent.name}/{name} stands on somebody's spot");
                    if (e["road"] == null && new[] { b.center, b.min, b.max, new Vector3(b.min.x, 0f, b.max.z), new Vector3(b.max.x, 0f, b.min.z) }.Any(q => _pass.WayDistance(new Vector2(q.x, q.z)) < 0f)) _warnings.Add($"{parent.name}/{name} may reach onto a way");
                    return;
                }
                default: throw new System.ArgumentException($"unknown kind '{kind}'");
            }
            _added++;

            Vector3 Local(Vector3 world) => world - parent.position;
        }

        // Slabs of rock laid against a wall, each at the pose its generator gave it, in one material of our own. Nobody walks on them.
        private static void Cliff(Transform holder, string name, JObject e)
        {
            var look = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS}{(string)e["material"]}.mat");
            if (look == null) { _warnings.Add($"{holder.name}/{name}: no material {(string)e["material"]}; left out"); return; }
            Dictionary<string, Mesh> thin = AssetDatabase.LoadAllAssetsAtPath(SLABS).OfType<Mesh>().ToDictionary(m => m.name.Replace("Slab", "SM_Rock"));
            JObject[] parts = e["parts"].OfType<JObject>().ToArray();
            if (parts.Length == 0) { _warnings.Add($"{holder.name}/{name}: no slabs; left out"); return; }
            // Everything is read before the group exists: a half-laid one would count as laid on the next run.
            Vector3[] at = parts.Select(p => Point(p["position"])).ToArray(), scales = parts.Select(p => Point(p["scale"])).ToArray();
            Quaternion[] turns = parts.Select(p => p["rotation"]).Select(r => new Quaternion((float)r[0], (float)r[1], (float)r[2], (float)r[3])).ToArray();
            var kits = new Dictionary<string, GameObject>();
            foreach (string kit in parts.Select(p => (string)p["kit"]).Distinct())
            {
                string path = WorkerHutKitBuilder.KitPath(kit);
                var asset = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || !thin.ContainsKey(kit)) { _warnings.Add($"{holder.name}/{name}: no prefab {kit}, or no thin mesh for it in {SLABS}; left out"); return; }
                kits[kit] = asset;
            }
            Transform group = Group(holder, name, at.Aggregate(Vector3.zero, (sum, q) => sum + q) / at.Length, holder.gameObject.scene);
            for (int i = 0; i < parts.Length; i++)
            {
                string kit = (string)parts[i]["kit"];
                Transform t = ((GameObject)PrefabUtility.InstantiatePrefab(kits[kit], group)).transform;
                t.name = $"Slab_{i:00}";
                t.SetPositionAndRotation(at[i], turns[i]);
                t.localScale = scales[i];
                foreach (MeshRenderer renderer in t.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = look;
                foreach (MeshFilter filter in t.GetComponentsInChildren<MeshFilter>(true)) filter.sharedMesh = thin[kit];
                foreach (MeshCollider body in t.GetComponentsInChildren<MeshCollider>(true)) body.sharedMesh = thin[kit];
                var bake = t.gameObject.AddComponent<NavMeshModifier>();
                (bake.overrideArea, bake.area) = (true, UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable"));
                foreach (Transform part in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            _added++;
        }

        /// <summary>A kit prefab with the middle of its underside on the ground, sunk by a share of its height.</summary>
        private static Transform Stand(Transform parent, string name, string kit, Vector2 p, float yaw, Vector3 scale, Vector3 tilt, float sink, float lift, bool solid, bool lean, int lod)
        {
            string path = kit.StartsWith("Wood_") ? $"{TREES}{kit}.prefab" : kit.StartsWith("Clutter_") ? $"{CLUTTER}{kit}.prefab" : WorkerHutKitBuilder.KitPath(kit);
            var asset = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { _warnings.Add($"{parent.name}/{name}: no prefab {kit}"); return null; }
            Transform t = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            t.name = name;
            Coarsen(t, lod);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt);
            if (lean) turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Normal(p)), 35f) * turn;
            t.rotation = turn * asset.transform.rotation;
            t.localScale = Vector3.Scale(asset.transform.localScale, scale);
            Bounds b = Bounds(t);
            // A rock stands on the lowest ground under it, or its downhill side hangs in the air. One that leans with the slope needs only its middle.
            float ground = Height(p);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                float under = Height(p + new Vector2(Mathf.Cos(a) * b.extents.x, Mathf.Sin(a) * b.extents.z) * 0.75f);
                ground = Mathf.Min(ground, lean ? Mathf.Lerp(Height(p), under, 0.25f) : under);
            }
            t.position += new Vector3(p.x - b.center.x, ground + lift - (lean && t.up.y < 0.97f && b.size.y > 1f ? 0.5f : sink) * b.size.y - b.min.y, p.y - b.center.z);

            foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) c.enabled = solid;
            if (solid && t.GetComponentInChildren<Collider>(true) == null)
            {
                MeshFilter coarse = t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).OrderBy(f => f.sharedMesh.vertexCount).First();
                var hull = coarse.gameObject.AddComponent<MeshCollider>();
                hull.sharedMesh = coarse.sharedMesh;
                hull.convex = true;
            }
            var bake = t.gameObject.AddComponent<NavMeshModifier>();
            if (solid) { bake.overrideArea = true; bake.area = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable"); }
            else bake.ignoreFromBuild = true;
            Boulder(t);
            if (b.size.y < LOW) foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (Transform part in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            _added++;
            return t;
        }

        // The kit's rocks take the mountains' own stone (Game/NordicRock): the arch, the cliffs and the boulders are one rock.
        private static void Boulder(Transform t)
        {
            var stone = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS}M_Pass_Boulder.mat");
            if (stone == null) return;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.sharedMaterials.Any(m => m != null && m.name == KIT_STONE))
                    r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name == KIT_STONE ? stone : m).ToArray();
        }

        // A stone half a metre wide needs none of the kit's finest meshes: its first levels of detail go, the coarser ones move up.
        private static void Coarsen(Transform t, int levels)
        {
            if (levels <= 0 || !t.TryGetComponent(out LODGroup group)) return;
            LOD[] all = group.GetLODs();
            levels = Mathf.Min(levels, all.Length - 1);
            LOD[] kept = all.Skip(levels).ToArray();
            foreach (Renderer finest in all.Take(levels).SelectMany(l => l.renderers))
                if (finest != null && !kept.Any(l => l.renderers.Contains(finest))) finest.enabled = false;
            group.SetLODs(kept);
        }

        private static bool Missing(Transform holder, string name)
        {
            if (holder.Find(name) == null) return true;
            _kept++;
            return false;
        }

        private static Transform Group(Transform parent, string name, Vector3 at, Scene scene)
        {
            Transform t = parent != null ? parent.Find(name) : scene.GetRootGameObjects().Where(g => g.name == name).Select(g => g.transform).FirstOrDefault();
            if (t != null) return t;
            var made = new GameObject(name);
            SceneManager.MoveGameObjectToScene(made, scene);
            Undo.RegisterCreatedObjectUndo(made, "Place Pass Dressing");
            made.transform.SetParent(parent, false);
            made.transform.position = at;
            return made.transform;
        }

        // Where the opening's people stand, sit, lie down and walk.
        private static List<Vector2> People(Scene scene)
        {
            var all = new List<Vector2>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "PassOpening") all.AddRange(root.GetComponentsInChildren<Transform>(true).Skip(1).Where(t => t.childCount == 0).Select(t => new Vector2(t.position.x, t.position.z)));
                if (root.name != "PassCamp") continue;
                all.AddRange(root.GetComponentsInChildren<Game.World.Seat>(true).Select(s => new Vector2(s.transform.position.x, s.transform.position.z)));
                all.AddRange(root.GetComponentsInChildren<Game.World.Bed>(true).SelectMany(b => new[] { -0.8f, 0f, 0.8f }.Select(d => b.transform.position + b.transform.forward * d)).Select(q => new Vector2(q.x, q.z)));
            }
            return all;
        }

        // [x, z] stands on the ground, [x, y, z] is a point of the world.
        private static Vector3 Point(JToken t) => t.Count() == 2 ? Ground((float)t[0], (float)t[1]) : new Vector3((float)t[0], (float)t[1], (float)t[2]);
        private static Vector3 Ground(float x, float z) => new Vector3(x, Height(new Vector2(x, z)), z);
        private static float Height(Vector2 p) => Area1BlockoutBuilder.Ground(p.x < -500f ? Area1Terrain.Pass : Area1Terrain.Valley, p);

        private static Vector3 Normal(Vector2 p) =>
            new Vector3(Height(p + Vector2.left) - Height(p + Vector2.right), 2f, Height(p + Vector2.down) - Height(p + Vector2.up)).normalized;

        private static Bounds Bounds(Transform t)
        {
            Renderer[] all = t.GetComponentsInChildren<Renderer>();
            Bounds b = all[0].bounds;
            foreach (Renderer r in all) b.Encapsulate(r.bounds);
            return b;
        }

        // string.GetHashCode differs from run to run.
        private static int GetHashCodeStable(this string s) => s.Aggregate(17, (h, c) => unchecked(h * 31 + c));
    }
}
