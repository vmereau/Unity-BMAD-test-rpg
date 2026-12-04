using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Hit-stop + camera impulse on melee hits the player is part of (spec-hit-stop-camera-impulse). Read by
    /// <see cref="CombatImpactFeedback"/> on the Player; resolved by <see cref="HitStopRules.Resolve"/>.
    /// Tune in play: edits to the asset apply to the next hit and are kept after leaving play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Hit Stop", fileName = "HitStopConfig")]
    public class HitStopConfigSO : ScriptableObject
    {
        [Header("Switches (A/B in play)")]
        [Tooltip("Freeze the attacker's and the victim's Animators (and movement) on a hit.")]
        public bool hitStopEnabled = true;
        [Tooltip("Kick the camera (Cinemachine Impulse) on a hit.")]
        public bool impulseEnabled = true;

        [Header("Freeze")]
        [Tooltip("Animator.speed while frozen. Also scales the player's walk move and the scripted attack steps. 0 = full stop.")]
        [Range(0f, 1f)] public float frozenAnimatorSpeed = 0f;
        [Tooltip("Upper clamp (s) of any freeze — safety net against a mistyped duration.")]
        [Min(0f)] public float maxDuration = 0.2f;

        [Header("Freeze durations (s) — player lands a hit")]
        [Tooltip("A landed hit, no heavy flag.")]
        [Min(0f)] public float landedHitDuration = 0.06f;
        [Tooltip("Last step of the combo (finisher). The longest matching heavy duration wins.")]
        [Min(0f)] public float finisherDuration = 0.09f;
        [Tooltip("The hit staggers or knocks the target down (stance broken).")]
        [Min(0f)] public float staggerDuration = 0.09f;
        [Tooltip("The hit kills or knocks the target out.")]
        [Min(0f)] public float killDuration = 0.1f;

        [Header("Freeze durations (s) — other events")]
        [Tooltip("An NPC's swing lands on the player.")]
        [Min(0f)] public float hitTakenDuration = 0.07f;
        [Tooltip("A regular block, the player's or an NPC's guard against the player.")]
        [Min(0f)] public float blockDuration = 0.06f;
        [Tooltip("A perfect block (parry), either direction.")]
        [Min(0f)] public float perfectBlockDuration = 0.14f;

        [Header("Camera impulse")]
        [Tooltip("Length (s) of the camera bump (Cinemachine impulse duration).")]
        [Min(0.01f)] public float impulseDuration = 0.15f;
        [Tooltip("Downward part of the kick direction, added to the horizontal attacker → victim direction (0 = flat).")]
        [Min(0f)] public float impulseDownBias = 0.5f;
        [Tooltip("Kick strength (≈ metres of camera travel at the peak) of a landed hit.")]
        [Min(0f)] public float landedHitForce = 0.04f;
        [Tooltip("Kick of a landed finisher / staggering / killing hit.")]
        [Min(0f)] public float heavyLandedHitForce = 0.08f;
        [Tooltip("Kick when the player takes a hit.")]
        [Min(0f)] public float hitTakenForce = 0.15f;
        [Tooltip("Kick of a regular block.")]
        [Min(0f)] public float blockForce = 0.12f;
        [Tooltip("Kick of a perfect block.")]
        [Min(0f)] public float perfectBlockForce = 0.15f;

        [Header("Perfect parry — the player parries an NPC melee swing (spec-perfect-parry-moment)")]
        [Tooltip("Global slow-mo after the parry freeze (the only gameplay Time.timeScale writer: ParrySlowMotion).")]
        public bool slowMoEnabled = true;
        [Tooltip("Time.timeScale while slowed.")]
        [Range(0.05f, 1f)] public float slowMoScale = 0.3f;
        [Tooltip("Real seconds (unscaled) held at slowMoScale, starting when the parry freeze ends.")]
        [Min(0f)] public float slowMoHold = 0.3f;
        [Tooltip("Real seconds (unscaled) of the ease back to normal speed.")]
        [Min(0f)] public float slowMoRecover = 0.12f;
        [Tooltip("Scale Time.fixedDeltaTime with the slow-mo, so physics keeps stepping smoothly (restored after).")]
        public bool scaleFixedDeltaTime = true;
        [Tooltip("Colour pulse (vignette + desaturation Volume on the Player) following the slow-mo.")]
        public bool pulseEnabled = true;
        [Tooltip("Volume weight at full slow-mo; it follows the time scale back to 0.")]
        [Range(0f, 1f)] public float pulseMaxWeight = 1f;
    }
}
