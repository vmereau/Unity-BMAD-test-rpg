using System;
using System.Collections.Generic;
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
    /// <summary>Whether a link writes a fact (Setter) or depends on it (Reader).</summary>
    public enum FactLinkKind { Setter, Reader }

    /// <summary>Where a fact link was found. Add a value here when a new setter/reader source appears.</summary>
    public enum FactLinkSource
    {
        ScenePersistentID,
        PrefabPersistentID,
        ClosedScene,
        StartDialogueNode,
        ChoiceOption,
        QuestPart,
        MemoryUnlock,
        MemoryInvalidation,
        PlayerReward,
        QuestFactTarget,
        Recipe,
        ContainerTake,
        WorldFactTrigger,
        DoorLatch,
        /// <summary>A scene <c>FactRemovedObject</c> hides its target (blocker / NPC) while the fact is true.</summary>
        FactRemovedObject,
        /// <summary>A scene <c>FactSeizure</c>: its trigger facts are read, its done fact is set (spec-fact-driven-seizure).</summary>
        FactSeizure,
        /// <summary>A scene <c>FactStock</c>: its trigger facts are read, its done fact is set (spec-cook-beer-shop).</summary>
        FactStock,
        /// <summary>A <c>MealEatenFact</c> turns true when its meal is first eaten (first-meal bonus claimed).</summary>
        Meal,
        /// <summary><c>CookingUI._mealDiscoveredFact</c>: first meal discovered in the Experiment tab.</summary>
        CookingDiscovery,
        /// <summary>A scene <c>ContainerOpenFact</c> sets its fact the first time the player opens its container.</summary>
        ContainerOpen,
        /// <summary>A scene <c>Ownership</c> legal window opens while its <c>_legalWhile</c> facts are all true.</summary>
        OwnershipWhile,
        /// <summary>A scene <c>Ownership</c> legal window closes once any <c>_legalUntil</c> fact is true (a closer).</summary>
        OwnershipUntil,
        /// <summary>A scene <c>ContainerPutFact</c> sets its fact once the player has stowed the listed goods.</summary>
        ContainerPut,
        /// <summary>A scene <c>RestrictedArea</c> is legal for the player while its <c>_legalWhile</c> facts are all true.</summary>
        AreaLegalWhile,
        /// <summary>A scene <c>RestrictedArea</c> legal window closes once any <c>_legalUntil</c> fact is true (a closer).</summary>
        AreaLegalUntil,
        /// <summary>A <c>PickpocketPockets</c> entry: taking it makes the matching <c>NpcLacksItemFact</c> (same NPC + item) true.</summary>
        Pickpocket,
        /// <summary><c>ArrivalSequenceSO.completedFact</c>: set when the story sequence ends (or is dev-skipped).</summary>
        StorySequence,
        /// <summary><c>ArenaFightSO.wonFact</c> / <c>signedUpFact</c>: set by the scene's <c>ArenaMatch</c> on the win / the sign-up (spec-arena-fights-6-full-ladder).</summary>
        ArenaFight,
        /// <summary><c>OriginSO.originFact</c> and <c>SaveSystem._hadBelongingsFact</c>: set on the new-game boot for the picked origin.</summary>
        Origin,
        /// <summary>A dialogue choice's faction act (<c>ChoiceOption.factionActs</c>) changes the faction a faction fact reads.</summary>
        FactionChoiceAct,
        /// <summary>A <c>PlayerRewardSO</c>'s faction act changes the faction a faction fact reads.</summary>
        FactionRewardAct,
    }

    /// <summary>One authored faction act (dialogue choice or reward) with where it lives (spec-faction-3, V28).</summary>
    public sealed class FactionActBinding
    {
        public Game.Factions.FactionAct Act;
        /// <summary><see cref="FactLinkSource.FactionChoiceAct"/> or <see cref="FactLinkSource.FactionRewardAct"/>.</summary>
        public FactLinkSource Source;
        /// <summary>The choice node or the reward asset.</summary>
        public UnityEngine.Object Owner;
        public NPCEntity Npc;
        public NPCMemoryEntrySO Memory;
        public string Label;
    }

    /// <summary>One edge between a <see cref="Fact"/> and the asset / scene object that sets or reads it.</summary>
    public sealed class FactLink
    {
        public Fact Fact;
        public FactLinkKind Kind;
        public FactLinkSource Source;
        /// <summary>Asset or scene component. Null for <see cref="FactLinkSource.ClosedScene"/>.</summary>
        public UnityEngine.Object Owner;
        /// <summary>Scene (or prefab) asset path for PersistentID / closed-scene setters.</summary>
        public string ScenePath;
        public NPCEntity Npc;
        public NPCMemoryEntrySO Memory;
        /// <summary>Human-readable description, e.g. "Warden › Mem_Warden_ErrandAssign › Choice 'I'll do it'".</summary>
        public string Label;
        /// <summary>Quest part location for <see cref="FactLinkSource.QuestPart"/> readers.</summary>
        public QuestPartLocation? Location;
    }

    /// <summary>A choice option whose visibility requires a memory (ChoiceOption.requiredMemory).</summary>
    public sealed class MemoryGateLink
    {
        /// <summary>The requiredMemory.</summary>
        public NPCMemoryEntrySO Memory;
        /// <summary>ChoiceDialogueNode or TeachChoiceDialogueNode.</summary>
        public DialogueNode Node;
        public int ChoiceIndex;
        public string ChoiceText;
        /// <summary>Owner of <see cref="Node"/> (null if unreachable from any NPC).</summary>
        public NPCEntity Npc;
        /// <summary>Memory whose startdialog chain reaches <see cref="Node"/> (may be null).</summary>
        public NPCMemoryEntrySO OwnerMemory;
        /// <summary>e.g. "Warden › Choice_Warden_ErrandAssign › Choice 'I already did it'".</summary>
        public string Label;
    }

    [Flags] public enum MemoryInvolvement { None = 0, ReadsQuestFact = 1, SetsQuestFact = 2 }

    /// <summary>A memory involved in a quest, and why.</summary>
    public sealed class InvolvedMemory
    {
        public NPCMemoryEntrySO Memory;
        /// <summary>First NPC listing the memory; null = on no NPC.</summary>
        public NPCEntity Npc;
        public MemoryInvolvement Reasons;
        /// <summary>"reads Step 1 › Part 1", "dialogue sets Start", ...</summary>
        public List<string> ReasonLabels = new List<string>();
    }

    public enum MemoryLiveState { Locked, Active, ActiveDialoguePlayed, Invalidated }

    public enum MemoryConditionList { Unlock, Invalidation }

    /// <summary>Note = a <c>QuestSO.notes</c> entry: shown in the log, never part of the quest's progress.</summary>
    public enum QuestPartSlot { Start, Step, Completed, Failed, Note }

    /// <summary>
    /// Address of a quest part. <see cref="PartIndex"/> is -1 when the location designates a whole
    /// step. Display strings are 1-based ("Step 1 › Part 2").
    /// </summary>
    public readonly struct QuestPartLocation : IEquatable<QuestPartLocation>
    {
        public readonly QuestPartSlot Slot;
        public readonly int StepIndex;
        public readonly int PartIndex;

        public QuestPartLocation(QuestPartSlot slot, int stepIndex, int partIndex)
        {
            Slot = slot;
            StepIndex = stepIndex;
            PartIndex = partIndex;
        }

        public static QuestPartLocation Start => new QuestPartLocation(QuestPartSlot.Start, -1, 0);
        public static QuestPartLocation StepPart(int step, int part) => new QuestPartLocation(QuestPartSlot.Step, step, part);
        public static QuestPartLocation Step(int step) => new QuestPartLocation(QuestPartSlot.Step, step, -1);
        public static QuestPartLocation Completed(int part) => new QuestPartLocation(QuestPartSlot.Completed, -1, part);
        public static QuestPartLocation Failed(int part) => new QuestPartLocation(QuestPartSlot.Failed, -1, part);
        public static QuestPartLocation Note(int part) => new QuestPartLocation(QuestPartSlot.Note, -1, part);

        public override string ToString()
        {
            switch (Slot)
            {
                case QuestPartSlot.Start: return "Start";
                case QuestPartSlot.Step:
                    return PartIndex < 0 ? $"Step {StepIndex + 1}" : $"Step {StepIndex + 1} › Part {PartIndex + 1}";
                case QuestPartSlot.Completed: return $"Completed #{PartIndex + 1}";
                case QuestPartSlot.Failed: return $"Failed #{PartIndex + 1}";
                case QuestPartSlot.Note: return $"Note #{PartIndex + 1}";
                default: return Slot.ToString();
            }
        }

        public bool Equals(QuestPartLocation other) =>
            Slot == other.Slot && StepIndex == other.StepIndex && PartIndex == other.PartIndex;

        public override bool Equals(object obj) => obj is QuestPartLocation other && Equals(other);

        public override int GetHashCode() => ((int)Slot * 397 ^ StepIndex) * 397 ^ PartIndex;
    }

    /// <summary>A <see cref="PersistentID"/> found in a loaded scene or a prefab, with its KilledFact.</summary>
    public struct KilledFactBinding
    {
        public KilledFact Fact;
        public Entity Entity;
        public GameObject GameObject;
        /// <summary>The PersistentID component (link Owner).</summary>
        public Component Component;
        /// <summary>Scene path, or prefab asset path when <see cref="IsPrefab"/>.</summary>
        public string ScenePath;
        public bool IsPrefab;
    }

    /// <summary>One <c>PickpocketPockets</c> entry found in a loaded scene or a prefab (validator V26).</summary>
    public sealed class PocketBinding
    {
        /// <summary>NPC display name (its entity name, else the GameObject name).</summary>
        public string NpcLabel;
        /// <summary>The PickpocketPockets component (link Owner).</summary>
        public UnityEngine.Object Owner;
        public Game.Inventory.ItemSO Item;
        /// <summary>The carrying NPC (its <c>PersistentID</c> entity); null when the GameObject has none.</summary>
        public NPCEntity Npc;
        /// <summary>Scene path, or prefab asset path.</summary>
        public string ScenePath;
        /// <summary>Found in a prefab asset; dropped when a scene instance of the same component is loaded.</summary>
        public bool IsPrefab;
        /// <summary>Identity of the component's original prefab source (or of the component itself when it has none):
        /// a base prefab, its variants and their scene instances share it.</summary>
        public object SourceKey;
    }

    /// <summary>A key that opens a door NPCs can cross (<c>Lockable.KeyItem</c> on a door with a <c>DoorNavLink</c>).</summary>
    public struct NpcDoorKey
    {
        public Game.Inventory.ItemSO Key;
        /// <summary>The door's GameObject name, e.g. "TunnelDoor_Basement".</summary>
        public string DoorLabel;
    }

    /// <summary>A good a <c>ContainerPutFact</c> asks for, with the fact it sets.</summary>
    public struct ItemFactFeed
    {
        public Game.Inventory.ItemSO Item;
        public Fact Fact;
        public string Label;
    }

    /// <summary>
    /// Raw inputs of <see cref="QuestReferenceIndex.Build"/>. Filled by <see cref="QuestIndexCollector"/>
    /// in the editor, or by hand in tests (no AssetDatabase / scenes needed).
    /// </summary>
    public sealed class IndexSources
    {
        public QuestSO[] Quests = Array.Empty<QuestSO>();
        public NPCEntity[] Npcs = Array.Empty<NPCEntity>();
        public NPCMemoryEntrySO[] Memories = Array.Empty<NPCMemoryEntrySO>();
        public DialogueNode[] DialogueNodes = Array.Empty<DialogueNode>();
        public PlayerRewardSO[] Rewards = Array.Empty<PlayerRewardSO>();
        public RecipeSO[] Recipes = Array.Empty<RecipeSO>();
        public QuestFact[] QuestFacts = Array.Empty<QuestFact>();
        public Fact[] AllFacts = Array.Empty<Fact>();
        public List<KilledFactBinding> KilledBindings = new List<KilledFactBinding>();
        public List<FactLink> SceneFactSetters = new List<FactLink>(); // ContainerTakeFact + ContainerOpenFact + WorldFactTrigger + DoorLatch + FactSeizure done
        /// <summary>First nodes of the pages of the scene's <c>ReadableObject</c>s: dialogue the player reads, with no NPC (V4).</summary>
        public List<DialogueNode> ReadablePages = new List<DialogueNode>();
        public List<FactLink> SceneFactReaders = new List<FactLink>(); // FactRemovedObject, FactSeizure (loaded and closed scenes)
        public List<FactLink> AssetFactSetters = new List<FactLink>(); // prefab components (CookingUI meal discovery), story sequence data (ArrivalSequenceSO)
        public List<(KilledFact fact, string scenePath)> ClosedSceneRefs = new List<(KilledFact fact, string scenePath)>();
        public HashSet<QuestSO> EventsManagerQuests = new HashSet<QuestSO>();
        public HashSet<QuestSO> QuestLogQuests = new HashSet<QuestSO>();
        /// <summary>Pickpocket entries (V26); Build adds them as setters of the matching NpcLacksItemFacts.</summary>
        public List<PocketBinding> Pockets = new List<PocketBinding>();
        public List<NpcDoorKey> NpcDoorKeys = new List<NpcDoorKey>();
        /// <summary>ContainerPutFact goods (V26 "quest item": the fact is read by a quest part).</summary>
        public List<ItemFactFeed> ItemPuts = new List<ItemFactFeed>();
        /// <summary>The faction catalog (V28: acts and faction facts must name a listed faction). Null = not checked.</summary>
        public Game.Factions.FactionCatalogSO FactionCatalog;
    }
}
