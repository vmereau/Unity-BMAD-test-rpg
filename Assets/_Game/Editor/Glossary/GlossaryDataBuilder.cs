using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Dialogue;
using Game.Editor.QuestExplorer;
using Game.Glossary;
using Game.NPC;
using Game.Quest;
using Game.UI;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Glossary
{
    /// <summary>
    /// Keeps the Glossary data in step with the NPCs, quests and dialogues (spec-glossary-tab). For every catalog entry:
    /// creates the missing met fact (<c>WorldFact_Met_{NpcFolder}</c> in <c>Data/NPCs/&lt;Npc&gt;/Facts/</c>, assigned to
    /// <see cref="NPCEntity"/>) or found fact (<c>WorldFact_Found_{Place}</c> in <c>Data/Glossary/Facts/</c>), and bakes a
    /// person's "Appears in" quests (quests whose part facts the NPC sets, whose facts gate its memories, or that need its
    /// death / its pockets) and its TRAINER / TRADER flags (a teach or shop node reachable from its memories).
    /// Idempotent: a second run changes nothing. Run it after editing quests or NPC dialogue.
    /// MCP: <c>return Game.Editor.Glossary.GlossaryDataBuilder.Refresh();</c>
    /// </summary>
    public static class GlossaryDataBuilder
    {
        public const string CatalogPath = "Assets/_Game/Data/Glossary/GlossaryCatalog.asset";
        private const string PlaceFactsFolder = "Assets/_Game/Data/Glossary/Facts";
        private const string JournalPrefab = "Assets/_Game/Prefabs/UI/QuestLog/QuestLogUI.prefab";
        private const string EntryPrefix = "Glossary_";

        [MenuItem("Tools/Glossary/Refresh Glossary")]
        public static string RefreshMenu()
        {
            string report = Refresh();
            Debug.Log("[GlossaryDataBuilder] " + report);
            return report;
        }

        public static string Refresh()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GlossaryCatalogSO>(CatalogPath);
            if (catalog == null) return $"ERROR: {CatalogPath} not found";

            var report = new StringBuilder();
            int changed = 0;
            var index = QuestIndexCollector.BuildIndex();
            var journalOrder = JournalOrder();
            // An unreadable Journal list would bake an empty Appears in for everyone and look like a normal run.
            if (journalOrder.Count == 0) return $"ERROR: no quests read from {JournalPrefab} (QuestLogUI._allQuests): nothing changed";
            var trainers = NpcsOwning<TeachChoiceDialogueNode>(index);
            var traders = NpcsOwning<ShopDialogueNode>(index);

            foreach (var entry in catalog.People)
            {
                if (entry == null) { report.AppendLine("WARNING: empty people slot"); continue; }
                var npc = entry.Npc;
                if (npc == null) { report.AppendLine($"WARNING: {entry.name} has no NPC"); continue; }
                string folder = Path.GetFileName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(npc)));
                var met = npc.MetFact != null ? npc.MetFact
                    : EnsureFact($"Assets/_Game/Data/NPCs/{folder}/Facts", $"Met_{folder}", report);
                if (npc.MetFact != met && SetRef(npc, "_metFact", met)) { changed++; report.AppendLine($"{npc.name}: met fact {met.name}"); }

                var quests = AppearsIn(npc, index, journalOrder);
                if (SetBaked(entry, quests, trainers.Contains(npc), traders.Contains(npc)))
                {
                    changed++;
                    report.AppendLine($"{entry.name}: appears in [{string.Join(", ", quests.Select(q => q.name))}]" +
                                      $"{(trainers.Contains(npc) ? " trainer" : "")}{(traders.Contains(npc) ? " trader" : "")}");
                }
            }

            foreach (var entry in catalog.Places)
            {
                if (entry == null) { report.AppendLine("WARNING: empty places slot"); continue; }
                if (entry.KnownFact != null) continue;
                string key = entry.name.StartsWith(EntryPrefix) ? entry.name.Substring(EntryPrefix.Length) : entry.name;
                var found = EnsureFact(PlaceFactsFolder, $"Found_{key}", report);
                if (SetRef(entry, "_foundFact", found)) { changed++; report.AppendLine($"{entry.name}: found fact {found.name}"); }
            }

            if (changed > 0) AssetDatabase.SaveAssets();
            report.Insert(0, $"Glossary refreshed: {changed} change(s)\n");
            return report.ToString().TrimEnd();
        }

        // ── Baking ──────────────────────────────────────────────────────────────

        /// <summary>Quests the NPC is part of, in Journal order (quests outside the Journal are skipped).</summary>
        private static List<QuestSO> AppearsIn(NPCEntity npc, QuestReferenceIndex index, List<QuestSO> journalOrder)
        {
            var result = new List<QuestSO>();
            foreach (var quest in journalOrder)
            {
                if (quest == null) continue;
                // Only the quest's own progress counts: its start, step and completion parts, and not a computed quest
                // fact (another quest's state). Failure and note parts are left out (they name whoever could spoil the
                // quest), and so are memories a fact merely closes: a person is in a quest when they set one of its facts,
                // or when one of its facts opens a memory of theirs (they react to it).
                foreach (var (loc, part) in index.GetParts(quest))
                {
                    if (part.fact == null || part.fact is QuestFact) continue;
                    if (loc.Slot != QuestPartSlot.Start && loc.Slot != QuestPartSlot.Step && loc.Slot != QuestPartSlot.Completed)
                        continue;
                    if (part.fact == npc.KilledFact || part.fact == npc.MetFact ||
                        (part.fact is NpcLacksItemFact lacks && lacks.Npc == npc) ||
                        index.GetSetters(part.fact).Any(link => link.Npc == npc) ||
                        index.GetReaders(part.fact).Any(link => link.Npc == npc && link.Source == FactLinkSource.MemoryUnlock))
                    {
                        result.Add(quest);
                        break;
                    }
                }
            }
            return result;
        }

        /// <summary>NPCs that own (through a memory's dialogue chain) at least one node of type <typeparamref name="T"/>.</summary>
        private static HashSet<NPCEntity> NpcsOwning<T>(QuestReferenceIndex index) where T : DialogueNode
        {
            var result = new HashSet<NPCEntity>();
            var paths = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!paths.Add(path)) continue;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path)) // every node of the file, sub-assets too
                {
                    if (!(asset is T node)) continue;
                    var owner = index.GetDialogueOwner(node);
                    if (owner?.npc != null) result.Add(owner.Value.npc);
                }
            }
            return result;
        }

        private static List<QuestSO> JournalOrder()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JournalPrefab);
            var log = prefab != null ? prefab.GetComponent<QuestLogUI>() : null;
            var result = new List<QuestSO>();
            if (log == null) return result;
            var list = new SerializedObject(log).FindProperty("_allQuests");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is QuestSO quest) result.Add(quest);
            return result;
        }

        // ── Assets ──────────────────────────────────────────────────────────────

        /// <summary>The WorldFact named <c>WorldFact_{key}</c> in <paramref name="folder"/>, created when missing.</summary>
        private static WorldFact EnsureFact(string folder, string key, StringBuilder report)
        {
            string path = $"{folder}/WorldFact_{key}.asset";
            var fact = AssetDatabase.LoadAssetAtPath<WorldFact>(path);
            if (fact != null) return fact;
            EnsureFolder(folder);
            fact = ScriptableObject.CreateInstance<WorldFact>().Init(key);
            AssetDatabase.CreateAsset(fact, path);
            report.AppendLine($"created {path}");
            return fact;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static bool SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop.objectReferenceValue == value) return false;
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            return true;
        }

        private static bool SetBaked(GlossaryEntrySO entry, List<QuestSO> quests, bool trainer, bool trader)
        {
            var so = new SerializedObject(entry);
            var list = so.FindProperty("_appearsIn");
            bool same = list.arraySize == quests.Count;
            for (int i = 0; same && i < quests.Count; i++)
                same = list.GetArrayElementAtIndex(i).objectReferenceValue == quests[i];
            var trainerProp = so.FindProperty("_isTrainer");
            var traderProp = so.FindProperty("_isTrader");
            if (same && trainerProp.boolValue == trainer && traderProp.boolValue == trader) return false;

            list.arraySize = quests.Count;
            for (int i = 0; i < quests.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = quests[i];
            trainerProp.boolValue = trainer;
            traderProp.boolValue = trader;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(entry);
            return true;
        }
    }
}
