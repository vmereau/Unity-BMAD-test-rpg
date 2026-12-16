using Game.Dialogue;
using UnityEngine;

namespace Game.Animations
{
    /// <summary>Pure rules of the turn in place (spec-dialogue-turn-in-place, <c>TurnInPlaceTests</c>). Angles: + = to the right.</summary>
    public static class TurnInPlaceRules
    {
        /// <summary>
        /// Index of the clip for a turn of <paramref name="angle"/> degrees: the smallest one on that side that reaches it
        /// (stretched by <c>minAngle</c> at most), else the largest. -1 under <c>minAngle</c> or without a clip on that side.
        /// </summary>
        public static int Pick(TurnInPlaceSetSO set, float angle)
        {
            float wanted = Mathf.Abs(angle);
            if (set == null || wanted < set.minAngle) return -1;
            int best = -1;
            for (int i = 0; i < set.turns.Length; i++)
            {
                TurnInPlaceSetSO.Turn turn = set.turns[i];
                if (turn == null || turn.clip == null || turn.angle * angle <= 0f) continue;
                if (best < 0)
                {
                    best = i;
                    continue;
                }
                float reach = Mathf.Abs(turn.angle), bestReach = Mathf.Abs(set.turns[best].angle);
                bool enough = reach + set.minAngle >= wanted, bestEnough = bestReach + set.minAngle >= wanted;
                if (enough != bestEnough ? enough : enough ? reach < bestReach : reach > bestReach) best = i;
            }
            return best;
        }

        /// <summary>
        /// Degrees off its goal at which a standing NPC starts a turn: <c>minAngle</c>, or <c>trackAngle</c> for a goal that moves
        /// about (it would shuffle without a stop).
        /// </summary>
        public static float StartAngle(TurnInPlaceSetSO set, bool tracking) =>
            tracking ? Mathf.Max(set.minAngle, set.trackAngle) : set.minAngle;

        /// <summary>How much of the clip plays over its copy that steps on the spot (0..1).</summary>
        public static float Amount(float angle, float clipAngle) =>
            Mathf.Approximately(clipAngle, 0f) ? 0f : Mathf.Clamp01(Mathf.Abs(angle / clipAngle));

        /// <summary>
        /// Degrees the root turns with a clip played for <paramref name="angle"/>: never more than the clip's own, or the feet
        /// slide for the rest (at most <c>minAngle</c>, left as it is).
        /// </summary>
        public static float Reach(float angle, float clipAngle) =>
            Mathf.Sign(angle) * Mathf.Min(Mathf.Abs(angle), Mathf.Abs(clipAngle));

        /// <summary>
        /// The clip time (normalized) the Animator will show this frame: it evaluates after <c>Update</c>, so the root
        /// moved for the time read in <c>Update</c> would lag one frame behind the feet.
        /// </summary>
        public static float NextTime(float normalizedTime, float clipLength, float speed, float deltaTime) =>
            clipLength <= 0f ? 1f : Mathf.Clamp01(normalizedTime + deltaTime * speed / clipLength);
    }
}
