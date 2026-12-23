using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
    /// The Area 1 boss compound (the gang boss's house, its porch and gate, the landing and the stair from the mafia
    /// square, the public stand on the fight pit's rim, the box over the pit, the drying shed and the physic garden):
    /// the capture of the ground its model is fitted to, the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/boss compound</c>) and the command that puts it in the hand-owned
    /// <c>TentCamp/MafiaZone</c> with its gameplay objects. The compound is a set of <b>pieces</b>, each one object
    /// under <c>Pieces</c> with its meshes, walk surfaces, colliders, Not Walkable volumes, lights and kit plants: a
    /// piece moved or switched off by hand takes all of them along. The root's frame is the world's. Look:
    /// <c>Art/Environment/Camp/BOSS_COMPOUND_CONCEPTS.md</c>.
    /// </summary>
    public static class BossCompoundBuilder
    {
        private const string TAG = "[BossCompoundBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/BossCompound/BossCompound.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/boss compound/";
        private const string MODEL_PATH = MODEL_FOLDER + "BossCompound.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "BossCompound.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/boss_compound_ground.json";
        private const string SCRIPT = "build_boss_compound.py";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        private const string HERB_PATH = "Assets/_Game/Prefabs/Harvestables/Harvestable_HealingPlant.prefab";
        private const string OWNER_PATH = "Assets/_Game/Data/NPCs/StashOwner/NPC_StashOwner.asset";
        private const string DOORMAN_PATH = "Assets/_Game/Data/NPCs/GangDoorman/NPC_GangDoorman.asset";
        private const string MATERIAL_PREFIX = "M_Camp_";
        // The kit's plants are a saturated yellow: the garden's smoke-leaf wears an own, muted copy of their material.
        internal const string LEAF_MATERIAL = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_SmokeLeaf.mat";
        private const string LEAF_KIT = "SM_Plant_";
        private static readonly Color LeafTint = new Color(0.36f, 0.38f, 0.24f, 1f);
        internal const string PIECES = "Pieces";
        internal const string GOODS = "Goods";
        internal const string HOUSE = "House";
        internal const string LANDING = "Landing";
        internal const int VERSION = 1;

        /// <summary>The kit props the model script may ask for (a piece's <c>goods</c>), by name.</summary>
        private static readonly Dictionary<string, string> Kit = new Dictionary<string, string>
        {
            { "SM_Plant_01", "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/SM_Plant_01.prefab" },
            { "SM_Plant_03", "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/SM_Plant_03.prefab" },
            { "SM_Mushroom_01d", "Assets/Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/SM_Mushroom_01d.prefab" },
        };

        private static readonly (string name, int count)[] Anchors =
        {
            ("house", 6), ("porch", 4), ("landing", 5), ("gate", 4), ("doorman", 4), ("stairFoot", 3), ("stand", 6), ("box", 5), ("shed", 5),
            ("ridgeWorldY", 1), ("chimneyTop", 3),
        };

        // The ground the model is fitted to: the shelf, the pit's west bank, the east rocks and the lakeside under them.
        private const float GRID_MIN_X = 36f, GRID_MAX_X = 72f, GRID_MIN_Z = 7f, GRID_MAX_Z = 30f, GRID_STEP = 0.5f;

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string ZONE = "/Area1_Blockout/TentCamp/MafiaZone";
        internal const string ROOT = "BossCompound";
        internal const string FITTINGS = "BossCompoundFittings";
        internal const string DOOR = "Door_BossHouse";
        internal const string DOORMAN_SPOT = "DoormanSpot";
        private const string DOOR_SAVE_ID = "area1-boss-house-door";
        private const string HARVESTABLES = "/Environment/Harvestables";
        internal const string HERBS = "BossGarden";
        private const string HERB_SAVE_ID = "area1-boss-garden-herb-";
        private const string AREAS = "/RestrictedAreas";
        internal const string AREA = "RA_BossCompound";
        private const string CAMP = "/Camp";
        private static readonly string[] Graybox =
        {
            ZONE + "/BossApproach", ZONE + "/BossHouse", ZONE + "/BossGarden", ZONE + "/BossOverlook", ZONE + "/ArenaSpectatorPlatforms", "/Outskirts/EastPaddock",
        };
        // What a ground capture looks through: what the build replaces, and what is not ground.
        private static readonly string[] NotGround =
        {
            ZONE + "/BossApproach", ZONE + "/BossHouse", ZONE + "/BossGarden", ZONE + "/BossOverlook", ZONE + "/ArenaSpectatorPlatforms", ZONE + "/" + ROOT,
            ZONE + "/" + FITTINGS, "/Outskirts/EastPaddock", "/Area1_Blockout/CampEdge", "/NPCs", "/CampGroundClutter", "/CampGroundDecals", "/Camp/" + ROOT,
            HARVESTABLES, "/Area1_Blockout/FightPit/Ring", "/Camp/FightPit",
        };

        /// <summary>What the parts file says about where the compound stands and what the scene needs from it.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin.</summary>
            public Vector2 Centre;
            public JObject Anchors;
            public JArray Herbs, Restricted;
            public JObject Door;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
        }

        /// <summary>Reads the compound's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!(parts["centre"] is JArray centre) || centre.Count != 2 || !GuardPostBuilder.AllNumbers(centre))
            {
                problem = "'centre' must be [x, z]";
                return false;
            }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            foreach ((string name, int count) in Anchors)
            {
                if (anchors[name] is JArray values && values.Count == count && GuardPostBuilder.AllNumbers(values)) continue;
                problem = $"anchor '{name}' must be {count} numbers";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            foreach (string needed in new[] { HOUSE, LANDING })
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            foreach (JToken piece in parts["pieces"])
                foreach (JToken prop in piece["goods"])
                    if (!Kit.ContainsKey((string)prop["kit"]))
                    {
                        problem = $"piece '{(string)piece["name"]}': unknown kit prop '{(string)prop["kit"]}'";
                        return false;
                    }
            if (!(parts["herbs"] is JArray herbs))
            {
                problem = "no list 'herbs'";
                return false;
            }
            foreach (JToken token in herbs)
                if (!(token is JObject herb) || !IsText(herb["piece"]) || !seen.Contains((string)herb["piece"]) || !IsVector(herb["position"]) || !GuardPostBuilder.IsNumber(herb["yaw"]))
                {
                    problem = "every 'herbs' entry needs piece (one of the pieces), position [x, y, z] and yaw";
                    return false;
                }
            if (!(parts["door"] is JObject door) || !IsText(door["piece"]) || !seen.Contains((string)door["piece"]) || !IsVector(door["position"])
                || !GuardPostBuilder.IsNumber(door["yaw"]) || !GuardPostBuilder.IsNumber(door["scaleY"]) || (float)door["scaleY"] <= 0f)
            {
                problem = "'door' needs piece (one of the pieces), position [x, y, z], yaw and scaleY above 0";
                return false;
            }
            if (!(parts["restricted"] is JArray restricted) || restricted.Count == 0)
            {
                problem = "no list 'restricted'";
                return false;
            }
            foreach (JToken token in restricted)
                if (!(token is JArray box) || box.Count != 6 || !GuardPostBuilder.AllNumbers(box) || (float)box[1] <= (float)box[0] || (float)box[3] <= (float)box[2] || (float)box[5] <= (float)box[4])
                {
                    problem = "every 'restricted' box must be [min x, max x, min z, max z, min y, max y]";
                    return false;
                }
            facts = new Facts { Centre = new Vector2((float)centre[0], (float)centre[1]), Anchors = anchors, Herbs = herbs, Door = door, Restricted = restricted };
            problem = null;
            return true;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String;

        private static bool IsVector(JToken token) => token is JArray array && array.Count == 3 && GuardPostBuilder.AllNumbers(array);

        private static Vector3 Vector(JToken token) => new Vector3((float)token[0], (float)token[1], (float)token[2]);

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Boss Compound Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// The ground under the compound on a grid in world x, z: <c>heights</c> is the terrain, <c>solid</c> the
        /// terrain or whatever solid stands on it (the rim rocks, the east rocks), looking through what the build
        /// replaces. Run after sculpting or moving rocks there, then rerun the model script and rebuild the prefab.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find(ZONE) == null)
            {
                GameLog.Error(TAG, $"Open StartingTown first: no terrain or no {ZONE}; nothing written.");
                return false;
            }
            Physics.SyncTransforms();
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var heights = new StringBuilder();
            var solid = new StringBuilder();
            var counted = new Dictionary<Collider, bool>();
            float y = terrain.transform.position.y;
            for (int row = 0; row < rows; row++)
            {
                heights.Append("    [");
                solid.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float x = GRID_MIN_X + column * GRID_STEP, z = GRID_MIN_Z + row * GRID_STEP;
                    float height = terrain.SampleHeight(new Vector3(x, 0f, z)) + y;
                    float top = height;
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, height + 40f, z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider is TerrainCollider) continue;
                        if (!counted.TryGetValue(hit.collider, out bool ground))
                        {
                            ground = IsGround(hit.collider.transform);
                            counted[hit.collider] = ground;
                        }
                        if (ground && hit.point.y > top) top = hit.point.y;
                    }
                    string end = column < columns - 1 ? "," : "";
                    heights.Append(height.ToString("F3", CultureInfo.InvariantCulture)).Append(end);
                    solid.Append(top.ToString("F3", CultureInfo.InvariantCulture)).Append(end);
                }
                heights.Append(row < rows - 1 ? "],\n" : "]\n");
                solid.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {4},\n",
                GRID_MIN_X, GRID_MIN_Z, GRID_STEP, columns, rows));
            text.Append("  \"heights\": [\n").Append(heights).Append("  ],\n  \"solid\": [\n").Append(solid).Append("  ]\n}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Boss Compound Prefab.");
            return true;
        }

        private static bool IsGround(Transform at)
        {
            var path = new StringBuilder();
            for (Transform t = at; t != null; t = t.parent) path.Insert(0, "/" + t.name);
            string full = path.ToString();
            foreach (string root in NotGround)
                if (full == root || full.StartsWith(root + "/")) return false;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Boss Compound Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, kit prop, a model object the parts
        /// file names, a malformed parts file or a material that is not a camp material stops before saving, so the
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
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                GuardPostBuilder.Remap(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var kit = new Dictionary<string, GameObject>();
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            foreach (KeyValuePair<string, string> pair in Kit)
            {
                kit[pair.Key] = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Value);
                if (kit[pair.Key] == null) absent.Add(pair.Value);
            }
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
            Material leaf = LeafMaterial(kit);

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, null);
                    BuildGoods(pieces.Find((string)piece["name"]), (JArray)piece["goods"], kit, leaf);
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

        /// <summary>A piece's kit props (the garden's plants, the mushrooms): no collider unless asked, never in the bake.</summary>
        /// <summary>
        /// The smoke-leaf's material: a copy of the kit plant's, tinted to the camp's muted olive with no hue
        /// variation. Made only when missing, so a hand tune survives.
        /// </summary>
        private static Material LeafMaterial(Dictionary<string, GameObject> kit)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(LEAF_MATERIAL);
            if (material != null) return material;
            Material source = null;
            foreach (KeyValuePair<string, GameObject> pair in kit)
                if (pair.Key.StartsWith(LEAF_KIT) && source == null) source = pair.Value.GetComponentInChildren<Renderer>(true)?.sharedMaterial;
            if (source == null) return null;
            material = new Material(source) { name = Path.GetFileNameWithoutExtension(LEAF_MATERIAL) };
            if (material.HasProperty("_Color")) material.SetColor("_Color", LeafTint);
            if (material.HasProperty("_HueVariationColor")) material.SetColor("_HueVariationColor", new Color(0f, 0f, 0f, 0f));
            material.DisableKeyword("EFFECT_HUE_VARIATION");
            AssetDatabase.CreateAsset(material, LEAF_MATERIAL);
            return material;
        }

        private static void BuildGoods(Transform piece, JArray goods, Dictionary<string, GameObject> kit, Material leaf)
        {
            if (goods.Count == 0) return;
            var holder = new GameObject(GOODS).transform;
            holder.SetParent(piece, false);
            holder.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            foreach (JToken token in goods)
            {
                var prop = (GameObject)PrefabUtility.InstantiatePrefab(kit[(string)token["kit"]], holder);
                prop.transform.localPosition = Vector(token["position"]);
                prop.transform.localRotation = Quaternion.Euler(Vector(token["euler"]));
                prop.transform.localScale = Vector3.one * (float)token["scale"];
                if (leaf != null && ((string)token["kit"]).StartsWith(LEAF_KIT))
                    foreach (Renderer renderer in prop.GetComponentsInChildren<Renderer>(true))
                    {
                        var materials = new Material[renderer.sharedMaterials.Length];
                        for (int i = 0; i < materials.Length; i++) materials[i] = leaf;
                        renderer.sharedMaterials = materials;
                    }
                if ((bool)token["solid"]) continue;
                foreach (Collider collider in prop.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            }
        }

        /// <summary>Every mesh the parts file names is in the model, on camp materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts)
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

        [MenuItem("Tools/World/Place Area 1 Boss Compound")]
        private static void PlaceMenu() => Place(false);

        [MenuItem("Tools/World/Reset Boss Compound Restricted Area")]
        private static void ResetAreaMenu() => Place(true);

        /// <summary>
        /// Puts the compound in the scene and readies the hand-owned objects round it <b>as its pieces stand</b>:
        /// removes the graybox roots it replaces, adds the prefab instance under <c>TentCamp/MafiaZone</c> when there
        /// is none (an instance already there is left alone: its pieces are the user's to move), hangs the house's
        /// door in the <c>House</c> piece's west doorway, plants the healing herbs in their beds (owned, with fixed
        /// save ids) and sets the doorman's stand spot on the landing. After moving a piece by hand, run it again:
        /// the door, the herbs and the spot follow. <c>RestrictedAreas/RA_BossCompound</c> is hand-owned: it is built
        /// from the script's boxes only when it does not exist, or when <paramref name="resetArea"/> asks for it.
        /// Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place(bool resetArea = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            var herbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HERB_PATH);
            var owner = AssetDatabase.LoadAssetAtPath<ScriptableObject>(OWNER_PATH);
            var doorman = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DOORMAN_PATH);
            GameObject zone = GameObject.Find(ZONE), areas = GameObject.Find(AREAS), harvestables = GameObject.Find(HARVESTABLES), camp = GameObject.Find(CAMP);
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Boss Compound Prefab)");
            if (doorPrefab == null || doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null)
                missing.Add(DOOR_PATH + " (with DoorInteractable + Lockable)");
            if (herbPrefab == null || herbPrefab.GetComponent<Harvestable>() == null) missing.Add(HERB_PATH + " (with Harvestable)");
            if (owner == null) missing.Add(OWNER_PATH);
            if (doorman == null) missing.Add(DOORMAN_PATH);
            if (zone == null) missing.Add(ZONE);
            if (areas == null) missing.Add(AREAS);
            if (harvestables == null) missing.Add(HARVESTABLES);
            if (camp == null) missing.Add(CAMP);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            int removed = 0;
            foreach (string path in Graybox)
            {
                GameObject old = GameObject.Find(path);
                if (old == null) continue;
                Object.DestroyImmediate(old);
                removed++;
            }
            Transform root = zone.transform.Find(ROOT);
            bool placed = root == null;
            if (placed)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, zone.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
                Keep(root);
            }
            Transform pieces = root.Find(PIECES);
            Transform fittings = Child(zone.transform, FITTINGS);
            var notes = new List<string>();

            // the house door, in the House piece's frame
            Transform house = Piece(pieces, (string)facts.Door["piece"]);
            Transform door = fittings.Find(DOOR);
            if (house == null) notes.Add($"no active piece '{(string)facts.Door["piece"]}': the door is left where it is");
            else
            {
                if (door == null) door = NewDoor(fittings, doorPrefab, owner);
                door.SetPositionAndRotation(house.TransformPoint(Vector(facts.Door["position"])), house.rotation * Quaternion.Euler(0f, (float)facts.Door["yaw"], 0f));
                door.localScale = new Vector3(1f, (float)facts.Door["scaleY"], 1f);
                Keep(door);
            }

            // the doorman's stand spot, in the Landing piece's frame
            Transform landing = Piece(pieces, LANDING);
            if (landing == null) notes.Add($"no active piece '{LANDING}': the doorman's spot is left where it is");
            else
            {
                float[] at = facts.Anchor("doorman");
                Transform spot = Child(fittings, DOORMAN_SPOT);
                spot.SetPositionAndRotation(landing.TransformPoint(new Vector3(at[0], at[1], at[2])), landing.rotation * Quaternion.Euler(0f, at[3], 0f));
            }

            // the healing herbs, each in its bed's frame
            Transform herbs = Child(harvestables.transform, HERBS);
            for (int i = herbs.childCount - 1; i >= 0; i--)   // the group is this command's: nothing else stays in it
            {
                string name = herbs.GetChild(i).name;
                if (!name.StartsWith("Herb_") || !int.TryParse(name.Substring(5), out int index) || index >= facts.Herbs.Count) Object.DestroyImmediate(herbs.GetChild(i).gameObject);
            }
            int planted = 0;
            for (int i = 0; i < facts.Herbs.Count; i++)
            {
                JToken data = facts.Herbs[i];
                string name = $"Herb_{i:00}";
                Transform bed = Piece(pieces, (string)data["piece"]);
                Transform herb = herbs.Find(name);
                if (bed == null)
                {
                    if (herb != null) Object.DestroyImmediate(herb.gameObject);   // its bed was switched off
                    continue;
                }
                if (herb == null) herb = NewHerb(herbs, herbPrefab, owner, name, HERB_SAVE_ID + i.ToString("00"));
                herb.SetPositionAndRotation(bed.TransformPoint(Vector(data["position"])), bed.rotation * Quaternion.Euler(0f, (float)data["yaw"], 0f));
                Keep(herb);
                planted++;
            }

            bool built = areas.transform.Find(AREA) == null || resetArea;
            if (built) BuildArea(areas.transform, facts, owner, doorman);
            Child(camp.transform, ROOT);   // the user's own props
            EditorSceneManager.MarkSceneDirty(zone.scene);
            GameLog.Info(TAG, $"Boss compound: {removed} graybox root(s) removed, the prefab {(placed ? "placed" : "left as it stands")}, the door hung, {planted} herb(s) planted, " +
                              (built ? $"{AREA} built from the script's boxes" : $"{AREA} left as it is (hand-owned; Tools/World/Reset Boss Compound Restricted Area rebuilds it)") +
                              $"{(notes.Count > 0 ? ". " + string.Join("; ", notes) : "")}. Rebake and save.");
            return true;
        }

        /// <summary>
        /// Records a prefab instance's name and pose as overrides. Set straight on the object they are lost at the
        /// prefab's next import: the instance goes back to the prefab's name and origin, and a rerun then adds a
        /// second one beside it.
        /// </summary>
        private static void Keep(Transform instance)
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            EditorUtility.SetDirty(instance);
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return child;
        }

        private static Transform Piece(Transform pieces, string name)
        {
            Transform piece = pieces == null ? null : pieces.Find(name);
            return piece != null && piece.gameObject.activeInHierarchy ? piece : null;
        }

        /// <summary>The game's door prefab: unlocked, no key, owned, with a fixed save id, out of the bake.</summary>
        private static Transform NewDoor(Transform parent, GameObject prefab, ScriptableObject owner)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            door.name = DOOR;
            door.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var lockSo = new SerializedObject(door.GetComponent<Lockable>());
            lockSo.FindProperty("_isLocked").boolValue = false;
            lockSo.FindProperty("_keyItem").objectReferenceValue = null;
            lockSo.ApplyModifiedPropertiesWithoutUndo();
            var ownerSo = new SerializedObject(door.AddComponent<Ownership>());
            ownerSo.FindProperty("_owner").objectReferenceValue = owner;
            ownerSo.ApplyModifiedPropertiesWithoutUndo();
            var saveable = door.GetComponent<SaveableObject>();
            if (saveable == null) saveable = door.AddComponent<SaveableObject>();   // the prefab has none; scene doors add it
            var saveSo = new SerializedObject(saveable);
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = DOOR_SAVE_ID;
            saveSo.ApplyModifiedPropertiesWithoutUndo();
            return door.transform;
        }

        private static Transform NewHerb(Transform parent, GameObject prefab, ScriptableObject owner, string name, string saveId)
        {
            var herb = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            herb.name = name;
            var ownerSo = new SerializedObject(herb.AddComponent<Ownership>());
            ownerSo.FindProperty("_owner").objectReferenceValue = owner;
            ownerSo.ApplyModifiedPropertiesWithoutUndo();
            var saveSo = new SerializedObject(herb.GetComponent<SaveableObject>());
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = saveId;
            saveSo.ApplyModifiedPropertiesWithoutUndo();
            return herb.transform;
        }

        /// <summary>The restricted area over the gate steps, the porch, the house, the box and the garden: the gang's, at all hours.</summary>
        private static void BuildArea(Transform areas, Facts facts, ScriptableObject owner, ScriptableObject doorman)
        {
            Transform old = areas.Find(AREA);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(AREA) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = facts.Origin;
            for (int i = 0; i < facts.Restricted.Count; i++)
            {
                JToken b = facts.Restricted[i];   // min x, max x, min z, max z, min y, max y
                var box = new GameObject($"Box_{i}") { layer = area.layer };
                box.transform.SetParent(area.transform, false);
                box.transform.position = new Vector3(((float)b[0] + (float)b[1]) * 0.5f, ((float)b[4] + (float)b[5]) * 0.5f, ((float)b[2] + (float)b[3]) * 0.5f);
                var collider = box.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3((float)b[1] - (float)b[0], (float)b[5] - (float)b[4], (float)b[3] - (float)b[2]);
            }
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            SerializedProperty entities = so.FindProperty("_ownerEntities");
            entities.arraySize = 2;
            entities.GetArrayElementAtIndex(0).objectReferenceValue = owner;
            entities.GetArrayElementAtIndex(1).objectReferenceValue = doorman;
            so.FindProperty("_ownerFactions").arraySize = 0;
            so.FindProperty("_useHours").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
