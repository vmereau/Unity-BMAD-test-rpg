using UnityEngine;

namespace Game.Core
{
    public enum SpeechCutKind
    {
        /// <summary>The speaker is hit: its voice stops, its subtitle stays readable.</summary>
        Voice = 0,
        /// <summary>The speaker is knocked out or dead: voice, subtitle and waiting line all go.</summary>
        Everything = 1,
        /// <summary>A dialogue window opened: ambient barks stop and waiting ones are dropped. No speaker.</summary>
        DialogueOpened = 2,
        /// <summary>The window moved to another line: the previous line's voice stops. No speaker.</summary>
        DialogueLine = 3,
        /// <summary>The dialogue window closed. No speaker.</summary>
        DialogueClosed = 4,
    }

    /// <summary>Stops spoken lines (consumed by <c>NpcVoicePlayer</c> and <c>SpeechBubbleUI</c>, spec-npc-voice-system).</summary>
    [System.Serializable]
    public struct SpeechCut
    {
        /// <summary>Root of the speaker (runtime scene ref); its speech anchor is this transform or a child of it.</summary>
        public Transform speakerRoot;
        public SpeechCutKind kind;

        public SpeechCut(SpeechCutKind kind, Transform speakerRoot = null)
        {
            this.kind = kind;
            this.speakerRoot = speakerRoot;
        }

        /// <summary>True when <paramref name="speaker"/> (a speech anchor) belongs to the cut speaker.</summary>
        public bool Concerns(Transform speaker) =>
            speaker != null && speakerRoot != null && speaker.IsChildOf(speakerRoot);
    }

    [CreateAssetMenu(menuName = "Game/Events/Speech Cut", fileName = "NewSpeechCutEvent")]
    public class GameEventSO_SpeechCut : GameEventSO<SpeechCut> { }
}
