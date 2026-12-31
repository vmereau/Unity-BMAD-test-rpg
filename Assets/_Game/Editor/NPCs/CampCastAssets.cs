using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Audio;
using Game.Core;
using Game.Dialogue;
using Game.Editor.Audio;
using Game.Editor.Glossary;
using Game.Glossary;
using Game.Inventory;
using Game.NPC;
using Game.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Makes the assets of <see cref="CampCast"/>: each man's <see cref="NPCEntity"/> and KilledFact, the small talk of
    /// <see cref="CampCastDialogues"/>, the names of the storekeeper and the smith, the glossary entries. What exists keeps
    /// everything set on it: only empty references are filled, a name or a note is changed only while it is still the old one.
    /// Refuses before any change when something it needs is missing (the heads first: <see cref="CampCastHeads"/>).
    /// MCP: <c>return Game.Editor.NPCs.CampCastAssets.Create();</c>
    /// </summary>
    public static class CampCastAssets
    {
        private const string TAG = "[CampCastAssets]";
        private const string GENERIC_FACTS = "Assets/_Game/Data/Enemies/StartingTown/Generic";
        private const string TONES = "Assets/_Game/Data/Characters/SkinTones", VOICES = "Assets/_Game/Data/Audio/Voices";
        private const string ITEMS = "Assets/_Game/Data/Items", PEOPLE = "Assets/_Game/Data/Glossary/People";
        private const string KITE_SHIELD = "Shield_KiteWoodShield";
        // The Storekeeper, the template of the named men, has no clothes of his own.
        internal const string WORK_CLOTHES = "Armor_CompanyWorkClothes";

        // A new man starts as a copy of one of these: stats, faction, fighting tier, clothes, witness profile.
        private static readonly Dictionary<CampCast.Trade, string> Templates = new Dictionary<CampCast.Trade, string>
        {
            [CampCast.Trade.Worker] = $"{CampCast.NPCS}/CampWorker/NPC_CampWorker_Quarry1.asset",
            [CampCast.Trade.Guard] = $"{CampCast.NPCS}/CampGuard/NPC_CompanyGuard_SideEntrance.asset",
            [CampCast.Trade.Named] = $"{CampCast.NPCS}/Storekeeper/NPC_Storekeeper.asset",
        };

        /// <summary>Display names given late: changed only while the asset still has the old one.</summary>
        internal static readonly (string path, string was, string name)[] Renames =
        {
            ($"{CampCast.NPCS}/Storekeeper/NPC_Storekeeper.asset", "Storekeeper", "Donato Conti"),
            ($"{CampCast.NPCS}/BlackSmith/NPC_Blacksmith.asset", "Blacksmith", "Rainer"),
        };

        /// <summary>New people of the glossary, each listed after the last entry of his group. <c>npc</c> = his folder under <c>Data/NPCs</c>; a man of
        /// another tool's cast is found by it too.</summary>
        internal static readonly (string npc, string name, string group, string role, string note)[] People =
        {
            ("Innkeeper", "Gaspard Bonnet", "The camp", "innkeeper of The Short Measure",
                "He keeps the tavern in the Company yard: pours, sweeps and goes up last. Anyone may sit in the big room. The guards have their corner."),
            ("Doctor", "Lambert Sorel", "The camp", "doctor at the sick house",
                "He runs the sick house by the timber yard. Before him it was the carpenter who set the bones."),
            ("Carpenter", "Marten", "The camp", "carpenter at the timber yard",
                "He makes the coffins, and the crutches. He set the camp's bones until the doctor came."),
            ("Wat", "Walter", "The camp", "quarryman, out of work",
                "His back gave out at the quarry, and they moved him to the Wretches' Corner. He sits by the fire there all day."),
            ("Jory", "Pascal", "The camp", "quarryman with a bad knee",
                "He sits with Walter in the Wretches' Corner and does the talking for both of them. He's sure things are about to get better."),
            ("Colm", "Jordi", "The camp", "porter on the quay",
                "He carries crates between the fishery and the quay. He's worked on the water for two years and can't swim."),
            ("Piers", "Sylvain", "The camp", "sawyer at the timber yard",
                "He works the top of the big saw. Remi works the other end."),
            ("Emmet", "Remi", "The camp", "sawyer at the timber yard",
                "He works the bottom of the big saw, with Sylvain on top."),
            ("Ansel", "Ansel", "The camp", "woodcutter in the East Court",
                "He splits firewood in the East Court and sleeps in the bunkhouse there. When he can."),
            ("NightGuard", "Wim", "The Company", "guard, night patrol",
                "He should be patrolling the fields at night. He sleeps in the East Court bunkhouse, in any bed he likes."),
        };

        internal const string KEEL_WAS = "He runs the Company store from a table in the yard. He doesn't like the prices any more than I do, but he charges them.";
        internal const string KEEL_NOTE = "He runs the Company store, next to the forge. He doesn't like the prices any more than I do, but he charges them.";

        [MenuItem("Tools/NPCs/2. Create Camp Cast Assets")]
        private static void Menu() => GameLog.Info(TAG, Create());

        public static string Create()
        {
            if (CampCastHeads.Refusal() is string refusal) return refusal;
            var missing = new List<string>();
            foreach (string template in Templates.Values) Need<NPCEntity>(template, missing);
            foreach ((string path, _, _) in Renames) Need<NPCEntity>(path, missing);
            Need<GlossaryCatalogSO>(GlossaryDataBuilder.CatalogPath, missing);
            foreach (string kit in new[] { KITE_SHIELD, WORK_CLOTHES }) if (Item(kit) == null) missing.Add(kit);
            foreach (CampCast.Member man in CampCast.Members)
            {
                if (CampCastHeads.Appearance(man.Head + CampCastHeads.TALKING) == null) missing.Add($"HeadAppearance_{man.Head}{CampCastHeads.TALKING} (bake the heads first)");
                Need<SkinToneSO>(Tone(man), missing);
                Need<NpcVoiceSO>(Voice(man), missing);
                foreach ((string item, _, _) in man.Carries) if (Item(item) == null) missing.Add($"{item} in {ITEMS}");
                if (man.Wears != null && Item(man.Wears) == null) missing.Add($"{man.Wears} in {ITEMS}");
            }
            if (missing.Count > 0) return $"REFUSED, nothing was made. Missing: {string.Join(", ", missing.Distinct())}.";

            var report = new List<string>();
            foreach (CampCast.Member man in CampCast.Members) Entity(man, report);
            foreach (CampCastDialogues.Topic topic in CampCastDialogues.Topics) Dialogue(topic, report);
            foreach ((string path, string was, string name) in Renames)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>(path);
                if (npc.entityName != was) continue;
                npc.entityName = name;
                EditorUtility.SetDirty(npc);
                report.Add($"{npc.name} is called {name}");
            }
            GlossaryEntries(report);
            AssetDatabase.SaveAssets();
            NPCMemoriesAutoSync.SyncAllNpcMemories();
            report.Add(GlossaryDataBuilder.Refresh());
            AssetDatabase.SaveAssets();
            report.Add($"voices listed in {VoicesListFile.Write()}");
            return string.Join("\n", report);
        }

        // ------------------------------------------------------------------------------------------------------------------- men

        internal static string FactPath(CampCast.Member man) => man.Trade == CampCast.Trade.Named
            ? $"{CampCast.NPCS}/{man.Folder}/Facts/KilledFact_{man.Name}.asset"
            : $"{GENERIC_FACTS}/KilledFact_{man.Name}.asset";

        private static string Tone(CampCast.Member man) => $"{TONES}/Tone_{man.Tone}.asset";
        private static string Voice(CampCast.Member man) => $"{VOICES}/Voice_{man.Voice}.asset";

        internal static void Entity(CampCast.Member man, List<string> report)
        {
            var fact = Asset<KilledFact>(FactPath(man), f => f.Init(Guid.NewGuid().ToString()), report);
            var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>(man.AssetPath);
            if (npc == null)
            {
                npc = ScriptableObject.CreateInstance<NPCEntity>();
                EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<NPCEntity>(Templates[man.Trade]), npc);
                npc.name = $"NPC_{man.Name}";
                npc.entityName = man.DisplayName;
                npc.memories = new List<NPCMemoryEntrySO>();
                var fresh = new SerializedObject(npc);
                foreach (string own in new[] { "_killedFact", "_metFact", "_head", "_skinTone", "_voice", "_serviceFaction", "_brushOffBarks" })
                    fresh.FindProperty(own).objectReferenceValue = null;
                foreach (string list in new[] { "_ownBarks", "_relationshipConditions", "_recoveryConditions" }) fresh.FindProperty(list).ClearArray();
                fresh.FindProperty("_voiceIsTemporary").boolValue = true;   // lent: no line of his is recorded in it
                if (man.Shield)
                {
                    SerializedProperty kit = fresh.FindProperty("_startingEquipment");
                    kit.arraySize++;
                    kit.GetArrayElementAtIndex(kit.arraySize - 1).objectReferenceValue = Item(KITE_SHIELD);
                }
                if (man.Wears != null)
                {
                    SerializedProperty kit = fresh.FindProperty("_startingEquipment");
                    kit.arraySize = 1;
                    kit.GetArrayElementAtIndex(0).objectReferenceValue = Item(man.Wears);
                }
                fresh.ApplyModifiedPropertiesWithoutUndo();
                EnsureFolder(man.AssetPath);
                AssetDatabase.CreateAsset(npc, man.AssetPath);
                report.Add($"made {npc.name}");
            }
            var so = new SerializedObject(npc);
            Fill(so, "_killedFact", fact);
            SerializedProperty worn = so.FindProperty("_startingEquipment");
            if (worn.arraySize == 0)
            {
                worn.arraySize = 1;
                worn.GetArrayElementAtIndex(0).objectReferenceValue = Item(WORK_CLOTHES);
                report.Add($"{npc.name} wears {WORK_CLOTHES}");
            }
            Fill(so, "_head", CampCastHeads.Appearance(man.Head + CampCastHeads.TALKING));
            Fill(so, "_skinTone", AssetDatabase.LoadAssetAtPath<SkinToneSO>(Tone(man)));
            Fill(so, "_voice", AssetDatabase.LoadAssetAtPath<NpcVoiceSO>(Voice(man)));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------------------------------------------------- small talk

        /// <summary>One topic: start, text nodes, the choice node with the last line of the opening, the answers, the memory.</summary>
        private static void Dialogue(CampCastDialogues.Topic topic, List<string> report)
        {
            // The memory is made last: with it, the topic is whole and belongs to whoever edits it.
            if (AssetDatabase.LoadAssetAtPath<NPCMemoryEntrySO>(topic.MemoryPath) != null) return;
            string folder = topic.Directory;
            DialogueFact once = topic.OnceFact == null ? null
                : Asset<DialogueFact>(topic.FactPath, f => f.Init(topic.OnceFact.Substring("DialogueFact_".Length)), report);

            var options = new ChoiceOption[topic.Choices.Length];
            for (int i = 0; i < options.Length; i++)
            {
                CampCastDialogues.Choice choice = topic.Choices[i];
                options[i] = new ChoiceOption { text = choice.Says, nextNode = Chain($"{folder}/Text_{topic.Base}_{choice.Key}", choice.Reply, choice.Reply.Length, null) };
            }
            CampCastDialogues.Line last = topic.Opening[topic.Opening.Length - 1];
            var node = Node<ChoiceDialogueNode>($"{folder}/Choice_{topic.Base}.asset", last.Text, last.Mood, null, n => n.choices = options);
            DialogueNode first = Chain($"{folder}/Text_{topic.Base}", topic.Opening, topic.Opening.Length - 1, node);
            var start = Node<StartDialogueNode>($"{folder}/Start_{topic.Base}.asset", topic.Start, DialogueMood.Neutral, first, n => n.dialogueFact = once);

            Asset<NPCMemoryEntrySO>(topic.MemoryPath, memory =>
            {
                memory.unlockConditions = Array.Empty<Fact>();
                memory.invalidationConditions = once == null ? Array.Empty<Fact>() : new Fact[] { once };
                memory.effects = new NPCMemoryEffects { startdialog = start };
            }, report);
        }

        /// <summary>The first <paramref name="count"/> lines as text nodes (<c>name</c>, <c>name_2</c>…) that lead to <paramref name="then"/>; that node itself when there are none.</summary>
        private static DialogueNode Chain(string path, CampCastDialogues.Line[] lines, int count, DialogueNode then)
        {
            for (int i = count - 1; i >= 0; i--)
                then = Node<TextDialogueNode>($"{path}{(i == 0 ? "" : $"_{i + 1}")}.asset", lines[i].Text, lines[i].Mood, then, null);
            return then;
        }

        private static T Node<T>(string path, string text, DialogueMood mood, DialogueNode next, Action<T> more) where T : DialogueNode
        {
            var node = AssetDatabase.LoadAssetAtPath<T>(path);
            if (node != null) return node;
            node = ScriptableObject.CreateInstance<T>();
            node.text = text;
            node.nextNode = next;
            more?.Invoke(node);
            EnsureFolder(path);
            AssetDatabase.CreateAsset(node, path);
            var so = new SerializedObject(node);
            so.FindProperty("_mood").intValue = (int)mood;
            so.FindProperty("_id").stringValue = AssetDatabase.AssetPathToGUID(path);   // OnValidate has not run on it yet
            so.ApplyModifiedPropertiesWithoutUndo();
            return node;
        }

        // --------------------------------------------------------------------------------------------------------------- glossary

        private static void GlossaryEntries(List<string> report)
        {
            var catalog = new SerializedObject(AssetDatabase.LoadAssetAtPath<GlossaryCatalogSO>(GlossaryDataBuilder.CatalogPath));
            SerializedProperty people = catalog.FindProperty("_people");
            foreach ((string key, string name, string group, string role, string note) in People)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>(CampCast.Members.FirstOrDefault(m => m.Folder == key)?.AssetPath
                    ?? AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:NPCEntity", new[] { $"{CampCast.NPCS}/{key}" }).First()));
                string path = $"{PEOPLE}/Glossary_{key}.asset";
                var entry = AssetDatabase.LoadAssetAtPath<GlossaryEntrySO>(path);
                if (entry == null)
                {
                    entry = ScriptableObject.CreateInstance<GlossaryEntrySO>();
                    var so = new SerializedObject(entry);
                    so.FindProperty("_kind").intValue = (int)GlossaryKind.Person;
                    so.FindProperty("_displayName").stringValue = name;
                    so.FindProperty("_group").stringValue = group;
                    so.FindProperty("_role").stringValue = role;
                    so.FindProperty("_npc").objectReferenceValue = npc;
                    so.FindProperty("_note").stringValue = note;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.CreateAsset(entry, path);
                    report.Add($"made {entry.name}");
                }
                int after = -1;
                bool listed = false;
                for (int i = 0; i < people.arraySize; i++)
                {
                    var other = people.GetArrayElementAtIndex(i).objectReferenceValue as GlossaryEntrySO;
                    listed |= other == entry;
                    if (other != null && new SerializedObject(other).FindProperty("_group").stringValue == group) after = i;
                }
                if (listed) continue;
                int at = after < 0 ? people.arraySize : after + 1;
                people.InsertArrayElementAtIndex(at);
                people.GetArrayElementAtIndex(at).objectReferenceValue = entry;
            }
            catalog.ApplyModifiedPropertiesWithoutUndo();

            var keel = AssetDatabase.LoadAssetAtPath<GlossaryEntrySO>($"{PEOPLE}/Glossary_Storekeeper.asset");
            if (keel == null) return;
            var shop = new SerializedObject(keel);
            if (shop.FindProperty("_displayName").stringValue == "The Storekeeper") shop.FindProperty("_displayName").stringValue = "Donato Conti";
            if (shop.FindProperty("_note").stringValue == KEEL_WAS) shop.FindProperty("_note").stringValue = KEEL_NOTE;
            if (shop.ApplyModifiedPropertiesWithoutUndo()) report.Add("Glossary_Storekeeper: his name and his store");
        }

        // ---------------------------------------------------------------------------------------------------------------- helpers

        internal static ItemSO Item(string name) => AssetDatabase.FindAssets($"{name} t:ItemSO", new[] { ITEMS })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p) == name)
            .Select(AssetDatabase.LoadAssetAtPath<ItemSO>).FirstOrDefault();

        internal static void Fill(SerializedObject so, string property, Object value)
        {
            SerializedProperty reference = so.FindProperty(property);
            if (reference.objectReferenceValue == null) reference.objectReferenceValue = value;
        }

        internal static T Asset<T>(string path, Action<T> set, List<string> report) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            set(asset);
            EnsureFolder(path);
            AssetDatabase.CreateAsset(asset, path);
            report.Add($"made {asset.name}");
            return asset;
        }

        private static void Need<T>(string path, List<string> missing) where T : Object
        {
            if (AssetDatabase.LoadAssetAtPath<T>(path) == null) missing.Add(path);
        }

        internal static void EnsureFolder(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            EnsureFolder(folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        }
    }
}
