using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 east court (the worker hut family round a yard, east of the camp square): the prefab built round
    /// the Blender model (<c>Art/Environment/Camp/models/east court</c>) and the command that puts it in the
    /// hand-owned <c>TentCamp/PlayersZone</c>. The court is a set of <b>pieces</b> (bunkhouse, twin hut, long hut,
    /// sleeping shed, fire, seats, lantern pole, woodpile, barrels, gateway stumps, passage tarp, gap boards and
    /// two roof variations laid on kept huts), each one object under <c>Pieces</c> with its meshes, colliders, Not
    /// Walkable volumes, lights and kit props as children, so a piece moved or switched off by hand takes all of
    /// them along. The model script writes a parts file that this builder and the tests read, so no size is
    /// written twice. The root stands unturned on the court's flat ground. Look:
    /// <c>Art/Environment/Camp/EAST_COURT_CONCEPTS.md</c>; contract: <c>Prefabs/World/EastCourt/CLAUDE.md</c>.
    /// </summary>
    public static class EastCourtBuilder
    {
        private const string TAG = "[EastCourtBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/EastCourt/EastCourt.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/east court/";
        private const string MODEL_PATH = MODEL_FOLDER + "EastCourt.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "EastCourt.json";
        private const string SCRIPT = "build_east_court.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string MATERIAL_PREFIX = "M_Camp_";
        private const string CLUTTER_FOLDER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const string CLUTTER_PREFIX = "Clutter_";
        // The game's own prefabs: nothing a player can use is modelled into the court.
        private const string FLOOR_BED = "Bed_FloorPallet";
        private const string FLOOR_BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        /// <summary>The kept hut that gets a real door, under <see cref="ZONE"/>, and the door's name under it.</summary>
        internal const string DOOR_HUT = "worker-hut-13";
        internal const string DOOR = "Door";
        internal const string DOOR_SAVE_ID = "area1-east-court-hut-13-door";
        // The door prefab's leaf is 1.1 m wide and reaches 2.01 m; a hut's doorway is 1.05 m wide and 2.14 m high over a 0.1 m sill.
        private const float DOOR_SCALE_X = 0.95f, DOOR_SCALE_Y = 1.06f, DOOR_INSET = 0.07f, HUT_WALL = 1.5f;
        internal const string PIECES = "Pieces";
        internal const string GOODS = "Goods";
        public const int VERSION = 1;

        /// <summary>The library's wood slots take the hut shell's materials here, so the court reads as the huts' wood.</summary>
        private static readonly (string slot, string material)[] SlotMaterials =
        {
            ("Wh_Wood", "M_Camp_HutShell"), ("Wh_Frame", "M_Camp_HutShellDark"),
        };

        /// <summary>Parts that take one material of their own, whatever slot the script modelled them on.</summary>
        public static readonly (string part, string material)[] PartMaterials =
        {
            ("Blankets", "M_Camp_WoolGrey"), ("Sacks", "M_Camp_SackCloth"), ("Cloth", "M_Camp_Tarp"),
            ("Bark", "M_Camp_PalisadeLog"),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        internal const string ZONE = "/Area1_Blockout/TentCamp/PlayersZone";
        internal const string ROOT = "EastCourt";
        private const string WALL_RUN = "/Camp/WallRun";
        /// <summary>What the court replaces, under <see cref="ZONE"/>.</summary>
        internal static readonly string[] Replaced =
        {
            "worker-hut-08", "worker-hut-09", "worker-hut-10", "worker-hut-10 (1)", "worker-hut-10 (2)", "worker-hut-11", "worker-hut-12",
            "worker-hut-14", "worker-hut-14 (1)", "worker-hut-14 (3)", "worker-tarp-south", "Fire",
        };
        /// <summary>The two pieces of the kit log wall pulled out for the gateway, under <see cref="WALL_RUN"/>.</summary>
        internal static readonly string[] Opened = { "SM_Wall_A (1)", "SM_Wall_A (2)" };
        /// <summary>What stood against those two pieces, and where it goes when the gateway is opened (world move).</summary>
        private static readonly (string name, Vector3 move)[] Shifted =
        {
            ("SM_Cart_02", new Vector3(-0.3f, 0f, 5.6f)), ("SM_Crate_02", new Vector3(-0.15f, 0f, 1.6f)), ("SM_crateLogs", new Vector3(-0.66f, 0f, -3.33f)),
        };

        /// <summary>What the parts file says about where the court stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the root.</summary>
            public Vector2 Centre;
            public float GroundWorldY;
            public JArray Doors;

            public Vector3 Origin => new Vector3(Centre.x, GroundWorldY, Centre.y);
        }

        /// <summary>Reads the court's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!GuardPostBuilder.TryReadPieces(parts, out _, out problem)) return false;
            if (!(parts["doors"] is JArray doors) || doors.Count == 0)
            {
                problem = "no list 'doors'";
                return false;
            }
            foreach (JToken token in doors)
                if (!(token is JObject door) || door["piece"] == null || door["wall"] == null || !GuardPostBuilder.IsNumber(door["from"])
                    || !GuardPostBuilder.IsNumber(door["to"]) || !GuardPostBuilder.IsNumber(door["head"]))
                {
                    problem = "every 'doors' entry needs piece, wall, from, to and head";
                    return false;
                }
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), GroundWorldY = (float)parts["groundWorldY"], Doors = doors };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build East Court Prefab")]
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

        /// <summary>The game's floor bed: a place to sleep with no solid collider, so it stays out of the bake with the goods.</summary>
        private static Transform Bed(Transform parent)
        {
            var bed = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH), parent);
            bed.name = "FloorBed";
            return bed.transform;
        }

        /// <summary>
        /// The game's door in the doorway of <see cref="DOOR_HUT"/>, as a child of the hut so it moves with it: unlocked,
        /// no key, no owner (the hut has none), a fixed save id, out of the bake (its own NavCut closes the doorway).
        /// An existing door is put back in the doorway and otherwise left as it is.
        /// </summary>
        private static string PlaceDoor(Transform zone, GameObject prefab)
        {
            Transform hut = zone.Find(DOOR_HUT);
            if (hut == null)
            {
                GameLog.Warn(TAG, $"{ZONE}/{DOOR_HUT} not found: no door placed.");
                return "no door (hut missing)";
            }
            float from = 0f, to = 1.05f;
            if (WorkerHutKitBuilder.TryGetVariant(hut.gameObject, out var variant))
            {
                from = variant.DoorMinX;
                to = variant.DoorMaxX;
            }
            Transform door = hut.Find(DOOR);
            bool made = door == null;
            if (made)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hut);
                go.name = DOOR;
                go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var lockSo = new SerializedObject(go.GetComponent<Lockable>());
                lockSo.FindProperty("_isLocked").boolValue = false;
                lockSo.FindProperty("_keyItem").objectReferenceValue = null;
                lockSo.ApplyModifiedPropertiesWithoutUndo();
                var saveable = go.GetComponent<SaveableObject>();
                if (saveable == null) saveable = go.AddComponent<SaveableObject>();   // the prefab has none; scene doors add it
                var saveSo = new SerializedObject(saveable);
                saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = DOOR_SAVE_ID;
                saveSo.ApplyModifiedPropertiesWithoutUndo();
                door = go.transform;
            }
            // the leaf runs along the door's +X from its hinge, in the middle of the wall's thickness
            door.localPosition = new Vector3(from + (to - from - 1.1f * DOOR_SCALE_X) * 0.5f + 0.02f * DOOR_SCALE_X, 0f, HUT_WALL - DOOR_INSET);
            door.localRotation = Quaternion.identity;
            door.localScale = new Vector3(DOOR_SCALE_X, DOOR_SCALE_Y, 1f);
            EditorUtility.SetDirty(door);
            return made ? $"a door hung on {DOOR_HUT}" : $"the door of {DOOR_HUT} put back in its doorway";
        }

        /// <summary>A camp clutter prefab (straw on a floor): collider-free, with its own cull. An empty object when it is missing.</summary>
        private static Transform Clutter(string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CLUTTER_FOLDER + name + ".prefab");
            if (asset == null) return Orphan(name, parent);
            return ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
        }

        private static Transform Orphan(string name, Transform parent)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            return holder;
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
                        if (material != null && material.name.StartsWith(MATERIAL_PREFIX)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to {MATERIAL_PREFIX}* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 East Court")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Puts the court in the scene: removes the ten huts, the tarp bay and the graybox fire it replaces, opens
        /// the gateway in <c>Camp/WallRun</c> (two wall pieces out; the cart and the two crates that stood against
        /// them moved aside, that once only), stands the prefab as <c>PlayersZone/EastCourt</c> when it is not there
        /// yet, and rebuilds each piece's kit props under its <c>Goods</c> child. An instance already in the scene is
        /// left where it is, with its pieces as they were moved by hand. Everything is checked before anything
        /// changes; it never saves and never bakes.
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
            if (!TryRead(parts, out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build East Court Prefab)");
            GameObject zone = GameObject.Find(ZONE), wallRun = GameObject.Find(WALL_RUN);
            if (zone == null) missing.Add(ZONE);
            if (wallRun == null) missing.Add(WALL_RUN);
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            if (doorPrefab == null || doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null)
                missing.Add(DOOR_PATH + " (with DoorInteractable + Lockable)");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH) == null) missing.Add(FLOOR_BED_PATH);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            int removed = 0;
            foreach (string name in Replaced)
            {
                Transform old = zone.transform.Find(name);
                if (old == null) continue;
                Object.DestroyImmediate(old.gameObject);
                removed++;
            }
            bool opened = false;
            foreach (string name in Opened)
            {
                Transform old = wallRun.transform.Find(name);
                if (old == null) continue;
                Object.DestroyImmediate(old.gameObject);
                opened = true;
            }
            if (opened)
                foreach ((string name, Vector3 move) in Shifted)
                {
                    Transform prop = wallRun.transform.Find(name);
                    if (prop == null)
                    {
                        GameLog.Warn(TAG, $"{WALL_RUN}/{name} not found: check that nothing stands in the gateway.");
                        continue;
                    }
                    prop.position += move;
                    EditorUtility.SetDirty(prop);
                }

            Transform root = zone.transform.Find(ROOT);
            bool stood = root == null;
            if (stood)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, zone.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
            }
            int props = BuildGoods(root, parts);
            string door = PlaceDoor(zone.transform, doorPrefab);
            EditorSceneManager.MarkSceneDirty(zone.scene);
            GameLog.Info(TAG, $"East court: {removed} replaced objects removed, the gateway {(opened ? "opened (cart and crates moved aside)" : "left as it is")}, " +
                              $"{ZONE}/{ROOT} {(stood ? $"stood at {facts.Origin}" : "left where it stands")}, {props} props and beds placed, {door}. Rebake and save.");
            return true;
        }

        /// <summary>
        /// The kit props of the court (the kettle, a bowl), each under its piece's <c>Goods</c> child, so it moves with
        /// the piece. The model's script owns where each stands (<c>goods</c> of a piece, the piece's frame).
        /// </summary>
        private static int BuildGoods(Transform root, JObject parts)
        {
            int count = 0;
            foreach (JToken token in parts["pieces"])
            {
                var goods = (JArray)token["goods"];
                Transform piece = root.Find(PIECES + "/" + (string)token["name"]);
                if (piece == null)
                {
                    if (goods.Count > 0) GameLog.Warn(TAG, $"Goods: {ROOT} has no piece '{token["name"]}' (deleted by hand?); its props are left out.");
                    continue;
                }
                Transform old = piece.Find(GOODS);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                if (goods.Count == 0) continue;
                var holder = new GameObject(GOODS).transform;
                holder.SetParent(piece, false);
                holder.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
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
                }
            }
            return count;
        }
    }
}
