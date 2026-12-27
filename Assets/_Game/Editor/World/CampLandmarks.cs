using System.Collections.Generic;
using System.Linq;
using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Rules = Game.Editor.World.CampMarksRules;

namespace Game.Editor.World
{
    /// <summary>
    /// The camp's landmarks (spec-camp-district-landmarks): poles over the roofs with what they carry, washing lines, trade
    /// signs on the Company buildings, and props by a fire. Built by <see cref="CampMarksPlacer"/> under its root, from the
    /// same file; the shapes come from the Blender script beside <see cref="MODEL"/>.
    /// </summary>
    internal static class CampLandmarks
    {
        internal const string MODEL = "Assets/_Game/Art/Environment/Camp/models/district signs/DistrictSigns.fbx";
        private const string SHIRT = "Assets/_Game/Art/Environment/Camp/models/drying shirt/DryingShirt.fbx";
        private const string CAMP = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string INTERIOR = "Assets/_Game/Art/Environment/Interior/Materials/";
        private const string ROPE = CAMP + "M_Camp_Rope.mat";
        private const string PALE = INTERIOR + "M_Int_Wax.mat";      // the camp's own linen and bone are dark grey against the sky and the forest
        private const string HUTS = "Area1_Blockout";     // a hut's goods stand elsewhere under the hut's own name

        private const float ROPE_RADIUS = 0.016f;
        private const float SIGN_HALF_HEIGHT = 0.43f;
        private const float TIP_SLACK = 0.05f;            // between a pole's height in the file and its model's
        private const float LASH_REACH = 0.4f;            // from a pole back to the gable: a tall hut's roof stands out over its wall
        private const float SIGN_MAX_TURN = 15f;          // degrees between a sign and the wall it is nailed to

        /// <summary>The model's material slots → existing materials.</summary>
        internal static readonly (string slot, string path)[] Slots =
        {
            ("Ds_Pole", CAMP + "M_Camp_PoleWood.mat"), ("Ds_Bone", PALE), ("Ds_Dark", CAMP + "M_Camp_TarredWood.mat"),
            ("Ds_Rag", PALE), ("Ds_Rope", ROPE), ("Ds_Iron", INTERIOR + "M_Int_Iron.mat"),
            ("Ds_Board", CAMP + "M_Camp_NewLog.mat"), ("Ds_Wood", CAMP + "M_Camp_RoughWood.mat"), ("Ds_Sack", INTERIOR + "M_Int_Sack.mat"), ("Ds_Tin", PALE),
        };

        private static readonly Dictionary<string, string> WashModels = new() { ["sack"] = "Wash_Sack", ["linen"] = "Wash_Linen", ["shirt"] = "DryingShirt" };

        internal class Kit
        {
            public readonly Dictionary<string, (Mesh mesh, Material[] materials)> Models = new();
            public Material Rope;
        }

        /// <summary>Everything the landmarks need, checked before the scene is touched.</summary>
        internal static bool TryLoad(Rules.Data data, out Kit kit, out string problem)
        {
            kit = new Kit { Rope = AssetDatabase.LoadAssetAtPath<Material>(ROPE) };
            var missing = new List<string>();
            foreach (string path in Slots.Select(s => s.path).Distinct())
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) missing.Add(path);
            if (missing.Count == 0) Remap();
            foreach (string path in new[] { MODEL, SHIRT })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) { missing.Add(path); continue; }
                foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                    kit.Models[r.name] = (f.sharedMesh, r.sharedMaterials);
                    // A slot without a row in Slots keeps its imported look, and nothing would say so.
                    if (path == MODEL && missing.Count == 0 && r.sharedMaterials.Any(m => !Slots.Any(s => s.path == AssetDatabase.GetAssetPath(m)))) missing.Add($"a camp material for a slot of '{r.name}' (CampLandmarks.Slots)");
                }
            }
            if (kit.Models.TryGetValue("DryingShirt", out var shirt))
                kit.Models["DryingShirt"] = (shirt.mesh, shirt.materials.Select(_ => AssetDatabase.LoadAssetAtPath<Material>(PALE)).ToArray());
            if (missing.Count == 0)
            {
                IEnumerable<string> wanted = data.poles.Select(p => p.model).Concat(data.poles.Select(p => p.top)).Concat(data.tradeSigns.Select(s => s.model)).Concat(WashModels.Values);
                foreach (string name in wanted.Where(n => !string.IsNullOrEmpty(n)).Distinct())
                    if (!kit.Models.ContainsKey(name)) missing.Add($"the model '{name}'");
                foreach (Rules.Prop p in data.props)
                    if (WorkerHutKitBuilder.KitPath(p.kit) == null) missing.Add($"the kit prefab '{p.kit}'");
            }
            problem = missing.Count == 0 ? null : string.Join(", ", missing.Distinct()) + " is missing";
            Kit loaded = kit;
            Rules.Pole off = problem != null ? null : data.poles.FirstOrDefault(p => Mathf.Abs(Tip(loaded.Models[p.model].mesh).y - p.height) > TIP_SLACK);
            if (off != null) problem = $"pole '{off.id}' is {off.height} m high in the file and {Tip(kit.Models[off.model].mesh).y:F2} m in its model '{off.model}'";
            return problem == null;
        }

        internal static void Build(Rules.Data data, Kit kit, Terrain terrain, List<CampMarksPlacer.Painted> walls, Transform root,
            List<SignNames.Sign> signs, List<string> problems)
        {
            var poles = new Dictionary<string, Pose>();
            foreach (Rules.Pole p in data.poles)
            {
                if (!TryHut(p.on, terrain, out Transform hut, out string wrong)) { problems.Add($"pole '{p.id}' {wrong}"); continue; }
                Quaternion turn = Quaternion.Euler(0f, hut.eulerAngles.y + p.end switch { -1 => 180f, 2 => 90f, -2 => -90f, _ => 0f }, 0f);
                Vector3 at = hut.position + turn * Vector3.forward * p.@out;
                // The gable must be right behind it, or the lashing holds nothing.
                if (!CampMarksPlacer.Hit(walls, new Ray(at + Vector3.up * 3.35f, turn * Vector3.back), LASH_REACH, out _, out Transform behind) ||
                    !CampMarksPlacer.Belongs(behind, p.on)) { problems.Add($"pole '{p.id}' has no gable of '{p.on}' behind it"); continue; }
                Transform group = Group(root, data, p.district);
                GameObject pole = Draw(p.id, group, at, turn, kit, p.model);
                Mesh wood = kit.Models[p.model].mesh;
                pole.AddComponent<MeshCollider>().sharedMesh = wood;      // a bent pole: no plain shape follows it
                Vector3 tip = at + turn * Tip(wood);
                if (!string.IsNullOrEmpty(p.top)) Draw(p.top, pole.transform, tip, Quaternion.Euler(0f, p.topYaw, 0f), kit, p.top);
                poles[p.id] = new Pose(at, turn);
            }
            foreach (Rules.Line l in data.lines)
                if (poles.TryGetValue(l.from, out Pose a) && poles.TryGetValue(l.to, out Pose b))
                {
                    Vector3 tied = a.position + Vector3.up * l.height, other = new(b.position.x, tied.y, b.position.z);
                    if (tied.y > b.position.y + data.poles.First(p => p.id == l.to).height) { problems.Add($"line '{l.id}' is tied over the tip of '{l.to}'"); continue; }
                    HangWashing(l, tied, other, kit, terrain, Group(root, data, data.poles.First(p => p.id == l.from).district), problems);
                }

            var trades = new GameObject("TradeSigns").transform;
            trades.SetParent(root, false);
            foreach (Rules.TradeSign s in data.tradeSigns)
            {
                Vector3 look = s.Aim - s.Eye, flat = new Vector3(look.x, 0f, look.z).normalized;
                if (!CampMarksPlacer.Hit(walls, new Ray(s.Eye, look.normalized), look.magnitude + 0.5f, out RaycastHit hit, out Transform owner)) { problems.Add($"trade sign '{s.id}' looks at nothing"); continue; }
                if (!CampMarksPlacer.Belongs(owner, s.on)) { problems.Add($"trade sign '{s.id}' is hidden: '{owner.name}' stands before '{s.on}'"); continue; }
                if (Vector3.Angle(hit.normal, -flat) > SIGN_MAX_TURN) { problems.Add($"trade sign '{s.id}' does not face its wall ({Vector3.Angle(hit.normal, -flat):F0}° off)"); continue; }
                Draw(s.id, trades, hit.point, Quaternion.LookRotation(-flat), kit, s.model);
                signs.Add(new SignNames.Sign { name = s.name, from = hit.point, to = hit.point, halfHeight = SIGN_HALF_HEIGHT, facing = -flat });
            }
            if (data.props.Length > 0 && NavMesh.CalculateTriangulation().vertices.Length == 0) problems.Add("no NavMesh is loaded, so a prop's place can't be checked");
            foreach (Rules.Prop p in data.props) Stand(p, terrain, Group(root, data, p.district), problems);
        }

        /// <summary>The one hut of that name under the blockout, upright and unscaled.</summary>
        private static bool TryHut(string name, Terrain terrain, out Transform hut, out string wrong)
        {
            GameObject blockout = terrain.gameObject.scene.GetRootGameObjects().FirstOrDefault(g => g.name == HUTS);
            Transform[] found = blockout == null ? new Transform[0] : blockout.GetComponentsInChildren<Transform>().Where(t => t.name == name).ToArray();
            hut = found.Length == 1 ? found[0] : null;
            wrong = hut == null ? $"needs one object '{name}' under {HUTS}: there are {found.Length}"
                : (hut.lossyScale - Vector3.one).magnitude > 0.01f || Vector3.Angle(hut.up, Vector3.up) > 1f ? $"needs '{name}' upright and unscaled" : null;
            return wrong == null;
        }

        private static void HangWashing(Rules.Line line, Vector3 from, Vector3 to, Kit kit, Terrain terrain, Transform parent, List<string> problems)
        {
            var group = new GameObject(line.id).transform;
            group.SetParent(parent, false);
            group.position = from;
            CampMarksPlacer.Drawn("Rope", group, from, Quaternion.identity, CampClothMesh.Rope(line.id + "_Rope", Vector3.zero, to - from, line.sag, ROPE_RADIUS), new[] { kit.Rope }, true);
            Vector3 along = to - from;
            float step = along.magnitude / (line.wash.Length + 1f);
            for (int i = 1; i < line.wash.Length; i++)
                if ((Rules.Washing[line.wash[i - 1]].x + Rules.Washing[line.wash[i]].x) * 0.5f > step) { problems.Add($"line '{line.id}' is too short for its washing"); break; }
            Quaternion turn = Quaternion.LookRotation(Vector3.Cross(new Vector3(along.x, 0f, along.z).normalized, Vector3.up), Vector3.up);
            for (int i = 0; i < line.wash.Length; i++)
            {
                float t = (i + 1f) / (line.wash.Length + 1f);
                Vector3 at = Vector3.Lerp(from, to, t) + Vector3.down * (line.sag * 4f * t * (1f - t));
                float over = at.y - Rules.Washing[line.wash[i]].y - terrain.SampleHeight(at) - terrain.transform.position.y;
                if (over < Rules.HEADROOM) problems.Add($"line '{line.id}': its {line.wash[i]} hangs {over:F2} m over the ground");
                Draw($"{line.wash[i]}_{i}", group, at, turn * Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f), kit, WashModels[line.wash[i]]);
            }
        }

        private static void Stand(Rules.Prop p, Terrain terrain, Transform parent, List<string> problems)
        {
            var at = new Vector3(p.x, 0f, p.z);
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            Transform prop = WorkerHutKitBuilder.Piece(p.kit, parent, parent.InverseTransformPoint(at));
            prop.localRotation = Quaternion.identity;     // measured square on: the box round a turned prop is wider than the prop
            prop.localScale = Vector3.one * p.scale;
            prop.name = p.id;
            // The kit's colliders are off; one plain shape round what is drawn instead.
            Bounds drawn = default;
            foreach (MeshRenderer r in prop.GetComponentsInChildren<MeshRenderer>())
                if (drawn.size == Vector3.zero) drawn = r.bounds; else drawn.Encapsulate(r.bounds);
            float radius = Mathf.Min(drawn.extents.x, drawn.extents.z);
            var body = prop.gameObject.AddComponent<CapsuleCollider>();
            body.center = prop.InverseTransformPoint(drawn.center);
            body.radius = radius / p.scale;
            body.height = drawn.size.y / p.scale;
            prop.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
            if (NavMesh.SamplePosition(at, out NavMeshHit near, 2f, NavMesh.AllAreas))
            {
                float gap = new Vector2(near.position.x - at.x, near.position.z - at.z).magnitude;
                if (gap < radius) problems.Add($"prop '{p.id}' stands on ground people walk on ({gap:F2} m from it, {radius:F2} m wide)");
            }
        }

        private static GameObject Draw(string name, Transform parent, Vector3 at, Quaternion turn, Kit kit, string model) =>
            CampMarksPlacer.Drawn(name, parent, at, turn, kit.Models[model].mesh, kit.Models[model].materials, true);

        private static Transform Group(Transform root, Rules.Data data, string district) =>
            root.Cast<Transform>().First(t => t.name == data.districts.First(d => d.id == district).name);

        /// <summary>Where a pole's model ends, in its frame: a bent one ends beside its foot.</summary>
        private static Vector3 Tip(Mesh wood)
        {
            float top = wood.bounds.max.y;
            Vector3[] end = wood.vertices.Where(v => v.y > top - 0.03f).ToArray();
            return end.Aggregate(Vector3.zero, (sum, v) => sum + v) / end.Length;
        }

        private static void Remap()
        {
            if (AssetImporter.GetAtPath(MODEL) is not ModelImporter importer) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string path) in Slots)
            {
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (have.TryGetValue(key, out Object current) && current == wanted) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }
}
