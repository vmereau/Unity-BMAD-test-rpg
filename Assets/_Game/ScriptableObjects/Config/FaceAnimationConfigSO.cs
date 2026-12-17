using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// How speech-ready NPC faces move (spec-npc-talking-head-prototype): lip sync, blinks, gaze, moods. Assigned on the
    /// <c>HeadAppearanceSO</c> of each head that has blend shapes; read by <c>Game.AI.NpcFace</c>, math in <c>FaceRules</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Face Animation", fileName = "FaceAnimationConfig")]
    public class FaceAnimationConfigSO : ScriptableObject
    {
        [Header("Mouth")]
        [Tooltip("How far the mouth goes into each speech position.")]
        [Range(0f, 1f)] public float mouthStrength = 0.85f;
        [Tooltip("Seconds to go from one position to the next.")]
        [Min(0f)] public float mouthBlend = 0.08f;
        [Tooltip("The mouth starts moving this long before the sound, as real lips do.")]
        [Min(0f)] public float mouthLead = 0.04f;
        [Tooltip("Seconds to close the mouth when the line stops or is cut.")]
        [Min(0f)] public float mouthRelease = 0.1f;

        [Header("Blink")]
        [Tooltip("Shortest and longest pause between two blinks, in seconds.")]
        [Min(0.1f)] public float blinkEveryMin = 2f;
        [Min(0.1f)] public float blinkEveryMax = 5.5f;
        [Min(0.01f)] public float blinkClose = 0.07f;
        [Min(0f)] public float blinkHold = 0.04f;
        [Min(0.01f)] public float blinkOpen = 0.13f;
        [Tooltip("Seconds for the eyes to shut or open when knocked out, asleep or getting up.")]
        [Min(0f)] public float eyesShut = 0.3f;

        [Header("Gaze (in a dialogue, at the player)")]
        [Tooltip("Height of the player's eyes above the player's feet.")]
        [Min(0f)] public float playerEyeHeight = 1.65f;
        [Tooltip("Degrees the eyes turn when a Look shape is fully on, sideways. Measured on the baked mesh; the same for every head fitted from the MakeHuman base.")]
        [Min(1f)] public float lookSideDegrees = 15f;
        [Min(1f)] public float lookUpDegrees = 10f;
        [Min(1f)] public float lookDownDegrees = 11.5f;
        [Tooltip("Further round than this the player is out of sight: the eyes go back to the middle.")]
        [Range(0f, 180f)] public float giveUpAngle = 55f;
        [Tooltip("Degrees per second.")]
        [Min(1f)] public float gazeSpeed = 120f;

        [Header("Moods")]
        [Range(0f, 1f)] public float smile = 0.9f;
        [Range(0f, 1f)] public float sad = 1f;
        [Tooltip("Share of the mood kept while the mouth is speaking, so the lips stay readable.")]
        [Range(0f, 1f)] public float moodWhileSpeaking = 0.7f;
        [Min(0f)] public float moodBlend = 0.5f;

        [Header("Cost")]
        [Tooltip("Metres from the player beyond which the face stays still.")]
        [Min(0f)] public float maxDistance = 12f;

        private void OnValidate() => blinkEveryMax = Mathf.Max(blinkEveryMin, blinkEveryMax);
    }
}
