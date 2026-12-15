using System;
using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>Loudness and range of one delivery.</summary>
    [Serializable]
    public struct DeliveryProfile
    {
        [Range(0f, 1f)] public float volume;
        [Tooltip("Full volume within this distance (m).")]
        [Min(0f)] public float minDistance;
        [Tooltip("Silent beyond this distance (m).")]
        [Min(0.1f)] public float maxDistance;

        public DeliveryProfile(float volume, float minDistance, float maxDistance)
        {
            this.volume = volume;
            this.minDistance = minDistance;
            this.maxDistance = maxDistance;
        }
    }

    /// <summary>NPC voice tuning (spec-npc-voice-system). Read by <c>NpcVoicePlayer</c>.</summary>
    [CreateAssetMenu(menuName = "Game/Config/NPC Voice Config", fileName = "NpcVoiceConfig")]
    public class NpcVoiceConfigSO : ScriptableObject
    {
        private const string TAG = "[NpcVoice]";

        [Header("Deliveries")]
        public DeliveryProfile shout = new(1f, 5f, 25f);
        public DeliveryProfile plain = new(0.85f, 3f, 16f);
        public DeliveryProfile threat = new(0.75f, 2.5f, 13f);
        public DeliveryProfile whisper = new(0.6f, 1.5f, 7f);

        [Header("Several NPCs at once")]
        [Tooltip("NPCs heard in one group reaction; the others act silently. Keep at or below SpeechBubbleUI's subtitle count.")]
        [Min(1)] public int maxSpeakers = 3;
        [Tooltip("Seconds between two speakers of a group — shortest.")]
        [Min(0f)] public float gapMin = 0.3f;
        [Tooltip("Seconds between two speakers of a group — longest.")]
        [Min(0f)] public float gapMax = 0.8f;
        [Tooltip("A bark this many seconds after the group's last one starts a new group.")]
        [Min(0f)] public float groupWindow = 1f;
        [Tooltip("An ambient bark farther than this from the listener (m) is neither said nor shown. Matches the subtitle range " +
                 "(SpeechBubbleUI._maxVisibleDistance); no delivery should carry farther.")]
        [Min(1f)] public float groupRange = 25f;

        [Header("Subtitle")]
        [Tooltip("Subtitle time (s) of a line that asks for none. A longer voice clip always wins.")]
        [Min(0.1f)] public float defaultDuration = 3f;

        public DeliveryProfile For(BarkDelivery delivery) => delivery switch
        {
            BarkDelivery.Shout => shout,
            BarkDelivery.Threat => threat,
            BarkDelivery.Whisper => whisper,
            _ => plain,
        };

#if UNITY_EDITOR
        private void OnValidate()
        {
            gapMax = Mathf.Max(gapMin, gapMax);
            if (Mathf.Max(shout.maxDistance, plain.maxDistance, threat.maxDistance, whisper.maxDistance) > groupRange)
                GameLog.Warn(TAG, $"'{name}': a delivery carries farther than groupRange ({groupRange} m) — heard without a subtitle");
        }
#endif
    }
}
