using System;
using System.Collections.Generic;
using Game.Dialogue;
using UnityEngine;

namespace Game.Audio
{
    public enum VoiceClipStatus
    {
        Found,
        /// <summary>No clip for this line in this voice.</summary>
        Missing,
        /// <summary>A clip exists, but the line's words changed since it was recorded.</summary>
        Outdated,
    }

    /// <summary>ElevenLabs plan a clip was made on. Only Paid clips may ship (<c>VoiceReleaseCheck</c>). Serialized by value.</summary>
    public enum VoicePlan
    {
        Unknown = 0,
        Free = 1,
        Paid = 2,
    }

    /// <summary>Where a voice comes from: enough to find it again and record more lines with it (spec-voice-clip-tools).</summary>
    [Serializable]
    public class VoiceOrigin
    {
        [Tooltip("Name on ElevenLabs, e.g. 'Wyatt - Seasoned Mentor'.")]
        public string vendorVoice;
        [Tooltip("ElevenLabs voice ID.")]
        public string vendorVoiceId;
        [Tooltip("Where it was found, e.g. 'Voice Library (Infinity)' or 'Voice Design'.")]
        public string foundIn;
        [Tooltip("Model the lines are recorded with, e.g. 'eleven_v4'.")]
        public string model;
        [Tooltip("e.g. 'stability 50, similarity 75, English'.")]
        public string settings;

        public bool IsKnown => !string.IsNullOrWhiteSpace(vendorVoice) && !string.IsNullOrWhiteSpace(vendorVoiceId);
    }

    /// <summary>How one clip was made. Written by the voice clip tools; the game doesn't read it.</summary>
    [Serializable]
    public class VoiceRecording
    {
        [Tooltip("Only Paid clips may ship.")]
        public VoicePlan plan;
        [Tooltip("The delivery the clip was recorded and levelled for.")]
        public BarkDelivery delivery;
        public string vendorVoice;
        public string vendorVoiceId;
        public string model;
        public string settings;
        public string date;
        [Tooltip("The original file this clip was cut from (project path).")]
        public string sourceFile;
        [Tooltip("Why someone should listen to this clip. Empty = nothing to check.")]
        [TextArea] public string review;
        [Tooltip("The last review someone cleared with Keep: cutting the same recording again doesn't bring it back.")]
        [HideInInspector] public string keptReview;
    }

    /// <summary>One recorded line of a voice.</summary>
    [Serializable]
    public class VoiceClip
    {
        [Tooltip("Asset holding the line: a BarkSetSO or a voiced dialogue node.")]
        public ScriptableObject source;
        [Tooltip("The line's id inside a bark set (0 for a dialogue node).")]
        public int lineId;
        public AudioClip clip;
        [Tooltip("Exactly what the clip says. A line whose words differ from it no longer plays this clip.")]
        [TextArea] public string recordedText;
        [Tooltip("Lip sync of this take (Tools/Audio/Make Lip Sync Data). Empty = lips stay closed. A new take starts empty.")]
        public MouthTrack mouth = new();
        public VoiceRecording recording = new();
    }

    /// <summary>
    /// One voice (spec-npc-voice-system): the clips recorded with it, tied to a line, never to a list position. Any
    /// number of NPCs can use it: the link is <c>NPCEntity.Voice</c>, set by hand, and only there. Assets in <c>Data/Audio/Voices/</c>, filled by <c>Tools/Audio/NPC Voices</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Audio/NPC Voice", fileName = "Voice_")]
    public class NpcVoiceSO : ScriptableObject
    {
        [Tooltip("Who it sounds like, to judge which NPCs it fits: sex, age, accent, timbre, manner.")]
        [SerializeField, TextArea] private string _soundsLike;
        [SerializeField] private VoiceOrigin _origin = new();
        [SerializeField] private List<VoiceClip> _clips = new();

        public string SoundsLike => _soundsLike;
        public VoiceOrigin Origin => _origin;
        public IReadOnlyList<VoiceClip> Clips => _clips;

        /// <summary>The clip of <paramref name="line"/>, usable only when the status is <see cref="VoiceClipStatus.Found"/>.</summary>
        public VoiceClipStatus Find(in SpokenLine line, out AudioClip clip)
        {
            VoiceClipStatus status = FindTake(line, out VoiceClip take);
            clip = take?.clip;
            return status;
        }

        /// <summary>The take of <paramref name="line"/>, null unless the status is <see cref="VoiceClipStatus.Found"/>.</summary>
        public VoiceClipStatus FindTake(in SpokenLine line, out VoiceClip take)
        {
            take = null;
            if (!line.IsVoiced || _clips == null) return VoiceClipStatus.Missing;
            VoiceClipStatus status = VoiceClipStatus.Missing;
            foreach (VoiceClip entry in _clips)
            {
                if (entry == null || entry.clip == null || entry.source != line.Source || entry.lineId != line.Id) continue;
                if (SpokenTextRules.SameWords(entry.recordedText, line.Text))
                {
                    take = entry;
                    return VoiceClipStatus.Found;
                }
                status = VoiceClipStatus.Outdated; // keep looking: a newer take may follow
            }
            return status;
        }

#if UNITY_EDITOR
        public void SetSource(string soundsLike, VoiceOrigin origin)
        {
            _soundsLike = soundsLike;
            _origin = origin;
            UnityEditor.EditorUtility.SetDirty(this);
        }

        /// <summary>Stores a new take, in place of any other take of the same line.</summary>
        public void SetClip(VoiceClip take)
        {
            int index = _clips.FindIndex(c => c != null && c.source == take.source && c.lineId == take.lineId);
            _clips.RemoveAll(c => c == null || (c.source == take.source && c.lineId == take.lineId));
            _clips.Insert(index < 0 || index > _clips.Count ? _clips.Count : index, take);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        public void RemoveClip(VoiceClip take)
        {
            if (_clips.Remove(take)) UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
