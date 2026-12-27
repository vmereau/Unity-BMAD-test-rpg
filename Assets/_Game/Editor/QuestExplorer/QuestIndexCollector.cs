using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Crafting;
using Game.Dialogue;
using Game.Inventory;
using Game.NPC;
using Game.Player;
using Game.Progression;
using Game.Quest;
using Game.UI;
using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.QuestExplorer
{
    /// <summary>
    /// Editor I/O half of the index: gathers <see cref="IndexSources"/> from the AssetDatabase, loaded
    /// scenes, prefabs and a text scan of closed scenes. All private fields are read through
    /// <see cref="SerializedObject"/>.
    /// </summary>
    public static class QuestIndexCollector
    {
        private const string TAG = "[QuestExplorer]";
        private const string HAD_BELONGINGS_LABEL = "New game with an origin that had belongings";
        public const string PREFABS_FOLDER = "Assets/_Game/Prefabs";
        public const string SCENES_FOLDER = "Assets/_Game/Scenes";
        public const string QUEST_EVENTS_PREFAB_PATH = "Assets/_Game/Prefabs/QuestEventsManager.prefab";
        public const string QUEST_LOG_PREFAB_PATH = "Assets/_Game/Prefabs/UI/QuestLog/QuestLogUI.prefab";
        public const string COOKING_UI_PREFAB_PATH = "Assets/_Game/Prefabs/UI/Cooking/CookingUI.prefab";

        private static readonly Regex GuidRegex = new Regex("guid: ([0-9a-f]{32})", RegexOptions.Compiled);
        private static readonly HashSet<string> s_warnedPrefabs = new HashSet<string>();

        public static QuestReferenceIndex BuildIndex() => QuestReferenceIndex.Build(Collect());

        public static IndexSources Collect()
        {
            var s = new IndexSources
            {
                Quests = LoadAll<QuestSO>("t:QuestSO"),
                Npcs = LoadAll<NPCEntity>("t:NPCEntity"),
                Memories = LoadAll<NPCMemoryEntrySO>("t:NPCMemoryEntrySO"),
                DialogueNodes = LoadAll<DialogueNode>("t:DialogueNode"),
                Rewards = LoadAll<PlayerRewardSO>("t:PlayerRewardSO"),
                Recipes = LoadAll<RecipeSO>("t:RecipeSO"),
                AllFacts = LoadAll<Fact>("t:Fact")
            };
            s.QuestFacts = s.AllFacts.OfType<QuestFact>().ToArray();
            s.FactionCatalog = LoadAll<Game.Factions.FactionCatalogSO>("t:FactionCatalogSO").FirstOrDefault();

            var loadedScenePaths = CollectLoadedScenes(s.KilledBindings);
            for (int i = 0; i < SceneManager.sceneCount; i++)
                foreach (var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                {
                    foreach (var setter in root.GetComponentsInChildren<ContainerTakeFact>(true))
                        AddSceneSetter(s, setter, FactLinkSource.ContainerTake, $"Container take: {setter.name}");
                    foreach (var setter in root.GetComponentsInChildren<ContainerOpenFact>(true))
                        AddSceneSetter(s, setter, FactLinkSource.ContainerOpen, $"Container open: {setter.name}");
                    foreach (var setter in root.GetComponentsInChildren<ContainerPutFact>(true))
                    {
                        AddSceneSetter(s, setter, FactLinkSource.ContainerPut, $"Container put: {setter.name}");
                        AddPutGoods(s, setter);
                    }
                    foreach (var setter in root.GetComponentsInChildren<WorldFactTrigger>(true))
                        AddSceneSetter(s, setter, FactLinkSource.WorldFactTrigger, $"Fact trigger: {setter.name}");
                    foreach (var setter in root.GetComponentsInChildren<DoorLatch>(true))
                        AddSceneSetter(s, setter, FactLinkSource.DoorLatch, $"Door latch: {setter.name}", "_unlatchedFact");
                    foreach (var save in root.GetComponentsInChildren<SaveSystem>(true))
                        AddSceneSetter(s, save, FactLinkSource.Origin, HAD_BELONGINGS_LABEL, "_hadBelongingsFact");
                    foreach (var match in root.GetComponentsInChildren<ArenaMatch>(true))
                    {
                        AddSceneSetter(s, match, FactLinkSource.ArenaFight, $"Arena: any win ({match.name})", "_anyWinFact");
                        AddSceneSetter(s, match, FactLinkSource.ArenaFight, $"Arena: signed up ({match.name})", "_signedUpFact");
                    }
                    foreach (var reader in root.GetComponentsInChildren<FactRemovedObject>(true))
                    {
                        string does = new SerializedObject(reader).FindProperty("_shownWhileTrue").boolValue ? "Shows" : "Removes";
                        AddSceneReader(s, reader, FactLinkSource.FactRemovedObject, $"{does} object: {reader.name}");
                        AddSceneArrayReaders(s, reader, FactLinkSource.FactRemovedObject, $"{does} object: {reader.name}", "_anyOfFacts");
                    }
                    foreach (var seizure in root.GetComponentsInChildren<FactSeizure>(true))
                    {
                        AddSceneArrayReaders(s, seizure, FactLinkSource.FactSeizure, $"Seizes goods: {seizure.name}", "_facts");
                        AddSceneSetter(s, seizure, FactLinkSource.FactSeizure, $"Seizure done: {seizure.name}", "_doneFact");
                    }
                    foreach (var readable in root.GetComponentsInChildren<ReadableObject>(true))
                    {
                        using var pages = new SerializedObject(readable);
                        for (int p = 0; p < pages.FindProperty("_pages").arraySize; p++)
                        {
                            if (pages.FindProperty($"_pages.Array.data[{p}].topic").objectReferenceValue is DialogueNode page) s.ReadablePages.Add(page);
                            AddSceneArrayReaders(s, readable, FactLinkSource.FactRemovedObject, $"Page to read: {readable.name}", $"_pages.Array.data[{p}].onlyIf");
                        }
                    }
                    foreach (var shift in root.GetComponentsInChildren<WorkShift>(true))
                        AddSceneSetter(s, shift, FactLinkSource.WorldFactTrigger, $"Work done: {shift.name}", "_doneFact");
                    foreach (var snare in root.GetComponentsInChildren<SnareCheck>(true))
                        AddSceneSetter(s, snare, FactLinkSource.WorldFactTrigger, $"Snare checked: {snare.name}", "_checkedFact");
                    foreach (var stock in root.GetComponentsInChildren<FactStock>(true))
                    {
                        AddSceneArrayReaders(s, stock, FactLinkSource.FactStock, $"Stocks items: {stock.name}", "_facts");
                        AddSceneSetter(s, stock, FactLinkSource.FactStock, $"Stock added: {stock.name}", "_doneFact");
                    }
                    foreach (var ownership in root.GetComponentsInChildren<Ownership>(true))
                    {
                        AddSceneArrayReaders(s, ownership, FactLinkSource.OwnershipWhile, $"Legal while: {ownership.name}", "_legalWhile");
                        AddSceneArrayReaders(s, ownership, FactLinkSource.OwnershipUntil, $"Legal until: {ownership.name}", "_legalUntil");
                    }
                    foreach (var area in root.GetComponentsInChildren<RestrictedArea>(true))
                    {
                        AddSceneArrayReaders(s, area, FactLinkSource.AreaLegalWhile, $"Area legal while: {area.name}", "_legalWhile");
                        AddSceneArrayReaders(s, area, FactLinkSource.AreaLegalUntil, $"Area legal until: {area.name}", "_legalUntil");
                    }
                    AddPocketsAndDoorKeys(s, root, root.scene.path);
                }
            CollectPrefabs(s);
            CollectClosedScenes(s, loadedScenePaths);

            s.EventsManagerQuests = ReadQuestList<QuestEventsManager>(QUEST_EVENTS_PREFAB_PATH, "_quests");
            s.QuestLogQuests = ReadQuestList<QuestLogUI>(QUEST_LOG_PREFAB_PATH, "_allQuests");
            AddPrefabSetter<CookingUI>(s, COOKING_UI_PREFAB_PATH, "_mealDiscoveredFact", FactLinkSource.CookingDiscovery,
                "Cooking: first meal discovered by experimenting (CookingUI)");
            AddStorySequenceSetters(s);
            AddArenaFightSetters(s);
            AddOriginSetters(s);
            return s;
        }

        // ArrivalSequenceSO.completedFact: set by ArrivalSequence when event-001 ends or is dev-skipped. Owner = the data asset.
        private static void AddStorySequenceSetters(IndexSources s)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(ArrivalSequenceSO)))
            {
                var data = AssetDatabase.LoadAssetAtPath<ArrivalSequenceSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.completedFact == null) continue;
                s.AssetFactSetters.Add(new FactLink
                {
                    Fact = data.completedFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.StorySequence,
                    Owner = data, Label = $"Story sequence ends: {data.name}"
                });
            }
        }

        // ArenaFightSO.wonFact / signedUpFact: set by the scene's ArenaMatch on the win / while signed up. Owner = the fight asset.
        private static void AddArenaFightSetters(IndexSources s)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(ArenaFightSO)))
            {
                var fight = AssetDatabase.LoadAssetAtPath<ArenaFightSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (fight == null) continue;
                string who = fight.fighter != null ? fight.fighter.name : fight.name;
                if (fight.wonFact != null)
                    s.AssetFactSetters.Add(new FactLink
                    {
                        Fact = fight.wonFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.ArenaFight,
                        Owner = fight, Label = $"Arena: {who} knocked out in the pit ({fight.name})"
                    });
                if (fight.signedUpFact != null)
                    s.AssetFactSetters.Add(new FactLink
                    {
                        Fact = fight.signedUpFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.ArenaFight,
                        Owner = fight, Label = $"Arena: signed up to fight {who} ({fight.name})"
                    });
            }
        }

        // OriginSO.originFact: set by PlayerSaveAdapter.ApplyOrigin on the new-game boot. Owner = the origin asset.
        private static void AddOriginSetters(IndexSources s)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(OriginSO)))
            {
                var origin = AssetDatabase.LoadAssetAtPath<OriginSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (origin == null || origin.originFact == null) continue;
                s.AssetFactSetters.Add(new FactLink
                {
                    Fact = origin.originFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.Origin,
                    Owner = origin, Label = $"New game as {origin.displayName} ({origin.name})"
                });
            }
        }

        // A WorldFact field on a UI / system prefab component (e.g. CookingUI._mealDiscoveredFact). Owner = the prefab asset.
        private static void AddPrefabSetter<T>(IndexSources s, string prefabPath, string factField, FactLinkSource source,
            string label) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var component = prefab != null ? prefab.GetComponentInChildren<T>(true) : null;
            if (component == null)
            {
                if (s_warnedPrefabs.Add(prefabPath))
                    GameLog.Warn(TAG, $"{typeof(T).Name} not found at '{prefabPath}' — its fact setter isn't indexed");
                return;
            }
            using var so = new SerializedObject(component);
            if (so.FindProperty(factField)?.objectReferenceValue is WorldFact fact)
                s.AssetFactSetters.Add(new FactLink
                {
                    Fact = fact, Kind = FactLinkKind.Setter, Source = source, Owner = prefab, Label = label
                });
        }

        // V26 inputs under a root (scene root or prefab asset): pickpocket entries and keys to doors NPCs cross.
        private static void AddPocketsAndDoorKeys(IndexSources s, GameObject root, string path)
        {
            foreach (var pockets in root.GetComponentsInChildren<PickpocketPockets>(true))
            {
                NPCEntity entity = pockets.TryGetComponent(out PersistentID pid) ? pid.Entity as NPCEntity : null;
                string npc = entity != null ? QuestReferenceIndex.NpcDisplayName(entity) : pockets.gameObject.name;
                var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(pockets);
                UnityEngine.Object sourceKey = original != null ? original : pockets;
                foreach (var entry in pockets.Items)
                    if (entry.item != null)
                        s.Pockets.Add(new PocketBinding
                        {
                            NpcLabel = npc, Npc = entity, Owner = pockets, Item = entry.item, ScenePath = path,
                            IsPrefab = path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase), SourceKey = sourceKey
                        });
            }
            foreach (var link in root.GetComponentsInChildren<DoorNavLink>(true))
            {
                if (!link.TryGetComponent(out Lockable lockable) || lockable.KeyItem == null) continue;
                s.NpcDoorKeys.Add(new NpcDoorKey
                {
                    Key = lockable.KeyItem, DoorLabel = link.name // same door in a prefab and its scene instance: one label
                });
            }
        }

        // ContainerPutFact._items: each good feeds the component's fact (V26 "quest item" when a quest part reads it).
        private static void AddPutGoods(IndexSources s, ContainerPutFact setter)
        {
            using var so = new SerializedObject(setter);
            if (!(so.FindProperty("_fact")?.objectReferenceValue is WorldFact fact)) return;
            var items = so.FindProperty("_items");
            if (items == null || !items.isArray) return;
            for (int i = 0; i < items.arraySize; i++)
                if (items.GetArrayElementAtIndex(i).FindPropertyRelative("item")?.objectReferenceValue is ItemSO item)
                    s.ItemPuts.Add(new ItemFactFeed { Item = item, Fact = fact, Label = $"Container put: {setter.name}" });
        }

        private static void AddSceneSetter(IndexSources s, Component setter, FactLinkSource source, string label,
            string factField = "_fact")
        {
            using var serialized = new SerializedObject(setter);
            var fact = serialized.FindProperty(factField)?.objectReferenceValue as WorldFact;
            if (fact != null) s.SceneFactSetters.Add(new FactLink
            {
                Fact = fact, Kind = FactLinkKind.Setter, Source = source,
                Owner = setter, ScenePath = setter.gameObject.scene.path, Label = label
            });
        }

        private static void AddSceneReader(IndexSources s, Component reader, FactLinkSource source, string label,
            string factField = "_fact")
        {
            using var serialized = new SerializedObject(reader);
            var fact = serialized.FindProperty(factField)?.objectReferenceValue as Fact;
            if (fact != null) s.SceneFactReaders.Add(new FactLink
            {
                Fact = fact, Kind = FactLinkKind.Reader, Source = source,
                Owner = reader, ScenePath = reader.gameObject.scene.path, Label = label
            });
        }

        // Every fact in an array field (FactRemovedObject._anyOfFacts, FactSeizure._facts) is a reader.
        private static void AddSceneArrayReaders(IndexSources s, Component reader, FactLinkSource source, string label,
            string arrayField)
        {
            using var serialized = new SerializedObject(reader);
            var array = serialized.FindProperty(arrayField);
            if (array == null || !array.isArray) return;
            for (int i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue is Fact fact)
                    s.SceneFactReaders.Add(new FactLink
                    {
                        Fact = fact, Kind = FactLinkKind.Reader, Source = source,
                        Owner = reader, ScenePath = reader.gameObject.scene.path, Label = label
                    });
        }

        /// <summary>Reads PersistentID._killedFact (private) — shared with the window's context menu.</summary>
        public static KilledFact ReadKilledFact(PersistentID pid)
        {
            if (pid == null) return null;
            using var so = new SerializedObject(pid);
            return so.FindProperty("_killedFact")?.objectReferenceValue as KilledFact;
        }

        private static T[] LoadAll<T>(string filter) where T : UnityEngine.Object
        {
            var result = new List<T>();
            var seen = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets(filter))
            {
                if (!seen.Add(guid)) continue;
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            return result.ToArray();
        }

        private static HashSet<string> CollectLoadedScenes(List<KilledFactBinding> bindings)
        {
            var paths = new HashSet<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                if (!string.IsNullOrEmpty(scene.path)) paths.Add(scene.path);
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var pid in root.GetComponentsInChildren<PersistentID>(true))
                    {
                        bindings.Add(new KilledFactBinding
                        {
                            Fact = ReadKilledFact(pid),
                            Entity = pid.Entity,
                            GameObject = pid.gameObject,
                            Component = pid,
                            ScenePath = scene.path,
                            IsPrefab = false
                        });
                    }
                }
            }
            return paths;
        }

        private static void CollectPrefabs(IndexSources s)
        {
            var bindings = s.KilledBindings;
            if (!AssetDatabase.IsValidFolder(PREFABS_FOLDER)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PREFABS_FOLDER }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                AddPocketsAndDoorKeys(s, prefab, path);
                foreach (var pid in prefab.GetComponentsInChildren<PersistentID>(true))
                {
                    var fact = ReadKilledFact(pid);
                    if (fact == null) continue; // unbound prefab templates are normal (scene instances override)
                    bindings.Add(new KilledFactBinding
                    {
                        Fact = fact,
                        Entity = pid.Entity,
                        GameObject = pid.gameObject,
                        Component = pid,
                        ScenePath = path,
                        IsPrefab = true
                    });
                }
            }
        }

        private static void CollectClosedScenes(IndexSources s, HashSet<string> loadedScenePaths)
        {
            if (!AssetDatabase.IsValidFolder(SCENES_FOLDER)) return;

            // Scene components whose fact field (factField) is a WorldFact setter.
            var setterScripts = new Dictionary<string, (FactLinkSource source, string label, string factField)>();
            string takeScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/ContainerTakeFact.cs");
            string triggerScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/WorldFactTrigger.cs");
            string latchScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/DoorLatch.cs");
            if (!string.IsNullOrEmpty(takeScriptGuid)) setterScripts[takeScriptGuid] = (FactLinkSource.ContainerTake, "Container take", "_fact");
            string openScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/ContainerOpenFact.cs");
            if (!string.IsNullOrEmpty(openScriptGuid)) setterScripts[openScriptGuid] = (FactLinkSource.ContainerOpen, "Container open", "_fact");
            string putScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/ContainerPutFact.cs");
            if (!string.IsNullOrEmpty(putScriptGuid)) setterScripts[putScriptGuid] = (FactLinkSource.ContainerPut, "Container put", "_fact");
            if (!string.IsNullOrEmpty(triggerScriptGuid)) setterScripts[triggerScriptGuid] = (FactLinkSource.WorldFactTrigger, "Fact trigger", "_fact");
            if (!string.IsNullOrEmpty(latchScriptGuid)) setterScripts[latchScriptGuid] = (FactLinkSource.DoorLatch, "Door latch", "_unlatchedFact");
            string seizureScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/FactSeizure.cs");
            if (!string.IsNullOrEmpty(seizureScriptGuid)) setterScripts[seizureScriptGuid] = (FactLinkSource.FactSeizure, "Seizure done", "_doneFact");
            string stockScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/FactStock.cs");
            if (!string.IsNullOrEmpty(stockScriptGuid)) setterScripts[stockScriptGuid] = (FactLinkSource.FactStock, "Stock added", "_doneFact");
            string shiftScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/WorkShift.cs");
            if (!string.IsNullOrEmpty(shiftScriptGuid)) setterScripts[shiftScriptGuid] = (FactLinkSource.WorldFactTrigger, "Work done", "_doneFact");
            string snareScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/SnareCheck.cs");
            if (!string.IsNullOrEmpty(snareScriptGuid)) setterScripts[snareScriptGuid] = (FactLinkSource.WorldFactTrigger, "Snare checked", "_checkedFact");
            string arenaScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/Arena/ArenaMatch.cs");
            if (!string.IsNullOrEmpty(arenaScriptGuid)) setterScripts[arenaScriptGuid] = (FactLinkSource.ArenaFight, "Arena: any win", "_anyWinFact");
            string saveScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/Core/Save/SaveSystem.cs");
            if (!string.IsNullOrEmpty(saveScriptGuid)) setterScripts[saveScriptGuid] = (FactLinkSource.Origin, HAD_BELONGINGS_LABEL, "_hadBelongingsFact");
            var worldByGuid = s.AllFacts.OfType<WorldFact>().ToDictionary(
                fact => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fact)));
            // Scene components whose _fact (any Fact) is read: FactRemovedObject.
            string removerScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/FactRemovedObject.cs");
            string ownershipScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/Ownership.cs");
            string areaScriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/World/RestrictedArea.cs");
            var factByGuid = new Dictionary<string, Fact>();
            foreach (var fact in s.AllFacts)
            {
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fact));
                if (!string.IsNullOrEmpty(guid)) factByGuid[guid] = fact;
            }

            var killedByGuid = new Dictionary<string, KilledFact>();
            foreach (var fact in s.AllFacts.OfType<KilledFact>())
            {
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fact));
                if (!string.IsNullOrEmpty(guid)) killedByGuid[guid] = fact;
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { SCENES_FOLDER }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (loadedScenePaths.Contains(path)) continue;
                try
                {
                    string text = File.ReadAllText(path);
                    string killedScanText = text; // minus reader blocks (FactRemovedObject, FactSeizure, FactStock, Ownership, RestrictedArea): a KilledFact read there is not a setter
                    // Only the fact field on this component is a setter; unrelated scene fact references are readers.
                    foreach (Match block in Regex.Matches(text, @"(?ms)^--- !u!114 .*?(?=^---|\z)"))
                    {
                        var script = Regex.Match(block.Value, @"m_Script: \{fileID: \d+, guid: ([0-9a-f]{32}),");
                        if (!script.Success) continue;
                        if (!string.IsNullOrEmpty(removerScriptGuid) && script.Groups[1].Value == removerScriptGuid)
                        {
                            var readGuids = FactGuidsInArray(block.Value, "_anyOfFacts");
                            string readGuid = FactGuidInBlock(block.Value, "_fact");
                            if (readGuid != null) readGuids.Insert(0, readGuid);
                            foreach (string guidRead in readGuids)
                                if (factByGuid.TryGetValue(guidRead, out var readFact))
                                    s.SceneFactReaders.Add(new FactLink
                                    {
                                        Fact = readFact, Kind = FactLinkKind.Reader, Source = FactLinkSource.FactRemovedObject,
                                        ScenePath = path, Label = $"{(block.Value.Contains("_shownWhileTrue: 1") ? "Shows" : "Removes")} object in {Path.GetFileNameWithoutExtension(path)}"
                                    });
                            killedScanText = killedScanText.Replace(block.Value, string.Empty);
                            continue;
                        }
                        bool isSeizure = !string.IsNullOrEmpty(seizureScriptGuid) && script.Groups[1].Value == seizureScriptGuid;
                        bool isStock = !string.IsNullOrEmpty(stockScriptGuid) && script.Groups[1].Value == stockScriptGuid;
                        if (isSeizure || isStock)
                        {
                            // Trigger facts are read (a KilledFact there is not a setter); the done fact is the setter below.
                            foreach (string guidRead in FactGuidsInArray(block.Value, "_facts"))
                                if (factByGuid.TryGetValue(guidRead, out var readFact))
                                    s.SceneFactReaders.Add(new FactLink
                                    {
                                        Fact = readFact, Kind = FactLinkKind.Reader,
                                        Source = isSeizure ? FactLinkSource.FactSeizure : FactLinkSource.FactStock,
                                        ScenePath = path,
                                        Label = $"{(isSeizure ? "Seizes goods" : "Stocks items")} in {Path.GetFileNameWithoutExtension(path)}"
                                    });
                            killedScanText = killedScanText.Replace(block.Value, string.Empty);
                        }
                        bool isOwnership = !string.IsNullOrEmpty(ownershipScriptGuid) && script.Groups[1].Value == ownershipScriptGuid;
                        bool isArea = !string.IsNullOrEmpty(areaScriptGuid) && script.Groups[1].Value == areaScriptGuid;
                        if (isOwnership || isArea)
                        {
                            // Legal-window facts are read (a KilledFact there is not a setter).
                            foreach (var (field, source, what) in isOwnership
                                         ? new[]
                                         {
                                             ("_legalWhile", FactLinkSource.OwnershipWhile, "Legal while"),
                                             ("_legalUntil", FactLinkSource.OwnershipUntil, "Legal until")
                                         }
                                         : new[]
                                         {
                                             ("_legalWhile", FactLinkSource.AreaLegalWhile, "Area legal while"),
                                             ("_legalUntil", FactLinkSource.AreaLegalUntil, "Area legal until")
                                         })
                                foreach (string guidRead in FactGuidsInArray(block.Value, field))
                                    if (factByGuid.TryGetValue(guidRead, out var readFact))
                                        s.SceneFactReaders.Add(new FactLink
                                        {
                                            Fact = readFact, Kind = FactLinkKind.Reader, Source = source,
                                            ScenePath = path, Label = $"{what} in {Path.GetFileNameWithoutExtension(path)}"
                                        });
                            killedScanText = killedScanText.Replace(block.Value, string.Empty);
                            continue;
                        }
                        if (!setterScripts.TryGetValue(script.Groups[1].Value, out var setter)) continue;
                        string factGuid = FactGuidInBlock(block.Value, setter.factField);
                        if (factGuid != null && worldByGuid.TryGetValue(factGuid, out var worldFact))
                            s.SceneFactSetters.Add(new FactLink
                            {
                                Fact = worldFact, Kind = FactLinkKind.Setter, Source = setter.source,
                                ScenePath = path, Label = $"{setter.label} in {Path.GetFileNameWithoutExtension(path)}"
                            });
                    }
                    var found = new HashSet<KilledFact>();
                    foreach (Match m in GuidRegex.Matches(killedScanText))
                    {
                        if (killedByGuid.TryGetValue(m.Groups[1].Value, out var fact) && found.Add(fact))
                            s.ClosedSceneRefs.Add((fact, path));
                    }
                }
                catch (Exception e)
                {
                    GameLog.Warn(TAG, $"Could not scan closed scene '{path}': {e.Message}");
                }
            }
        }

        /// <summary>
        /// Pure: the asset GUIDs listed in a serialized array field (<c>field:</c> then <c>- {fileID: …, guid: …}</c>
        /// lines) of one scene YAML component block. Prefab-instance overrides are not read.
        /// </summary>
        public static List<string> FactGuidsInArray(string block, string arrayField)
        {
            var guids = new List<string>();
            if (string.IsNullOrEmpty(block) || string.IsNullOrEmpty(arrayField)) return guids;
            var header = Regex.Match(block, $@"(?m)^([ \t]*){Regex.Escape(arrayField)}:[ \t]*\r?$");
            if (!header.Success) return guids;
            string indent = header.Groups[1].Value;
            string rest = block.Substring(header.Index + header.Length);
            foreach (string raw in rest.Split('\n'))
            {
                string text = raw.TrimEnd('\r');
                if (text.Length == 0) continue;
                var item = Regex.Match(text, $@"^{Regex.Escape(indent)}- \{{fileID: -?\d+(?:, guid: ([0-9a-f]{{32}}))?");
                if (!item.Success) break;
                if (item.Groups[1].Success) guids.Add(item.Groups[1].Value);
            }
            return guids;
        }

        /// <summary>
        /// Pure: the asset GUID referenced by the serialized field <paramref name="factField"/> in one scene YAML
        /// component block, or null. The field name is matched whole (<c>_fact</c> never matches <c>_unlatchedFact</c>).
        /// </summary>
        public static string FactGuidInBlock(string block, string factField)
        {
            if (string.IsNullOrEmpty(block) || string.IsNullOrEmpty(factField)) return null;
            var match = Regex.Match(block, $@"(?m)^\s*{Regex.Escape(factField)}: \{{fileID: \d+, guid: ([0-9a-f]{{32}}),");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static HashSet<QuestSO> ReadQuestList<T>(string prefabPath, string propertyName) where T : Component
        {
            var set = new HashSet<QuestSO>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var component = prefab != null ? prefab.GetComponentInChildren<T>(true) : null;
            if (component == null)
            {
                if (s_warnedPrefabs.Add(prefabPath))
                    GameLog.Warn(TAG, $"{typeof(T).Name} not found at '{prefabPath}' — registration checks will report every quest as missing");
                return set;
            }

            using var so = new SerializedObject(component);
            var prop = so.FindProperty(propertyName);
            if (prop == null || !prop.isArray) return set;
            for (int i = 0; i < prop.arraySize; i++)
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue is QuestSO quest)
                    set.Add(quest);
            return set;
        }
    }
}
