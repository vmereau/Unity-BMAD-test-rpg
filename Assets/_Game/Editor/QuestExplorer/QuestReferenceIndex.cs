using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using _Game.ScriptableObjects.Entities;
using Game.Core;
using Game.Crafting;
using Game.Dialogue;
using Game.NPC;
using Game.Progression;
using Game.Quest;
using UnityEngine;

namespace Game.Editor.QuestExplorer
{
    /// <summary>
    /// UI-agnostic reverse index: every <see cref="Fact"/> → its setters and readers, dialogue node →
    /// owning NPC + memory, NPC → scene objects, quest → registration and targeting QuestFacts,
    /// memory → gated choices, quest → involved memories.
    /// Pure C# over <see cref="IndexSources"/> — no AssetDatabase, no SerializedObject — so tests and a
    /// future graph view can reuse it.
    /// </summary>
    public sealed class QuestReferenceIndex
    {
        private static readonly IReadOnlyList<FactLink> NoLinks = new FactLink[0];
        private static readonly IReadOnlyList<QuestFact> NoQuestFacts = new QuestFact[0];
        private static readonly IReadOnlyList<GameObject> NoObjects = new GameObject[0];
        private static readonly IReadOnlyList<MemoryGateLink> NoGates = new MemoryGateLink[0];
        private static readonly IReadOnlyList<InvolvedMemory> NoMemories = new InvolvedMemory[0];

        private readonly Dictionary<Fact, List<FactLink>> _setters = new Dictionary<Fact, List<FactLink>>();
        private readonly Dictionary<Fact, List<FactLink>> _readers = new Dictionary<Fact, List<FactLink>>();
        private readonly HashSet<DialogueNode> _readableNodes = new HashSet<DialogueNode>(); // dialogue of a ReadableObject's pages
        private readonly Dictionary<DialogueNode, (NPCEntity npc, NPCMemoryEntrySO memory)> _dialogueOwners =
            new Dictionary<DialogueNode, (NPCEntity npc, NPCMemoryEntrySO memory)>();
        private readonly Dictionary<NPCMemoryEntrySO, NPCEntity> _memoryOwners = new Dictionary<NPCMemoryEntrySO, NPCEntity>();
        private readonly Dictionary<Entity, List<GameObject>> _sceneObjectsByEntity = new Dictionary<Entity, List<GameObject>>();
        private readonly Dictionary<QuestSO, List<QuestFact>> _questFactsByQuest = new Dictionary<QuestSO, List<QuestFact>>();
        private readonly Dictionary<NPCMemoryEntrySO, List<MemoryGateLink>> _gatesByMemory = new Dictionary<NPCMemoryEntrySO, List<MemoryGateLink>>();
        private readonly HashSet<NPCMemoryEntrySO> _ownedMemories = new HashSet<NPCMemoryEntrySO>();
        private readonly Dictionary<QuestSO, List<InvolvedMemory>> _involvedCache = new Dictionary<QuestSO, List<InvolvedMemory>>();
        private readonly HashSet<QuestSO> _eventsManagerQuests;
        private readonly HashSet<QuestSO> _questLogQuests;
        private readonly List<QuestSO> _quests;
        private readonly List<Fact> _allFacts;
        private readonly List<NPCMemoryEntrySO> _allMemories = new List<NPCMemoryEntrySO>();
        private readonly List<PocketBinding> _pockets = new List<PocketBinding>();
        private readonly Dictionary<Game.Inventory.ItemSO, List<string>> _doorKeys = new Dictionary<Game.Inventory.ItemSO, List<string>>();
        private readonly Dictionary<Game.Inventory.ItemSO, List<ItemFactFeed>> _itemFeeds = new Dictionary<Game.Inventory.ItemSO, List<ItemFactFeed>>();
        private readonly List<FactionActBinding> _factionActs = new List<FactionActBinding>();
        private readonly Game.Factions.FactionCatalogSO _factionCatalog;

        public IReadOnlyList<QuestSO> Quests => _quests;
        public IReadOnlyList<Fact> AllFacts => _allFacts;
        /// <summary>Every memory asset plus every memory listed on an NPC, ordered by name.</summary>
        public IReadOnlyList<NPCMemoryEntrySO> AllMemories => _allMemories;
        /// <summary>Every <c>PickpocketPockets</c> entry found (loaded scenes + prefabs), for V26.</summary>
        public IReadOnlyList<PocketBinding> Pockets => _pockets;
        /// <summary>Every faction act on a dialogue choice (teaching choices excluded) or a reward, for V28.</summary>
        public IReadOnlyList<FactionActBinding> FactionActs => _factionActs;
        /// <summary>The faction catalog found by the collector, or null.</summary>
        public Game.Factions.FactionCatalogSO FactionCatalog => _factionCatalog;
        /// <summary>Every NPC asset found by the collector (V30: service faction).</summary>
        public IReadOnlyList<NPCEntity> Npcs => _npcs;
        private readonly List<NPCEntity> _npcs;

        private QuestReferenceIndex(IndexSources s)
        {
            _quests = NonNull(s.Quests);
            _npcs = NonNull(s.Npcs);
            _allFacts = NonNull(s.AllFacts);
            _eventsManagerQuests = s.EventsManagerQuests ?? new HashSet<QuestSO>();
            _questLogQuests = s.QuestLogQuests ?? new HashSet<QuestSO>();
            _factionCatalog = s.FactionCatalog;
        }

        public static QuestReferenceIndex Build(IndexSources s)
        {
            var index = new QuestReferenceIndex(s);
            index.MapDialogueOwnership(s.Npcs);
            index.MapReadablePages(s.ReadablePages);
            index.MapDialogueSetters(s.DialogueNodes);
            index.MapMemoryGates(s.DialogueNodes);
            index.MapKilledSetters(s.KilledBindings, s.ClosedSceneRefs);
            index.MapRecipeSetters(s.Recipes);
            index.MapComputedFactSetters(s.AllFacts, s.Recipes);
            index.MapRewardActs(s.Rewards);
            index.MapFactionFactSetters();
            if (s.AssetFactSetters != null)
                foreach (var link in s.AssetFactSetters)
                    if (link != null && link.Fact != null) AddLink(index._setters, link);
            if (s.SceneFactSetters != null)
                foreach (var link in s.SceneFactSetters)
                    if (link != null && link.Fact != null) AddLink(index._setters, link);
            if (s.SceneFactReaders != null)
                foreach (var link in s.SceneFactReaders)
                    if (link != null && link.Fact != null) AddLink(index._readers, link);
            index.MapQuestReaders();
            index.MapMemoryReaders(s.Memories);
            index.MapRewardReaders(s.Rewards);
            index.MapQuestFacts(s.QuestFacts);
            index.MapPockets(s);
            return index;
        }

        // ── Queries ───────────────────────────────────────────────────────────

        public IReadOnlyList<FactLink> GetSetters(Fact fact) =>
            fact != null && _setters.TryGetValue(fact, out var list) ? list : NoLinks;

        public IReadOnlyList<FactLink> GetReaders(Fact fact) =>
            fact != null && _readers.TryGetValue(fact, out var list) ? list : NoLinks;

        /// <summary>Doors NPCs cross that this item unlocks (labels), empty when none.</summary>
        public IReadOnlyList<string> GetNpcDoorsOpenedBy(Game.Inventory.ItemSO item) =>
            item != null && _doorKeys.TryGetValue(item, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>
        /// Facts this item feeds that a quest part (not a note) reads: dialogue choices that take it
        /// (<c>ChoiceOption.requiredItem</c> → its dialogueFact / extraFacts) and <c>ContainerPutFact</c> goods.
        /// </summary>
        public IReadOnlyList<ItemFactFeed> GetQuestFeeds(Game.Inventory.ItemSO item) =>
            item != null && _itemFeeds.TryGetValue(item, out var list) ? list : (IReadOnlyList<ItemFactFeed>)Array.Empty<ItemFactFeed>();

        /// <summary>True when a quest part other than a note reads the fact.</summary>
        public bool IsReadByQuestProgress(Fact fact) =>
            GetReaders(fact).Any(l => l.Source == FactLinkSource.QuestPart && l.Location?.Slot != QuestPartSlot.Note);

        /// <summary>Every <c>NpcLacksItemFact</c> asset for this NPC + item (empty when either is null).</summary>
        public IEnumerable<NpcLacksItemFact> GetLacksFacts(NPCEntity npc, Game.Inventory.ItemSO item)
        {
            if (npc == null || item == null) yield break;
            foreach (var fact in _allFacts)
                if (fact is NpcLacksItemFact lacks && lacks.Npc == npc && lacks.Item == item) yield return lacks;
        }

        /// <summary>True when a quest note reads the fact.</summary>
        public bool IsReadByQuestNote(Fact fact) =>
            GetReaders(fact).Any(l => l.Source == FactLinkSource.QuestPart && l.Location?.Slot == QuestPartSlot.Note);

        public IEnumerable<(QuestPartLocation loc, QuestPart part)> GetParts(QuestSO quest) => EnumerateParts(quest);

        public bool IsInEventsManager(QuestSO quest) => quest != null && _eventsManagerQuests.Contains(quest);

        public bool IsInQuestLog(QuestSO quest) => quest != null && _questLogQuests.Contains(quest);

        public IReadOnlyList<QuestFact> GetQuestFactsTargeting(QuestSO quest) =>
            quest != null && _questFactsByQuest.TryGetValue(quest, out var list) ? list : NoQuestFacts;

        public (NPCEntity npc, NPCMemoryEntrySO memory)? GetDialogueOwner(DialogueNode node) =>
            node != null && _dialogueOwners.TryGetValue(node, out var owner) ? owner : ((NPCEntity, NPCMemoryEntrySO)?)null;

        public NPCEntity GetMemoryOwner(NPCMemoryEntrySO memory) =>
            memory != null && _memoryOwners.TryGetValue(memory, out var npc) ? npc : null;

        /// <summary>Live scene GameObjects whose PersistentID entity is this NPC (prefab bindings excluded).</summary>
        public IReadOnlyList<GameObject> GetSceneObjectsForNpc(NPCEntity npc) =>
            npc != null && _sceneObjectsByEntity.TryGetValue(npc, out var list) ? list : NoObjects;

        /// <summary>Choice options whose requiredMemory is this memory.</summary>
        public IReadOnlyList<MemoryGateLink> GetGates(NPCMemoryEntrySO memory) =>
            memory != null && _gatesByMemory.TryGetValue(memory, out var list) ? list : NoGates;

        /// <summary>True when the memory is listed in any <c>NPCEntity.memories</c>.</summary>
        public bool IsOwnedByNpc(NPCMemoryEntrySO memory) => memory != null && _ownedMemories.Contains(memory);

        /// <summary>
        /// Memories whose conditions read one of the quest's part facts (or a QuestFact targeting the quest),
        /// or whose start dialogue chain sets one of the quest's part facts. Not transitive. Ordered by NPC
        /// display name (no NPC last), then memory name.
        /// </summary>
        public IReadOnlyList<InvolvedMemory> GetInvolvedMemories(QuestSO quest)
        {
            if (quest == null) return NoMemories;
            if (_involvedCache.TryGetValue(quest, out var cached)) return cached;

            var byMemory = new Dictionary<NPCMemoryEntrySO, InvolvedMemory>();
            void Involve(NPCMemoryEntrySO memory, MemoryInvolvement reason, string label)
            {
                if (memory == null) return;
                if (!byMemory.TryGetValue(memory, out var im))
                    byMemory[memory] = im = new InvolvedMemory { Memory = memory, Npc = GetMemoryOwner(memory) };
                im.Reasons |= reason;
                if (!im.ReasonLabels.Contains(label)) im.ReasonLabels.Add(label);
            }

            void InvolveReaders(Fact fact, string target)
            {
                foreach (var link in GetReaders(fact))
                {
                    if (link.Source == FactLinkSource.MemoryUnlock)
                        Involve(link.Memory, MemoryInvolvement.ReadsQuestFact, $"reads {target}");
                    else if (link.Source == FactLinkSource.MemoryInvalidation)
                        Involve(link.Memory, MemoryInvolvement.ReadsQuestFact, $"invalidated by {target}");
                }
            }

            foreach (var (loc, part) in EnumerateParts(quest))
            {
                if (part.fact == null) continue;
                // (a) conditions reading the part fact
                InvolveReaders(part.fact, loc.ToString());
                // (b) start dialogue chains setting the part fact
                foreach (var link in GetSetters(part.fact))
                {
                    if (link.Memory == null) continue;
                    if (link.Source != FactLinkSource.StartDialogueNode && link.Source != FactLinkSource.ChoiceOption) continue;
                    Involve(link.Memory, MemoryInvolvement.SetsQuestFact, $"dialogue sets {loc}");
                }
            }
            // (a) conditions reading a QuestFact that targets the quest
            foreach (var qf in GetQuestFactsTargeting(quest))
                InvolveReaders(qf, $"→ {QuestFactStateLabel(qf)}");

            var result = byMemory.Values
                .OrderBy(im => im.Npc == null ? 1 : 0)
                .ThenBy(im => NpcDisplayName(im.Npc), StringComparer.Ordinal)
                .ThenBy(im => im.Memory.name, StringComparer.Ordinal)
                .ToList();
            _involvedCache[quest] = result;
            return result;
        }

        /// <summary>
        /// Mirrors NPCMemoryEntrySO.IsActive and NPCMemoryComponent's dialogue-played skip.
        /// Null conditions are skipped, like TopicUnlockEvaluator.
        /// </summary>
        public static MemoryLiveState EvaluateMemory(NPCMemoryEntrySO memory, Func<Fact, bool> getFact,
            Func<DialogueFact, bool> isDialoguePlayed)
        {
            if (memory == null || getFact == null) return MemoryLiveState.Locked;

            if (memory.invalidationConditions != null)
                foreach (var fact in memory.invalidationConditions)
                    if (fact != null && getFact(fact)) return MemoryLiveState.Invalidated;

            if (memory.unlockConditions != null)
                foreach (var fact in memory.unlockConditions)
                    if (fact != null && !getFact(fact)) return MemoryLiveState.Locked;

            var startFact = memory.effects?.startdialog?.dialogueFact;
            return startFact != null && isDialoguePlayed != null && isDialoguePlayed(startFact)
                ? MemoryLiveState.ActiveDialoguePlayed
                : MemoryLiveState.Active;
        }

        /// <summary>All parts in display order: start, steps/parts, completed, failed, notes.</summary>
        public static IEnumerable<(QuestPartLocation loc, QuestPart part)> EnumerateParts(QuestSO quest)
        {
            if (quest == null) yield break;
            yield return (QuestPartLocation.Start, quest.startPart);
            if (quest.steps != null)
            {
                for (int i = 0; i < quest.steps.Count; i++)
                {
                    var parts = quest.steps[i].parts;
                    if (parts == null) continue;
                    for (int j = 0; j < parts.Count; j++)
                        yield return (QuestPartLocation.StepPart(i, j), parts[j]);
                }
            }
            if (quest.completedParts != null)
                for (int j = 0; j < quest.completedParts.Count; j++)
                    yield return (QuestPartLocation.Completed(j), quest.completedParts[j]);
            if (quest.failedParts != null)
                for (int j = 0; j < quest.failedParts.Count; j++)
                    yield return (QuestPartLocation.Failed(j), quest.failedParts[j]);
            if (quest.notes != null)
                for (int j = 0; j < quest.notes.Count; j++)
                    yield return (QuestPartLocation.Note(j), quest.notes[j]);
        }

        /// <summary>True for dialogue the player reads on a <c>ReadableObject</c> in the scene.</summary>
        public bool IsReadInWorld(DialogueNode node) => node != null && _readableNodes.Contains(node);

        public static string NpcDisplayName(NPCEntity npc)
        {
            if (npc == null) return "(no NPC)";
            return string.IsNullOrEmpty(npc.entityName) ? npc.name : npc.entityName;
        }

        public static string SceneName(string path) =>
            string.IsNullOrEmpty(path) ? "?" : Path.GetFileNameWithoutExtension(path);

        // ── Build steps ───────────────────────────────────────────────────────

        private void MapDialogueOwnership(NPCEntity[] npcs)
        {
            if (npcs == null) return;
            var stack = new Stack<DialogueNode>();
            var visited = new HashSet<DialogueNode>();
            foreach (var npc in npcs)
            {
                if (npc == null || npc.memories == null) continue;
                foreach (var memory in npc.memories)
                {
                    if (memory == null) continue;
                    _ownedMemories.Add(memory);
                    if (!_memoryOwners.ContainsKey(memory)) _memoryOwners[memory] = npc;

                    var root = memory.effects?.startdialog;
                    if (root == null) continue;

                    // Iterative DFS — dialogue graphs can contain cycles. First owner wins.
                    visited.Clear();
                    stack.Clear();
                    stack.Push(root);
                    while (stack.Count > 0)
                    {
                        var node = stack.Pop();
                        if (node == null || !visited.Add(node)) continue;
                        if (!_dialogueOwners.ContainsKey(node)) _dialogueOwners[node] = (npc, memory);
                        foreach (var next in Successors(node)) stack.Push(next);
                    }
                }
            }
        }

        private void MapReadablePages(List<DialogueNode> pages)
        {
            var stack = new Stack<DialogueNode>(pages);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (node == null || !_readableNodes.Add(node)) continue;
                foreach (var next in Successors(node)) stack.Push(next);
            }
        }

        private static IEnumerable<DialogueNode> Successors(DialogueNode node)
        {
            if (node.nextNode != null) yield return node.nextNode;
            switch (node)
            {
                case ChoiceDialogueNode choice when choice.choices != null:
                    foreach (var option in choice.choices)
                        if (option?.nextNode != null) yield return option.nextNode;
                    break;
                case TeachChoiceDialogueNode teach when teach.choices != null:
                    foreach (var option in teach.choices)
                    {
                        if (option == null) continue;
                        if (option.nextNode != null) yield return option.nextNode;
                        if (option.confirmNextNode != null) yield return option.confirmNextNode;
                        if (option.denyNextNode != null) yield return option.denyNextNode;
                    }
                    break;
            }
        }

        private void MapDialogueSetters(DialogueNode[] nodes)
        {
            // Union of the asset list and every node reached from an NPC, so nothing is missed.
            var all = new HashSet<DialogueNode>(_dialogueOwners.Keys);
            if (nodes != null)
                foreach (var n in nodes) if (n != null) all.Add(n);

            foreach (var node in all)
            {
                var owner = GetDialogueOwner(node);
                string prefix = owner.HasValue
                    ? $"{NpcDisplayName(owner.Value.npc)} › {owner.Value.memory.name}"
                    : _readableNodes.Contains(node) ? "Read in the world" : "(no NPC)";

                if (node is StartDialogueNode start && start.dialogueFact != null)
                {
                    AddLink(_setters, new FactLink
                    {
                        Fact = start.dialogueFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.StartDialogueNode,
                        Owner = node, Npc = owner?.npc, Memory = owner?.memory,
                        Label = $"{prefix} › Start '{Shorten(node.text)}'"
                    });
                }

                IEnumerable<ChoiceOption> options = node switch
                {
                    ChoiceDialogueNode c => c.choices,
                    TeachChoiceDialogueNode t => t.choices,
                    _ => null
                };
                if (options == null) continue;
                foreach (var option in options)
                {
                    if (option == null) continue;
                    string label = $"{prefix} › {node.name} › Choice '{Shorten(option.text)}'";
                    if (option.dialogueFact != null)
                        AddLink(_setters, new FactLink
                        {
                            Fact = option.dialogueFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.ChoiceOption,
                            Owner = node, Npc = owner?.npc, Memory = owner?.memory, Label = label
                        });
                    // Faction acts: applied by DialogueSystem.ApplyChoice; teaching choices never apply them.
                    if (option.factionActs != null && !(node is TeachChoiceDialogueNode))
                        foreach (var act in option.factionActs)
                            _factionActs.Add(new FactionActBinding
                            {
                                Act = act, Source = FactLinkSource.FactionChoiceAct, Owner = node,
                                Npc = owner?.npc, Memory = owner?.memory, Label = $"{label} › {act}"
                            });
                    // extraFacts: recorded with dialogueFact by DialogueSystem.ApplyChoice, so the same choice sets them,
                    // once each. Teaching choices never apply them (ApplyTeachChoice), so they set nothing there.
                    if (option.extraFacts == null || node is TeachChoiceDialogueNode) continue;
                    for (int i = 0; i < option.extraFacts.Length; i++)
                    {
                        var extra = option.extraFacts[i];
                        if (extra == null || extra == option.dialogueFact
                            || System.Array.IndexOf(option.extraFacts, extra) < i) continue;
                        AddLink(_setters, new FactLink
                        {
                            Fact = extra, Kind = FactLinkKind.Setter, Source = FactLinkSource.ChoiceOption,
                            Owner = node, Npc = owner?.npc, Memory = owner?.memory, Label = label
                        });
                    }
                }
            }
        }

        private void MapMemoryGates(DialogueNode[] nodes)
        {
            // Same node union as MapDialogueSetters.
            var all = new HashSet<DialogueNode>(_dialogueOwners.Keys);
            if (nodes != null)
                foreach (var n in nodes) if (n != null) all.Add(n);

            foreach (var node in all)
            {
                IReadOnlyList<ChoiceOption> options = node switch
                {
                    ChoiceDialogueNode c => c.choices,
                    TeachChoiceDialogueNode t => t.choices,
                    _ => null
                };
                if (options == null) continue;

                var owner = GetDialogueOwner(node);
                for (int i = 0; i < options.Count; i++)
                {
                    var option = options[i];
                    if (option?.requiredMemory == null) continue;
                    if (!_gatesByMemory.TryGetValue(option.requiredMemory, out var list))
                        _gatesByMemory[option.requiredMemory] = list = new List<MemoryGateLink>();
                    list.Add(new MemoryGateLink
                    {
                        Memory = option.requiredMemory, Node = node, ChoiceIndex = i, ChoiceText = option.text,
                        Npc = owner?.npc, OwnerMemory = owner?.memory,
                        Label = $"{NpcDisplayName(owner?.npc)} › {node.name} › Choice '{Shorten(option.text)}'"
                    });
                }
            }
        }

        private void MapKilledSetters(List<KilledFactBinding> bindings, List<(KilledFact fact, string scenePath)> closed)
        {
            if (bindings != null)
            {
                foreach (var b in bindings)
                {
                    if (!b.IsPrefab && b.Entity != null && b.GameObject != null)
                    {
                        if (!_sceneObjectsByEntity.TryGetValue(b.Entity, out var objects))
                            _sceneObjectsByEntity[b.Entity] = objects = new List<GameObject>();
                        if (!objects.Contains(b.GameObject)) objects.Add(b.GameObject);
                    }

                    if (b.Fact == null) continue;
                    string goName = b.GameObject != null ? b.GameObject.name : "(missing)";
                    AddLink(_setters, new FactLink
                    {
                        Fact = b.Fact, Kind = FactLinkKind.Setter,
                        Source = b.IsPrefab ? FactLinkSource.PrefabPersistentID : FactLinkSource.ScenePersistentID,
                        Owner = b.Component != null ? b.Component : b.GameObject,
                        ScenePath = b.ScenePath,
                        Label = b.IsPrefab
                            ? $"{goName} [prefab {SceneName(b.ScenePath)}]"
                            : $"{goName} [{SceneName(b.ScenePath)}]"
                    });
                }
            }

            if (closed == null) return;
            foreach (var (fact, scenePath) in closed)
            {
                if (fact == null) continue;
                AddLink(_setters, new FactLink
                {
                    Fact = fact, Kind = FactLinkKind.Setter, Source = FactLinkSource.ClosedScene,
                    ScenePath = scenePath,
                    Label = $"[{SceneName(scenePath)}] (closed)"
                });
            }
        }

        // V26 inputs: pocket entries (setters of the matching NpcLacksItemFacts), NPC door keys, and the items that feed a
        // quest part's fact. Runs after the quest readers, so "read by a quest part" is known.
        private void MapPockets(IndexSources s)
        {
            if (s.Pockets != null)
                foreach (var pocket in s.Pockets)
                {
                    if (pocket == null || pocket.Item == null) continue;
                    // A prefab's component is reported only when no loaded scene instance of it exists (the instance
                    // may have removed or changed the entry), and once across a base prefab and its variants.
                    if (pocket.IsPrefab && s.Pockets.Any(o => o != null && !o.IsPrefab && o.SourceKey != null && Equals(o.SourceKey, pocket.SourceKey))) continue;
                    // Same item twice on one component (two depths), or the same prefab entry inherited by a variant.
                    if (_pockets.Any(o => o.Item == pocket.Item &&
                                          ((o.Owner != null && o.Owner == pocket.Owner) ||
                                           (o.IsPrefab && pocket.IsPrefab && o.SourceKey != null && Equals(o.SourceKey, pocket.SourceKey)))))
                        continue;
                    _pockets.Add(pocket);
                    foreach (var lacks in GetLacksFacts(pocket.Npc, pocket.Item))
                        AddLink(_setters, new FactLink
                        {
                            Fact = lacks, Kind = FactLinkKind.Setter, Source = FactLinkSource.Pickpocket,
                            Owner = pocket.Owner, ScenePath = pocket.ScenePath, Npc = pocket.Npc,
                            Label = $"Pickpocketed from {pocket.NpcLabel}: {pocket.Item.name}"
                        });
                }
            _pockets.Sort((a, b) =>
            {
                int byNpc = string.CompareOrdinal(a.NpcLabel, b.NpcLabel);
                return byNpc != 0 ? byNpc : string.CompareOrdinal(a.Item.name, b.Item.name);
            });

            if (s.NpcDoorKeys != null)
                foreach (var key in s.NpcDoorKeys)
                {
                    if (key.Key == null) continue;
                    if (!_doorKeys.TryGetValue(key.Key, out var labels)) _doorKeys[key.Key] = labels = new List<string>();
                    if (!labels.Contains(key.DoorLabel)) labels.Add(key.DoorLabel);
                }

            var feeds = new List<ItemFactFeed>();
            var nodes = new HashSet<DialogueNode>(_dialogueOwners.Keys);
            if (s.DialogueNodes != null) foreach (var n in s.DialogueNodes) if (n != null) nodes.Add(n);
            foreach (var node in nodes)
            {
                IEnumerable<ChoiceOption> options = node switch
                {
                    ChoiceDialogueNode c => c.choices,
                    TeachChoiceDialogueNode t => t.choices,
                    _ => null
                };
                if (options == null) continue;
                foreach (var option in options)
                {
                    if (option?.requiredItem == null) continue;
                    string label = $"{node.name} › Choice '{Shorten(option.text)}'";
                    if (option.dialogueFact != null)
                        feeds.Add(new ItemFactFeed { Item = option.requiredItem, Fact = option.dialogueFact, Label = label });
                    if (option.extraFacts != null && !(node is TeachChoiceDialogueNode))
                        foreach (var extra in option.extraFacts)
                            if (extra != null) feeds.Add(new ItemFactFeed { Item = option.requiredItem, Fact = extra, Label = label });
                }
            }
            if (s.ItemPuts != null) feeds.AddRange(s.ItemPuts);

            foreach (var feed in feeds)
            {
                if (feed.Item == null || feed.Fact == null || !IsReadByQuestProgress(feed.Fact)) continue;
                if (!_itemFeeds.TryGetValue(feed.Item, out var list)) _itemFeeds[feed.Item] = list = new List<ItemFactFeed>();
                if (!list.Any(f => f.Fact == feed.Fact)) list.Add(feed);
            }
        }

        private void MapQuestReaders()
        {
            foreach (var quest in _quests)
            {
                foreach (var (loc, part) in EnumerateParts(quest))
                {
                    if (part.fact == null) continue; // reported by the validator
                    AddLink(_readers, new FactLink
                    {
                        Fact = part.fact, Kind = FactLinkKind.Reader, Source = FactLinkSource.QuestPart,
                        Owner = quest, Location = loc,
                        Label = $"{QuestDisplayName(quest)} › {loc}"
                    });
                }
            }
        }

        private void MapMemoryReaders(NPCMemoryEntrySO[] memories)
        {
            var all = new HashSet<NPCMemoryEntrySO>(_memoryOwners.Keys);
            if (memories != null)
                foreach (var m in memories) if (m != null) all.Add(m);
            _allMemories.AddRange(all.OrderBy(m => m.name, StringComparer.Ordinal));

            foreach (var memory in all)
            {
                var npc = GetMemoryOwner(memory);
                AddMemoryConditions(memory, npc, memory.unlockConditions, FactLinkSource.MemoryUnlock, "unlock");
                AddMemoryConditions(memory, npc, memory.invalidationConditions, FactLinkSource.MemoryInvalidation, "invalidation");
            }
        }

        private void AddMemoryConditions(NPCMemoryEntrySO memory, NPCEntity npc, Fact[] facts, FactLinkSource source, string what)
        {
            if (facts == null) return;
            foreach (var fact in facts)
            {
                if (fact == null) continue;
                AddLink(_readers, new FactLink
                {
                    Fact = fact, Kind = FactLinkKind.Reader, Source = source,
                    Owner = memory, Npc = npc, Memory = memory,
                    Label = $"{NpcDisplayName(npc)} › {memory.name} ({what})"
                });
            }
        }

        /// <summary>A recipe sets its <c>knownFact</c> when the player first cooks it in the Experiment tab or reads a recipe item.</summary>
        private void MapRecipeSetters(RecipeSO[] recipes)
        {
            if (recipes == null) return;
            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.knownFact == null) continue;
                AddLink(_setters, new FactLink
                {
                    Fact = recipe.knownFact, Kind = FactLinkKind.Setter, Source = FactLinkSource.Recipe,
                    Owner = recipe, Label = $"Recipe {recipe.name} (discovered by cooking or a recipe item)"
                });
            }
        }

        /// <summary>
        /// Computed facts with a known source: a <see cref="MealEatenFact"/> is "set" by its meal (first eat), a
        /// <see cref="CraftedFact"/> by every <see cref="RecipeSO"/> whose <c>knownFact</c> is its recipe (first craft).
        /// </summary>
        private void MapComputedFactSetters(Fact[] facts, RecipeSO[] recipes)
        {
            if (facts == null) return;
            foreach (var fact in facts)
            {
                if (fact is MealEatenFact meal && meal.Meal != null)
                    AddLink(_setters, new FactLink
                    {
                        Fact = fact, Kind = FactLinkKind.Setter, Source = FactLinkSource.Meal,
                        Owner = meal.Meal, Label = $"Meal {meal.Meal.name} (first eaten, first-meal bonus claimed)"
                    });
                else if (fact is CraftedFact crafted && crafted.Recipe != null && recipes != null)
                    foreach (var recipe in recipes)
                    {
                        if (recipe == null || recipe.knownFact != crafted.Recipe) continue;
                        AddLink(_setters, new FactLink
                        {
                            Fact = fact, Kind = FactLinkKind.Setter, Source = FactLinkSource.Recipe,
                            Owner = recipe, Label = $"Recipe {recipe.name} (first cooked / forged)"
                        });
                    }
            }
        }

        private void MapRewardActs(PlayerRewardSO[] rewards)
        {
            if (rewards == null) return;
            foreach (var reward in rewards)
            {
                if (reward == null || reward.FactionActs == null) continue;
                foreach (var act in reward.FactionActs)
                    _factionActs.Add(new FactionActBinding
                    {
                        Act = act, Source = FactLinkSource.FactionRewardAct, Owner = reward,
                        Label = $"Reward {reward.name} › {act}"
                    });
            }
        }

        /// <summary>
        /// A faction fact is "set" by every act on its faction, and by a Leave of one of its parents (the leave cascades to
        /// held sub-factions). Effects on other factions (derived shunning, a closed join chain) aren't listed.
        /// </summary>
        private void MapFactionFactSetters()
        {
            if (_factionActs.Count == 0) return;
            foreach (var fact in _allFacts)
            {
                if (!(fact is FactionFact factionFact) || factionFact.Faction == null) continue;
                var owners = new HashSet<UnityEngine.Object>(); // several acts of one choice / reward = one setter
                foreach (var binding in _factionActs)
                {
                    var act = binding.Act;
                    if (act == null || act.faction == null) continue;
                    bool targets = act.faction == factionFact.Faction ||
                                   (act.kind == Game.Factions.FactionActKind.Leave &&
                                    Game.Factions.FactionSO.IsAncestorOf(act.faction, factionFact.Faction));
                    if (!targets || !owners.Add(binding.Owner)) continue;
                    AddLink(_setters, new FactLink
                    {
                        Fact = fact, Kind = FactLinkKind.Setter, Source = binding.Source, Owner = binding.Owner,
                        Npc = binding.Npc, Memory = binding.Memory, Label = binding.Label
                    });
                }
            }
        }

        private void MapRewardReaders(PlayerRewardSO[] rewards)
        {
            if (rewards == null) return;
            foreach (var reward in rewards)
            {
                if (reward == null) continue;
                Fact fact = reward.FactType switch
                {
                    RewardFactType.Killed => reward.KilledFact,
                    RewardFactType.Quest => reward.QuestFact,
                    RewardFactType.Dialogue => reward.DialogueFact,
                    _ => null
                };
                if (fact == null) continue;
                AddLink(_readers, new FactLink
                {
                    Fact = fact, Kind = FactLinkKind.Reader, Source = FactLinkSource.PlayerReward,
                    Owner = reward, Label = $"Reward {reward.name}"
                });
            }
        }

        private void MapQuestFacts(QuestFact[] questFacts)
        {
            if (questFacts == null) return;
            foreach (var qf in questFacts)
            {
                if (qf == null || qf.Quest == null) continue;
                if (!_questFactsByQuest.TryGetValue(qf.Quest, out var list))
                    _questFactsByQuest[qf.Quest] = list = new List<QuestFact>();
                if (!list.Contains(qf)) list.Add(qf);

                AddLink(_readers, new FactLink
                {
                    Fact = qf, Kind = FactLinkKind.Reader, Source = FactLinkSource.QuestFactTarget,
                    Owner = qf.Quest,
                    Label = $"→ {QuestDisplayName(qf.Quest)} · {QuestFactStateLabel(qf)}"
                });
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        public static string QuestDisplayName(QuestSO quest)
        {
            if (quest == null) return "(no quest)";
            return string.IsNullOrEmpty(quest.title) ? quest.name : quest.title;
        }

        /// <summary>"IsStarted" / "IsCompleted" / "IsFailed" / "Step: {title}" — same wording as QuestFactEditor.</summary>
        public static string QuestFactStateLabel(QuestFact qf)
        {
            if (qf == null) return "?";
            if (!qf.IsStepState) return qf.QuestState.ToString();
            int i = qf.QuestStepIndex;
            var steps = qf.Quest != null ? qf.Quest.steps : null;
            if (steps == null || i < 0 || i >= steps.Count) return $"Step {i} (out of range)";
            return string.IsNullOrEmpty(steps[i].title) ? $"Step {i} (no title)" : $"Step: {steps[i].title}";
        }

        private static string Shorten(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            text = text.Replace('\n', ' ');
            return text.Length <= 40 ? text : text.Substring(0, 37) + "...";
        }

        private static void AddLink(Dictionary<Fact, List<FactLink>> map, FactLink link)
        {
            if (!map.TryGetValue(link.Fact, out var list))
                map[link.Fact] = list = new List<FactLink>();
            list.Add(link);
        }

        private static List<T> NonNull<T>(T[] items) where T : UnityEngine.Object
        {
            var list = new List<T>();
            if (items == null) return list;
            foreach (var item in items) if (item != null) list.Add(item);
            return list;
        }
    }
}
