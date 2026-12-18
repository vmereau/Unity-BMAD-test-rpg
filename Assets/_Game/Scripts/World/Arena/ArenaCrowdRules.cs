using Game.Combat;

namespace Game.World
{
    /// <summary>Pure rules of the arena crowd (spec-arena-fights-7-crowd, <c>ArenaCrowdRulesTests</c>).</summary>
    public static class ArenaCrowdRules
    {
        /// <summary>
        /// A listed spectator is taken to the stands only when he is loaded, alive, conscious, awake, free (standing or
        /// walking his routine, not fighting or chasing) and not this fight's own fighter. A sleeper is never woken.
        /// </summary>
        public static bool CanTake(bool loaded, bool isFighter, bool dead, bool unconscious, bool asleep, bool inFreeRoutine) =>
            loaded && !isFighter && !dead && !unconscious && !asleep && inFreeRoutine;

        /// <summary>
        /// What a melee contact between the two men means to the crowd; false for anything else (a third man, a plain
        /// block). A kick wins over the hit it also is; a parry is either man's perfect block.
        /// </summary>
        public static bool TryEventOf(bool attackerIsPlayer, bool attackerIsFighter, bool victimIsPlayer, bool victimIsFighter,
            CombatImpactKind kind, CombatImpactFlags flags, out ArenaCrowdEvent crowdEvent)
        {
            crowdEvent = ArenaCrowdEvent.Start;
            bool betweenThem = (attackerIsPlayer && victimIsFighter) || (attackerIsFighter && victimIsPlayer);
            if (!betweenThem) return false;
            if (kind == CombatImpactKind.PerfectBlock) { crowdEvent = ArenaCrowdEvent.Parry; return true; }
            if ((flags & CombatImpactFlags.Kick) != 0) { crowdEvent = ArenaCrowdEvent.Kick; return true; }
            if (kind != CombatImpactKind.Hit) return false;
            crowdEvent = attackerIsPlayer ? ArenaCrowdEvent.PlayerHit : ArenaCrowdEvent.FighterHit;
            return true;
        }

        /// <summary>A line may be said: always on an event that ignores the cooldown, else once the cooldown has run.</summary>
        public static bool MayBark(bool ignoresCooldown, float now, float lastBarkTime, float cooldown) =>
            ignoresCooldown || now - lastBarkTime >= cooldown;

        /// <summary>
        /// Index in <c>[0, count)</c> from <paramref name="random01"/>, never <paramref name="lastIndex"/> when count ≥ 2;
        /// −1 when count ≤ 0.
        /// </summary>
        public static int PickClip(int count, int lastIndex, float random01) =>
            Game.Dialogue.BarkSetSO.PickIndex(count, lastIndex, random01);
    }
}
