using Game.Dialogue;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// <b>Static.</b> Who the player is talking to right now (spec-dialogue-staging-camera-and-facing). Written only by
    /// <c>DialogueSystem</c>; the dialogue camera, the speaking NPC and the player <b>poll it every frame</b> and none waits
    /// for an "ended" event, so no way out of a dialogue can leave one of them stuck. Reset on play-mode enter.
    /// </summary>
    public static class DialogueStage
    {
        private static Transform s_speaker;
        private static bool s_hasLine;

        /// <summary>The NPC's speech source (<c>EntityBrain.SpeechSource</c>); null when nothing is staged.</summary>
        public static Transform Speaker => s_speaker != null ? s_speaker : null;

        /// <summary>A conversation (or the trade window opened from it) is staged. A destroyed speaker reads as not staged.</summary>
        public static bool IsStaged => s_speaker != null;

        /// <summary>Framing and turn speeds, published with the speaker. Null only if DialogueSystem has none assigned.</summary>
        public static DialogueStagingConfigSO Config { get; private set; }

        /// <summary>The last staging ended by the player's death: the view cuts back instead of blending.</summary>
        public static bool EndedWithCut { get; private set; }

        /// <summary>
        /// The speaker is saying a line: its text is on screen. False on the topic list, over choices without a text and
        /// during a trade, which all stay staged.
        /// </summary>
        public static bool HasLine => s_hasLine && IsStaged;

        /// <summary>What the speaker's body shows for the line (<see cref="DialogueMoodRules.Resolve"/>). Read only with <see cref="HasLine"/>.</summary>
        public static DialogueMood LineMood { get; private set; }

        /// <summary>Changes with every line said, so a poller tells a new line from the one it already handled.</summary>
        public static uint LineSerial { get; private set; }

        public static void SayLine(DialogueMood mood)
        {
            LineMood = mood;
            LineSerial++;
            s_hasLine = true;
        }

        public static void ClearLine() => s_hasLine = false;

        public static void Begin(Transform speaker, DialogueStagingConfigSO config)
        {
            s_speaker = speaker;
            s_hasLine = false;
            Config = config;
            EndedWithCut = false;
        }

        public static void End(bool cut = false)
        {
            s_speaker = null;
            s_hasLine = false;
            EndedWithCut = cut;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_speaker = null;
            s_hasLine = false;
            Config = null;
            EndedWithCut = false;
        }
    }

    /// <summary>Pure rules of the dialogue staging (<c>DialogueStageRulesTests</c>).</summary>
    public static class DialogueStageRules
    {
        /// <summary>Staged while the dialogue is open, or the trade window it opened still is.</summary>
        public static bool ShouldStage(bool dialogueOpen, bool openedTrade, bool tradeOpen)
            => dialogueOpen || (openedTrade && tradeOpen);

        /// <summary>
        /// The conversation can't go on: the speaker is gone (destroyed or inactive), down or fighting, or the player took
        /// a hit since it opened. <paramref name="hadSpeaker"/> false = it never had one (nothing to lose).
        /// </summary>
        public static bool IsInterrupted(bool hadSpeaker, bool speakerPresent, bool speakerDown, bool speakerInCombat,
            uint damageRevisionAtOpen, uint damageRevisionNow)
        {
            if (damageRevisionAtOpen != damageRevisionNow) return true;
            return hadSpeaker && (!speakerPresent || speakerDown || speakerInCombat);
        }
    }
}
