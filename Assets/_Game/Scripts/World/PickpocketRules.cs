using UnityEngine;

namespace Game.World
{
    /// <summary>Player pickpocketing tier, from the learned skills. None = no attempt (no prompt).</summary>
    public enum PickpocketTier { None, Beginner, Expert }

    /// <summary>How deep a marked item sits in an NPC's pockets (coins always come first).</summary>
    public enum PocketDepth { Light, Heavy }

    /// <summary>Pocket layers in reach order. Coins = every gold stack the mark carries.</summary>
    public enum PocketLayer { Coins = 1, Light = 2, Heavy = 3 }

    /// <summary>
    /// The mark's state for the difficulty. Alert = it can't be pickpocketed right now: reacting to something (suspicious,
    /// warning, searching, watching, pursuing, confronting, intercepting, looting, glaring after a catch), down, or not started.
    /// </summary>
    public enum PickpocketMarkState { Alert, Asleep, Standing, Walking }

    /// <summary>
    /// What an NPC's prompt shows for pickpocketing (spec-npc-interaction-prompt-unify). Hidden = no pickpocket intent (the
    /// usual Talk / Wake shows); TooFar / NothingToSteal = "Pickpocket" shown disabled with a reason; Available = it runs.
    /// </summary>
    public enum PickpocketPrompt { Hidden, Available, TooFar, NothingToSteal }

    public enum PickpocketOutcome { Ongoing, Abort, Take, Caught }

    /// <summary>
    /// <b>Static, pure.</b> Pickpocketing rules (spec-pickpocket-core): prompt gate, the one difficulty number, notice and
    /// twitch times, layers reached while holding, outcome. Tested by <c>PickpocketRulesTests</c>.
    /// </summary>
    public static class PickpocketRules
    {
        private const float EPSILON = 0.0001f;

        /// <summary>Deepest layer a tier can reach (0 = untrained).</summary>
        public static PocketLayer? DeepestLayer(PickpocketTier tier) => tier switch
        {
            PickpocketTier.Beginner => PocketLayer.Light,
            PickpocketTier.Expert => PocketLayer.Heavy,
            _ => null,
        };

        /// <summary>True when <paramref name="layer"/> is within the tier's reach.</summary>
        public static bool CanReach(PickpocketTier tier, PocketLayer layer)
        {
            PocketLayer? deepest = DeepestLayer(tier);
            return deepest.HasValue && layer <= deepest.Value;
        }

        /// <summary>
        /// The reach steps of one attempt: the non-empty layers the tier can reach, in reach order (an empty layer has no
        /// step, but each layer keeps its depth — see <see cref="ReachTime"/>). Fills <paramref name="steps"/>
        /// (length ≥ 3) and returns the count.
        /// </summary>
        public static int BuildSteps(bool hasCoins, bool hasLight, bool hasHeavy, PickpocketTier tier, PocketLayer[] steps)
        {
            int count = 0;
            if (hasCoins && CanReach(tier, PocketLayer.Coins)) steps[count++] = PocketLayer.Coins;
            if (hasLight && CanReach(tier, PocketLayer.Light)) steps[count++] = PocketLayer.Light;
            if (hasHeavy && CanReach(tier, PocketLayer.Heavy)) steps[count++] = PocketLayer.Heavy;
            return count;
        }

        /// <summary>Layer of a marked item.</summary>
        public static PocketLayer LayerOf(PocketDepth depth) => depth == PocketDepth.Heavy ? PocketLayer.Heavy : PocketLayer.Light;

        /// <summary>
        /// True when the player clearly means to pickpocket: sneaking and trained, the mark in an allowed state (not
        /// <see cref="PickpocketMarkState.Alert"/>), not suspicious, and not seeing the player. Distance and pockets don't count.
        /// </summary>
        public static bool HasIntent(bool sneaking, PickpocketTier tier, PickpocketMarkState markState, bool markSuspicious,
            bool markSeesPlayer) =>
            sneaking && tier != PickpocketTier.None && markState != PickpocketMarkState.Alert && !markSuspicious &&
            !markSeesPlayer;

        /// <summary>
        /// The pickpocket prompt for a mark the intent holds on (<see cref="HasIntent"/>): nothing reachable at the
        /// player's tier → NothingToSteal (wins: walking closer would not help); beyond <paramref name="reach"/> → TooFar;
        /// otherwise Available.
        /// </summary>
        public static PickpocketPrompt PromptState(float flatDistance, float reach, int reachableLayerCount) =>
            reachableLayerCount <= 0 ? PickpocketPrompt.NothingToSteal
            : flatDistance > reach ? PickpocketPrompt.TooFar
            : PickpocketPrompt.Available;

        /// <summary>Intent and prompt in one call: Hidden without intent, else <see cref="PromptState"/>.</summary>
        public static PickpocketPrompt Evaluate(bool sneaking, PickpocketTier tier, PickpocketMarkState markState,
            bool markSuspicious, bool markSeesPlayer, float flatDistance, float reach, int reachableLayerCount) =>
            HasIntent(sneaking, tier, markState, markSuspicious, markSeesPlayer)
                ? PromptState(flatDistance, reach, reachableLayerCount)
                : PickpocketPrompt.Hidden;

        /// <summary>Base difficulty of a mark state (Alert → 1, never attempted anyway).</summary>
        public static float StateDifficulty(PickpocketMarkState state, PickpocketConfigSO config) => state switch
        {
            PickpocketMarkState.Asleep => config.asleepDifficulty,
            PickpocketMarkState.Standing => config.standingDifficulty,
            PickpocketMarkState.Walking => config.walkingDifficulty,
            _ => 1f,
        };

        /// <summary>The one difficulty number, 0..1: mark state minus Dexterity and the expert bonus.</summary>
        public static float Difficulty(float stateDifficulty, int dexterity, float dexterityPerPoint, PickpocketTier tier,
            float expertBonus) =>
            Mathf.Clamp01(stateDifficulty - Mathf.Max(0, dexterity) * dexterityPerPoint -
                          (tier == PickpocketTier.Expert ? expertBonus : 0f));

        /// <summary>Difficulty 0: one tap takes every reachable layer, no meter.</summary>
        public static bool IsAutoSuccess(float difficulty) => difficulty <= EPSILON;

        /// <summary>Seconds of holding before the mark notices.</summary>
        public static float NoticeTime(float difficulty, float maxNotice, float minNotice) =>
            Mathf.Lerp(maxNotice, minNotice, Mathf.Clamp01(difficulty));

        /// <summary>Seconds of holding before the twitch tell (never negative).</summary>
        public static float TwitchTime(float noticeTime, PickpocketTier tier, float tellLead, float expertTellLead) =>
            Mathf.Max(0f, noticeTime - (tier == PickpocketTier.Expert ? expertTellLead : tellLead));

        /// <summary>Seconds of holding per reach step for a tier.</summary>
        public static float StepTime(PickpocketTier tier, float layerTime, float expertReachSpeed) =>
            tier == PickpocketTier.Expert && expertReachSpeed > 0f ? layerTime / expertReachSpeed : layerTime;

        /// <summary>
        /// Hold time at which <paramref name="layer"/> is reached. Depth is fixed per layer (coins 1, light 2, heavy 3
        /// steps), even when a shallower layer is empty — so taking one layer per attempt never makes the next one cheaper.
        /// </summary>
        public static float ReachTime(PocketLayer layer, float stepTime) => (int)layer * Mathf.Max(0f, stepTime);

        /// <summary>Steps of <paramref name="steps"/> (in reach order) reached after <paramref name="holdTime"/>.</summary>
        public static int StepsReached(float holdTime, float stepTime, PocketLayer[] steps, int stepCount)
        {
            int reached = 0;
            for (int i = 0; i < stepCount && i < steps.Length; i++)
            {
                if (holdTime + EPSILON < ReachTime(steps[i], stepTime)) break;
                reached++;
            }
            return reached;
        }

        /// <summary>
        /// The attempt's state. Seen by the mark, or held up to the notice (even when released on that same frame) →
        /// Caught (nothing taken). Released before it → Take with at least one step reached, else Abort. Otherwise Ongoing.
        /// </summary>
        public static PickpocketOutcome Resolve(float holdTime, bool released, float noticeTime, int stepsReached,
            bool markSeesPlayer)
        {
            if (markSeesPlayer || holdTime >= noticeTime) return PickpocketOutcome.Caught;
            if (released) return stepsReached > 0 ? PickpocketOutcome.Take : PickpocketOutcome.Abort;
            return PickpocketOutcome.Ongoing;
        }

        /// <summary>
        /// Next hold time after <paramref name="deltaTime"/>, held at the twitch for one frame when it hasn't shown yet:
        /// a long frame never jumps straight from before the twitch to the notice.
        /// </summary>
        public static float AdvanceHold(float holdTime, float deltaTime, bool twitched, float twitchTime)
        {
            float next = holdTime + Mathf.Max(0f, deltaTime);
            return !twitched && holdTime < twitchTime && next > twitchTime ? twitchTime : next;
        }
    }
}
