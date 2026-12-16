using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Dialogue staging tuning (spec-dialogue-staging-camera-and-facing): how the dialogue camera frames the speaking NPC
    /// and how fast both turn to each other. Assigned on <c>DialogueSystem</c>, read through <see cref="DialogueStage"/>.
    /// Math: <c>Game.Player.DialogueFramingMath</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Dialogue Staging", fileName = "DialogueStagingConfig")]
    public class DialogueStagingConfigSO : ScriptableObject
    {
        [Header("Face on screen")]
        [Tooltip("Horizontal place of the NPC's face for a right-shoulder framing (0 = left edge, 1 = right edge). Mirrored for the left shoulder; the close shot is centred.")]
        [Range(0f, 1f)] public float faceScreenX = 0.54f;
        [Tooltip("Place of the NPC's face from the top of the screen (0 = top). The dialogue band covers the bottom.")]
        [Range(0f, 1f)] public float faceScreenFromTop = 0.35f;
        [Tooltip("Metres from the Head bone (base of the skull) up to the middle of the face.")]
        public float faceHeightOffset = 0.08f;
        [Tooltip("Face height above the NPC's feet when it has no humanoid Head bone.")]
        [Min(0f)] public float fallbackFaceHeight = 1.6f;

        [Header("Shoulder framing (from the player's CameraTarget)")]
        [Tooltip("Metres to the side of the player.")]
        [Min(0f)] public float shoulderSide = 0.58f;
        [Tooltip("Metres behind the player.")]
        [Min(0f)] public float shoulderBack = 1f;
        [Tooltip("Metres above CameraTarget.")]
        public float shoulderRaise = 0.1f;
        [Tooltip("Shortest arm a shoulder framing may be squeezed to by walls; under it the next framing is tried.")]
        [Min(0f)] public float minShoulderArm = 0.75f;

        [Header("Close framing (between the two)")]
        [Tooltip("Metres from the NPC's face to the camera.")]
        [Min(0.1f)] public float closeDistance = 1.2f;
        [Tooltip("The close camera stays at least this far in front of the player.")]
        [Min(0f)] public float closeMinFromPlayer = 0.3f;
        [Tooltip("The close framing is refused when the camera would be nearer the face than this.")]
        [Min(0f)] public float minCloseDistance = 0.8f;
        [Tooltip("Metres above CameraTarget.")]
        public float closeRaise = 0f;

        [Header("Lens")]
        [Tooltip("Metres of scene the picture is high at the NPC's face: a farther speaker gets a narrower lens.")]
        [Min(0.1f)] public float visibleHeight = 1.25f;
        [Range(5f, 90f)] public float minFieldOfView = 18f;
        [Range(5f, 90f)] public float maxFieldOfView = 46f;

        [Header("Holding the view")]
        [Tooltip("Radius of the line-of-sight test from the camera to the face (the arm uses the third-person rig's own radius).")]
        [Min(0f)] public float sightRadius = 0.04f;
        [Tooltip("Seconds the view must stay blocked before another framing is picked (also the retry delay while none fits).")]
        [Min(0f)] public float blockedRepickTime = 0.8f;
        [Tooltip("Seconds of smoothing on the NPC's face position, so idle breathing doesn't shake the picture.")]
        [Min(0f)] public float faceSmoothTime = 0.35f;
        [Tooltip("Ease sharpness of the arm when an obstacle shortens it or leaves.")]
        [Min(0.1f)] public float armEaseSpeed = 8f;
        [Tooltip("Seconds of smoothing of the third-person yaw towards the NPC when no dialogue framing fits (or while swimming).")]
        [Min(0.05f)] public float thirdPersonYawTime = 0.25f;

        [Header("Turning to each other")]
        [Tooltip("Clips the speaking NPC steps with while it turns to the player (spec-dialogue-turn-in-place). None = it turns at npcTurnSpeed.")]
        public Game.Dialogue.TurnInPlaceSetSO turns;
        [Tooltip("Degrees per second a speaker without turn clips (a monster, or a controller without the turn states) turns to the player.")]
        [Min(1f)] public float npcTurnSpeed = 200f;
        [Tooltip("Degrees per second the player turns to the speaking NPC.")]
        [Min(1f)] public float playerTurnSpeed = 270f;

        [Header("Gestures (spec-dialogue-talking-gestures)")]
        [Tooltip("What the speaking NPC plays per line mood. None = NPCs talk without gestures.")]
        public Game.Dialogue.DialogueGestureSetSO gestures;

        private void OnValidate()
        {
            if (maxFieldOfView < minFieldOfView) maxFieldOfView = minFieldOfView;
        }
    }
}
