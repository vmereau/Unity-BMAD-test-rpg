using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Pure rules of a fight crowd (spec-arena-fights-7-crowd, spec-camp-brawl-response; <c>CrowdRulesTests</c>): who may
    /// be taken, what an impact means to the crowd, bark cooldown, clip pick, ring spot angles.
    /// </summary>
    public static class CrowdRules
    {
        /// <summary>
        /// A man is taken to watch only when he is loaded, alive, conscious, awake, free (standing or walking his routine,
        /// not fighting or chasing) and not in the fight himself. A sleeper is never woken.
        /// </summary>
        public static bool CanTake(bool loaded, bool inFight, bool dead, bool unconscious, bool asleep, bool inFreeRoutine) =>
            loaded && !inFight && !dead && !unconscious && !asleep && inFreeRoutine;

        /// <summary>
        /// A brawl crowd also refuses a man who would step into the fight (defends an opponent, or would assist the player)
        /// and one another crowd already holds (spectating, or his routine held by someone else).
        /// </summary>
        public static bool CanTakeIntoBrawl(bool canTake, bool wouldJoin, bool spectating, bool routineHeld) =>
            canTake && !wouldJoin && !spectating && !routineHeld;

        /// <summary>
        /// What a melee contact between the player and a fighter (his opponent) means to the crowd; false for anything else
        /// (a third man, a plain block). A kick wins over the hit it also is; a parry is either side's perfect block.
        /// </summary>
        public static bool TryEventOf(bool attackerIsPlayer, bool attackerIsFighter, bool victimIsPlayer, bool victimIsFighter,
            CombatImpactKind kind, CombatImpactFlags flags, out CrowdEvent crowdEvent)
        {
            crowdEvent = CrowdEvent.Start;
            bool betweenThem = (attackerIsPlayer && victimIsFighter) || (attackerIsFighter && victimIsPlayer);
            if (!betweenThem) return false;
            if (kind == CombatImpactKind.PerfectBlock) { crowdEvent = CrowdEvent.Parry; return true; }
            if ((flags & CombatImpactFlags.Kick) != 0) { crowdEvent = CrowdEvent.Kick; return true; }
            if (kind != CombatImpactKind.Hit) return false;
            crowdEvent = attackerIsPlayer ? CrowdEvent.PlayerHit : CrowdEvent.FighterHit;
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

        /// <summary>
        /// Ring angles (degrees, [0, 360)) for spectators who start at <paramref name="angles"/> (their bearing from the
        /// ring's centre): neighbours are pushed apart, each by half the deficit, until every gap around the ring is at
        /// least <paramref name="minGap"/> (capped at 360 / count, so a full ring stays reachable). Order around the ring is
        /// kept; one angle is returned unchanged. Modifies and returns <paramref name="angles"/>.
        /// </summary>
        public static IList<float> SpreadAngles(IList<float> angles, float minGap)
        {
            int n = angles?.Count ?? 0;
            if (n == 0) return angles;
            for (int i = 0; i < n; i++) angles[i] = Mathf.Repeat(angles[i], 360f);
            if (n == 1) return angles;

            var order = new List<int>(n);
            for (int i = 0; i < n; i++) order.Add(i);
            order.Sort((a, b) => angles[a] != angles[b] ? angles[a].CompareTo(angles[b]) : a.CompareTo(b));
            var sorted = new float[n];
            for (int i = 0; i < n; i++) sorted[i] = angles[order[i]];

            float gap = Mathf.Min(minGap, 360f / n) - 0.01f;
            for (int pass = 0; pass < 200; pass++)
            {
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float current = j == 0 ? sorted[0] + 360f - sorted[n - 1] : sorted[j] - sorted[i];
                    float deficit = gap - current;
                    if (deficit <= 0f) continue;
                    sorted[i] -= deficit * 0.5f;
                    sorted[j] += deficit * 0.5f;
                    moved = true;
                }
                if (!moved) break;
            }
            for (int i = 0; i < n; i++) angles[order[i]] = Mathf.Repeat(sorted[i], 360f);
            return angles;
        }
    }
}
