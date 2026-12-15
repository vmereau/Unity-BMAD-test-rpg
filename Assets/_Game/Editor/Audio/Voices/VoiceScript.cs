using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Audio;
using Game.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// The lines of one recording session (spec-voice-clip-tools), in a folder of its own outside <c>Assets/</c>:
    /// <c>script.txt</c> is pasted into ElevenLabs, <c>script.json</c> remembers which line is which. The recording is added
    /// to the folder on import and kept, so it can be cut again without new credits.
    /// </summary>
    [Serializable]
    public class VoiceScript
    {
        [Serializable]
        public class Entry
        {
            /// <summary>GUID of the bark set or dialogue node.</summary>
            public string source;
            /// <summary>Its name, for people reading the file.</summary>
            public string sourceName;
            public int lineId;
            public string delivery;
            /// <summary>What is recorded, even if the asset's text changes later.</summary>
            public string text;
        }

        /// <summary>A recording of this script that was imported, and the plan it was made on.</summary>
        [Serializable]
        public class Recording
        {
            public string file;
            public string plan;
        }

        public const string ROOT = "Tools/Voices/recordings";
        private const string JSON = "script.json";
        private const string TEXT = "script.txt";

        public string voice;
        public string date;
        /// <summary>The voice's origin when the script was written: what its recordings are made with, even if the voice
        /// asset changes later.</summary>
        public VoiceOrigin origin = new();
        public List<Recording> recordings = new();
        public List<Entry> lines = new();

        public VoicePlan PlanOf(string file) =>
            Enum.TryParse(recordings.Find(r => r.file == file)?.plan, out VoicePlan plan) ? plan : VoicePlan.Unknown;

        public void SetPlan(string file, VoicePlan plan)
        {
            recordings.RemoveAll(r => r.file == file);
            recordings.Add(new Recording { file = file, plan = plan.ToString() });
        }

        /// <summary>Lines of a report to record: missing and outdated ones, the Free ones when asked, and any other picked by
        /// hand.</summary>
        public static List<SpokenLine> LinesToRecord(VoiceReport report, bool includeFree, Func<SpokenLine, bool> again = null) =>
            report.Rows.Where(r => !r.Plays || (includeFree && r.CannotShip) || (again != null && again(r.Line)))
                .Select(r => r.Line).ToList();

        public static VoiceScript Create(NpcVoiceSO voice, IEnumerable<SpokenLine> lines, DateTime now) => new()
        {
            voice = voice.name,
            date = now.ToString("yyyy-MM-dd"),
            origin = JsonUtility.FromJson<VoiceOrigin>(JsonUtility.ToJson(voice.Origin)), // a copy
            lines = lines.Select(l => new Entry
            {
                source = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(l.Source)),
                sourceName = l.Source.name,
                lineId = l.Id,
                delivery = l.Delivery.ToString(),
                text = l.Text,
            }).ToList(),
        };

        /// <summary>Text for the ElevenLabs website: one paragraph per line, with the acting tag of its delivery.</summary>
        public string ToRecordingText()
        {
            var text = new StringBuilder();
            foreach (Entry entry in lines)
            {
                string spoken = string.Join(" ", entry.text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
                text.Append(Tag(DeliveryOf(entry))).Append(spoken).Append("\n\n");
            }
            return text.ToString().TrimEnd() + "\n";
        }

        /// <summary>Tags checked by ear in the listening test (ElevenLabs research, 2026-12-15).</summary>
        private static string Tag(BarkDelivery delivery) => delivery switch
        {
            BarkDelivery.Shout => "[shouting] ",
            BarkDelivery.Threat => "[low, threatening] ",
            BarkDelivery.Whisper => "[whispering] ",
            _ => string.Empty,
        };

        public static BarkDelivery DeliveryOf(Entry entry) =>
            Enum.TryParse(entry.delivery, out BarkDelivery delivery) ? delivery : BarkDelivery.Plain;

        /// <summary>Saves both files in a new folder <c>recordings/&lt;Voice&gt;/&lt;date time&gt;/</c> and returns it.</summary>
        public string SaveNew(DateTime now)
        {
            string name = $"{ROOT}/{voice}/{now:yyyy-MM-dd_HHmm}", folder = name;
            for (int i = 2; Directory.Exists(folder); i++) folder = $"{name}_{i}";
            Directory.CreateDirectory(folder);
            File.WriteAllText($"{folder}/{TEXT}", ToRecordingText());
            Save(folder);
            return folder;
        }

        /// <summary>The session a clip was cut in ("2026-12-15_1713"); sessions sort by time. Empty for a clip from elsewhere.</summary>
        public static string SessionOf(string sourceFile)
        {
            if (string.IsNullOrEmpty(sourceFile) || !sourceFile.StartsWith(ROOT + "/")) return string.Empty;
            string[] parts = sourceFile.Substring(ROOT.Length + 1).Split('/');
            return parts.Length == 3 ? parts[1] : string.Empty;
        }

        public void Save(string folder) => File.WriteAllText($"{folder}/{JSON}", JsonUtility.ToJson(this, true) + "\n");

        public static VoiceScript Load(string folder)
        {
            string path = $"{folder}/{JSON}";
            return File.Exists(path) ? JsonUtility.FromJson<VoiceScript>(File.ReadAllText(path)) : null;
        }

        /// <summary>The voice's session folders, newest first.</summary>
        public static string[] FoldersOf(NpcVoiceSO voice)
        {
            string root = $"{ROOT}/{voice.name}";
            return Directory.Exists(root)
                ? Directory.GetDirectories(root).Select(d => d.Replace('\\', '/')).OrderByDescending(d => d, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }
    }
}
