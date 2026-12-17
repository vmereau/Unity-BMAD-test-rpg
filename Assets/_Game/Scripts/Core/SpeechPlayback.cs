using System.Collections.Generic;
using Game.Audio;
using UnityEngine;

namespace Game.Core
{
    /// <summary>What a speaker is being heard saying at this moment.</summary>
    public readonly struct SpokenSound
    {
        public readonly AudioClip Clip;
        /// <summary>Mouth positions of this take; null or empty when none were made.</summary>
        public readonly MouthTrack Mouth;
        /// <summary>Playback position in seconds. Stays put while the game is paused; 0 once the clip has run out.</summary>
        public readonly float Time;

        public SpokenSound(AudioClip clip, MouthTrack mouth, float time)
        {
            Clip = clip;
            Mouth = mouth;
            Time = time;
        }
    }

    /// <summary>
    /// <b>Static.</b> Which voice clips are playing right now, and where they are (spec-npc-talking-head-prototype).
    /// Written only by <c>NpcVoicePlayer</c>, together with the audio source; faces <b>poll it every frame</b>, so however
    /// a line is cut, the mouth stops with the sound and no "ended" event can be missed. Reset on play-mode enter.
    /// </summary>
    public static class SpeechPlayback
    {
        private struct Entry
        {
            public Transform Speaker;
            public AudioSource Source;
            public MouthTrack Mouth;
        }

        private static readonly List<Entry> s_entries = new();

        public static void Begin(Transform speaker, AudioSource source, MouthTrack mouth)
        {
            End(source); // pooled source: never two entries
            s_entries.RemoveAll(e => e.Source == null || e.Speaker == null); // destroyed with their scene
            s_entries.Add(new Entry { Speaker = speaker, Source = source, Mouth = mouth });
        }

        public static void End(AudioSource source)
        {
            for (int i = s_entries.Count - 1; i >= 0; i--)
                if (s_entries[i].Source == source) s_entries.RemoveAt(i);
        }

        /// <summary>The latest clip playing for <paramref name="speaker"/> (its <c>EntityBrain.SpeechSource</c>).</summary>
        public static bool TryGet(Transform speaker, out SpokenSound sound)
        {
            sound = default;
            if (speaker == null) return false;
            for (int i = s_entries.Count - 1; i >= 0; i--)
            {
                Entry entry = s_entries[i];
                if (entry.Speaker != speaker || entry.Source == null || entry.Source.clip == null) continue;
                sound = new SpokenSound(entry.Source.clip, entry.Mouth, entry.Source.time);
                return true;
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => s_entries.Clear();
    }
}
