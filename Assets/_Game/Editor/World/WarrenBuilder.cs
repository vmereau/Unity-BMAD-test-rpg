using System.Collections.Generic;
using System.IO;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 Warren (the worker quarter stacked against the west bank behind the canteen): the prefab built
    /// round the Blender model (<c>Art/Environment/Camp/models/warren</c>) and the command that puts it in the
    /// hand-owned <c>TentCamp</c>. The Warren is a set of <b>pieces</b> (bank row, lookout, loft house, two bridges,
    /// stilt hut, den, sleeping shed, court fire, seats, straw heap, lean-to, latrine corner, gap boards), each one
    /// object under <c>Pieces</c> with its meshes, walk boxes, colliders, Not Walkable volumes, lights and props as
    /// children, so a piece moved or switched off by hand takes all of them along. The model script writes a parts
    /// file that this builder and the tests read, so no size is written twice. The root stands unturned on the
    /// court's ground. Look: <c>Art/Environment/Camp/WARREN_CONCEPTS.md</c>; contract:
    /// <c>Prefabs/World/Warren/CLAUDE.md</c>.
    /// </summary>
    public static class WarrenBuilder
    {
        private const string TAG = "[WarrenBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Warren/Warren.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/warren/";
        private const string MODEL_PATH = MODEL_FOLDER + "Warren.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "Warren.json";
        private const string SCRIPT = "build_warren.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string CLUTTER_FOLDER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const string CLUTTER_PREFIX = "Clutter_";
        // The game's own prefab: nothing a player can use is modelled into the Warren.
        internal const string FLOOR_BED = "Bed_FloorPallet";
        private const string FLOOR_BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab";
        internal const string PIECES = "Pieces";
        internal const string GOODS = "Goods";
        internal const string BED_NAME = "FloorBed";
        public const int VERSION = 1;

        /// <summary>The library's wood slots take the camp's common wood (<see cref="DistrictWoods"/>).</summary>
        private static readonly (string slot, string material)[] SlotMaterials =
        {
            ("Wh_Wood", "M_Camp_HutShell"), ("Wh_Frame", "M_Camp_HutShellDark"), ("Wh_ShinglePale", "M_Camp_HutShellPale"),
        };

        /// <summary>Parts that take one material of their own, whatever slot the script modelled them on.</summary>
        public static readonly (string part, string material)[] PartMaterials =
        {
            ("Sacks", "M_Camp_SackCloth"), ("Cloth", "M_Camp_Tarp"), ("Straw", "M_Camp_Straw"),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        internal const string CAMP = "/Area1_Blockout/TentCamp";
        internal const string ROOT = "Warren";
        /// <summary>What the Warren replaces: rooted paths of hand-placed graybox huts, hovels, tarp bays and the old latrine.</summary>
        internal static readonly string[] Replaced =
        {
            CAMP + "/PlayersZone/worker-hut-02 (14)", CAMP + "/PlayersZone/worker-hut-02 (15)", CAMP + "/PlayersZone/worker-hut-02 (16)",
            CAMP + "/PlayersZone/worker-hut-02 (17)",
            CAMP + "/WretchesCorner/worker-hut-21 (1)", CAMP + "/WretchesCorner/worker-hut-21 (2)", CAMP + "/WretchesCorner/worker-hut-21 (3)",
            CAMP + "/WretchesCorner/worker-hut-21 (4)", CAMP + "/WretchesCorner/worker-hut-21 (5)", CAMP + "/WretchesCorner/worker-hut-21 (6)", CAMP + "/WretchesCorner/worker-hut-21 (7)",
            CAMP + "/WretchesCorner/worker-hut-21 (8)", CAMP + "/WretchesCorner/worker-hut-21 (9)", CAMP + "/WretchesCorner/worker-hut-21 (10)",
            CAMP + "/WretchesCorner/worker-tarp-wretches (7)", CAMP + "/WretchesCorner/worker-tarp-wretches (8)",
            CAMP + "/WretchesCorner/worker-tarp-wretches (9)", CAMP + "/WretchesCorner/worker-tarp-wretches (10)",
            CAMP + "/WretchesCorner/worker-tarp-wretches (11)", CAMP + "/WretchesCorner/worker-tarp-wretches (12)",
            CAMP + "/WretchesCorner/worker-tarp-wretches (13)", CAMP + "/WretchesCorner/worker-tarp-wretches (14)",
            CAMP + "/WretchesCorner/worker-tarp-wretches (15)",
            "/Area1_Blockout/Latrine (1)",
        };

        /// <summary>What the parts file says about where the Warren stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the root.</summary>
            public Vector2 Centre;
            public float GroundWorldY;
            /// <summary>World y of the upper level's floors and of the lookout's.</summary>
            public float DeckWorldY, LookoutWorldY;
            /// <summary>How many floor beds the pieces hold.</summary>
            public int Beds;

            public Vector3 Origin => new Vector3(Centre.x, GroundWorldY, Centre.y);
        }

        /// <summary>Reads the Warren's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out Facts facts, out string problem)
        {
            facts = default;
            if (parts == null)
            {
                problem = "no parts file";
                return false;
            }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION)
            {
                problem = $"'version' must be {VERSION}";
                return false;
            }
            if (!(parts["centre"] is JArray centre) || centre.Count != 2 || !GuardPostBuilder.AllNumbers(centre) || !GuardPostBuilder.IsNumber(parts["groundWorldY"]))
            {
                problem = "'centre' must be [x, z], with 'groundWorldY' a number";
                return false;
            }
            if (!GuardPostBuilder.IsNumber(parts["deckWorldY"]) || !GuardPostBuilder.IsNumber(parts["lookoutWorldY"]) || !GuardPostBuilder.IsNumber(parts["beds"]))
            {
                problem = "'deckWorldY', 'lookoutWorldY' and 'beds' must be numbers";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out _, out problem)) return false;
            facts = new Facts
            {
                Centre = new Vector2((float)centre[0], (float)centre[1]), GroundWorldY = (float)parts["groundWorldY"],
                DeckWorldY = (float)parts["deckWorldY"], LookoutWorldY = (float)parts["lookoutWorldY"], Beds = (int)parts["beds"],
            };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Warren Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp material stops before saving, so the
        /// prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            var absent = new List<string>();
            var own = new Dictionary<string, Material>();
            foreach ((string part, string material) in PartMaterials)
            {
                own[part] = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (own[part] == null) absent.Add(MATERIALS + material + ".mat");
            }
            foreach ((string _, string material) in SlotMaterials)
                if (AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat") == null) absent.Add(MATERIALS + material + ".mat");
            if (File.Exists(MODEL_PATH) && absent.Count == 0)
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                GuardPostBuilder.Remap(MODEL_PATH);
                RemapWood();
                SiteInteriors.RemapInside(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryRead(parts, out _, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts, own)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, null);
                    Transform built = pieces.Find((string)piece["name"]);
                    foreach ((string part, string _) in PartMaterials)
                    {
                        Transform mesh = built.Find(part);
                        if (mesh == null) continue;
                        var renderer = mesh.GetComponent<MeshRenderer>();
                        var materials = new Material[renderer.sharedMaterials.Length];
                        for (int i = 0; i < materials.Length; i++) materials[i] = own[part];
                        renderer.sharedMaterials = materials;
                    }
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The wood slots to the hut shell's two materials (after the warehouse's map is copied).</summary>
        private static void RemapWood()
        {
            var importer = AssetImporter.GetAtPath(MODEL_PATH) as ModelImporter;
            if (importer == null) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string material) in SlotMaterials)
            {
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (wanted == null || (have.TryGetValue(key, out Object current) && current == wanted)) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts, Dictionary<string, Material> own)
        {
            bool complete = true;
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}'; {PREFAB_PATH} left as it was.");
                        complete = false;
                        continue;
                    }
                    if (own.ContainsKey((string)mesh["part"])) continue;   // takes its own material
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Warren")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Puts the Warren in the scene, as one undo step: removes the graybox huts, hovels, tarp bays and the old
        /// latrine it replaces (<see cref="Replaced"/>), stands the prefab as <c>TentCamp/Warren</c> when it is not
        /// there yet, and rebuilds each piece's floor beds and props under its <c>Goods</c> child, where the piece
        /// stands now. An instance already in the scene is left where it is, with its pieces as they were moved by
        /// hand. Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            bool read = TryRead(parts, out Facts facts, out string problem);
            if (!read) missing.Add($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Warren Prefab)");
            GameObject camp = GameObject.Find(CAMP);
            if (camp == null) missing.Add(CAMP);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH) == null) missing.Add(FLOOR_BED_PATH);
            if (read && prefab != null)
            {
                // A prefab older than the parts file, or a kit prop gone: found here, before the graybox is removed.
                var kits = new HashSet<string>();
                foreach (JToken token in parts["pieces"])
                {
                    if (prefab.transform.Find(PIECES + "/" + (string)token["name"]) == null)
                        missing.Add($"piece '{token["name"]}' in {PREFAB_PATH} (run Tools/World/Build Warren Prefab)");
                    foreach (JToken good in SiteInteriors.NotOurs(token)) kits.Add((string)good["kit"]);
                }
                foreach (string kit in kits)
                {
                    if (kit == FLOOR_BED) continue;
                    string path = kit.StartsWith(CLUTTER_PREFIX) ? CLUTTER_FOLDER + kit + ".prefab" : WorkerHutKitBuilder.KitPath(kit);
                    if (path == null || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) missing.Add($"kit prop '{kit}'");
                }
            }
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Place Area 1 Warren");
            int group = Undo.GetCurrentGroup();
            int removed = 0;
            foreach (string path in Replaced)
            {
                GameObject old = GameObject.Find(path);
                if (old == null) continue;
                Undo.DestroyObjectImmediate(old);
                removed++;
            }

            Transform root = camp.transform.Find(ROOT);
            bool stood = root == null;
            if (stood)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, camp.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Place Area 1 Warren");
            }
            int props = BuildGoods(root, parts, out int beds);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(camp.scene);
            GameLog.Info(TAG, $"Warren: {removed} replaced objects removed, {CAMP}/{ROOT} {(stood ? $"stood at {facts.Origin}" : "left where it stands")}, " +
                              $"{beds} floor beds and {props - beds} props placed. Rebake and save.");
            return true;
        }

        /// <summary>
        /// The floor beds and props of the Warren, each under its piece's <c>Goods</c> child, so it moves with the
        /// piece. The model's script owns where each stands (<c>goods</c> of a piece, the piece's frame).
        /// </summary>
        private static int BuildGoods(Transform root, JObject parts, out int beds)
        {
            int count = 0;
            beds = 0;
            foreach (JToken token in parts["pieces"])
            {
                JArray goods = SiteInteriors.NotOurs(token);
                Transform piece = root.Find(PIECES + "/" + (string)token["name"]);
                if (piece == null)
                {
                    if (goods.Count > 0) GameLog.Warn(TAG, $"Goods: {ROOT} has no piece '{token["name"]}' (deleted by hand?); its beds and props are left out.");
                    continue;
                }
                Transform old = piece.Find(GOODS);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                if (goods.Count == 0) continue;
                var holder = new GameObject(GOODS).transform;
                holder.SetParent(piece, false);
                holder.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                Undo.RegisterCreatedObjectUndo(holder.gameObject, "Place Area 1 Warren");
                foreach (JToken good in goods)
                {
                    string kit = (string)good["kit"];
                    Transform prop = kit == FLOOR_BED ? Bed(holder) : kit.StartsWith(CLUTTER_PREFIX) ? Clutter(kit, holder) : WorkerHutKitBuilder.Piece(kit, holder, Vector3.zero);
                    prop.SetPositionAndRotation(piece.TransformPoint(GuardPostBuilder.Vector(good["position"])),
                        piece.rotation * Quaternion.Euler(GuardPostBuilder.Vector(good["euler"])));
                    prop.localScale = Vector3.one * (float)good["scale"];
                    if (prop.GetComponentInChildren<Renderer>(true) == null)
                    {
                        GameLog.Error(TAG, $"Goods: kit piece '{kit}' not found; an empty '{prop.name}' stands in for it.");
                        continue;
                    }
                    count++;
                    if (kit == FLOOR_BED) beds++;
                }
            }
            return count;
        }

        /// <summary>The game's floor bed: a place to sleep with no owner and no solid collider, so it stays out of the bake with the goods.</summary>
        private static Transform Bed(Transform parent)
        {
            var bed = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH), parent);
            bed.name = BED_NAME;
            return bed.transform;
        }

        /// <summary>A camp clutter prefab (straw on a floor): collider-free, with its own cull. An empty object when it is missing.</summary>
        private static Transform Clutter(string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CLUTTER_FOLDER + name + ".prefab");
            if (asset == null)
            {
                var holder = new GameObject(name).transform;
                holder.SetParent(parent, false);
                return holder;
            }
            return ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
        }
    }
}
