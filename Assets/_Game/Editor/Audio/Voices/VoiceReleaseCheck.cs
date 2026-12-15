using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Clips made on the ElevenLabs Free plan may never be sold, even after upgrading: a release build stops while one
    /// remains in any voice (spec-voice-clip-tools). Development builds only warn. A clip without a plan counts as Free.
    /// </summary>
    public class VoiceReleaseCheck : IPreprocessBuildWithReport
    {
        private const string TAG = "[VoiceRelease]";

        public int callbackOrder => -100; // before anything slow

        public void OnPreprocessBuild(BuildReport report) =>
            Check(VoiceLineCatalog.AllVoices(), (report.summary.options & BuildOptions.Development) != 0);

        /// <summary>Throws for a release build while a clip can't ship.</summary>
        public static void Check(IEnumerable<NpcVoiceSO> voices, bool developmentBuild)
        {
            string problems = Problems(voices);
            if (problems == null) return;
            if (!developmentBuild) throw new BuildFailedException(problems);
            GameLog.Warn(TAG, problems);
        }

        /// <summary>The clips that block a release, or null.</summary>
        public static string Problems(IEnumerable<NpcVoiceSO> voices)
        {
            List<string> clips = voices.SelectMany(v => NotShippable(v).Select(c => $"  {v.name}: {Describe(c)}")).ToList();
            return clips.Count == 0
                ? null
                : $"{clips.Count} voice clips were not made on a paid ElevenLabs plan and can't be released. Record them " +
                  $"again on a paid plan, or remove those no longer used (Tools/Audio/NPC Voices):\n{string.Join("\n", clips)}";
        }

        public static IEnumerable<VoiceClip> NotShippable(NpcVoiceSO voice) =>
            voice.Clips.Where(c => c != null && c.clip != null && c.recording.plan != VoicePlan.Paid);

        public static string Describe(VoiceClip take) =>
            $"{take.clip.name} ({(take.recording.plan == VoicePlan.Free ? "Free" : "no plan")}) \"{take.recordedText}\"";

        [MenuItem("Tools/Audio/Check Voices For Release")]
        private static void CheckFromMenu()
        {
            string problems = Problems(VoiceLineCatalog.AllVoices());
            if (problems == null) GameLog.Info(TAG, "Every voice clip can ship.");
            else GameLog.Error(TAG, problems);
        }
    }
}
