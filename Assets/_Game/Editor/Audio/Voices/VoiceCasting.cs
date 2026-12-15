using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Audio;
using Game.Dialogue;
using Game.NPC;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Giving an NPC a voice, step by step: what each voice would need for it, a new voice asset, the script of its lines, the
    /// link. The link comes last, so that an NPC never speaks with a voice that has no clips yet. Used by the
    /// <c>/NPC:voice</c> command through MCP, e.g. <c>return Game.Editor.Audio.VoiceCasting.Overview("Cook");</c>
    /// </summary>
    public static class VoiceCasting
    {
        public const string VOICE_FOLDER = "Assets/_Game/Data/Audio/Voices";

        /// <summary>By folder or asset name: "Cook" or "NPC_Cook".</summary>
        public static NPCEntity Npc(string name)
        {
            string asset = name.StartsWith("NPC_") ? name : "NPC_" + name;
            return VoiceLineCatalog.Load().Npcs.Find(n => string.Equals(n.name, asset, StringComparison.OrdinalIgnoreCase))
                   ?? throw new InvalidOperationException($"No NPC named {asset}.");
        }

        public static NpcVoiceSO Voice(string name) =>
            VoiceLineCatalog.AllVoices().Find(v => v.name == name) ?? throw new InvalidOperationException($"No voice named {name}.");

        /// <summary>The NPC's voice today, its dialogue texts, and for every voice: who it sounds like, who uses it, and what it
        /// would still have to record for this NPC.</summary>
        public static string Overview(string npcName)
        {
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            NPCEntity npc = Npc(npcName);
            List<DialogueNode> unvoiced = SpokenNodes(npc).Where(n => !n.Spoken.IsVoiced).ToList();
            var text = new StringBuilder();
            text.AppendLine($"{VoicesListFile.NpcName(npc)}: " + (npc.Voice == null ? "no voice" : npc.Voice.name) +
                            (npc.VoiceIsTemporary ? " (for now)" : string.Empty));
            text.AppendLine($"Dialogue texts not voiced yet: {unvoiced.Count} ({unvoiced.Sum(n => n.text.Length)} characters), in no count below.");
            foreach (NpcVoiceSO voice in VoiceLineCatalog.AllVoices())
            {
                List<SpokenLine> missing = LinesToRecord(voice, npc, catalog);
                string users = string.Join(", ", catalog.Users(voice).Select(VoicesListFile.NpcName));
                text.AppendLine($"{voice.name}");
                text.AppendLine($"  sounds like: {(string.IsNullOrWhiteSpace(voice.SoundsLike) ? "unknown" : voice.SoundsLike)}");
                text.AppendLine($"  used by: {(users.Length == 0 ? "no NPC" : users)}");
                text.AppendLine($"  for {npc.name}: {missing.Count} lines to record ({missing.Sum(l => l.Text.Length)} characters); " +
                                $"{VoiceReleaseCheck.NotShippable(voice).Count()} clips of this voice can't ship");
            }
            return text.ToString();
        }

        /// <summary>The lines this NPC can say that don't play in this voice yet, linked to it or not.</summary>
        public static List<SpokenLine> LinesToRecord(NpcVoiceSO voice, NPCEntity npc, VoiceLineCatalog catalog) =>
            catalog.LinesOfNpc(npc).Where(l => !VoiceReport.RowFor(voice, l).Plays).ToList();

        /// <summary>Everything the NPC says in the dialogue window: every node of its folder but the topic labels.</summary>
        public static List<DialogueNode> SpokenNodes(NPCEntity npc) =>
            VoiceLineCatalog.All<DialogueNode>(Path.GetDirectoryName(AssetDatabase.GetAssetPath(npc)).Replace('\\', '/'))
                .Where(n => n is not StartDialogueNode && !string.IsNullOrWhiteSpace(n.text)).ToList();

        /// <summary>A new voice, used by no NPC yet. Name: <c>Voice_&lt;Type&gt;&lt;N&gt;_&lt;ElevenLabs name&gt;</c>.</summary>
        public static string Create(string name, string soundsLike, string vendorVoice, string vendorVoiceId, string foundIn)
        {
            string path = $"{VOICE_FOLDER}/{name}.asset";
            if (!name.StartsWith("Voice_")) throw new InvalidOperationException("A voice is named Voice_<Type><N>_<ElevenLabs name>.");
            if (File.Exists(path)) throw new InvalidOperationException($"{path} exists already.");
            NpcVoiceSO same = VoiceLineCatalog.AllVoices().Find(v => v.Origin.vendorVoiceId == vendorVoiceId);
            if (same != null) throw new InvalidOperationException($"{same.name} is this ElevenLabs voice already: link the NPC to it.");
            var voice = ScriptableObject.CreateInstance<NpcVoiceSO>();
            voice.SetSource(soundsLike, new VoiceOrigin
            {
                vendorVoice = vendorVoice, vendorVoiceId = vendorVoiceId, foundIn = foundIn,
                model = "eleven_v4", settings = "stability 50, similarity 75, English",
            });
            AssetDatabase.CreateAsset(voice, path);
            VoicesListFile.Write();
            return path;
        }

        /// <summary>Ticks Voiced on every dialogue text of the NPC, so that they are asked for. The delivery stays as set.</summary>
        public static string VoiceDialogues(string npcName)
        {
            List<DialogueNode> nodes = SpokenNodes(Npc(npcName)).Where(n => !n.Spoken.IsVoiced).ToList();
            foreach (DialogueNode node in nodes)
            {
                var so = new SerializedObject(node);
                so.FindProperty("_voiced").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(node);
            }
            return $"{nodes.Count} texts now voiced: {string.Join(", ", nodes.Select(n => n.name))}";
        }

        /// <summary>Saves the script of the lines this NPC needs from this voice. Returns its folder, then the text to record.</summary>
        public static string WriteScript(string voiceName, string npcName)
        {
            NpcVoiceSO voice = Voice(voiceName);
            List<SpokenLine> lines = LinesToRecord(voice, Npc(npcName), VoiceLineCatalog.Load());
            if (lines.Count == 0) return "Nothing to record.";
            VoiceScript script = VoiceScript.Create(voice, lines, DateTime.Now);
            return $"{script.SaveNew(DateTime.Now)}\n{script.ToRecordingText()}";
        }

        /// <summary>Links the NPC to the voice. Refused while lines it can say have no clip, unless <paramref name="evenIfSilent"/>.</summary>
        public static string Link(string npcName, string voiceName, bool evenIfSilent = false)
        {
            NPCEntity npc = Npc(npcName);
            NpcVoiceSO voice = Voice(voiceName);
            List<SpokenLine> silent = LinesToRecord(voice, npc, VoiceLineCatalog.Load());
            if (silent.Count > 0 && !evenIfSilent)
                throw new InvalidOperationException($"{npc.name} would be silent on {silent.Count} lines: record them first. " +
                                                    string.Join(" / ", silent.Take(5).Select(l => l.Text)));
            string before = npc.Voice == null ? "no voice" : npc.Voice.name;
            var so = new SerializedObject(npc);
            so.FindProperty("_voice").objectReferenceValue = voice;
            so.FindProperty("_voiceIsTemporary").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(npc);
            VoicesListFile.Write();
            return $"{npc.name}: {before} -> {voice.name}, {silent.Count} lines without a clip";
        }
    }
}
