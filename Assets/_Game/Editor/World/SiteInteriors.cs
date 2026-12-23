using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.NPC;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor.World
{
    /// <summary>
    /// What stands loose inside the finished buildings: the <c>goods</c> of each piece (furniture, dishes, props) and the
    /// <c>containers</c> (working chests) of a site's parts file. They are hand-owned, under
    /// <c>/Camp/&lt;Site&gt;/Interior/&lt;Piece&gt;</c> and <c>/Camp/&lt;Site&gt;/Chests</c>, never in the generated prefab or its Sites
    /// root: a Sites run replaces that root whole, which would drop the seats and beds an NPC's day points at. The four sites'
    /// place commands call <see cref="Place"/>. A rerun adds what is missing and leaves what stands where it is.
    /// </summary>
    internal static class SiteInteriors
    {
        private const string TAG = "[SiteInteriors]";
        internal const string INTERIOR = "Interior", CHESTS = "Chests";
        internal const string BASE = "base", PIVOT = "pivot";
        private const string CAMP = "/Camp";
        private const string PIECES = "Pieces";
        private const string NPCS = "Assets/_Game/Data/NPCs";
        private const string ITEMS = "Assets/_Game/Data/Items";
        private const string CONTAINER_PREFIX = "Container_";
        private const string CUTLERY_PREFIX = "Meal_";
        private const int NOT_WALKABLE = 1;
        private const float MOVED = 0.01f, TURNED = 1f;   // m, degrees: past these a good stands where someone put it
        private const float BED_FOOT = 1.5f, BED_SIDE = 0.45f, BED_FLOOR = 0.02f;

        /// <summary>The slots of the rooms' inside faces, the same in every site's model: the interior kit's materials.</summary>
        internal static readonly (string slot, string material)[] InsideSlots =
        {
            ("In_Wall", InteriorKitBuilder.MaterialPath("WallBoards")), ("In_Floor", InteriorKitBuilder.MaterialPath("FloorBoards")),
            ("In_Timber", InteriorKitBuilder.MaterialPath("Timber")), ("In_RoofUnder", InteriorKitBuilder.MaterialPath("RoofUnder")),
            ("In_Stone", InteriorKitBuilder.MaterialPath("Stone")), ("In_Soot", InteriorKitBuilder.MaterialPath("Soot")),
            ("In_Lime", InteriorKitBuilder.MaterialPath("Daub")), ("In_Board", InteriorKitBuilder.MaterialPath("Board")),
            ("In_Top", InteriorKitBuilder.MaterialPath("Top")), ("In_Oak", InteriorKitBuilder.MaterialPath("Oak")),
            ("In_MarkSoot", InteriorKitBuilder.MaterialPath("MarkSoot")), ("In_MarkMud", InteriorKitBuilder.MaterialPath("MarkMud")),
            ("In_MarkLane", InteriorKitBuilder.MaterialPath("MarkLane")),
            ("Sm_PaintRed", InteriorKitBuilder.MaterialPath("PaintRed")), ("In_Meat", InteriorKitBuilder.MaterialPath("Meat")), ("In_Herb", InteriorKitBuilder.MaterialPath("Herb")),
        };

        /// <summary>One finished site: where its prefab stands, its parts file, and what the parts file doesn't say.</summary>
        internal sealed class Site
        {
            /// <summary>The group under <c>/Camp</c>.</summary>
            public string Name;
            /// <summary>Rooted path of the prefab's instance.</summary>
            public string Seated;
            public string Parts;
            /// <summary>The piece a room's anchor belongs to: a chest follows it when it was moved by hand.</summary>
            public (string room, string piece)[] Rooms;
            /// <summary>
            /// Seats and beds whose usual approach is against a wall or another good (measured on the parts file's boxes), and the
            /// free side. For a bed: Front its +Z side, Behind its -Z side, Ends its foot.
            /// </summary>
            public (string piece, string good, SeatSide side)[] Approaches;
        }

        internal static readonly Site ShortMeasure = new Site
        {
            Name = "ShortMeasure", Seated = "/Area1_Blockout/ShortMeasure", Parts = ShortMeasureBuilder.PARTS_PATH,
            Rooms = new[]
            {
                ("roomCellar", ShortMeasureBuilder.CELLAR), ("roomKeeper", ShortMeasureBuilder.HOUSE), ("roomDormitory", ShortMeasureBuilder.HOUSE),
                ("room1", ShortMeasureBuilder.HOUSE), ("room2", ShortMeasureBuilder.HOUSE), ("room3", ShortMeasureBuilder.HOUSE),
            },
            Approaches = new[]
            {
                ("Table_Door", "Seat_KitStool_2", SeatSide.Left), ("GalleryTable", "Seat_Chair_0", SeatSide.Behind),
                ("Room_1", "Bed_Good_0", SeatSide.Behind), ("Room_1", "Seat_KitStool_0", SeatSide.Left), ("Room_1", "Seat_TableBench_0", SeatSide.Front),
                ("Room_2", "Bed_Good_Rust_0", SeatSide.Behind), ("Room_2", "Seat_KitStool_0", SeatSide.Front), ("KeeperRoom", "Seat_KitStool_0", SeatSide.Right),
                ("Table_Guards", "Seat_TableBench_1", SeatSide.Ends), ("Room_2", "Seat_Chair_0", SeatSide.Left),
            },
        };

        internal static readonly Site TimberYard = new Site
        {
            Name = "TimberYard", Seated = "/Area1_Blockout/TimberYard/Yard", Parts = TimberYardBuilder.PARTS_PATH,
            Rooms = new[] { ("roomWard", TimberYardBuilder.SICK_HOUSE), ("roomTreatment", TimberYardBuilder.SICK_HOUSE) },
            Approaches = new[]
            {
                ("Cot_0", "Bed_SickCot_0", SeatSide.Ends), ("Cot_1", "Bed_SickCot_0", SeatSide.Ends), ("Cot_2", "Bed_SickCot_0", SeatSide.Ends), ("Cot_3", "Bed_SickCot_0", SeatSide.Ends),
            },
        };

        internal static readonly Site Garrison = new Site
        {
            Name = "Garrison", Seated = "/Area1_Blockout/Garrison", Parts = GarrisonBuilder.PARTS_PATH,
            Rooms = new[]
            {
                ("roomBarracks", GarrisonBuilder.BARRACKS), ("roomArmoury", GarrisonBuilder.BARRACKS), ("roomStaff", GarrisonBuilder.STAFF), ("roomLedger", GarrisonBuilder.STAFF),
            },
            Approaches = Array.Empty<(string, string, SeatSide)>(),
        };

        internal static readonly Site ForgeStore = new Site
        {
            Name = "ForgeStore", Seated = "/Area1_Blockout/TimberYard/ForgeStore", Parts = ForgeStoreBuilder.PARTS_PATH,
            Rooms = new[] { ("roomEdric", ForgeStoreBuilder.RANGE), ("roomBack", ForgeStoreBuilder.RANGE), ("roomShop", ForgeStoreBuilder.RANGE) },
            Approaches = Array.Empty<(string, string, SeatSide)>(),
        };

        internal static readonly Site[] Sites = { ShortMeasure, TimberYard, Garrison, ForgeStore };

        /// <summary>A working chest of a parts file.</summary>
        internal struct Chest
        {
            public string Name, Kind, Room;
            /// <summary>In the frame of the prefab's root, y a world height.</summary>
            public Vector3 Position;
            public float Yaw;
            public ContainerPlacer.Lock Lock;
            /// <summary>Whose it is: the name of an entity asset without its <c>NPC_</c>. Null: nobody in particular.</summary>
            public string Owner;
            public (string item, int count)[] Items;
        }

        // ------------------------------------------------------------------------------ parts file (no scene, no asset database)

        /// <summary>A site's own slots and the insides' (<see cref="InsideSlots"/>).</summary>
        internal static (string slot, string material)[] WithInside(params (string slot, string material)[] own) => own.Concat(InsideSlots).ToArray();

        /// <summary>Whether a model's mesh may wear this material: a camp material outside, an interior kit one inside.</summary>
        internal static bool IsCampOrKit(string material) =>
            material.StartsWith("M_Camp_", StringComparison.Ordinal) || material.StartsWith(InteriorKitBuilder.MATERIAL_PREFIX, StringComparison.Ordinal);

        /// <summary>
        /// Whether a good closes the floor under it for NPCs: the furniture of the game and of the kit, whose boxes are on its own
        /// prefab. Dishes, pegs and pack props don't: what blocks the way among those has its box in the parts file.
        /// </summary>
        internal static bool ClosesFloor(JToken good)
        {
            var kit = (string)good["kit"];
            if (good["prefab"] != null || kit.StartsWith(CUTLERY_PREFIX, StringComparison.Ordinal)) return false;
            foreach (string prefix in new[] { "Seat_", "Bed_", "CookingStation_", "Table_", "Screen_" })
                if (kit.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return kit == "WashStand";
        }

        /// <summary>The scene names of a piece's goods, in the file's order: the kit's name and a count of its own (<c>Seat_KitStool_1</c>).</summary>
        internal static string[] GoodNames(JToken piece)
        {
            var counts = new Dictionary<string, int>();
            var goods = (JArray)piece["goods"];
            var names = new string[goods.Count];
            for (int i = 0; i < names.Length; i++)
            {
                var kit = (string)goods[i]["kit"];
                counts.TryGetValue(kit, out int n);
                counts[kit] = n + 1;
                names[i] = $"{kit}_{n}";
            }
            return names;
        }

        /// <summary>Reads the <c>containers</c> list. False, with what is wrong, when it is missing or an entry can't be placed as written.</summary>
        internal static bool TryReadChests(JObject parts, out List<Chest> chests, out string problem)
        {
            chests = new List<Chest>();
            if (!(parts?["containers"] is JArray list))
            {
                problem = "no list 'containers'";
                return false;
            }
            var names = new HashSet<string>();
            foreach (JToken token in list)
            {
                if (!(token is JObject entry) || !IsText(entry["name"]) || !IsText(entry["kind"]) || !IsText(entry["room"]) || !IsText(entry["lock"])
                    || !(entry["position"] is JArray position) || position.Count != 3 || !GuardPostBuilder.AllNumbers(position) || !GuardPostBuilder.IsNumber(entry["yaw"])
                    || !(entry["items"] is JArray items))
                {
                    problem = "every 'containers' entry needs name, kind, room, position [x, y, z], yaw, lock and the list items";
                    return false;
                }
                var chest = new Chest { Name = (string)entry["name"], Kind = (string)entry["kind"], Room = (string)entry["room"], Yaw = (float)entry["yaw"] };
                chest.Position = new Vector3((float)position[0], (float)position[1], (float)position[2]);
                if (!names.Add(chest.Name))
                {
                    problem = $"two containers are called '{chest.Name}'";
                    return false;
                }
                if (!chest.Kind.StartsWith(CONTAINER_PREFIX, StringComparison.Ordinal) || !InteriorKitBuilder.ChestNames.Contains(chest.Kind))
                {
                    problem = $"container '{chest.Name}': no kind '{chest.Kind}' in the interior kit";
                    return false;
                }
                if (!(parts["anchors"]?[chest.Room] is JArray room) || room.Count != 6)
                {
                    problem = $"container '{chest.Name}': no room '{chest.Room}' among the anchors";
                    return false;
                }
                if (!Enum.TryParse((string)entry["lock"], out chest.Lock) || !Enum.IsDefined(typeof(ContainerPlacer.Lock), chest.Lock))
                {
                    problem = $"container '{chest.Name}': no lock '{entry["lock"]}' ({string.Join(", ", Enum.GetNames(typeof(ContainerPlacer.Lock)))})";
                    return false;
                }
                JToken owner = entry["owner"];
                if (owner != null && owner.Type != JTokenType.Null && !IsText(owner))
                {
                    problem = $"container '{chest.Name}': 'owner' must be a name or null";
                    return false;
                }
                chest.Owner = owner == null || owner.Type == JTokenType.Null ? null : (string)owner;
                chest.Items = new (string, int)[items.Count];
                for (int i = 0; i < items.Count; i++)
                {
                    if (!(items[i] is JObject item) || !IsText(item["item"]) || item["count"]?.Type != JTokenType.Integer || (int)item["count"] < 1)
                    {
                        problem = $"container '{chest.Name}': every item needs its asset's name and a count from 1";
                        return false;
                    }
                    chest.Items[i] = ((string)item["item"], (int)item["count"]);
                }
                chests.Add(chest);
            }
            problem = null;
            return true;
        }

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String && ((string)token).Length > 0;

        /// <summary>The entity asset of a chest's owner, <c>Data/NPCs/*/NPC_&lt;owner&gt;.asset</c>; null when there is none (yet).</summary>
        internal static string OwnerPath(string owner)
        {
            string wanted = $"NPC_{owner}.asset";
            foreach (string path in Directory.GetFiles(NPCS, "NPC_*.asset", SearchOption.AllDirectories))
                if (string.Equals(Path.GetFileName(path), wanted, StringComparison.OrdinalIgnoreCase)) return path.Replace('\\', '/');
            return null;
        }

        /// <summary>The KilledFact of an owned chest, among its owner's facts.</summary>
        internal static string FactPath(string ownerPath, string chest) => $"{Path.GetDirectoryName(ownerPath)!.Replace('\\', '/')}/Facts/KilledFact_{chest}.asset";

        /// <summary>Items of the chests that no asset of <c>Data/Items</c> is called after.</summary>
        internal static List<string> MissingItems(IEnumerable<Chest> chests)
        {
            var known = new HashSet<string>(Directory.GetFiles(ITEMS, "*.asset", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension));
            return chests.SelectMany(c => c.Items).Select(i => i.item).Where(i => !known.Contains(i)).Distinct().ToList();
        }

        // ------------------------------------------------------------------------------------------------------------------ scene

        /// <summary>
        /// What <see cref="Place"/> needs and doesn't find, added to <paramref name="missing"/>: a readable parts file, every
        /// good's and chest's prefab, every item. A chest whose owner has no entity yet is not among them: it is only left out.
        /// </summary>
        internal static void Check(Site site, List<string> missing)
        {
            JObject parts = GuardPostBuilder.ReadParts(site.Parts);
            string problem = "missing or not readable";
            List<Chest> chests = null;
            if (parts == null || !GuardPostBuilder.TryReadPieces(parts, out _, out problem) || !TryReadChests(parts, out chests, out problem))
            {
                missing.Add($"{site.Parts}: {problem}");
                return;
            }
            var absent = new SortedSet<string>(StringComparer.Ordinal);
            foreach (JToken good in parts["pieces"].SelectMany(p => p["goods"]))
                if (GoodPath(good) is not { } path || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) absent.Add((string)good["prefab"] ?? (string)good["kit"]);
            foreach (Chest chest in chests)
            {
                string path = $"{InteriorKitBuilder.CONTAINER_FOLDER}{chest.Kind}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) absent.Add(chest.Kind);
                if (!site.Rooms.Any(r => r.room == chest.Room)) missing.Add($"the piece of the room '{chest.Room}' (SiteInteriors.{site.Name})");
            }
            if (absent.Count > 0) missing.Add($"prefabs {string.Join(", ", absent)} (run Tools/World/Build Interior Kit, then Build Seat And Tool Prefabs)");
            foreach (string item in MissingItems(chests)) missing.Add($"the item {item} in {ITEMS}");
        }

        internal static string GoodPath(JToken good) => (string)good["prefab"] ?? WorkerHutKitBuilder.KitPath((string)good["kit"]);

        /// <summary>
        /// Furnishes a site round its pieces as they stand: adds the goods and chests that are missing under
        /// <c>/Camp/&lt;Site&gt;</c>. One already there keeps its pose and what it holds; nothing is ever deleted. A group whose
        /// piece has walls of its own follows it when that piece was moved. Call <see cref="Check"/> first.
        /// Returns what it did, for the caller's log.
        /// </summary>
        internal static string Place(Site site) => Run(site, _ => false);

        private static string Run(Site site, Predicate<Transform> putBack)
        {
            JObject parts = GuardPostBuilder.ReadParts(site.Parts);
            TryReadChests(parts, out List<Chest> chests, out _);
            Transform root = GameObject.Find(site.Seated).transform;
            Transform own = Group(GameObject.Find(CAMP).transform, site.Name, true);
            Transform interior = Group(own, INTERIOR, true);
            int added = 0, back = 0, apart = 0;
            var strays = new List<string>();
            foreach (JToken piece in parts["pieces"])
            {
                var goods = (JArray)piece["goods"];
                var name = (string)piece["name"];
                Transform stands = root.Find($"{PIECES}/{name}");
                Transform holder = interior.Find(name);
                if (goods.Count == 0) continue;
                if (stands == null || !stands.gameObject.activeInHierarchy)
                {
                    GameLog.Warn(TAG, $"{site.Seated}/{PIECES}/{name} is gone or switched off: its goods are {(holder == null ? "left out" : "left as they stand")}.");
                    continue;
                }
                bool isNew = holder == null;
                if (isNew) holder = Group(interior, name, false);
                // A piece of goods alone draws nothing: its group here is the handle one moves by hand.
                if (isNew || ((JArray)piece["meshes"]).Count > 0 || putBack(holder)) SetPose(holder, stands.position, stands.rotation);

                string[] names = GoodNames(piece);
                for (int i = 0; i < names.Length; i++)
                {
                    Transform good = holder.Find(names[i]);
                    if (good == null)
                    {
                        good = Add(holder, names[i], goods[i]);
                        SetApproach(site, name, good);
                        added++;
                    }
                    else if (putBack(good))
                    {
                        Pose(good, goods[i]);
                        SetApproach(site, name, good);
                        back++;
                    }
                    else if (!StandsAsPlanned(good, goods[i])) apart++;
                }
                foreach (Transform child in holder)
                    if (Array.IndexOf(names, child.name) < 0) strays.Add($"{name}/{child.name}");
            }
            foreach (Transform holder in interior)
                if (!parts["pieces"].Any(p => (string)p["name"] == holder.name && ((JArray)p["goods"]).Count > 0)) strays.Add(holder.name);

            (int chestsAdded, List<string> waiting) = PlaceChests(site, root, own, parts, chests, putBack);
            EditorSceneManager.MarkSceneDirty(own.gameObject.scene);
            if (strays.Count > 0) GameLog.Info(TAG, $"{site.Name}: not in the parts file, left alone (added by hand, or of an older version): {string.Join(", ", strays)}.");
            if (waiting.Count > 0)
                GameLog.Warn(TAG, $"{site.Name}: chests left out until their owner has an entity (Data/NPCs/<Name>/NPC_<Name>.asset; then run this command again): {string.Join(", ", waiting)}.");
            return $"{added} goods and {chestsAdded} chests added to {CAMP}/{site.Name}" + (back > 0 ? $", {back} put back" : "") +
                   (apart > 0 ? $", {apart} goods left where they stand, away from the plan (select them and run {RESET} to put them back)" : "");
        }

        private static (int added, List<string> waiting) PlaceChests(Site site, Transform root, Transform own, JObject parts, List<Chest> chests, Predicate<Transform> putBack)
        {
            int added = 0;
            var waiting = new List<string>();
            if (chests.Count == 0) return (0, waiting);
            Transform group = Group(own, CHESTS, true);
            foreach (Chest chest in chests)
            {
                Transform existing = group.Find(chest.Name);
                if (existing != null && !putBack(existing)) continue;   // its place and what it holds are the user's by now
                string pieceName = site.Rooms.First(r => r.room == chest.Room).piece;
                Transform piece = root.Find($"{PIECES}/{pieceName}");
                if (piece == null)
                {
                    GameLog.Warn(TAG, $"{site.Seated}/{PIECES}/{pieceName} is gone: {chest.Name} is left out.");
                    continue;
                }
                // The file has the chest where the piece was built: it follows the piece as it stands.
                JToken built = parts["pieces"].First(p => (string)p["name"] == pieceName);
                Quaternion unturn = Quaternion.Inverse(Quaternion.Euler(0f, (float)built["yaw"], 0f));
                Vector3 position = piece.TransformPoint(unturn * (chest.Position - GuardPostBuilder.Vector(built["position"])));
                Quaternion rotation = piece.rotation * unturn * Quaternion.Euler(0f, chest.Yaw, 0f);
                if (existing != null)
                {
                    SetPose(existing, position, rotation);
                    continue;
                }
                NPCEntity owner = null;
                string fact = null;
                if (chest.Owner != null)
                {
                    string path = OwnerPath(chest.Owner);
                    owner = path == null ? null : AssetDatabase.LoadAssetAtPath<NPCEntity>(path);
                    if (owner == null)
                    {
                        waiting.Add($"{chest.Name} ({chest.Owner})");
                        continue;
                    }
                    fact = FactPath(path, chest.Name);
                }
                try
                {
                    ContainerPlacer.Place(group, chest.Name, chest.Kind, group.InverseTransformPoint(position), (Quaternion.Inverse(group.rotation) * rotation).eulerAngles.y, chest.Items, chest.Lock, owner, fact);
                    added++;
                }
                catch (Exception exception)   // one chest's fact or prefab must not leave the rest of the house half furnished
                {
                    GameLog.Error(TAG, $"{chest.Name}: {exception.Message} It is left out.");
                    if (group.Find(chest.Name) is { } half) Object.DestroyImmediate(half.gameObject);   // made by this call and not finished
                }
            }
            return (added, waiting);
        }

        private const string RESET = "Tools/World/Put Selected Interior Goods Back";

        /// <summary>Puts the selected goods, groups and chests of the finished interiors back where the parts files have them. What a chest holds is kept.</summary>
        [MenuItem(RESET)]
        private static void PutSelectedBack()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return;
            }
            var chosen = new HashSet<Transform>(Selection.transforms);
            bool Selected(Transform t)
            {
                for (; t != null; t = t.parent)
                    if (chosen.Contains(t)) return true;
                return false;
            }
            foreach (Site site in Sites)
            {
                GameObject own = GameObject.Find($"{CAMP}/{site.Name}");
                if (own == null || !chosen.Any(t => t.IsChildOf(own.transform))) continue;
                var missing = new List<string>();
                if (GameObject.Find(site.Seated) == null) missing.Add($"{site.Seated} (run Tools/World/Build Area 1 Sites)");
                Check(site, missing);
                if (missing.Count > 0) GameLog.Error(TAG, $"{site.Name}: missing {string.Join("; ", missing)}; nothing changed.");
                else GameLog.Info(TAG, Run(site, Selected) + ". Save the scene.");
            }
        }

        private static Transform Add(Transform holder, string name, JToken good)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GoodPath(good));
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            prop.name = name;
            if (SiteGoods.Path((string)good["kit"]) == null)
            {
                // A pack prop: its box, where it needs one, is the piece's. Its own mesh collider would only snag the player.
                foreach (Collider collider in prop.GetComponentsInChildren<Collider>(true))
                {
                    collider.enabled = (bool)good["solid"];
                    PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                }
                foreach (Transform part in prop.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
                }
            }
            Pose(prop.transform, good);
            if (!prop.TryGetComponent(out NavMeshModifier modifier)) modifier = prop.AddComponent<NavMeshModifier>();
            bool closes = ClosesFloor(good);
            modifier.ignoreFromBuild = !closes;
            modifier.overrideArea = closes;
            if (closes) modifier.area = NOT_WALKABLE;
            if (PrefabUtility.IsPartOfPrefabInstance(modifier)) PrefabUtility.RecordPrefabInstancePropertyModifications(modifier);
            return prop.transform;
        }

        /// <summary>
        /// Stands a good as the file has it, in its piece's frame. <c>by: base</c>: the position is the middle of the underside of
        /// what is drawn (the packs' pivots are anywhere), measured tilted and scaled but not yet turned.
        /// </summary>
        private static void Pose(Transform prop, JToken good)
        {
            (Vector3 position, Quaternion rotation) = Planned(prop, good);
            prop.SetLocalPositionAndRotation(position, rotation);
            prop.localScale = Vector3.one * (float)good["scale"];
            PrefabUtility.RecordPrefabInstancePropertyModifications(prop);
            EditorUtility.SetDirty(prop);
        }

        private static (Vector3 position, Quaternion rotation) Planned(Transform prop, JToken good)
        {
            Vector3 euler = GuardPostBuilder.Vector(good["euler"]), position = GuardPostBuilder.Vector(good["position"]);
            Quaternion yaw = Quaternion.Euler(0f, euler.y, 0f), tilt = Quaternion.Euler(euler.x, 0f, euler.z);
            if ((string)good["by"] == BASE)
            {
                Bounds drawn = Drawn(prop, Matrix4x4.TRS(Vector3.zero, tilt, Vector3.one * (float)good["scale"]));
                position -= yaw * new Vector3(drawn.center.x, drawn.min.y, drawn.center.z);
            }
            return (position, yaw * tilt);
        }

        private static bool StandsAsPlanned(Transform prop, JToken good)
        {
            (Vector3 position, Quaternion rotation) = Planned(prop, good);
            return Vector3.Distance(prop.localPosition, position) <= MOVED && Quaternion.Angle(prop.localRotation, rotation) <= TURNED;
        }

        /// <summary>The box round a prop's meshes with its root posed by <paramref name="pose"/>, whatever its pose now; the nearest detail level only.</summary>
        private static Bounds Drawn(Transform prop, Matrix4x4 pose)
        {
            var far = new HashSet<Renderer>();
            foreach (LODGroup group in prop.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] levels = group.GetLODs();
                foreach (LOD level in levels.Skip(1)) far.UnionWith(level.renderers.Where(r => r != null));
                if (levels.Length > 0) far.ExceptWith(levels[0].renderers.Where(r => r != null));   // one mesh may serve two levels
            }
            Bounds box = default;
            bool any = false;
            foreach (MeshFilter filter in prop.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || far.Contains(renderer)) continue;
                Matrix4x4 toHolder = pose * prop.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var at = new Vector3((corner & 1) == 0 ? mesh.min.x : mesh.max.x, (corner & 2) == 0 ? mesh.min.y : mesh.max.y, (corner & 4) == 0 ? mesh.min.z : mesh.max.z);
                    at = toHolder.MultiplyPoint3x4(at);
                    if (any) box.Encapsulate(at);
                    else box = new Bounds(at, Vector3.zero);
                    any = true;
                }
            }
            return box;
        }

        private static void SetApproach(Site site, string piece, Transform good)
        {
            foreach ((string p, string g, SeatSide side) in site.Approaches)
            {
                if (p != piece || g != good.name) continue;
                if (!good.TryGetComponent(out Bed bed))
                {
                    SeatAndToolPrefabBuilder.SetApproach(good, side);
                    continue;
                }
                if (bed.NpcApproach == null) continue;
                float reach = Drawn(good, Matrix4x4.identity).extents.z + BED_SIDE;
                (Vector3 at, float yaw) = side switch
                {
                    SeatSide.Behind => (new Vector3(0f, BED_FLOOR, -reach), 0f),
                    SeatSide.Ends => (new Vector3(-BED_FOOT, BED_FLOOR, 0f), 90f),
                    _ => (new Vector3(0f, BED_FLOOR, reach), 180f),
                };
                bed.NpcApproach.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(bed.NpcApproach);
            }
        }

        private static void SetPose(Transform target, Vector3 position, Quaternion rotation)
        {
            if (Vector3.Distance(target.position, position) < 1e-4f && Quaternion.Angle(target.rotation, rotation) < 0.01f) return;
            target.SetPositionAndRotation(position, rotation);
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static Transform Group(Transform parent, string name, bool atWorldOrigin)
        {
            Transform group = parent.Find(name);
            if (group != null) return group;
            group = new GameObject(name).transform;
            group.SetParent(parent, false);
            if (atWorldOrigin) group.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return group;
        }
    }
}
