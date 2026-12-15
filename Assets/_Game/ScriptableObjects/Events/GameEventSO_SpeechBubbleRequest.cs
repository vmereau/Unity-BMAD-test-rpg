using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The subtitle of a line that starts now (consumed by <c>SpeechBubbleUI</c>). Raised only by <c>NpcVoicePlayer</c>: to
    /// make an NPC say something, raise a <see cref="SpeechRequest"/> instead.
    /// </summary>
    [System.Serializable]
    public struct SpeechBubbleRequest
    {
        /// <summary>
        /// Runtime scene ref passed through Raise() — never stored in an SO asset. The bubble's anchor point (pass a
        /// dedicated anchor transform such as an entity's <c>SpeechAnchor</c>) and the identity for "one bubble per
        /// speaker".
        /// </summary>
        public Transform speaker;
        /// <summary>Line to show. Null / empty → the request is ignored with a warning.</summary>
        public string text;
        /// <summary>Seconds the bubble is fully visible (excluding fades). ≤ 0 → the UI default.</summary>
        public float duration;
        /// <summary>Extra metres above <c>speaker.position</c> (default 0).</summary>
        public float anchorHeight;
        /// <summary>
        /// A scripted story line (<c>EntityBrain.Say</c>, story sequences): still shown when the player turns ambient barks
        /// off (Options → Accessibility → Show barks). False for ambient barks (warnings, theft alerts, taunts).
        /// </summary>
        public bool story;
    }

    [CreateAssetMenu(menuName = "Game/Events/Speech Bubble Request", fileName = "NewSpeechBubbleRequestEvent")]
    public class GameEventSO_SpeechBubbleRequest : GameEventSO<SpeechBubbleRequest> { }
}
