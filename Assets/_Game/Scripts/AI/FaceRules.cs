using Game.Audio;
using Game.Dialogue;
using UnityEngine;

namespace Game.AI
{
    /// <summary>What a face does this frame (<see cref="FaceRules.Plan"/>).</summary>
    public readonly struct FacePlan
    {
        /// <summary>The face is animated. False = off screen or far: mouth, mood and gaze rest, the lids stay right.</summary>
        public readonly bool Moves;
        public readonly bool EyesShut;
        public readonly bool MaySpeak;
        /// <summary>The player is talking to this NPC: gaze and moods.</summary>
        public readonly bool InDialogue;

        public FacePlan(bool moves, bool eyesShut, bool maySpeak, bool inDialogue)
        {
            Moves = moves;
            EyesShut = eyesShut;
            MaySpeak = maySpeak;
            InDialogue = inDialogue;
        }
    }

    /// <summary>Pure rules of a speech-ready NPC face (spec-npc-talking-head-prototype). Used by <see cref="NpcFace"/>.</summary>
    public static class FaceRules
    {
        /// <param name="staged">The conversation on stage is with this NPC.</param>
        public static FacePlan Plan(bool visible, bool near, bool dead, bool unconscious, bool gettingUp, bool asleep, bool staged)
        {
            bool down = dead || (unconscious && !gettingUp);
            return new FacePlan(visible && near, down || asleep, !down, staged && !down);
        }

        /// <summary>
        /// Mouth position for a clip at <paramref name="time"/>, read <paramref name="lead"/> seconds ahead. Rest when the
        /// clip has no track, or at 0: an audio source that has run out reports 0 again.
        /// </summary>
        public static MouthShape MouthAt(MouthTrack track, float time, float lead)
            => track == null || track.IsEmpty || time <= 0f ? MouthShape.Rest : track.ShapeAt(time + lead);

        /// <summary>Moves a 0..1 weight at constant speed, a full swing taking <paramref name="seconds"/>.</summary>
        public static float Approach(float current, float target, float seconds, float deltaTime)
            => seconds <= 0f ? target : Mathf.MoveTowards(current, target, deltaTime / seconds);

        /// <summary>How shut the eyes are <paramref name="time"/> seconds into a blink: 0 open, 1 shut.</summary>
        public static float Blink(float time, float close, float hold, float open)
        {
            if (time < 0f) return 0f;
            if (time < close) return time / close;
            time -= close + hold;
            return time <= 0f ? 1f : Mathf.Clamp01(1f - time / open);
        }

        public static float BlinkLength(float close, float hold, float open) => close + hold + open;

        /// <summary>
        /// Where a target lies seen from the face, in degrees: x to his right, y up. <paramref name="local"/> is the
        /// direction in face axes (x right, y up, z forward).
        /// </summary>
        public static Vector2 AnglesTo(Vector3 local)
            => new(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg,
                Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg);

        /// <summary>Turn the eyes make for a target at these angles: held at their limits, back to the middle once it is out of sight.</summary>
        public static Vector2 Gaze(Vector2 angles, float side, float up, float down, float giveUp)
        {
            if (Mathf.Abs(angles.x) > giveUp || Mathf.Abs(angles.y) > giveUp) return Vector2.zero;
            return new Vector2(Mathf.Clamp(angles.x, -side, side), Mathf.Clamp(angles.y, -down, up));
        }

        /// <summary>How far a Look shape goes: a closing lid takes it away, or the two would crumple the lids.</summary>
        public static float LookWeight(float degrees, float fullDegrees, float lidsShut)
            => Mathf.Clamp01(degrees / fullDegrees) * (1f - Mathf.Clamp01(lidsShut));

        /// <summary>The share of a mood kept: less while the mouth is speaking, so the lips stay readable.</summary>
        public static float MoodShare(bool speaking, float whileSpeaking) => speaking ? whileSpeaking : 1f;

        /// <summary>Strength of the smile and of the sad face for a mood. Every other mood is neutral.</summary>
        public static (float smile, float sad) Mood(DialogueMood mood, float smile, float sad) => mood switch
        {
            DialogueMood.Warm => (smile, 0f),
            DialogueMood.Sad => (0f, sad),
            _ => (0f, 0f),
        };
    }
}
