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
    }

    /// <summary>
    /// One voice (spec-npc-voice-system): the clips recorded with it, tied to a line, never to a list position. Assigned
    /// by hand on <c>NPCEntity</c>. Assets in <c>Data/Audio/Voices/</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Audio/NPC Voice", fileName = "Voice_")]
    public class NpcVoiceSO : ScriptableObject
    {
        [SerializeField] private List<VoiceClip> _clips = new();

        public IReadOnlyList<VoiceClip> Clips => _clips;

        /// <summary>The clip of <paramref name="line"/>, usable only when the status is <see cref="VoiceClipStatus.Found"/>.</summary>
        public VoiceClipStatus Find(in SpokenLine line, out AudioClip clip)
        {
            clip = null;
            if (!line.IsVoiced || _clips == null) return VoiceClipStatus.Missing;
            VoiceClipStatus status = VoiceClipStatus.Missing;
            foreach (VoiceClip entry in _clips)
            {
                if (entry == null || entry.clip == null || entry.source != line.Source || entry.lineId != line.Id) continue;
                if (SpokenTextRules.SameWords(entry.recordedText, line.Text))
                {
                    clip = entry.clip;
                    return VoiceClipStatus.Found;
                }
                status = VoiceClipStatus.Outdated; // keep looking: a newer take may follow
            }
            return status;
        }
    }
}
