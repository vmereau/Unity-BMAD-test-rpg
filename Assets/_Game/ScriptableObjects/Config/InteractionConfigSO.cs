using UnityEngine;

namespace Game.World
{
    [CreateAssetMenu(fileName = "InteractionConfig", menuName = "Game/Config/Interaction Config")]
    public class InteractionConfigSO : ScriptableObject
    {
        [Header("Detection")]
        [Tooltip("Reach in metres, measured from the player's CameraTarget (InteractionSystem._reachOrigin), not the camera.")]
        public float interactionRange = 3f;
        public float nameRange = 8f;
        public float scanRadius = 0.5f;
        public float scanInterval = 0.2f;

        [Header("Sign names (camp marks, signpost, trade signs)")]
        [Tooltip("A sign further than this from the camera shows no name.")]
        [Min(0f)] public float signNameRange = 14f;
        [Tooltip("How far past a sign's edge the screen centre may be and still count as looking at it (m).")]
        [Min(0f)] public float signAimRadius = 0.15f;

        [Header("Highlight")]
        [Tooltip("Default outline color of the focused interactable (InteractionHighlight can override it).")]
        public Color outlineColor = new Color(1f, 0.85f, 0.45f, 1f);
        [Tooltip("Outline color of a focused interactable the player may not take / open (owned by a living NPC). Overrides InteractionHighlight's colour.")]
        public Color illegalOutlineColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Rendering layer drawn by InteractionOutlineFeature. Must match the feature's outlineLayer.")]
        public RenderingLayerMask outlineRenderingLayer;
    }
}
