using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    /// <summary>Where the opening on the mountain pass picks up on a region load.</summary>
    public enum PassStart { Over, NewGame, Evening, RollCall, March }

    /// <summary>What the marching convoy does at its lane point.</summary>
    public enum MarchStep { Walking, WaitForPlayer, Advance, AtTheGate }

    /// <summary>Pure decisions behind <see cref="PassOpening"/> (tested by <c>PassOpeningRulesTests</c>).</summary>
    public static class PassOpeningRules
    {
        private const float TUMBLE_SHARE = 0.65f, SLOWEST_TUMBLE = 6f;    // of the speed at the first hit; metres a second

        /// <summary>
        /// Over once its own fact or the arrival's is set (a save from before the pass existed never plays it). Otherwise the furthest
        /// stage its facts tell: nothing yet = a new game.
        /// </summary>
        public static PassStart StartAt(bool over, bool arrivalDone, bool begun, bool morning, bool rollCallDone)
        {
            if (over || arrivalDone) return PassStart.Over;
            if (!begun) return PassStart.NewGame;
            if (!morning) return PassStart.Evening;
            return rollCallDone ? PassStart.March : PassStart.RollCall;
        }

        /// <summary>The camp gets up at <paramref name="wakeHour"/>; the evening's own hours never count as morning.</summary>
        public static bool IsMorning(int hour, int wakeHour, int eveningHour) => hour >= wakeHour && hour < eveningHour;

        /// <summary>
        /// The worker comes with his offer once the player knows the sergeant's rules and has done one thing of the evening, or has
        /// had <paramref name="patience"/> seconds for it.
        /// </summary>
        public static bool OfferReady(bool metSergeant, bool ate, bool fought, float secondsSinceMet, float patience) =>
            metSergeant && (ate || fought || secondsSinceMet >= patience);

        /// <summary>
        /// The worker leading the player to the broken ledge goes on when the player is near him, or already closer to it. He jumps
        /// (<paramref name="last"/>) only with the player near.
        /// </summary>
        public static bool WorkerGoesOn(float playerDistance, float followDistance, float playerToEdge, float workerToEdge, bool last) =>
            playerDistance <= followDistance || (!last && playerToEdge < workerToEdge);

        /// <summary>
        /// The convoy moves on when its leader is at the point and the player is near him or already further down the road
        /// (<paramref name="playerPoint"/>: the lane point nearest to the player).
        /// </summary>
        public static MarchStep March(bool leaderArrived, float playerDistance, float followDistance, int playerPoint, int point, int lastPoint)
        {
            if (!leaderArrived) return MarchStep.Walking;
            if (playerDistance > followDistance && playerPoint <= point) return MarchStep.WaitForPlayer;
            return point >= lastPoint ? MarchStep.AtTheGate : MarchStep.Advance;
        }

        /// <summary>The nearest point, flat. -1 for an empty lane.</summary>
        public static int Nearest(IReadOnlyList<Vector3> lane, Vector3 at)
        {
            int best = -1;
            float least = float.PositiveInfinity;
            for (int i = 0; i < lane.Count; i++)
            {
                float dx = lane[i].x - at.x, dz = lane[i].z - at.z, d = dx * dx + dz * dz;
                if (d >= least) continue;
                least = d;
                best = i;
            }
            return best;
        }

        /// <summary>A leap from one place to another: <paramref name="t"/> 0..1, <paramref name="height"/> metres over the straight line at its middle.</summary>
        public static Vector3 Leap(Vector3 from, Vector3 to, float height, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += 4f * height * t * (1f - t);
            return p;
        }

        /// <summary>Metres fallen after <paramref name="seconds"/>.</summary>
        public static float Fallen(float seconds) => 0.5f * 9.81f * seconds * seconds;

        /// <summary>
        /// Something falling off a cliff: straight down from the first point to the second (the first ground under it), then tumbling along
        /// the others at a share of the speed it hit with. False, at the last point, once it is there.
        /// </summary>
        public static bool FallAlong(IReadOnlyList<Vector3> way, float seconds, out Vector3 at)
        {
            at = way[way.Count - 1];
            if (way.Count < 2) return false;
            float drop = Mathf.Max(0f, way[0].y - way[1].y), hit = Mathf.Sqrt(2f * drop / 9.81f);
            if (seconds < hit)
            {
                at = way[0] + Vector3.down * Fallen(seconds);
                return true;
            }
            float left = (seconds - hit) * Mathf.Max(SLOWEST_TUMBLE, TUMBLE_SHARE * 9.81f * hit);
            for (int i = 2; i < way.Count; i++)
            {
                float leg = Vector3.Distance(way[i - 1], way[i]);
                if (left < leg)
                {
                    at = Vector3.Lerp(way[i - 1], way[i], left / leg);
                    return true;
                }
                left -= leg;
            }
            return false;
        }
    }
}
