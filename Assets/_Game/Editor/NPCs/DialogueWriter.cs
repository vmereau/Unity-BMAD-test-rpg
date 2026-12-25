using System;
using System.IO;
using System.Linq;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Writes one NPC's topics as assets, laid out and named as <c>Data/NPCs/DIALOGUE.md</c> asks: <c>Dialogues/&lt;Topic&gt;/Start_ | Text_ |
    /// Choice_&lt;Npc&gt;_&lt;Topic&gt;[_&lt;Key&gt;]</c>, <c>Memories/Mem_&lt;Npc&gt;_&lt;Topic&gt;</c>. For quest builds done through MCP <c>execute_code</c>.
    /// What exists is written again with the words given, and keeps its GUID, its seen id and its voice settings. A line over the limit, an
    /// empty one or a dash is refused before anything is written. <see cref="Save"/> at the end: it also puts the memories in the NPC's list.
    /// </summary>
    public sealed class DialogueWriter
    {
        public const int MAX_LINE = 300;

        private readonly string _folder, _npc;
        private string _topic;

        /// <summary>Ticks Voiced on every line written: for an NPC whose voice is his own (Hobb). Left off, the box isn't touched.</summary>
        public bool Voiced;

        /// <param name="folder">Folder under <c>Data/NPCs</c>, or a whole <c>Assets/</c> path (the pages of a <c>ReadableObject</c>: <c>Data/Readables</c>).</param>
        /// <param name="npc">Name used in the assets, when it isn't the folder's.</param>
        public DialogueWriter(string folder, string npc = null)
        {
            _folder = folder.StartsWith("Assets/") ? folder : $"{CampCast.NPCS}/{folder}";
            _npc = npc ?? Path.GetFileName(folder);
            if (!AssetDatabase.IsValidFolder(_folder)) throw new ArgumentException($"{_folder} does not exist");
        }

        /// <summary>The topic every node written from here on belongs to.</summary>
        public DialogueWriter Topic(string topic)
        {
            _topic = topic;
            return this;
        }

        /// <summary>A line of the NPC. <paramref name="key"/>: null for the topic's first line.</summary>
        public TextDialogueNode Say(string key, string text, DialogueNode next = null, DialogueMood mood = DialogueMood.Neutral) =>
            Node<TextDialogueNode>("Text", key, text, next, mood);

        /// <summary>A line with answers under it; fill them with <see cref="Answers"/> (an answer may lead back to it).</summary>
        public ChoiceDialogueNode Ask(string key, string text, DialogueMood mood = DialogueMood.Neutral) =>
            Node<ChoiceDialogueNode>("Choice", key, text, null, mood);

        public static ChoiceDialogueNode Answers(ChoiceDialogueNode node, params ChoiceOption[] options)
        {
            foreach (ChoiceOption option in options) Check(option.text, node.name);
            node.choices = options;
            EditorUtility.SetDirty(node);
            return node;
        }

        /// <summary>An answer of the player: where it leads, and the facts it sets.</summary>
        public static ChoiceOption Answer(string text, DialogueNode next, params DialogueFact[] facts) => new ChoiceOption
        {
            text = text,
            nextNode = next,
            dialogueFact = facts.Length > 0 ? facts[0] : null,
            extraFacts = facts.Skip(1).ToArray(),
        };

        /// <summary>The topic's entry: what the player says to open it, and the fact set once it has played (null = it stays).</summary>
        public StartDialogueNode Start(string label, DialogueNode next, DialogueFact played = null)
        {
            if (next == null) throw new ArgumentException($"{_npc}_{_topic}: nothing after the start");
            var start = Node<StartDialogueNode>("Start", null, label, next, DialogueMood.Neutral);
            start.dialogueFact = played;
            EditorUtility.SetDirty(start);
            return start;
        }

        /// <summary>The memory that shows a topic, or gates a choice when <paramref name="start"/> is null.</summary>
        public NPCMemoryEntrySO Memory(string name, StartDialogueNode start, Fact[] unlock, Fact[] invalidate)
        {
            if (unlock.Concat(invalidate).Any(f => f == null)) throw new ArgumentException($"Mem_{_npc}_{name}: an empty condition");
            var memory = Asset<NPCMemoryEntrySO>($"{_folder}/Memories/Mem_{_npc}_{name}.asset");
            memory.unlockConditions = unlock;
            memory.invalidationConditions = invalidate;
            memory.effects = new NPCMemoryEffects { startdialog = start };
            EditorUtility.SetDirty(memory);
            return memory;
        }

        /// <summary>A topic the NPC opens a talk with by himself, once (<see cref="NPCPresence"/> in the open scene, to be saved after).</summary>
        public static void Opener(NPCPresence npc, Fact condition, StartDialogueNode topic, WorldFact played)
        {
            if (npc == null || condition == null || topic == null || played == null) throw new ArgumentException("an opener needs its NPC, its condition, its topic and its played fact");
            var so = new SerializedObject(npc);
            SerializedProperty list = so.FindProperty("_talkOpeners");
            int at = 0;
            while (at < list.arraySize && list.GetArrayElementAtIndex(at).FindPropertyRelative("topic").objectReferenceValue != topic) at++;
            if (at == list.arraySize) list.arraySize++;
            SerializedProperty opener = list.GetArrayElementAtIndex(at);
            opener.FindPropertyRelative("condition").objectReferenceValue = condition;
            opener.FindPropertyRelative("topic").objectReferenceValue = topic;
            opener.FindPropertyRelative("played").objectReferenceValue = played;
            opener.FindPropertyRelative("cancelWhenWitnessed").boolValue = false;   // a new element copies the last one
            so.ApplyModifiedProperties();
        }

        public static void Save()
        {
            AssetDatabase.SaveAssets();
            NPCMemoriesAutoSync.SyncAllNpcMemories();
            AssetDatabase.SaveAssets();
        }

        private T Node<T>(string prefix, string key, string text, DialogueNode next, DialogueMood mood) where T : DialogueNode
        {
            if (string.IsNullOrEmpty(_topic)) throw new InvalidOperationException("Topic() first");
            string name = $"{prefix}_{_npc}_{_topic}{(string.IsNullOrEmpty(key) ? "" : "_" + key)}";
            Check(text, name);
            string path = $"{_folder}/Dialogues/{_topic}/{name}.asset";
            var node = Asset<T>(path);
            node.text = text;
            node.nextNode = next;
            var so = new SerializedObject(node);
            so.FindProperty("_mood").intValue = (int)mood;
            so.FindProperty("_id").stringValue = AssetDatabase.AssetPathToGUID(path);   // OnValidate ran before the asset had one
            if (Voiced && prefix != "Start") so.FindProperty("_voiced").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(node);
            return node;
        }

        internal static void Check(string text, string where)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException($"{where}: no text");
            if (text.Length > MAX_LINE) throw new ArgumentException($"{where}: {text.Length} characters, {MAX_LINE} at most");
            if (text.IndexOf('\u2014') >= 0 || text.IndexOf('\u2013') >= 0) throw new ArgumentException($"{where}: a dash in \"{text}\"");
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
