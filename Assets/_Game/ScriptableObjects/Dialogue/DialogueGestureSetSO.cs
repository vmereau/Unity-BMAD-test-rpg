using System;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// The body gestures of a speaking NPC, per line mood (spec-dialogue-talking-gestures). Filled, with one
    /// <c>Humanoid_Template</c> UpperBody state per clip, by <c>Tools/Characters/Build Dialogue Gestures</c>. Assigned on
    /// <c>DialogueStagingConfigSO.gestures</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Dialogue Gesture Set", fileName = "DialogueGestureSet")]
    public class DialogueGestureSetSO : ScriptableObject
    {
        /// <summary>Animator state of a gesture: this prefix + its clip's name.</summary>
        public const string STATE_PREFIX = "Gesture_";

        [Serializable]
        public class Gesture
        {
            public DialogueMood mood;
            public AnimationClip clip;
            [Tooltip("Furthest the fingertips go in front of the body (m). Measured by the builder; a gesture that would reach into a wall is not picked.")]
            [Min(0f)] public float reach;
            [Tooltip("Same, while the hand is below counterHeight: a gesture that would go through a counter is not picked, one that passes over it is.")]
            [Min(0f)] public float lowReach;

            [NonSerialized] private int _stateHash;

            public int StateHash => _stateHash != 0 || clip == null
                ? _stateHash
                : _stateHash = Animator.StringToHash(STATE_PREFIX + clip.name);
        }

        [Tooltip("Filled by the builder from the clips in Animations/Gestures (the first word of a file name is its mood).")]
        public Gesture[] gestures = Array.Empty<Gesture>();

        [Header("Blending")]
        [Tooltip("Seconds a gesture takes to blend in over the idle, and back to it. Rebuild the gestures after a change: it sets when each state starts to leave.")]
        [Min(0.01f)] public float blendTime = 0.3f;
        [Tooltip("Seconds of crossfade from a running gesture to one of another mood.")]
        [Min(0f)] public float crossfadeTime = 0.25f;

        [Tooltip("A new line of the same mood keeps the running gesture, unless it has less than this left (s): the line then gets its own as it ends.")]
        [Min(0f)] public float minTimeLeft = 1f;

        [Header("Waiting for the turn")]
        [Tooltip("Degrees off the player under which a gesture may start.")]
        [Range(0f, 180f)] public float facingAngle = 35f;
        [Tooltip("Seconds after which it starts even if the NPC is still turning.")]
        [Min(0f)] public float maxTurnWait = 0.5f;

        [Header("Room in front")]
        [Tooltip("What the hands must not go through.")]
        public LayerMask obstacleMask = 1 | 1 << 8; // Default, Interactable (doors)
        [Tooltip("A hand above this passes over a counter (m above the feet). Rebuild the gestures after a change: it splits the measured reaches.")]
        [Min(0f)] public float counterHeight = 1.05f;
        [Tooltip("Height of the two bands probed for an obstacle (m): just under counterHeight (counter, table) and just above it (wall).")]
        [Min(0.01f)] public float probeBand = 0.35f;
        [Min(0.01f)] public float probeRadius = 0.08f;

        /// <summary>The mood actually played: the line's own, or Neutral when the set has no clip for it.</summary>
        public DialogueMood Effective(DialogueMood mood) => Has(mood) ? mood : DialogueMood.Neutral;

        public bool Has(DialogueMood mood)
        {
            foreach (Gesture gesture in gestures)
                if (IsPlayable(gesture, mood)) return true;
            return false;
        }

        /// <summary>
        /// Index of a gesture of <paramref name="mood"/> that fits in the metres free in front of the NPC, below and above
        /// <see cref="counterHeight"/>; -1 if none does. Never <paramref name="last"/> again: the same gesture on two
        /// lines in a row looks like a loop, the idle doesn't. <paramref name="roll"/> (0..1) picks among the others.
        /// </summary>
        public int Pick(DialogueMood mood, float lowRoom, float highRoom, int last, float roll)
        {
            int others = 0;
            for (int i = 0; i < gestures.Length; i++)
                if (i != last && IsPlayable(gestures[i], mood) && Fits(gestures[i], lowRoom, highRoom)) others++;
            if (others == 0) return -1;
            int skip = Mathf.Min((int)(Mathf.Clamp01(roll) * others), others - 1);
            for (int i = 0; i < gestures.Length; i++)
            {
                if (i == last || !IsPlayable(gestures[i], mood) || !Fits(gestures[i], lowRoom, highRoom)) continue;
                if (skip-- == 0) return i;
            }
            return -1;
        }

        /// <summary>Longest reach in the set: how far the room in front is worth probing.</summary>
        public float LongestReach()
        {
            float longest = 0f;
            foreach (Gesture gesture in gestures)
                if (gesture != null) longest = Mathf.Max(longest, gesture.reach);
            return longest;
        }

        private static bool Fits(Gesture gesture, float lowRoom, float highRoom) =>
            gesture.lowReach <= lowRoom && gesture.reach <= highRoom;

        private static bool IsPlayable(Gesture gesture, DialogueMood mood) =>
            gesture != null && gesture.clip != null && gesture.mood == mood;
    }
}
