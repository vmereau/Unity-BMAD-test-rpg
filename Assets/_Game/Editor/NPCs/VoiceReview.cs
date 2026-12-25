using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Writes the approved lines of a voice review (<c>/NPC:review-voice</c>, <c>docs/Dialogue/voice-review/&lt;Npc&gt;.md</c>) into the NPC's assets.
    /// Only the numbers given are written, and only the words change: links, facts, moods, ids and voice settings stay. One entry that
    /// can't be written (its old text is no longer in the asset, the new one is too long) refuses the whole call.
    /// </summary>
    public static class VoiceReview
    {
        public struct Entry
        {
            public int Number;
            public string Asset, Was, Now;
        }

        /// <param name="review">Path of the review, from the project's root.</param>
        /// <param name="approved">The entry numbers the user said yes to.</param>
        public static string Apply(string review, params int[] approved)
        {
            string file = File.ReadAllText(review);
            Match folder = Regex.Match(file, @"^folder: (\S+)", RegexOptions.Multiline);
            if (!folder.Success) throw new ArgumentException($"{review}: no \"folder:\" line");
            string root = $"{CampCast.NPCS}/{folder.Groups[1].Value}";
            if (!AssetDatabase.IsValidFolder(root)) throw new ArgumentException($"{root} does not exist");

            Dictionary<int, Entry> entries = Parse(file).ToDictionary(e => e.Number);
            var pending = new List<SerializedProperty>();
            var texts = new List<string>();
            foreach (int number in approved.Distinct())
            {
                if (!entries.TryGetValue(number, out Entry entry)) throw new ArgumentException($"{review}: no entry {number}");
                DialogueWriter.Check(entry.Now, entry.Asset);
                List<SerializedProperty> found = Find(root, entry);
                if (found.Count == 0) throw new ArgumentException($"{number}. {entry.Asset}: the text under Was is not in the asset");
                pending.AddRange(found);
                texts.AddRange(found.Select(_ => entry.Now));
            }

            for (int i = 0; i < pending.Count; i++)
            {
                SerializedObject asset = pending[i].serializedObject;
                asset.Update();
                pending[i].stringValue = texts[i];
                asset.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset.targetObject);
            }
            AssetDatabase.SaveAssets();
            return $"{pending.Count} texts written for {approved.Distinct().Count()} entries";
        }

        /// <summary>The entries of a review: <c>### 3. AssetName</c>, then its <c>- **Was:**</c> and <c>- **Now:**</c> lines.</summary>
        internal static List<Entry> Parse(string file)
        {
            var entries = new List<Entry>();
            foreach (Match m in Regex.Matches(file.Replace("\r", ""), @"^### (\d+)\. (\S+)[^\n]*\n(.*?)(?=^### |^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline))
                entries.Add(new Entry
                {
                    Number = int.Parse(m.Groups[1].Value),
                    Asset = m.Groups[2].Value,
                    Was = Line(m.Groups[3].Value, "Was"),
                    Now = Line(m.Groups[3].Value, "Now"),
                });
            return entries;
        }

        private static string Line(string body, string label) =>
            Regex.Match(body, $@"^- \*\*{label}:\*\* (.+)$", RegexOptions.Multiline).Groups[1].Value.Trim();

        /// <summary>Every spoken text of the asset that reads as the entry's old one: the node's own line, an answer, a bark.</summary>
        private static List<SerializedProperty> Find(string root, Entry entry)
        {
            var found = new List<SerializedProperty>();
            foreach (string guid in AssetDatabase.FindAssets($"{entry.Asset} t:ScriptableObject", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != entry.Asset) continue;
                SerializedProperty at = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(path)).GetIterator();
                while (at.Next(true))
                    if (at.propertyType == SerializedPropertyType.String && at.name == "text" && at.stringValue == entry.Was)
                        found.Add(at.Copy());
            }
            return found;
        }
    }
}
