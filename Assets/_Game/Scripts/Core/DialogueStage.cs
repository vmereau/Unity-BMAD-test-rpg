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

        /// <summary>The NPC's speech source (<c>EntityBrain.SpeechSource</c>); null when nothing is staged.</summary>
        public static Transform Speaker => s_speaker != null ? s_speaker : null;

        /// <summary>A conversation (or the trade window opened from it) is staged. A destroyed speaker reads as not staged.</summary>
        public static bool IsStaged => s_speaker != null;

        /// <summary>Framing and turn speeds, published with the speaker. Null only if DialogueSystem has none assigned.</summary>
        public static DialogueStagingConfigSO Config { get; private set; }

        /// <summary>The last staging ended by the player's death: the view cuts back instead of blending.</summary>
        public static bool EndedWithCut { get; private set; }

        public static void Begin(Transform speaker, DialogueStagingConfigSO config)
        {
            s_speaker = speaker;
            Config = config;
            EndedWithCut = false;
        }

        public static void End(bool cut = false)
        {
            s_speaker = null;
            EndedWithCut = cut;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_speaker = null;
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
