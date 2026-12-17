using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game.Audio;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Makes the mouth data of recorded lines (spec-npc-talking-head-prototype): runs Rhubarb Lip Sync on each clip's WAV
    /// with the words it says, and stores the result on the take (<see cref="VoiceClip.mouth"/>). The program is not in the
    /// repository: unzip the Windows release 1.14.0 into <c>Tools/Voices/rhubarb/</c> (see Scripts/Audio/CLAUDE.md).
    /// MCP: <c>return Game.Editor.Audio.LipSyncBaker.Bake(voice);</c>
    /// </summary>
    public static class LipSyncBaker
    {
        private const string TAG = "[LipSync]";
        private const string RHUBARB = "Tools/Voices/rhubarb/rhubarb.exe";
        private const int TIMEOUT_MS = 120000;

        [Serializable] private class Output { public List<Cue> mouthCues = new(); }
        [Serializable] private class Cue { public float start; public float end; public string value; }

        [MenuItem("Tools/Audio/Make Lip Sync Data", true)]
        private static bool CanBakeSelected() => Selection.activeObject is NpcVoiceSO;

        [MenuItem("Tools/Audio/Make Lip Sync Data")]
        private static void BakeSelected() => GameLog.Info(TAG, Bake((NpcVoiceSO)Selection.activeObject));

        /// <summary>Makes the data of every clip of <paramref name="voice"/> that has none (all of them with <paramref name="again"/>).</summary>
        public static string Bake(NpcVoiceSO voice, bool again = false)
        {
            if (!File.Exists(RHUBARB))
                throw new FileNotFoundException($"{RHUBARB} is missing: unzip Rhubarb Lip Sync 1.14.0 for Windows there.");
            List<VoiceClip> takes = voice.Clips.Where(c => c?.clip != null && (again || c.mouth == null || c.mouth.IsEmpty)).ToList();
            // Asset paths on the main thread; the program runs once per clip, several clips at a time.
            string[] files = takes.Select(t => Path.GetFullPath(AssetDatabase.GetAssetPath(t.clip))).ToArray();
            var results = new string[takes.Count];
            var errors = new string[takes.Count];
            EditorUtility.DisplayProgressBar("Lip sync", $"{voice.name}: {takes.Count} clips…", 0.5f);
            try
            {
                Parallel.For(0, takes.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) }, i =>
                {
                    try { results[i] = Run(files[i], takes[i].recordedText, i); }
                    catch (Exception error) { errors[i] = error.Message; }
                });
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            int made = 0;
            for (int i = 0; i < takes.Count; i++)
            {
                if (errors[i] != null) continue;
                try
                {
                    takes[i].mouth = Read(results[i]);
                    made++;
                }
                catch (Exception error) when (error is InvalidOperationException or ArgumentException)
                {
                    errors[i] = error.Message;
                }
            }
            EditorUtility.SetDirty(voice);
            AssetDatabase.SaveAssetIfDirty(voice);
            IEnumerable<string> problems = takes.Select((t, i) => errors[i] == null ? null : $"{t.clip.name}: {errors[i]}").Where(p => p != null);
            return $"{voice.name}: lip sync made for {made} of {takes.Count} clips.\n{string.Join("\n", problems)}";
        }

        /// <summary>Pure: Rhubarb's JSON as a track. Positions that repeat are merged.</summary>
        public static MouthTrack Read(string json)
        {
            var output = JsonUtility.FromJson<Output>(json);
            if (output?.mouthCues == null || output.mouthCues.Count == 0) throw new InvalidOperationException("no mouth positions in the result");
            var changes = new List<(float, MouthShape)>();
            foreach (Cue cue in output.mouthCues)
            {
                MouthShape shape = cue.value == "X" ? MouthShape.Rest
                    : Enum.TryParse(cue.value, out MouthShape parsed) ? parsed
                    : throw new InvalidOperationException($"unknown mouth position '{cue.value}'");
                if (changes.Count == 0 || changes[^1].Item2 != shape) changes.Add((cue.start, shape));
            }
            return MouthTrack.From(changes);
        }

        private static string Run(string wav, string words, int job)
        {
            string folder = Path.GetFullPath($"Temp/LipSync/{job}");
            Directory.CreateDirectory(folder);
            string dialog = Path.Combine(folder, "words.txt"), result = Path.Combine(folder, "result.json");
            File.WriteAllText(dialog, words, new UTF8Encoding(false));
            if (File.Exists(result)) File.Delete(result);
            var start = new System.Diagnostics.ProcessStartInfo(Path.GetFullPath(RHUBARB),
                $"-q -f json --threads 1 -d \"{dialog}\" -o \"{result}\" \"{wav}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start);
            var errors = new StringBuilder();
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (errors) errors.AppendLine(e.Data); };
            process.OutputDataReceived += (_, _) => { }; // a full pipe would block the program
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
            if (!process.WaitForExit(TIMEOUT_MS))
            {
                process.Kill();
                process.WaitForExit(); // frees its files
                throw new InvalidOperationException("took more than 2 minutes and was stopped");
            }
            process.WaitForExit(); // the last error lines
            if (process.ExitCode != 0 || !File.Exists(result)) throw new InvalidOperationException($"Rhubarb failed: {errors}");
            return File.ReadAllText(result);
        }
    }
}
