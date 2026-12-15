using Game.Dialogue;
using Game.NPC;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// An NPC wants to say something (consumed by <c>NpcVoicePlayer</c>, which plays the voice and raises the subtitle,
    /// spec-npc-voice-system). Ambient barks give the whole set: the player picks the line, so a group never repeats one.
    /// </summary>
    [System.Serializable]
    public struct SpeechRequest
    {
        /// <summary>Runtime scene ref passed through Raise(), never stored in an asset: the speaker's speech anchor.</summary>
        public Transform speaker;
        /// <summary>Who speaks: its voice, and the no-repeat memory of each set.</summary>
        public NPCEntity npc;
        /// <summary>Set to pick a line from. Null → <see cref="line"/>.</summary>
        public BarkSetSO barks;
        /// <summary>The exact line, when <see cref="barks"/> is null.</summary>
        [System.NonSerialized] public SpokenLine line;
        /// <summary>Seconds the subtitle is fully visible. ≤ 0 → the default. Never shorter than the voice clip.</summary>
        public float duration;
        /// <summary>Higher wins: a lower-priority line never replaces the one its speaker is saying.</summary>
        public int priority;
        /// <summary>Extra metres above <c>speaker.position</c> (default 0).</summary>
        public float anchorHeight;
        /// <summary>Scripted story line: outside the group limit, still subtitled when ambient barks are hidden.</summary>
        public bool story;
        /// <summary>Line shown in the dialogue window: voice only, no subtitle, outside the group limit.</summary>
        public bool dialogue;
    }

    [CreateAssetMenu(menuName = "Game/Events/Speech Request", fileName = "NewSpeechRequestEvent")]
    public class GameEventSO_SpeechRequest : GameEventSO<SpeechRequest> { }
}
