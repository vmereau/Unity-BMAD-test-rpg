using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.World
{
    /// <summary>
    /// The ruins grown into the cliff west of the valley (spec-area-1-pass-ruins): the rock that runs on from the broken ledge, the temple's
    /// front and its rooms in it, the three old beeches over them with their roots, and the wood on top. The prefab is built from the Blender
    /// model (<c>Art/Environment/Pass/models/pass ruins</c>); the place command stands it as the scene root <c>PassRuins</c>, unturned at the
    /// world's origin, and puts the ruins' chest in its room. Contract: <c>Prefabs/World/PassRuins/CLAUDE.md</c>.
    /// </summary>
    public static class PassRuinsBuilder
    {
        private const string TAG = "[PassRuinsBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/PassRuins/PassRuins.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Pass/models/pass ruins/";
        private const string MODEL_PATH = MODEL_FOLDER + "PassRuins.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "PassRuins.json";
        private const string SCRIPT = "build_pass_ruins.py";
        internal const string ROOT = "PassRuins", PIECES = "Pieces", PLANTS = "Plants", DAYLIGHT = "Daylight";
        private const string SOLID = "Solid", FAR = "Far", TREE = "Tree", KIT_BARK = "M_EuropeanBeech_Bark_01";
        public const int VERSION = 1;
        private const string MATERIALS = "Assets/_Game/Art/Environment/Pass/Materials/";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        /// <summary>The ruins' own stone, warmer and lighter than the fort's under the same textures, and their roots' bark. The other slots are the pass's.</summary>
        internal static readonly (string slot, string path)[] SlotMaterials =
            MountainPassBuilder.SlotMaterials.Where(s => s.slot != "Ps_Ancient" && s.slot != "Ps_Worn" && s.slot != "Ps_Cracked").Concat(new[]
            {
                ("Ps_Ancient", MATERIALS + "M_Ruins_Trim.mat"), ("Ps_Worn", MATERIALS + "M_Ruins_Stone.mat"), ("Ps_Cracked", MATERIALS + "M_Ruins_Cracked.mat"), ("Ps_Bark", MATERIALS + "M_Ruins_Bark.mat"),
            }).ToArray();
        private static readonly string[] PlantFolders = { "Assets/_Game/Art/Environment/Wilds/Trees/", "Assets/_Game/Art/Environment/Wilds/Undergrowth/", "Assets/_Game/Art/Environment/Pass/Plants/" };

        // How far away (m, for a lens of 60 degrees and a detail bias of 1) the far copy takes over, and where the small things go.
        private const float FAR_FROM = 70f, ROOMS_GONE = 110f, BLOCKS_GONE = 130f, LOW_PLANTS_GONE = 75f;
        private static readonly string[] Rooms = { "Hall", "WestRoom", "Corridor", "WindowRoom", "GorgeRoom", "HallRoots", "BackDoorRubble" };

        // ------------------------------------------------------------------------------------ parts file

        /// <summary>Checks the parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            if (parts == null) { problem = "no parts file"; return false; }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) { problem = $"'version' must be {VERSION}"; return false; }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> pieces, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
                foreach (string list in new[] { "goods", "lights", "lanterns" })
                    if (piece[list] is JArray { Count: > 0 }) { problem = $"piece '{(string)piece["name"]}': this builder does not build '{list}'"; return false; }
            foreach (string list in new[] { "trees", "plants", "lights" })
                if (!(parts[list] is JArray)) { problem = $"no list '{list}'"; return false; }
            foreach (JToken tree in parts["trees"])
                if (!(tree is JObject) || !IsText(tree["piece"]) || !pieces.Contains((string)tree["piece"]) || !IsText(tree["prefab"]) || !IsNumbers(tree["position"], 3)
                    || !GuardPostBuilder.IsNumber(tree["yaw"]) || !GuardPostBuilder.IsNumber(tree["scale"]) || !GuardPostBuilder.IsNumber(tree["tall"]) || (float)tree["scale"] <= 0f || (float)tree["tall"] <= 0f)
                { problem = "every 'trees' entry needs an existing piece, prefab, position, yaw, scale and tall"; return false; }
            foreach (JToken plant in parts["plants"])
                if (!(plant is JObject) || !IsText(plant["prefab"]) || !IsNumbers(plant["position"], 3) || !IsNumbers(plant["euler"], 3) || !GuardPostBuilder.IsNumber(plant["scale"]))
                { problem = "every 'plants' entry needs prefab, position, euler and scale"; return false; }
            if (!(parts["rooms"] is JObject rooms) || rooms.Count == 0) { problem = "no object 'rooms'"; return false; }
            foreach (JProperty room in rooms.Properties())
                if (!IsNumbers(room.Value, 5) || (float)room.Value[0] >= (float)room.Value[1] || (float)room.Value[2] >= (float)room.Value[3]) { problem = $"room '{room.Name}' needs x and x, z and z and its ceiling"; return false; }
            foreach (JToken light in parts["lights"])
                if (!(light is JObject) || !IsText(light["name"]) || !IsText(light["room"]) || rooms[(string)light["room"]] == null || !IsNumbers(light["position"], 3) || !IsNumbers(light["euler"], 3)
                    || !GuardPostBuilder.IsNumber(light["range"]) || !GuardPostBuilder.IsNumber(light["intensity"]))
                { problem = "every 'lights' entry needs name, an existing room, position, euler, range and intensity"; return false; }
            foreach (string spot in new[] { "Terrace", "Den", "Chest" })
                if (!(parts["spots"] is JObject spots) || !IsNumbers(spots[spot], 4)) { problem = $"no spot '{spot}' (x, y, z, yaw)"; return false; }
            if (!(parts["ways"] is JObject ways) || ways.Count == 0) { problem = "no object 'ways'"; return false; }
            foreach (JProperty way in ways.Properties())
                if (!(way.Value is JArray points) || points.Count < 2 || !points.All(p => IsNumbers(p, 3))) { problem = $"way '{way.Name}' needs two points (x, y, z) or more"; return false; }
            if (!(parts["rock"] is JArray rock) || rock.Count < 3 || !rock.All(p => IsNumbers(p, 2))) { problem = "'rock' needs three points (x, z) or more"; return false; }
            problem = null;
            return true;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String;

        private static bool IsNumbers(JToken token, int count) => token is JArray list && list.Count == count && list.All(GuardPostBuilder.IsNumber);

        /// <summary>A named place of the parts file: where it is and which way somebody there looks. False when the file can't be read.</summary>
        internal static bool TrySpot(string name, out Vector3 at, out float yaw)
        {
            at = Vector3.zero;
            yaw = 0f;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (run {SCRIPT}); nothing changed.");
                return false;
            }
            JToken spot = parts["spots"][name];
            if (spot == null) return false;
            at = new Vector3((float)spot[0], (float)spot[1], (float)spot[2]);
            yaw = (float)spot[3];
            return true;
        }

        /// <summary>
        /// For the pass's ground tool: where the ruins have a floor of stone or a way is walked to it (no grass), and where their rock hides the
        /// ground (no tree). False when the file can't be read.
        /// </summary>
        internal static bool TryGround(out System.Func<Vector2, bool> floor, out System.Func<Vector2, bool> rock)
        {
            floor = rock = null;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (run {SCRIPT}); nothing changed.");
                return false;
            }
            const float PAST = 0.9f, BESIDE = 1.1f;      // metres: half a cell of the grass map and half a clump
            Rect[] rooms = ((JObject)parts["rooms"]).Properties().Select(r => Rect.MinMaxRect((float)r.Value[0] - PAST, (float)r.Value[2] - PAST, (float)r.Value[1] + PAST, (float)r.Value[3] + PAST)).ToArray();
            Vector2[][] ways = ((JObject)parts["ways"]).Properties().Select(w => w.Value.Select(p => new Vector2((float)p[0], (float)p[2])).ToArray()).ToArray();
            Vector2[] edge = parts["rock"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            floor = at => rooms.Any(r => r.Contains(at)) || ways.Any(w => Area1TerrainMath.PolylineDistance(at, w, out _) < BESIDE);
            rock = at =>
            {
                bool inside = false;
                for (int i = 0, j = edge.Length - 1; i < edge.Length; j = i++)
                    if (edge[i].y > at.y != edge[j].y > at.y && at.x < (edge[j].x - edge[i].x) * (at.y - edge[i].y) / (edge[j].y - edge[i].y) + edge[i].x) inside = !inside;
                return inside;
            };
            return true;
        }

        // ------------------------------------------------------------------------------------ prefab

        [MenuItem("Tools/World/Build Pass Ruins Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>Rebuilds the prefab from the model and its parts file. Anything missing or malformed stops before saving. Pieces moved by hand in the scene stay where they are.</summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(InteriorDaylightBuilder.LOOK_PATH);
            if (dayNight == null || look == null) return Refuse($"{(dayNight == null ? DAY_NIGHT : InteriorDaylightBuilder.LOOK_PATH)} is missing");
            var plants = new Dictionary<string, GameObject>();
            foreach (string name in parts["trees"].Concat(parts["plants"]).Select(p => (string)p["prefab"]).Distinct())
            {
                GameObject plant = PlantFolders.Select(folder => AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab")).FirstOrDefault(p => p != null);
                if (plant == null) return Refuse($"no plant '{name}' in {string.Join(", ", PlantFolders)}");
                plants[name] = plant;
            }

            var trunk = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + "M_Ruins_Trunk.mat");
            if (trunk == null) return Refuse($"{MATERIALS}M_Ruins_Trunk.mat is missing");

            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            string absent = MountainPassBuilder.Remap(MODEL_PATH, SlotMaterials);
            if (absent != null) return Refuse($"{absent} is missing");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null) return Refuse($"{MODEL_PATH} did not import");

            // Read before the prefab's own copy exists: it has the same name as the scene's root.
            Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits($"/{ROOT}"), moved = FightPitBuilder.HandEdits($"/{ROOT}", PLANTS);
            var root = new GameObject(ROOT + " (building)");
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                string wrong = ModelProblem(source.transform, parts);
                if (wrong != null) return Refuse(wrong);
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, null, null, null, null);   // no lantern, light or banner
                    Transform built = pieces.Find((string)piece["name"]);
                    Transform solid = built.Find(SOLID);
                    if (solid != null) MountainPassBuilder.MakeCollider(solid.gameObject);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (JToken tree in parts["trees"])
                {
                    Transform piece = pieces.Find((string)tree["piece"]);
                    Transform stood = Plant(plants[(string)tree["prefab"]], piece, GuardPostBuilder.Vector(tree["position"]), Quaternion.Euler(0f, (float)tree["yaw"], 0f), (float)tree["scale"]);
                    stood.name = TREE;
                    foreach (Renderer part in stood.GetComponentsInChildren<Renderer>())
                        part.sharedMaterials = part.sharedMaterials.Select(m => m != null && m.name == KIT_BARK ? trunk : m).ToArray();   // one bark from the roots to the crown
                    stood.localScale = new Vector3(stood.localScale.x, stood.localScale.y * (float)tree["tall"] / (float)tree["scale"], stood.localScale.z);
                    Lighten(stood);
                    stood.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                }
                foreach (Transform piece in pieces) Levels(piece);

                var wood = new GameObject(PLANTS).transform;
                wood.SetParent(root.transform, false);
                wood.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var count = new Dictionary<string, int>();
                foreach (JToken plant in parts["plants"])
                {
                    string name = (string)plant["prefab"];
                    Transform stood = Plant(plants[name], wood, GuardPostBuilder.Vector(plant["position"]), Quaternion.Euler(GuardPostBuilder.Vector(plant["euler"])), (float)plant["scale"]);
                    count[name] = count.TryGetValue(name, out int n) ? n + 1 : 1;
                    stood.name = $"{name}_{count[name]:00}";
                    if (stood.GetComponentInChildren<LODGroup>() == null) Group(stood.gameObject, (stood.GetComponentsInChildren<Renderer>(), LOW_PLANTS_GONE));
                }
                Daylight(root.transform, parts, dayNight, look);

                string folder = Path.GetDirectoryName(PREFAB_PATH);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (!saved) return Refuse($"Could not save {PREFAB_PATH}");
                FightPitBuilder.Restore(edits, $"/{ROOT}");
                FightPitBuilder.Restore(moved, $"/{ROOT}", PLANTS);
                GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {((JArray)parts["trees"]).Count} beeches, {((JArray)parts["plants"]).Count} plants, {parts.Value<int?>("total")} triangles modelled)");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform Plant(GameObject prefab, Transform parent, Vector3 at, Quaternion turn, float scale)
        {
            Transform plant = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            plant.SetPositionAndRotation(at, turn * prefab.transform.rotation);
            plant.localScale = prefab.transform.localScale * scale;
            return plant;
        }

        /// <summary>An old beech without its closest copy: three stand side by side here, and nobody gets near their crowns.</summary>
        private static void Lighten(Transform tree)
        {
            var group = tree.GetComponentInChildren<LODGroup>();
            LOD[] levels = group != null ? group.GetLODs() : new LOD[0];
            if (levels.Length < 3) return;
            foreach (Renderer part in levels[0].renderers) if (part != null) part.gameObject.SetActive(false);
            group.SetLODs(levels.Skip(1).ToArray());
        }

        /// <summary>A piece with a far copy changes to it with distance; rooms and loose blocks go altogether.</summary>
        private static void Levels(Transform piece)
        {
            var near = new List<Renderer>();
            var far = new List<Renderer>();
            foreach (Transform part in piece)
                if (part.name != TREE && part.TryGetComponent(out MeshRenderer renderer)) (part.name.EndsWith(FAR) ? far : near).Add(renderer);
            if (near.Count == 0) return;
            float gone = Rooms.Contains(piece.name) ? ROOMS_GONE : far.Count > 0 ? 2500f : BLOCKS_GONE;
            if (far.Count > 0) Group(piece.gameObject, (near.ToArray(), FAR_FROM), (far.ToArray(), gone));
            else Group(piece.gameObject, (near.ToArray(), gone));
        }

        /// <summary>A detail group from sets of renderers, each shown up to a distance.</summary>
        private static void Group(GameObject holder, params (Renderer[] renderers, float upTo)[] levels)
        {
            var group = holder.AddComponent<LODGroup>();
            group.SetLODs(levels.Select((level, i) => new LOD(1f - 0.01f * (i + 1), level.renderers)).ToArray());
            group.RecalculateBounds();
            float size = group.size * Mathf.Max(Mathf.Abs(holder.transform.lossyScale.x), Mathf.Abs(holder.transform.lossyScale.y), Mathf.Abs(holder.transform.lossyScale.z));
            float above = 1f;
            group.SetLODs(levels.Select(level =>
            {
                above = Mathf.Min(size / (2f * level.upTo * Mathf.Tan(30f * Mathf.Deg2Rad)), above * 0.98f);   // a group only falls
                return new LOD(above, level.renderers);
            }).ToArray());
        }

        /// <summary>Each room's look and the daylight that comes in by its door, window or crack: the camp interiors' own components and look.</summary>
        private static void Daylight(Transform root, JObject parts, DayNightConfigSO config, VolumeProfile look)
        {
            var holder = new GameObject(DAYLIGHT).transform;
            holder.SetParent(root, false);
            foreach (JProperty room in ((JObject)parts["rooms"]).Properties())
            {
                float[] r = room.Value.Select(v => (float)v).ToArray();
                float floor = (float)parts["spots"]["Den"][1];
                var place = new InteriorDaylightBuilder.Place
                {
                    Name = room.Name,
                    Centre = new Vector3((r[0] + r[1]) * 0.5f, (floor + r[4]) * 0.5f, (r[2] + r[3]) * 0.5f),
                    Size = new Vector3(r[1] - r[0], r[4] - floor, r[3] - r[2]),
                    Openings = parts["lights"].Where(l => (string)l["room"] == room.Name).Select(l =>
                    {
                        Vector3 at = GuardPostBuilder.Vector(l["position"]);
                        return ((string)l["name"], at, at + Quaternion.Euler(GuardPostBuilder.Vector(l["euler"])) * Vector3.forward, (float)l["intensity"], (float)l["range"]);
                    }).ToArray(),
                };
                GameObject built = InteriorDaylightBuilder.Build(holder, place, config);
                built.GetComponent<Volume>().sharedProfile = look;
                built.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
        }

        /// <summary>The first mesh the parts file names that the model lacks or that wears a material of the FBX's own, or null.</summary>
        private static string ModelProblem(Transform model, JObject parts)
        {
            foreach (JToken mesh in parts["pieces"].SelectMany(piece => piece["meshes"]))
            {
                var name = (string)mesh["object"];
                Transform part = model.Find(name);
                if (part == null || !part.TryGetComponent(out MeshRenderer renderer)) return $"'{MODEL_PATH}' has no object '{name}' (run {SCRIPT})";
                foreach (Material material in renderer.sharedMaterials)
                    if (material == null || AssetDatabase.GetAssetPath(material) == MODEL_PATH) return $"'{name}' has a slot without a material here (SlotMaterials)";
            }
            return null;
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Pass Ruins")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab as the scene root <see cref="ROOT"/> when it is not there yet, and the ruins' chest where the parts file has it
        /// (a chest moved by hand goes back there). The goblins follow with <c>Place Pass Opening</c>, after the bake. Never saves, never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) return Refuse($"{PREFAB_PATH} is missing (run Tools/World/Build Pass Ruins Prefab)");
            Terrain terrain = Area1Terrain.Pass;
            if (terrain == null) return Refuse($"Open StartingTown first: no {Area1Terrain.PASS}");
            if (!TrySpot("Chest", out Vector3 at, out float yaw)) return false;

            GameObject standing = terrain.gameObject.scene.GetRootGameObjects().FirstOrDefault(r => r.name == ROOT);      // a switched-off root counts too
            if (standing == null)
            {
                Transform root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Place Pass Ruins");
            }
            else if (standing.transform.position != Vector3.zero || standing.transform.rotation != Quaternion.identity)
                GameLog.Warn(TAG, $"{ROOT} does not stand at the world's origin, unturned: it no longer fits the ground.");
            GameObject chest = GameObject.Find(PassOpeningPlacer.RUINS_CHEST);
            if (chest != null)
            {
                Undo.RecordObject(chest.transform, "Place Pass Ruins");
                chest.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(chest.transform);
            }
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            GameLog.Info(TAG, $"{ROOT} {(standing == null ? "placed" : "already stands, left as it is")}; chest {(chest == null ? "not in the scene yet (Place Pass Camp)" : "in its room")}. Bake, run Place Pass Opening, save.");
            return true;
        }

        /// <summary>Logs why nothing was done. Null, which Unity also reads as false for the command that returns a bool.</summary>
        private static GameObject Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return null;
        }
    }
}
