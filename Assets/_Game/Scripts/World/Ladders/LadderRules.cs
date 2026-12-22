using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    public enum LadderEnd { Foot, Top }

    /// <summary>
    /// Pure ladder rules (spec-climbable-ladders-arrival-towers): clip timing, who may get on, how far a climber can go
    /// before the next one, when an NPC gives way, and which end a chaser heads for. Heights are metres from the ladder's
    /// foot to a climber's feet; directions are +1 (up) / -1 (down). Tested by <c>LadderRulesTests</c>.
    /// </summary>
    public static class LadderRules
    {
        /// <summary>Another climber on the ladder, as the rules see it.</summary>
        public readonly struct Climber
        {
            public readonly float Height;
            public readonly int Direction;
            /// <summary>The player, hanging still: he may stay there for good, so nobody waits behind him.</summary>
            public readonly bool Parked;
            public Climber(float height, int direction, bool parked = false)
            {
                Height = height;
                Direction = direction;
                Parked = parked;
            }
        }

        /// <summary>Metres between two rungs: half a climb loop, so each hand and foot meets every other one.</summary>
        public const float RUNG_SPACING = 0.245f;
        /// <summary>No rung lower than this above the floor.</summary>
        public const float LOWEST_RUNG = 0.1f;
        /// <summary>A rung's top above its height: where soles and palms rest, whatever the skin's thickness.</summary>
        public const float RUNG_TOP = 0.02f;

        /// <summary>
        /// Rungs of a ladder up to a deck <paramref name="deckHeight"/> above its foot. They are counted down from the deck,
        /// where the step-off needs them in place; the odd remainder is at the floor, where getting on hides it.
        /// </summary>
        public static int RungCount(float deckHeight) =>
            Mathf.Max(0, Mathf.FloorToInt((deckHeight - LOWEST_RUNG) / RUNG_SPACING + 0.001f));

        /// <summary>Height of a rung above the ladder's foot; 0 is the highest.</summary>
        public static float RungHeight(float deckHeight, int fromTop) => deckHeight - RUNG_SPACING * (fromTop + 1);

        /// <summary>
        /// Normalized time of the climb loop at a height: the rungs are met whichever way the climber moves. Counted from
        /// <paramref name="topHeight"/>, where the step-off starts and the loop has to be at its start, as the rungs are.
        /// </summary>
        public static float LoopPhase(float height, float topHeight, float loopHeight) =>
            loopHeight > 0f ? Mathf.Repeat((height - topHeight) / loopHeight, 1f) : 0f;

        /// <summary>
        /// Normalized time of the step-off clip: its first <paramref name="approachShare"/> follows the height over the last
        /// <paramref name="approachHeight"/> metres, the rest the step itself.
        /// </summary>
        public static float TopClipTime(float height, float topHeight, float topStep, float approachHeight, float approachShare) =>
            topStep > 0f ? Mathf.Lerp(approachShare, 1f, topStep)
            : approachHeight > 0f ? approachShare * Mathf.Clamp01(1f + (height - topHeight) / approachHeight)
            : approachShare;

        /// <summary>
        /// Share of the step-off's rise and of its forward travel done at normalized time <paramref name="t"/>. The clip
        /// builder takes this same curve out of the clip, so body and clip agree whatever the shape: up first, then over.
        /// </summary>
        public static void TopStep(float t, out float rise, out float forward)
        {
            rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.7f, t));
            forward = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, t));
        }

        /// <summary>End nearest to a standing height.</summary>
        public static LadderEnd NearestEnd(float height, float ladderHeight) =>
            height > ladderHeight * 0.5f ? LadderEnd.Top : LadderEnd.Foot;

        /// <summary>No climber within <paramref name="gap"/> of that end.</summary>
        public static bool IsEndClear(LadderEnd end, float topHeight, float gap, IReadOnlyList<Climber> others)
        {
            for (int i = 0; i < others.Count; i++)
                if (end == LadderEnd.Foot ? others[i].Height < gap : others[i].Height > topHeight - gap) return false;
            return true;
        }

        /// <summary>Someone on the ladder moves the other way.</summary>
        public static bool HasOpposed(int direction, IReadOnlyList<Climber> others)
        {
            for (int i = 0; i < others.Count; i++)
                if (others[i].Direction == -direction) return true;
            return false;
        }

        /// <summary>An NPC gets on only behind climbers going its way; the player only needs the end to be clear.</summary>
        public static bool CanGetOn(LadderEnd end, bool isPlayer, float topHeight, float gap, IReadOnlyList<Climber> others) =>
            IsEndClear(end, topHeight, gap, others)
            && (isPlayer || !HasOpposed(end == LadderEnd.Foot ? 1 : -1, others));

        /// <summary>
        /// Height after a move of <paramref name="delta"/>, stopped <paramref name="gap"/> short of the next climber that
        /// way. Someone already closer than the gap can still move away.
        /// </summary>
        public static float Advance(float height, float delta, float gap, IReadOnlyList<Climber> others)
        {
            float target = height + delta;
            for (int i = 0; i < others.Count; i++)
            {
                float other = others[i].Height;
                if (delta > 0f && other > height) target = Mathf.Min(target, Mathf.Max(height, other - gap));
                else if (delta < 0f && other < height) target = Mathf.Max(target, Mathf.Min(height, other + gap));
            }
            return target;
        }

        /// <summary>The nearest climber ahead, if any.</summary>
        public static bool TryGetNextAhead(float height, int direction, IReadOnlyList<Climber> others, out Climber next)
        {
            next = default;
            bool found = false;
            for (int i = 0; i < others.Count; i++)
            {
                float distance = (others[i].Height - height) * direction;
                if (distance <= 0f || (found && distance >= (next.Height - height) * direction)) continue;
                next = others[i];
                found = true;
            }
            return found;
        }

        /// <summary>
        /// An NPC held up goes back once it has been stuck for <paramref name="limit"/> s against someone coming the other
        /// way, or against the player hanging still. Behind someone going its own way it waits, however long.
        /// </summary>
        public static bool ShouldGoBack(float height, int direction, float stuckSeconds, float limit, IReadOnlyList<Climber> others) =>
            stuckSeconds >= limit && TryGetNextAhead(height, direction, others, out Climber next)
            && (next.Parked || next.Direction == -direction);

        /// <summary>Two heights a ladder apart.</summary>
        public static bool IsOtherLevel(float a, float b, float levelHeight) => Mathf.Abs(a - b) >= levelHeight;
    }
}
