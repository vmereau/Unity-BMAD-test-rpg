using System;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// The clips an NPC steps with while it turns on the spot (spec-dialogue-turn-in-place). Filled, with one
    /// <c>Humanoid_Template</c> Base state per clip, by <c>Tools/Characters/Build Turn In Place</c>. Assigned on
    /// <c>HumanoidAIAnimationDriver</c> (<c>NPC_base Variant</c>) by that builder. Read by <c>Game.Animations.TurnInPlaceRules</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Turn In Place Set", fileName = "TurnInPlaceSet")]
    public class TurnInPlaceSetSO : ScriptableObject
    {
        /// <summary>Animator state of a turn: this prefix + its clip's name.</summary>
        public const string STATE_PREFIX = "Turn_";

        [Serializable]
        public class Turn
        {
            public AnimationClip clip;
            [Tooltip("Degrees the clip turns the body, + = to its right. Measured by the builder.")]
            public float angle;
            [Tooltip("Share of the turn done (0..1) over the clip's normalized time. Measured by the builder: the root must follow it, or the planted foot slides.")]
            public AnimationCurve progress;

            [NonSerialized] private int _stateHash;

            public int StateHash => _stateHash != 0 || clip == null
                ? _stateHash
                : _stateHash = Animator.StringToHash(STATE_PREFIX + clip.name);
        }

        [Tooltip("Filled by the builder from the clips in Animations/Turning.")]
        public Turn[] turns = Array.Empty<Turn>();

        [Tooltip("Degrees off its goal under which the NPC stays as it stands. Also how far past its own angle a clip is stretched before the next larger one is used.")]
        [Range(0f, 45f)] public float minAngle = 10f;
        [Tooltip("Degrees off a goal that moves about (a player it is suspicious of, or watches) before the NPC steps round. Keep it under half its view angle (55°), or it loses sight of the player by waiting.")]
        [Range(0f, 90f)] public float trackAngle = 30f;
        [Tooltip("Playback speed of the turn clips (1 = as recorded: 0.93 s for 90°, 1.63 s for 180°). The root follows.")]
        [Min(0.1f)] public float speed = 1.2f;
        [Tooltip("How high the feet step in the smallest turns, as a share of the full clip's step. Rebuild after a change.")]
        [Range(0f, 1f)] public float smallTurnLift = 0.8f;
        [Tooltip("Seconds of crossfade from the idle into a turn.")]
        [Min(0f)] public float blendInTime = 0.12f;
        [Tooltip("Seconds of crossfade back to the idle, at the end of a turn or when it is cut short. Rebuild after a change: the end-of-clip exits use it.")]
        [Min(0f)] public float blendOutTime = 0.2f;
        [Tooltip("An NPC stopped mid-walk turns once it is slower than this (m/s).")]
        [Min(0f)] public float maxWalkSpeed = 0.2f;
    }
}
