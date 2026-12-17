using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Audio;
using Game.Core;
using Game.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Turns one long recording into one clip per line of its script (spec-voice-clip-tools): finds the words
    /// (<c>Tools/Voices/recognise.py</c>), cuts, trims and levels, writes <c>Art/Sounds/voices/&lt;Voice&gt;/*.wav</c> and stores
    /// each take in the voice asset. No clip changes when the recording doesn't fit its script.
    /// </summary>
    public static class VoiceRecordingImporter
    {
        private const string TAG = "[VoiceImport]";
        private const string PYTHON = "Tools/Playtest/.venv/Scripts/python.exe";
        private const string RECOGNISE = "Tools/Voices/recognise.py";
        /// <summary>Unity's own temporary folder: the decoded sound is large and never kept.</summary>
        private const string WORK_FOLDER = "Temp/VoiceRecording";
        private const string INSTALL = "Run from the project root:\nuv venv --python 3.12 Tools/Playtest/.venv\n" +
                                       "uv pip install --python Tools/Playtest/.venv/Scripts/python.exe faster-whisper";
        private const int TIMEOUT_MS = 15 * 60 * 1000;
        /// <summary>Below the loudness target by more than this (dB) = listed for review.</summary>
        private const float MAX_SHORTFALL = 0.5f;

        /// <summary>More sound than this (s) without a heard word = listed for review.</summary>
        private const float MAX_UNEXPLAINED = 0.25f;

        /// <summary>What <c>recognise.py</c> writes.</summary>
        [Serializable]
        private class WordsFile
        {
            public HeardWord[] words;
        }

        /// <summary>One line of the script, cut and ready to store.</summary>
        public class Take
        {
            public VoiceScript.Entry Entry;
            public VoiceCut Cut;
            /// <summary>Why to listen to it. Empty = nothing to check.</summary>
            public string Review = string.Empty;
            /// <summary>Why it can't be imported. Null = it can.</summary>
            public string Problem;
            /// <summary>Imported, but the line's text has changed since the script.</summary>
            public bool TextChanged;
            /// <summary>It replaced a take that had lip sync data, which belongs to that take.</summary>
            public bool LipSyncCleared;
        }

        /// <summary>
        /// Imports the recording <paramref name="audioFile"/> of the session <paramref name="folder"/>. Returns a report;
        /// throws <see cref="InvalidOperationException"/>, with nothing changed, when it can't be done. A recording once
        /// imported as Free is refused as Paid unless <paramref name="freeWasAMistake"/>.
        /// </summary>
        public static string Import(NpcVoiceSO voice, string folder, string audioFile, VoicePlan plan, bool freeWasAMistake = false)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            VoiceScript script = CheckInputs(voice, folder, audioFile, plan);
            string recording = KeptPath(folder, audioFile), file = Path.GetFileName(recording);
            VoicePlan before = script.PlanOf(file);
            if (before == VoicePlan.Free && plan == VoicePlan.Paid && !freeWasAMistake)
                throw new InvalidOperationException("This same recording was imported as Free before: a Free recording never becomes Paid.");

            string words = $"{folder}/{Path.GetFileNameWithoutExtension(file)}.words.json";
            string newWords = $"{WORK_FOLDER}/words.json", decoded = $"{WORK_FOLDER}/decoded.wav";
            Directory.CreateDirectory(WORK_FOLDER);
            File.Delete(newWords);
            if (File.Exists(words)) File.Copy(words, newWords);
            RunRecogniser(audioFile, decoded, newWords);
            HeardWord[] heard = JsonUtility.FromJson<WordsFile>(File.ReadAllText(newWords)).words;
            float[] samples = DecodeWav16(File.ReadAllBytes(decoded), out int rate);

            var unused = new List<Vector2>();
            List<Take> takes = CutLines(script, heard, samples, rate, unused);

            // It is this script's recording: from here on, keep it.
            if (!File.Exists(recording)) File.Copy(audioFile, recording);
            File.Copy(newWords, words, true);
            script.SetPlan(file, plan);
            script.Save(folder);
            try
            {
                Store(voice, script, takes, rate, plan, recording);
            }
            finally
            {
                VoicesListFile.Write();
            }

            string planNote = before != VoicePlan.Unknown && before != plan ? $"Plan changed from {before} to {plan}.\n" : string.Empty;
            string report = planNote + Describe(takes, unused);
            GameLog.Info(TAG, $"{voice.name}: {report}");
            return report;
        }

        private static VoiceScript CheckInputs(NpcVoiceSO voice, string folder, string audioFile, VoicePlan plan)
        {
            if (voice == null) throw new InvalidOperationException("Pick a voice first.");
            if (plan == VoicePlan.Unknown)
                throw new InvalidOperationException("Choose the ElevenLabs plan of this recording: Free clips can never be released.");
            if (!voice.Origin.IsKnown)
                throw new InvalidOperationException($"{voice.name} has no ElevenLabs voice name and ID: fill in its Origin first.");
            VoiceScript script = VoiceScript.Load(folder);
            if (script == null || script.lines.Count == 0) throw new InvalidOperationException($"No script in {folder}.");
            if (script.voice != voice.name)
                throw new InvalidOperationException($"This script was written for {script.voice}, not {voice.name}.");
            if (!File.Exists(audioFile)) throw new InvalidOperationException($"Recording not found: {audioFile}");
            if (!File.Exists(PYTHON)) throw new InvalidOperationException($"Speech recognition is not installed. {INSTALL}");
            return script;
        }

        // Where the original is kept, beside its script. Another recording of the same script gets its own name.
        private static string KeptPath(string folder, string audioFile)
        {
            string full = Path.GetFullPath(audioFile);
            if (Path.GetDirectoryName(full) == Path.GetFullPath(folder)) return $"{folder}/{Path.GetFileName(full)}";
            string extension = Path.GetExtension(audioFile).ToLowerInvariant(), target = $"{folder}/recording{extension}";
            byte[] bytes = File.ReadAllBytes(full);
            for (int i = 2; File.Exists(target) && !bytes.AsSpan().SequenceEqual(File.ReadAllBytes(target)); i++)
                target = $"{folder}/recording_{i}{extension}";
            return target;
        }

        private static void RunRecogniser(string recording, string decoded, string words)
        {
            var start = new System.Diagnostics.ProcessStartInfo(Path.GetFullPath(PYTHON),
                $"\"{Path.GetFullPath(RECOGNISE)}\" \"{Path.GetFullPath(recording)}\" " +
                $"\"{Path.GetFullPath(decoded)}\" \"{Path.GetFullPath(words)}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            EditorUtility.DisplayProgressBar("NPC voices", "Finding the words in the recording…", 0.3f);
            try
            {
                using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start);
                var errors = new StringBuilder();
                process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (errors) errors.AppendLine(e.Data); };
                process.OutputDataReceived += (_, _) => { }; // a full pipe would block the script
                process.BeginErrorReadLine();
                process.BeginOutputReadLine();
                if (!process.WaitForExit(TIMEOUT_MS))
                {
                    process.Kill();
                    throw new InvalidOperationException("Speech recognition took more than 15 minutes and was stopped.");
                }
                process.WaitForExit(); // the last error lines
                if (process.ExitCode != 0)
                    throw new InvalidOperationException($"Speech recognition failed:\n{errors}" +
                        (errors.ToString().Contains("ModuleNotFoundError") ? $"It is not fully installed. {INSTALL}" : string.Empty));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Pure: the takes of a script in a recording. Throws when the recording is clearly not this script's.</summary>
        public static List<Take> CutLines(VoiceScript script, IReadOnlyList<HeardWord> heard, float[] samples, int rate,
            List<Vector2> unused = null)
        {
            HeardLine[] lines = VoiceWordAligner.Align(script.lines.Select(l => l.text).ToList(), heard);
            int found = lines.Count(l => l.IsUsable);
            if (found * 2 < script.lines.Count)
                throw new InvalidOperationException($"Only {found} of {script.lines.Count} lines were found in this recording: " +
                                                    "is it the right file? Nothing was imported.");

            VoiceCut[] cuts = VoiceCutter.Cut(samples, rate, lines, unused);
            var takes = new List<Take>();
            for (int i = 0; i < lines.Length; i++)
            {
                var take = new Take { Entry = script.lines[i], Cut = cuts[i] };
                takes.Add(take);
                if (!lines[i].WasHeard) take.Problem = "not heard";
                else if (!lines[i].IsUsable) take.Problem = $"mostly not recognised, heard \"{lines[i].Text}\"";
                else if (cuts[i] == null) take.Problem = "no sound where its words are";
                if (take.Problem != null) continue;

                VoiceCutter.Level(take.Cut, rate, VoiceScript.DeliveryOf(take.Entry));
                var review = new List<string>();
                if (!lines[i].SaysTheText) review.Add($"heard \"{lines[i].Text}\"");
                if (take.Cut.Unexplained > MAX_UNEXPLAINED)
                    review.Add($"{take.Cut.Unexplained:F1} s of sound without recognised words: maybe another line");
                if (take.Cut.Shortfall > MAX_SHORTFALL) review.Add($"{take.Cut.Shortfall:F1} dB quieter than its delivery should be");
                take.Review = string.Join("; ", review);
            }
            return takes;
        }

        private static void Store(NpcVoiceSO voice, VoiceScript script, List<Take> takes, int rate, VoicePlan plan, string recording)
        {
            string folder = $"{VoicesListFile.FOLDER}/{voice.name}";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh(); // the folder must exist for Unity before its clips
            VoiceOrigin origin = script.origin.IsKnown ? script.origin : voice.Origin;
            try
            {
                for (int i = 0; i < takes.Count; i++)
                {
                    Take take = takes[i];
                    if (take.Problem != null) continue;
                    EditorUtility.DisplayProgressBar("NPC voices", take.Entry.text, (float)i / takes.Count);
                    var source = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(take.Entry.source));
                    SpokenLine current = VoiceLineCatalog.FindLine(source, take.Entry.lineId);
                    VoiceClip old = voice.Clips.FirstOrDefault(c =>
                        c != null && c.clip != null && c.source == source && c.lineId == take.Entry.lineId);
                    take.Problem = WhyNotStored(take.Entry, current, old, plan, recording);
                    if (take.Problem != null) continue;
                    take.TextChanged = !SpokenTextRules.SameWords(take.Entry.text, current.Text);

                    var clip = new VoiceClip
                    {
                        source = source,
                        lineId = take.Entry.lineId,
                        recordedText = take.Entry.text,
                        recording = new VoiceRecording
                        {
                            plan = plan,
                            delivery = VoiceScript.DeliveryOf(take.Entry),
                            vendorVoice = origin.vendorVoice,
                            vendorVoiceId = origin.vendorVoiceId,
                            model = origin.model,
                            settings = origin.settings,
                            date = script.date,
                            sourceFile = recording,
                            review = take.Review,
                        },
                    };
                    if (old != null && old.recording.sourceFile == recording) KeepDecisions(old, clip);
                    if (clip.recording.delivery != VoiceScript.DeliveryOf(take.Entry))
                        VoiceCutter.Level(take.Cut, rate, clip.recording.delivery);
                    try
                    {
                        string path = ClipPath(voice, folder, source, take.Entry);
                        WriteClip(path, take.Cut.Samples, rate);
                        clip.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        take.LipSyncCleared = old?.mouth != null && !old.mouth.IsEmpty;
                        voice.SetClip(clip);
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
                    {
                        take.Problem = e.Message; // the other lines are still worth storing
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssetIfDirty(voice);
            }
        }

        /// <summary>Why a take must not replace what is there. Null = store it.</summary>
        public static string WhyNotStored(VoiceScript.Entry entry, SpokenLine current, VoiceClip old, VoicePlan plan, string recording)
        {
            if (!current.HasText) return $"{entry.sourceName} no longer has this line";
            if (old == null || old.recording.sourceFile == recording) return null;
            if (string.CompareOrdinal(VoiceScript.SessionOf(old.recording.sourceFile), VoiceScript.SessionOf(recording)) > 0)
                return "it has a newer take";
            bool oldPlays = SpokenTextRules.SameWords(old.recordedText, current.Text);
            if (oldPlays && old.recording.plan == VoicePlan.Paid && plan != VoicePlan.Paid) return "it has a Paid take";
            return oldPlays && !SpokenTextRules.SameWords(entry.text, current.Text)
                ? "its text changed since this script, and the clip it has fits the new text" : null;
        }

        /// <summary>Cutting the same recording again keeps what was accepted with Keep.</summary>
        public static void KeepDecisions(VoiceClip old, VoiceClip take)
        {
            if (SpokenTextRules.SameWords(old.recordedText, take.recordedText)) take.recordedText = old.recordedText;
            take.recording.delivery = old.recording.delivery;
            take.recording.keptReview = old.recording.keptReview;
            if (!string.IsNullOrEmpty(take.recording.review) && take.recording.review == old.recording.keptReview)
                take.recording.review = string.Empty;
        }

        /// <summary>Brings an imported clip to the loudness of another delivery (Keep after a delivery change). A clip from
        /// elsewhere is left as it is.</summary>
        public static void Relevel(AudioClip clip, BarkDelivery delivery)
        {
            string path = AssetDatabase.GetAssetPath(clip);
            if (!path.StartsWith(VoicesListFile.FOLDER + "/")) return;
            var cut = new VoiceCut { Samples = DecodeWav16(File.ReadAllBytes(path), out int rate) };
            VoiceCutter.Level(cut, rate, delivery);
            WriteClip(path, cut.Samples, rate);
        }

        // All or nothing: a file Unity can't import never replaces a good one.
        private static void WriteClip(string path, float[] samples, int rate)
        {
            byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try
            {
                File.WriteAllBytes(path, AudioOnsetTrimmer.EncodeWav16(samples, 1, rate));
                ImportClip(path);
            }
            catch
            {
                if (before != null)
                {
                    File.WriteAllBytes(path, before);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
                else AssetDatabase.DeleteAsset(path);
                throw;
            }
        }

        // A new take goes over the old file, so its GUID stays. Two sets with the same name never share a file.
        private static string ClipPath(NpcVoiceSO voice, string folder, ScriptableObject source, VoiceScript.Entry entry)
        {
            foreach (VoiceClip old in voice.Clips)
            {
                if (old == null || old.clip == null || old.source != source || old.lineId != entry.lineId) continue;
                string oldPath = AssetDatabase.GetAssetPath(old.clip);
                if (oldPath.StartsWith(folder + "/")) return oldPath;
            }
            string path = $"{folder}/{source.name}_{entry.lineId}.wav";
            bool taken = voice.Clips.Any(c => c != null && c.clip != null && AssetDatabase.GetAssetPath(c.clip) == path);
            return taken ? $"{folder}/{source.name}_{entry.lineId}_{entry.source.Substring(0, 8)}.wav" : path;
        }

        // Vorbis, compressed in memory: every clip of a voice is loaded with its NPC, and there will be about 24 voices.
        private static void ImportClip(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                throw new InvalidOperationException($"Unity could not import {path}");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.CompressedInMemory && settings.preloadAudioData) return;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false; // already mono; forcing it would also normalise and undo the levelling
            importer.SaveAndReimport();
        }

        private static string Describe(List<Take> takes, List<Vector2> unused)
        {
            var text = new StringBuilder();
            text.AppendLine($"{takes.Count(t => t.Problem == null)} of {takes.Count} lines imported.");
            foreach (Take take in takes.Where(t => t.Problem != null))
                text.AppendLine($"NOT IMPORTED: \"{take.Entry.text}\" ({take.Problem})");
            foreach (Take take in takes.Where(t => t.Problem == null && t.Review.Length > 0))
                text.AppendLine($"Review: \"{take.Entry.text}\" ({take.Review})");
            foreach (Take take in takes.Where(t => t.Problem == null && t.TextChanged))
                text.AppendLine($"Text changed since the script, won't play: \"{take.Entry.text}\"");
            int cleared = takes.Count(t => t.Problem == null && t.LipSyncCleared);
            if (cleared > 0) text.AppendLine($"Lip sync cleared on {cleared} lines: run Tools/Audio/Make Lip Sync Data on this voice.");
            foreach (Vector2 sound in unused)
                text.AppendLine($"Sound in no line, left out: {sound.x:F1}–{sound.y:F1} s");
            return text.ToString().TrimEnd();
        }

        /// <summary>Samples of a 16-bit mono WAV file.</summary>
        public static float[] DecodeWav16(byte[] wav, out int rate)
        {
            rate = 0;
            int position = 12; // after RIFF <size> WAVE
            while (position + 8 <= wav.Length)
            {
                string id = Encoding.ASCII.GetString(wav, position, 4);
                int size = BitConverter.ToInt32(wav, position + 4);
                position += 8;
                if (id == "fmt ") rate = BitConverter.ToInt32(wav, position + 4);
                if (id == "data")
                {
                    var samples = new float[Mathf.Min(size, wav.Length - position) / 2];
                    for (int i = 0; i < samples.Length; i++)
                        samples[i] = BitConverter.ToInt16(wav, position + i * 2) / (float)short.MaxValue;
                    return samples;
                }
                position += size + (size & 1);
            }
            throw new InvalidOperationException("Not a WAV file with sound in it.");
        }
    }
}
