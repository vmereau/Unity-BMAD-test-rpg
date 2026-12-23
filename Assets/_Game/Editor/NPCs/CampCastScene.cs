using System;
using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.NPC;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Settles <see cref="CampCast"/> in StartingTown: the men (instances of <c>NPC_base Variant</c>), their spots and rounds on
    /// the NavMesh, the two points an NPC needs on a floor bed, their days, and the owners of the areas the innkeeper and the
    /// doctor work in. Everything it needs is looked for first and it changes nothing when something is missing.
    /// A rerun only adds: a man, a spot or a round that stands keeps its place, purse, pockets and hours; an empty reference in a
    /// day (a Sites run or a place command replaced the bed or the bench) is filled again. A man deleted by hand comes back:
    /// switch him off instead. One undo step; it never saves the scene.
    /// MCP: <c>return Game.Editor.NPCs.CampCastScene.Settle();</c>
    /// </summary>
    public static class CampCastScene
    {
        private const string TAG = "[CampCastScene]";
        private const string PREFAB = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string TIME_SKIPPED = "Assets/_Game/Data/Events/OnTimeSkipped.asset", DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string SPOTS = "/NpcRoutineSpots", ROUTES = "/NpcPatrolRoutes";
        // How far the NavMesh may move a new spot, and how far from it a seat's or a bed's own approach may lie.
        private const float SNAP = 1f, REACH = 0.4f;

        // Where an NPC stands to lie down on a floor bed (its side as the other floor beds have it, then the far side, the foot, the
        // head), and where his root lies: StoneworksBuilder.SettleMasons uses the first of them.
        private static readonly (Vector3 at, float yaw)[] BedSides =
        {
            (new Vector3(-0.95f, 0.03f, 0f), 90f), (new Vector3(0.95f, 0.03f, 0f), 270f),
            (new Vector3(0f, 0.03f, -1.35f), 0f), (new Vector3(0f, 0.03f, 1.35f), 180f),
        };
        private static readonly Vector3 SleepAt = new Vector3(0.2f, -0.78f, 0f);

        [MenuItem("Tools/NPCs/3. Settle Camp Cast")]
        private static void Menu() => GameLog.Info(TAG, Settle());

        public static string Settle()
        {
            if (CampCastHeads.Refusal() is string refusal) return refusal;
            Scene scene = SceneManager.GetActiveScene();

            // ---- everything needed, before any change
            var missing = new List<string>();
            var beds = new Dictionary<string, Bed>();
            var seats = new Dictionary<string, Seat>();
            var groups = new Dictionary<string, Transform>();
            var npcs = new Dictionary<string, NPCEntity>();
            var prefab = Need<GameObject>(PREFAB, missing);
            var skipped = Need<GameEventSO_Float>(TIME_SKIPPED, missing);
            var dayNight = Need<DayNightConfigSO>(DAY_NIGHT, missing);
            Transform spotRoot = Need(scene, SPOTS, missing), routeRoot = Need(scene, ROUTES, missing);
            foreach (CampCast.Member man in CampCast.Members)
            {
                var npc = Need<NPCEntity>(man.AssetPath, missing);
                npcs[man.Name] = npc;
                if (npc != null && npc.KilledFact == null) missing.Add($"the KilledFact of {npc.name}");
                if (npc != null && npc.Head == null) missing.Add($"the head of {npc.name}");
                groups[man.Group] = Need(scene, $"/NPCs/{man.Group}", missing);
                foreach (CampCast.Block block in man.Day)
                {
                    if (block.Bed != null && !beds.ContainsKey(block.Bed)) beds[block.Bed] = FindBed(scene, CampCast.Beds[block.Bed], missing);
                    if (block.Seat != null && !seats.ContainsKey(block.Seat)) seats[block.Seat] = FindSeat(scene, block.Seat, missing);
                }
                foreach ((string item, _, _) in man.Carries) if (CampCastAssets.Item(item) == null) missing.Add(item);
            }
            foreach (KeyValuePair<string, CampCast.Place> spot in CampCast.Spots.Where(s => s.Value.Theirs)) Need(scene, $"{SPOTS}/{spot.Key}", missing);
            var areas = new List<(RestrictedArea area, NPCEntity owner)>();
            foreach ((string path, string member) in CampCast.Owners)
            {
                Transform area = Need(scene, path, missing);
                if (area == null) continue;
                if (area.TryGetComponent(out RestrictedArea owned)) areas.Add((owned, npcs[member]));
                else missing.Add($"the RestrictedArea of {path}");
            }
            if (!NavMesh.SamplePosition(Vector3.zero, out _, 200f, NavMesh.AllAreas)) missing.Add("a NavMesh (bake it first)");
            if (missing.Count > 0)
                return $"REFUSED, nothing was changed in {scene.name}. Missing: {string.Join(", ", missing.Distinct())}.\n" +
                       "The assets come from Create Camp Cast Assets; Camp/.../Interior, the garrison's spots and the areas from the place commands of the " +
                       "Short Measure, the timber yard and the garrison; the canteen's seats from its rebuilt prefab.";

            // ---- the scene
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Settle Camp Cast");
            int undo = Undo.GetCurrentGroup();
            var report = new List<string>();
            var warnings = new List<string>();
            var spots = new Dictionary<string, Transform>();
            foreach (KeyValuePair<string, CampCast.Place> spot in CampCast.Spots)
                spots[spot.Key] = Point(spotRoot, spot.Key, spot.Value.Position, spot.Value.Yaw, report, warnings);
            var routes = new Dictionary<string, Transform[]>();
            foreach (KeyValuePair<string, (string name, Vector3 at)[]> route in CampCast.Routes)
                routes[route.Key] = Route(routeRoot, route.Key, route.Value, report, warnings);
            foreach (KeyValuePair<string, Bed> bed in beds) SettleBed(bed.Key, bed.Value, report, warnings);
            foreach (KeyValuePair<string, Seat> seat in seats)
                if (seat.Value.Approach == null || !OnNavMesh(seat.Value.Approach.position, REACH)) warnings.Add($"{seat.Key}: its approach is off the NavMesh");

            foreach (CampCast.Member man in CampCast.Members)
            {
                bool made = false;
                Transform body = groups[man.Group].Find(man.Name);
                if (body == null)
                {
                    body = Body(man, npcs[man.Name], prefab, groups[man.Group], Station(man, spots, routes, seats));
                    made = true;
                    report.Add($"{man.Name} at {body.position}");
                }
                Day(man, body.gameObject, spots, routes, beds, seats, skipped, dayNight, report);
                Paths(man, body, spots, routes, seats, beds, warnings, made);
            }
            foreach ((RestrictedArea area, NPCEntity owner) in areas) Own(area, owner, report);

            Undo.CollapseUndoOperations(undo);
            if (report.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
            string done = report.Count == 0 ? "Nothing to add." : $"{string.Join("\n", report)}\nThe scene is not saved.";
            return warnings.Count == 0 ? done : $"{done}\n{warnings.Count} to look at:\n{string.Join("\n", warnings)}";
        }

        // ------------------------------------------------------------------------------------------------------------------- men

        private static Transform Body(CampCast.Member man, NPCEntity npc, GameObject prefab, Transform group, Transform at)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            Undo.RegisterCreatedObjectUndo(body, "Settle Camp Cast");
            body.name = man.Name;
            NavMesh.SamplePosition(at.position, out NavMeshHit hit, SNAP, NavMesh.AllAreas);
            body.transform.SetPositionAndRotation(hit.hit ? hit.position : at.position, Quaternion.Euler(0f, at.eulerAngles.y, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body.transform);

            var identity = new SerializedObject(body.GetComponentInChildren<PersistentID>(true));
            identity.FindProperty("entityType").objectReferenceValue = npc;
            identity.FindProperty("_killedFact").objectReferenceValue = npc.KilledFact;
            identity.ApplyModifiedProperties();
            var purse = new SerializedObject(body.GetComponentInChildren<GoldSystem>(true));
            purse.FindProperty("_startingGold").intValue = man.Purse;
            purse.ApplyModifiedProperties();

            // What he carries is his inventory (his loot), and all of it can be picked.
            var pack = new SerializedObject(body.GetComponentInChildren<InventorySystem>(true));
            SerializedProperty stock = pack.FindProperty("_startingItems");
            var pockets = new SerializedObject(Undo.AddComponent<PickpocketPockets>(body));
            SerializedProperty pocketed = pockets.FindProperty("_items");
            stock.arraySize = pocketed.arraySize = man.Carries.Length;
            for (int i = 0; i < man.Carries.Length; i++)
            {
                (string item, int count, bool deep) = man.Carries[i];
                stock.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = CampCastAssets.Item(item);
                stock.GetArrayElementAtIndex(i).FindPropertyRelative("count").intValue = count;
                pocketed.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = CampCastAssets.Item(item);
                pocketed.GetArrayElementAtIndex(i).FindPropertyRelative("depth").intValue = (int)(deep ? PocketDepth.Heavy : PocketDepth.Light);
            }
            pack.ApplyModifiedProperties();
            pockets.ApplyModifiedProperties();
            return body.transform;
        }

        /// <summary>Where a new man stands in the scene file: the first place of his day out of bed.</summary>
        private static Transform Station(CampCast.Member man, Dictionary<string, Transform> spots, Dictionary<string, Transform[]> routes, Dictionary<string, Seat> seats)
        {
            CampCast.Block block = man.Day.First(b => b.Activity != NpcActivity.Sleep);
            return block.Spot != null ? spots[block.Spot] : block.Route != null ? routes[block.Route][0] : seats[block.Seat].Approach;
        }

        private static void Day(CampCast.Member man, GameObject body, Dictionary<string, Transform> spots, Dictionary<string, Transform[]> routes,
            Dictionary<string, Bed> beds, Dictionary<string, Seat> seats, GameEventSO_Float skipped, DayNightConfigSO dayNight, List<string> report)
        {
            bool isNew = !body.TryGetComponent(out NpcRoutine routine);
            if (isNew) routine = Undo.AddComponent<NpcRoutine>(body);
            var so = new SerializedObject(routine);
            SerializedProperty blocks = so.FindProperty("_blocks");
            isNew |= blocks.arraySize == 0;
            CampCastAssets.Fill(so, "_brain", body.GetComponentInChildren<EntityBrain>(true));
            CampCastAssets.Fill(so, "_onTimeSkipped", skipped);
            if (isNew)
            {
                so.FindProperty("_torchAtNight").boolValue = man.Torch;
                if (man.Torch) CampCastAssets.Fill(so, "_dayNight", dayNight);
                blocks.arraySize = man.Day.Length;
                for (int i = 0; i < man.Day.Length; i++)
                {
                    SerializedProperty block = blocks.GetArrayElementAtIndex(i);
                    block.FindPropertyRelative("label").stringValue = man.Day[i].Label;
                    block.FindPropertyRelative("startHour").intValue = man.Day[i].Start;
                    block.FindPropertyRelative("endHour").intValue = man.Day[i].End;
                    block.FindPropertyRelative("activity").intValue = (int)man.Day[i].Activity;
                    block.FindPropertyRelative("workKind").intValue = (int)man.Day[i].Work;
                    foreach (string place in new[] { "spot", "bed", "seat" }) block.FindPropertyRelative(place).objectReferenceValue = null;
                    block.FindPropertyRelative("waypoints").arraySize = block.FindPropertyRelative("otherSeats").arraySize = 0;
                }
            }
            for (int i = 0; i < blocks.arraySize; i++)
            {
                SerializedProperty block = blocks.GetArrayElementAtIndex(i);
                // Only a block still as the table has it: one changed by hand is no longer ours to complete.
                CampCast.Block plan = man.Day.FirstOrDefault(b => b.Label == block.FindPropertyRelative("label").stringValue
                    && b.Start == block.FindPropertyRelative("startHour").intValue && b.End == block.FindPropertyRelative("endHour").intValue
                    && (int)b.Activity == block.FindPropertyRelative("activity").intValue);
                if (plan == null) continue;
                if (plan.Spot != null) FillIn(block, "spot", spots[plan.Spot]);
                if (plan.Bed != null) FillIn(block, "bed", beds[plan.Bed]);
                if (plan.Seat != null) FillIn(block, "seat", seats[plan.Seat]);
                if (plan.Route != null) FillIn(block.FindPropertyRelative("waypoints"), routes[plan.Route]);
                if (plan.Table == null) continue;
                Transform table = seats[plan.Seat].transform;
                while (table != null && ScenePath(table) != plan.Table) table = table.parent;
                if (table != null) FillIn(block.FindPropertyRelative("otherSeats"), table.GetComponentsInChildren<Seat>(true).Where(s => s != seats[plan.Seat]).ToArray());
            }
            if (so.ApplyModifiedProperties() || isNew) report.Add($"{man.Name}: {(isNew ? $"his day, {blocks.arraySize} blocks" : "places of his day filled again")}");
        }

        private static void FillIn(SerializedProperty block, string name, Object value)
        {
            SerializedProperty place = block.FindPropertyRelative(name);
            if (place.objectReferenceValue == null) place.objectReferenceValue = value;
        }

        /// <summary>A list with an empty slot, or none at all, is written again whole.</summary>
        private static void FillIn(SerializedProperty list, Object[] values)
        {
            bool whole = list.arraySize > 0;
            for (int i = 0; i < list.arraySize; i++) whole &= list.GetArrayElementAtIndex(i).objectReferenceValue != null;
            if (whole) return;
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void Own(RestrictedArea area, NPCEntity owner, List<string> report)
        {
            var so = new SerializedObject(area);
            SerializedProperty owners = so.FindProperty("_ownerEntities");
            for (int i = 0; i < owners.arraySize; i++) if (owners.GetArrayElementAtIndex(i).objectReferenceValue == owner) return;
            owners.arraySize++;
            owners.GetArrayElementAtIndex(owners.arraySize - 1).objectReferenceValue = owner;
            so.ApplyModifiedProperties();
            report.Add($"{area.name}: {owner.name} is an owner");
        }

        // ---------------------------------------------------------------------------------------------------------------- places

        private static Transform[] Route(Transform root, string man, (string name, Vector3 at)[] points, List<string> report, List<string> warnings)
        {
            Transform holder = root.Find(man);
            // A round that stands is his whoever moved, added or removed a point.
            if (holder != null && holder.childCount > 0) return holder.Cast<Transform>().ToArray();
            if (holder == null)
            {
                holder = new GameObject(man).transform;
                Undo.RegisterCreatedObjectUndo(holder.gameObject, "Settle Camp Cast");
                holder.SetParent(root, false);
            }
            return points.Select(p => Point(holder, p.name, p.at, 0f, report, warnings)).ToArray();
        }

        private static Transform Point(Transform parent, string name, Vector3 at, float yaw, List<string> report, List<string> warnings)
        {
            Transform point = parent.Find(name);
            if (point != null)
            {
                if (!OnNavMesh(point.position, REACH)) warnings.Add($"{name}: stands off the NavMesh at {point.position}");
                return point;
            }
            bool found = NavMesh.SamplePosition(at, out NavMeshHit hit, SNAP, NavMesh.AllAreas);
            if (!found) warnings.Add($"{name}: no NavMesh within {SNAP} m of {at}, put there all the same: move it");
            else if (Vector3.Distance(hit.position, at) > REACH) warnings.Add($"{name}: moved {Vector3.Distance(hit.position, at):0.00} m to the NavMesh, at {hit.position}: check what he faces");
            point = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(point.gameObject, "Settle Camp Cast");
            point.SetParent(parent, false);
            point.SetPositionAndRotation(found ? hit.position : at, Quaternion.Euler(0f, yaw, 0f));
            report.Add($"{name} at {point.position}");
            return point;
        }

        /// <summary>The kit's beds come with their points; a floor bed gets them here, on the first side a man can reach.</summary>
        private static void SettleBed(string key, Bed bed, List<string> report, List<string> warnings)
        {
            if (!bed.IsNpcBed)
            {
                (Vector3 at, float yaw) = BedSides.FirstOrDefault(s => OnNavMesh(bed.transform.TransformPoint(s.at), 0.3f));
                if (at == Vector3.zero)
                {
                    (at, yaw) = BedSides[0];
                    warnings.Add($"bed {key} ({ScenePath(bed.transform)}): no side of it is on the NavMesh, move its NpcApproach by hand");
                }
                var so = new SerializedObject(bed);
                CampCastAssets.Fill(so, "_npcApproach", Child(bed.transform, "NpcApproach", at, yaw));
                CampCastAssets.Fill(so, "_npcSleepAnchor", Child(bed.transform, "NpcSleepAnchor", SleepAt, 270f));
                so.ApplyModifiedProperties();
                report.Add($"bed {key}: the points of a sleeper");
            }
            else if (!OnNavMesh(bed.NpcApproach.position, REACH)) warnings.Add($"bed {key} ({ScenePath(bed.transform)}): its approach is off the NavMesh");
        }

        private static Transform Child(Transform parent, string name, Vector3 at, float yaw)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            child = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject, "Settle Camp Cast");
            child.SetParent(parent, false);
            child.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return child;
        }

        /// <summary>Whether he can walk from each place of his day to the next; doors are crossed by links made in Play only, so a cut path is a hint.</summary>
        private static void Paths(CampCast.Member man, Transform body, Dictionary<string, Transform> spots, Dictionary<string, Transform[]> routes,
            Dictionary<string, Seat> seats, Dictionary<string, Bed> beds, List<string> warnings, bool made)
        {
            if (!made) return;
            var path = new NavMeshPath();
            foreach (CampCast.Block block in man.Day)
            {
                IEnumerable<Transform> places = block.Route != null ? routes[block.Route]
                    : new[] { block.Spot != null ? spots[block.Spot] : block.Bed != null ? beds[block.Bed].NpcApproach : seats[block.Seat].Approach };
                foreach (Transform place in places)
                {
                    if (place == null || !NavMesh.SamplePosition(place.position, out NavMeshHit to, SNAP, NavMesh.AllAreas)) continue;
                    if (!NavMesh.CalculatePath(body.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        warnings.Add($"{man.Name}, {block.Label}: no whole path to {ScenePath(place)} (a door on the way?)");
                }
            }
        }

        private static bool OnNavMesh(Vector3 at, float within) => NavMesh.SamplePosition(at, out _, within, NavMesh.AllAreas);

        // --------------------------------------------------------------------------------------------------------------- lookups

        private static T Need<T>(string path, List<string> missing) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) missing.Add(path);
            return asset;
        }

        private static Transform Need(Scene scene, string path, List<string> missing)
        {
            Transform found = Find(scene, path);
            if (found == null) missing.Add(path);
            return found;
        }

        // Switched-off objects count: a man or a table switched off by hand is not missing.
        private static Transform Find(Scene scene, string path)
        {
            string[] parts = path.TrimStart('/').Split(new[] { '/' }, 2);
            Transform root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == parts[0])?.transform;
            return root == null || parts.Length == 1 ? root : root.Find(parts[1]);
        }

        private static Bed FindBed(Scene scene, CampCast.BedPlace place, List<string> missing)
        {
            int cut = place.Path.LastIndexOf('/');
            Transform parent = Find(scene, place.Path.Substring(0, cut));
            string name = place.Path.Substring(cut + 1);
            Bed bed = parent == null ? null : parent.Cast<Transform>().Where(c => c.name == name)
                .OrderBy(c => (c.position - place.Near).sqrMagnitude).Select(c => c.GetComponent<Bed>()).FirstOrDefault(b => b != null);
            if (bed == null) missing.Add($"the bed {place.Path}");
            return bed;
        }

        private static Seat FindSeat(Scene scene, string path, List<string> missing)
        {
            Transform found = Find(scene, path);
            Seat seat = found == null ? null : found.GetComponent<Seat>();
            if (seat == null) missing.Add($"the seat {path}");
            return seat;
        }

        private static string ScenePath(Transform t) => t.parent == null ? "/" + t.name : ScenePath(t.parent) + "/" + t.name;
    }
}
