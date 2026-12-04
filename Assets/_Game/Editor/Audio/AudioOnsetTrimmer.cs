using System.Collections.Generic;
using System.IO;
using Game.Audio;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// <c>Tools/Audio/Trim Clip Onsets</c>: writes an onset-trimmed <c>&lt;name&gt;_Trim.wav</c> beside each selected clip
    /// (or every clip under a selected folder), imports it with the short-SFX recipe and re-points every
    /// <see cref="SoundCueSO"/> from the source clip to the trimmed one. The source stays as is. Rule: <see cref="AudioOnsetMath"/>.
    /// Re-runnable: overwrites existing <c>_Trim</c> copies, never trims a <c>_Trim</c> clip.
    /// </summary>
    public static class AudioOnsetTrimmer
    {
        private const string TAG = "[AudioTrim]";
        private const string SUFFIX = "_Trim";
        /// <summary>Longer clips are not short SFX (music, ambience): never trimmed nor given the SFX recipe.</summary>
        private const float MAX_SFX_SECONDS = 5f;

        [MenuItem("Tools/Audio/Trim Clip Onsets")]
        private static void TrimSelection()
        {
            var paths = new List<string>();
            foreach (UnityEngine.Object obj in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (AssetDatabase.IsValidFolder(path)) paths.AddRange(ClipsUnder(path));
                else if (obj is AudioClip) paths.Add(path);
            }
            if (paths.Count == 0)
            {
                GameLog.Warn(TAG, "Select audio clips or folders first");
                return;
            }
            Trim(paths);
        }

        /// <summary>Trims every non-<c>_Trim</c> clip under <paramref name="folder"/> (recursive). For MCP / scripted runs.</summary>
        public static string TrimFolder(string folder) => Trim(new List<string>(ClipsUnder(folder)));

        /// <summary>Trims the given clips; returns the per-clip report (also logged).</summary>
        public static string Trim(IList<string> clipPaths)
        {
            var report = new System.Text.StringBuilder();
            var replacements = new Dictionary<AudioClip, AudioClip>();
            var seen = new HashSet<string>();
            var targets = new HashSet<string>();
            // No StartAssetEditing: each source is reimported as PCM and read at once, which a batch would defer.
            // One clip failing (locked file, import error) never stops the batch: the cues of the others are still re-pointed.
            foreach (string path in clipPaths)
            {
                if (!seen.Add(path)) continue; // a clip selected along with its folder
                string target = TrimmedPathFor(path);
                if (!targets.Add(target))
                {
                    report.AppendLine($"{Path.GetFileName(path)}: skipped (another source already writes {Path.GetFileName(target)})");
                    continue;
                }
                try
                {
                    string line = WriteTrimmed(path, target, out bool written);
                    report.AppendLine(line);
                    if (!written) continue;
                    AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
                    ApplyImportRecipe(target);
                    var src = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    var dst = AssetDatabase.LoadAssetAtPath<AudioClip>(target);
                    if (src != null && dst != null) replacements[src] = dst;
                }
                catch (System.Exception e)
                {
                    GameLog.Error(TAG, $"{Path.GetFileName(path)}: {e.Message}");
                    report.AppendLine($"{Path.GetFileName(path)}: FAILED ({e.Message})");
                }
            }

            int cues = RepointCues(replacements);
            report.AppendLine($"{replacements.Count} clip(s) trimmed, {cues} cue(s) re-pointed");
            GameLog.Info(TAG, report.ToString());
            return report.ToString();
        }

        private static IEnumerable<string> ClipsUnder(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileNameWithoutExtension(path).EndsWith(SUFFIX)) yield return path;
            }
        }

        private static string TrimmedPathFor(string path) =>
            Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + SUFFIX + ".wav").Replace('\\', '/');

        // Decodes the source at full quality (PCM for the read, original settings restored), trims, writes the wav.
        private static string WriteTrimmed(string path, string trimmedPath, out bool written)
        {
            written = false;
            string name = Path.GetFileName(path);
            if (Path.GetFileNameWithoutExtension(path).EndsWith(SUFFIX)) return $"{name}: skipped (already a trim)";
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) return $"{name}: skipped (no audio importer)";

            AudioImporterSampleSettings original = importer.defaultSampleSettings;
            float[] data;
            int channels, rate;
            try
            {
                AudioImporterSampleSettings pcm = original;
                pcm.compressionFormat = AudioCompressionFormat.PCM;
                pcm.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = pcm;
                importer.SaveAndReimport();

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) return $"{name}: skipped (clip did not load)";
                if (clip.length > MAX_SFX_SECONDS) return $"{name}: skipped ({clip.length:F1} s — not a short SFX)";
                clip.LoadAudioData();
                channels = clip.channels;
                rate = clip.frequency;
                data = new float[clip.samples * channels];
                if (!clip.GetData(data, 0)) return $"{name}: skipped (GetData failed)";
            }
            finally
            {
                importer.defaultSampleSettings = original;
                importer.SaveAndReimport();
            }

            int startFrame = AudioOnsetMath.FindTrimStartFrame(data, channels, rate);
            float peak = 0f;
            foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak < AudioOnsetMath.SILENT_PEAK)
            {
                GameLog.Warn(TAG, $"{name} is silent — not trimmed");
                return $"{name}: skipped (silent)";
            }

            int keep = data.Length - startFrame * channels;
            var trimmed = new float[keep];
            System.Array.Copy(data, startFrame * channels, trimmed, 0, keep);
            if (startFrame > 0) AudioOnsetMath.ApplyFadeIn(trimmed, channels, rate); // no cut, no click: keep the attack

            File.WriteAllBytes(trimmedPath, EncodeWav16(trimmed, channels, rate));
            written = true;
            return $"{name}: trimmed {startFrame * 1000f / rate:F0} ms → {Path.GetFileName(trimmedPath)}";
        }

        // Short-SFX recipe (Art/Sounds/CLAUDE.md): Decompress On Load, ADPCM, Force To Mono, Preload on, Normalize off.
        private static void ApplyImportRecipe(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) return;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.ADPCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            var so = new SerializedObject(importer);
            SerializedProperty normalize = so.FindProperty("m_Normalize") ?? so.FindProperty("normalize");
            if (normalize != null) { normalize.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            importer.SaveAndReimport();
        }

        private static int RepointCues(Dictionary<AudioClip, AudioClip> replacements)
        {
            if (replacements.Count == 0) return 0;
            int changedCues = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SoundCueSO"))
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCueSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (cue == null || cue.clips == null) continue;
                bool changed = false;
                for (int i = 0; i < cue.clips.Length; i++)
                {
                    if (cue.clips[i] != null && replacements.TryGetValue(cue.clips[i], out AudioClip trimmed))
                    {
                        cue.clips[i] = trimmed;
                        changed = true;
                    }
                }
                if (!changed) continue;
                EditorUtility.SetDirty(cue);
                changedCues++;
            }
            AssetDatabase.SaveAssets();
            return changedCues;
        }

        /// <summary>16-bit PCM RIFF/WAVE bytes of an interleaved buffer (samples clamped to ±1).</summary>
        public static byte[] EncodeWav16(float[] samples, int channels, int rate)
        {
            int dataBytes = samples.Length * 2;
            using var stream = new MemoryStream(44 + dataBytes);
            using var w = new BinaryWriter(stream);
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataBytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1); // PCM
            w.Write((short)channels);
            w.Write(rate);
            w.Write(rate * channels * 2);
            w.Write((short)(channels * 2));
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(dataBytes);
            foreach (float s in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
            w.Flush();
            return stream.ToArray();
        }
    }
}
