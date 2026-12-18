namespace Game.Combat
{
    /// <summary>The player's part in a melee contact; <see cref="None"/> = NPC vs NPC (no feedback).</summary>
    public enum HitStopRole { None, PlayerAttacker, PlayerVictim }

    /// <summary>Freeze length (s) of both bodies and camera kick strength of one contact.</summary>
    public readonly struct HitStopProfile
    {
        public readonly float Duration;
        public readonly float ImpulseForce;

        public HitStopProfile(float duration, float impulseForce)
        {
            Duration = duration;
            ImpulseForce = impulseForce;
        }
    }

    /// <summary>
    /// Pure rules of the hit-stop (spec-hit-stop-camera-impulse): who is involved, how long and how hard. No MonoBehaviour —
    /// covered by <c>HitStopRulesTests</c>.
    /// </summary>
    public static class HitStopRules
    {
        /// <summary>Player attacking wins over player victim (the player can't hit itself; both false = NPC vs NPC).</summary>
        public static HitStopRole RoleOf(bool attackerIsPlayer, bool victimIsPlayer)
        {
            if (attackerIsPlayer) return HitStopRole.PlayerAttacker;
            return victimIsPlayer ? HitStopRole.PlayerVictim : HitStopRole.None;
        }

        /// <summary>
        /// Profile of a contact. Blocks / parries use their own values whoever blocks. A landed player hit takes the longest of
        /// the matching heavy durations (finisher, stagger, kill) and the heavy force; flags are ignored for hits taken.
        /// Durations are clamped to <c>[0, maxDuration]</c>; a switched-off part returns 0.
        /// </summary>
        public static HitStopProfile Resolve(HitStopConfigSO config, HitStopRole role, CombatImpactKind kind,
            CombatImpactFlags flags)
        {
            if (config == null || role == HitStopRole.None) return default;

            float duration;
            float force;
            switch (kind)
            {
                case CombatImpactKind.Block:
                    duration = config.blockDuration;
                    force = config.blockForce;
                    break;
                case CombatImpactKind.PerfectBlock:
                    duration = config.perfectBlockDuration;
                    force = config.perfectBlockForce;
                    break;
                default:
                    if (role == HitStopRole.PlayerVictim)
                    {
                        duration = config.hitTakenDuration;
                        force = config.hitTakenForce;
                        break;
                    }
                    duration = config.landedHitDuration;
                    if ((flags & CombatImpactFlags.Finisher) != 0) duration = Max(duration, config.finisherDuration);
                    if ((flags & CombatImpactFlags.Stagger) != 0) duration = Max(duration, config.staggerDuration);
                    if ((flags & CombatImpactFlags.Kill) != 0) duration = Max(duration, config.killDuration);
                    force = (flags & CombatImpact.HeavyFlags) != 0 ? config.heavyLandedHitForce : config.landedHitForce;
                    break;
            }

            duration = config.hitStopEnabled ? Clamp(duration, 0f, config.maxDuration) : 0f;
            force = config.impulseEnabled ? Max(force, 0f) : 0f;
            return new HitStopProfile(duration, force);
        }

        /// <summary>
        /// The player parried an NPC melee swing (spec-perfect-parry-moment): the only contact that starts the slow-mo and the
        /// colour pulse. An NPC parrying the player, or any block, only gets the hit-stop and the sound.
        /// </summary>
        public static bool TriggersParrySlowMo(HitStopRole role, CombatImpactKind kind) =>
            role == HitStopRole.PlayerVictim && kind == CombatImpactKind.PerfectBlock;

        private static float Max(float a, float b) => a > b ? a : b;
        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>
    /// Freeze timer of one body and the time its freezes took away. Local time = scaled time − <see cref="FrozenTime"/>
    /// (<see cref="LocalTimeAt"/>), so attack timers read on it (stall watchdog, combo press buffer) never count a freeze, and
    /// it keeps following scaled time when nothing ticks (component disabled). Requests don't add up: the remaining freeze
    /// becomes the longer of the two.
    /// </summary>
    public sealed class HitStopClock
    {
        public float Remaining { get; private set; }
        /// <summary>Scaled seconds lost to freezes so far (× (1 − frozen factor)).</summary>
        public float FrozenTime { get; private set; }
        public bool IsFrozen => Remaining > 0f;

        /// <summary>Local time at scaled time <paramref name="now"/>.</summary>
        public float LocalTimeAt(float now) => now - FrozenTime;

        /// <summary>Freezes for <paramref name="duration"/> s from now, or keeps a longer running freeze.</summary>
        public void Request(float duration)
        {
            if (duration > Remaining) Remaining = duration;
        }

        /// <summary>
        /// Advances by <paramref name="deltaTime"/> scaled seconds. The frozen part of the step only counts
        /// × <paramref name="frozenFactor"/> on the local clock. Returns true on the tick the freeze ends.
        /// </summary>
        public bool Tick(float deltaTime, float frozenFactor)
        {
            if (deltaTime <= 0f || Remaining <= 0f) return false;
            float frozen = deltaTime < Remaining ? deltaTime : Remaining;
            FrozenTime += frozen * (1f - frozenFactor);
            Remaining -= deltaTime;
            if (Remaining > 0f) return false;
            Remaining = 0f;
            return true;
        }

        /// <summary>Ends any freeze now (disable / death); the time already lost stays lost.</summary>
        public void Clear() => Remaining = 0f;
    }
}
