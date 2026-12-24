using UnityEngine;

namespace Game.Stealth
{
    /// <summary>
    /// Global stealth / perception tuning. Per-entity values (view angle, eye height, proximity radius,
    /// fill time, lose-sight time, search duration) live on the Entity SO; sight range is
    /// <c>Entity.DetectionRange</c>. Assign StealthConfig.asset in Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Stealth", fileName = "StealthConfig")]
    public class StealthConfigSO : ScriptableObject
    {
        [Header("Sneak Modifiers")]
        [Tooltip("Sight range multiplier against a sneaking target (8 m → 4.8 m at 0.6).")]
        public float sneakSightRangeMultiplier = 0.6f;
        [Tooltip("360° proximity radius multiplier against a sneaking target.")]
        public float sneakProximityMultiplier = 0.35f;
        [Tooltip("Awareness fill rate multiplier against a sneaking target.")]
        public float sneakFillRateMultiplier = 0.5f;

        [Header("Visibility Falloff")]
        [Tooltip("Visibility factor at the far edge of the sight range (1 at distance 0).")]
        [Range(0f, 1f)] public float edgeDistanceFactor = 0.2f;
        [Tooltip("Visibility factor at the side edge of the view cone (1 on the cone axis).")]
        [Range(0f, 1f)] public float peripheralAngleFactor = 0.5f;

        [Header("Awareness")]
        [Tooltip("Awareness lost per second while the target is not visible.")]
        public float awarenessDrainPerSecond = 0.25f;
        [Tooltip("Awareness at or above which an idle/patrolling entity stops and turns toward the last seen point. Must be > 0.")]
        [Range(0.01f, 1f)] public float suspicionThreshold = 0.5f;
        [Tooltip("Awareness kept when an alerted entity loses the target and starts searching.")]
        [Range(0f, 1f)] public float searchStartAwareness = 0.5f;

        [Header("Sneak Attack")]
        [Tooltip("Seconds after taking damage during which an idle entity no longer counts as unaware (no repeated sneak-attack bonus on passive or neutral entities that don't fight back).")]
        [Min(0f)] public float damageAlertDuration = 10f;

        [Header("Sensing")]
        [Tooltip("Layers that block line of sight (level geometry).")]
        public LayerMask lineOfSightMask = 1; // Default
        [Tooltip("Seconds between line-of-sight raycasts.")]
        public float losCheckInterval = 0.1f;
        [Tooltip("Seconds between stealth-target scans in TargetRegistry.")]
        public float targetScanInterval = 0.25f;

        [Header("Hearing")]
        [Tooltip("Seconds to fill awareness from 0 to 1 while the target is heard (walking / running inside a hearing radius). Hostile and trespass modes only.")]
        [Min(0.05f)] public float hearingFillTime = 2f;
        [Tooltip("Seconds to fill awareness from 0 to 1 while an awake restricted-area owner hears a trespasser in its area. Asleep owners keep Hearing Fill Time.")]
        [Min(0.05f)] public float trespassHearingFillTime = 1f;
        [Tooltip("Hearing radius multiplier when line of sight is blocked (sound muffled by walls).")]
        [Range(0f, 1f)] public float occludedHearingFactor = 0.5f;
        [Tooltip("The same for a sleeper: steps outside his room (a wall, a floor, a closed door between) hardly reach him. " +
                 "At 0.2 a run is heard within 1.6 m, a walk within 0.8 m.")]
        [Range(0f, 1f)] public float asleepOccludedHearingFactor = 0.2f;
        [Tooltip("Below this flat speed (m/s) the player makes no noise.")]
        [Min(0f)] public float noiseMinSpeed = 0.5f;
        [Tooltip("Flat speed (m/s) from which the player's steps count as running (walk 3, run 6).")]
        [Min(0f)] public float runNoiseSpeed = 4.5f;

        [Header("Target Points")]
        [Tooltip("Height above the target's feet the line-of-sight ray aims at while standing.")]
        public float standingVisibilityHeight = 1.4f;
        [Tooltip("Height above the target's feet the line-of-sight ray aims at while sneaking.")]
        public float sneakingVisibilityHeight = 0.9f;

        [Header("Behaviour")]
        [Tooltip("Degrees/second a suspicious entity turns toward the last seen point. Bodies with turn clips (NPCs) step round instead.")]
        public float suspiciousTurnSpeed = 180f;
        [Tooltip("Degrees/second a searching entity rotates in place at the last seen point.")]
        public float searchTurnSpeed = 90f;

        [Header("Witness (non-hostile NPCs)")]
        [Tooltip("Degrees/second a watching witness turns to face the player. Bodies with turn clips (NPCs) step round instead.")]
        public float witnessTurnSpeed = 240f;
        [Tooltip("Seconds without line of sight before a watching witness gives up and resumes its routine.")]
        public float witnessLoseSightTime = 1.5f;
        [Tooltip("Seconds between two warnings (speech bubbles) from the same NPC. Detections inside it watch silently.")]
        public float witnessWarnCooldown = 20f;
        [Tooltip("Seconds the warning bubble stays fully visible.")]
        public float witnessBubbleDuration = 3f;
        [Tooltip("Speech bubble priority of witness warnings (higher replaces lower).")]
        public int witnessBubblePriority = 0;

        [Header("Theft Chase")]
        [Tooltip("Flat distance (m) at which a chasing witness catches the thief and confronts them (also needs line of " +
                 "sight and the height gap below theftCatchMaxHeight).")]
        public float theftCatchDistance = 1.8f;
        [Tooltip("Largest height gap (m) between the chasing witness and the thief that still counts as a catch: a stair " +
                 "step does, a floor above / below (cellar under the hall) doesn't.")]
        public float theftCatchMaxHeight = 1.2f;
        [Tooltip("Seconds a chasing witness stands still without catching the thief (at the last spot it saw / heard them, " +
                 "blocked, or under a thief it can't reach) before it gives up.")]
        public float theftChaseLoseSightTime = 4f;
        [Tooltip("Flat distance (m) to the thief beyond which a chasing witness gives up.")]
        public float theftChaseMaxDistance = 20f;
        [Tooltip("Seconds after which a chasing witness gives up.")]
        public float theftChaseMaxDuration = 30f;
        [Tooltip("Seconds a confronting NPC waits for the scold dialogue to open before resuming its routine.")]
        public float theftConfrontOpenTimeout = 0.5f;
        [Tooltip("Seconds the theft alert bubble stays fully visible.")]
        public float theftBubbleDuration = 2.5f;
        [Tooltip("Speech bubble priority of theft alerts (above witness warnings).")]
        public int theftAlertBubblePriority = 1;

        [Header("Theft Return (caught with the goods)")]
        [Tooltip("Shared topic opened after the scold line when the caught thief still carries stolen goods: its chain ends on " +
                 "the give-back / refuse choices. Null = scold line only (old behaviour).")]
        public Game.Dialogue.StartDialogueNode theftReturnDialogue;
        [Tooltip("Carried by the 'give it back' choice: the catcher takes the stolen goods still carried.")]
        public Game.Dialogue.DialogueSignalSO theftReturnSignal;
        [Tooltip("Carried by the 'refuse' choice (closing without the return signal counts as a refusal too): armed brawl.")]
        public Game.Dialogue.DialogueSignalSO theftRefuseSignal;

        [Header("Trespass")]
        [Tooltip("Seconds a restricted area is ignored by its owners after one of them scolded the trespasser (time to leave).")]
        public float trespassGraceDuration = 15f;
        [Tooltip("In-game hours a restricted area remembers its latest scold (warning). After that the trespasser gets a scold again instead of a fight. 0 = warnings expire at once (areas with a threshold above 0 never escalate).")]
        public float trespassWarningExpiryHours = 24f;
        [Tooltip("Flat distance (m) at which the owner keeping watch after a scold stops behind the trespasser (it stays on " +
                 "them, facing them, until they leave or the grace ends).")]
        public float trespassWatchFollowDistance = 3.5f;
        [Tooltip("Flat distance (m) beyond which the watching owner runs (EngageSpeed) instead of walking to catch up. " +
                 "Never below trespassWatchFollowDistance.")]
        public float trespassWatchRunDistance = 8f;
        [Tooltip("Metres past trespassWatchFollowDistance the trespasser must get before the stopped watching owner walks " +
                 "again (no stop / start jitter at the boundary).")]
        public float trespassWatchResumeMargin = 1f;

        [Header("Sleep (NPC routine Sleep blocks)")]
        [Tooltip("Seconds a woken sleeper waits, with the player beyond its walk hearing radius, before lying down again.")]
        public float sleepResumeDelay = 10f;
        [Tooltip("Seconds the 'woken up' bubble stays.")]
        public float wokenBubbleDuration = 3f;
        [Tooltip("Priority of the 'woken up' bubble.")]
        public int wokenBubblePriority = 1;

#if UNITY_EDITOR
        private void OnValidate()
        {
            suspicionThreshold      = Mathf.Clamp(suspicionThreshold, 0.01f, 1f); // 0 → Idle/Suspicious flip-flop
            awarenessDrainPerSecond = Mathf.Max(0f, awarenessDrainPerSecond);
            losCheckInterval        = Mathf.Max(0.01f, losCheckInterval);
            targetScanInterval      = Mathf.Max(0.01f, targetScanInterval);
            sneakSightRangeMultiplier = Mathf.Max(0f, sneakSightRangeMultiplier);
            sneakProximityMultiplier  = Mathf.Max(0f, sneakProximityMultiplier);
            sneakFillRateMultiplier   = Mathf.Max(0f, sneakFillRateMultiplier);
            witnessTurnSpeed          = Mathf.Max(0f, witnessTurnSpeed);
            witnessLoseSightTime      = Mathf.Max(0f, witnessLoseSightTime);
            witnessWarnCooldown       = Mathf.Max(0f, witnessWarnCooldown);
            witnessBubbleDuration     = Mathf.Max(0f, witnessBubbleDuration);
            theftCatchDistance        = Mathf.Max(0.5f, theftCatchDistance);
            theftCatchMaxHeight       = Mathf.Max(0.3f, theftCatchMaxHeight); // below that, a slope blocks every catch
            theftChaseLoseSightTime   = Mathf.Max(0f, theftChaseLoseSightTime);
            theftChaseMaxDistance     = Mathf.Max(0f, theftChaseMaxDistance);
            theftChaseMaxDuration     = Mathf.Max(0f, theftChaseMaxDuration);
            theftConfrontOpenTimeout  = Mathf.Max(0f, theftConfrontOpenTimeout);
            theftBubbleDuration       = Mathf.Max(0f, theftBubbleDuration);
            trespassGraceDuration     = Mathf.Max(0f, trespassGraceDuration);
            trespassWarningExpiryHours = Mathf.Max(0f, trespassWarningExpiryHours);
            trespassWatchFollowDistance = Mathf.Max(0.5f, trespassWatchFollowDistance);
            trespassWatchRunDistance   = Mathf.Max(trespassWatchFollowDistance, trespassWatchRunDistance);
            trespassWatchResumeMargin  = Mathf.Max(0f, trespassWatchResumeMargin);
            sleepResumeDelay          = Mathf.Max(0f, sleepResumeDelay);
            wokenBubbleDuration       = Mathf.Max(0f, wokenBubbleDuration);
        }
#endif
    }
}
