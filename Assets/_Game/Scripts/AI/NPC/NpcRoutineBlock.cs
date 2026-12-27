using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.AI
{
    /// <summary>What an NPC does during a routine block. Serialized: append only.</summary>
    public enum NpcActivity
    {
        /// <summary>Stand at <see cref="NpcRoutineBlock.spot"/> (position + facing); empty spot = the spawn spot.</summary>
        Stand,
        /// <summary>Loop through <see cref="NpcRoutineBlock.waypoints"/>, waiting <c>PatrolWaitTime</c> at each.</summary>
        Patrol,
        /// <summary>Walk to <see cref="NpcRoutineBlock.bed"/>'s approach point and sleep in it (hearing only, see EntityBrain).</summary>
        Sleep,
        /// <summary>
        /// Stand at <see cref="NpcRoutineBlock.spot"/> and loop the work clip of <see cref="NpcRoutineBlock.workKind"/> with its
        /// tool in hand (<c>NpcActivityCatalogSO</c>).
        /// </summary>
        Work,
        /// <summary>Walk to <see cref="NpcRoutineBlock.seat"/>'s approach point and sit on it. Missing / taken = stands there.</summary>
        Sit,
        /// <summary>
        /// Stand at <see cref="NpcRoutineBlock.spot"/>; NPCs at Talk spots near each other talk silently (gestures, no voice).
        /// </summary>
        Talk,
        /// <summary>
        /// Sit (on <see cref="NpcRoutineBlock.seat"/>, or a free one of <see cref="NpcRoutineBlock.otherSeats"/>) and have a meal:
        /// the clips, food and dishes of <c>NpcActivityCatalogSO</c>.
        /// </summary>
        Eat,
    }

    /// <summary>What a <see cref="NpcActivity.Work"/> block does. Serialized: append only.</summary>
    public enum NpcWorkKind
    {
        /// <summary>Chops wood with an axe.</summary>
        Chop,
        /// <summary>Hits stone with a pickaxe.</summary>
        Mine,
        /// <summary>Picks a field by hand.</summary>
        Harvest,
        /// <summary>Mows standing corn with a scythe.</summary>
        Reap,
    }

    /// <summary>
    /// One routine block: from <see cref="startHour"/> (inclusive) to <see cref="endHour"/> (exclusive), wrapping midnight.
    /// </summary>
    [Serializable]
    public class NpcRoutineBlock
    {
        [Tooltip("Optional name other systems match against (e.g. WorldFactTrigger's InRoutineBlock gate). Has no effect on the routine.")]
        public string label;
        [Range(0, 23)] public int startHour;
        [Range(0, 23)] public int endHour;
        [Tooltip("Optional: the block only counts while this fact is true. The next matching block of the list takes over otherwise.")]
        public Game.Core.Fact onlyIf;
        [Tooltip("Optional: the block stops counting once this fact is true.")]
        public Game.Core.Fact unless;
        public NpcActivity activity;
        [Tooltip("Where the NPC stands (position + facing). Empty = its spawn spot. Patrol uses it only when it has no waypoints.")]
        public Transform spot;
        [Tooltip("Patrol: waypoints walked in order, looping. Empty = stands at the spot / spawn spot instead.")]
        public List<Transform> waypoints = new List<Transform>();
        [Tooltip("Sleep: the bed slept in (needs its NPC approach + sleep anchor). Missing = stands at the spot instead.")]
        public Game.World.Bed bed;
        [Tooltip("Sleep, optional: other beds. The first free one is taken when somebody lies in his own.")]
        public List<Game.World.Bed> otherBeds = new List<Game.World.Bed>();
        [Tooltip("Sleep, with other beds: he has no bed of his own. Each night he takes another one of the list, never the same twice in a row.")]
        public bool newBedEachNight;
        [Tooltip("Work: what the NPC does at its spot (clip + tool from the NPC's NpcActivityCatalogSO).")]
        public NpcWorkKind workKind;
        [Tooltip("Sit / Eat: the seat sat on (approach + sit anchor). Missing or taken = stands at the seat's approach / the spot.")]
        public Game.World.Seat seat;
        [Tooltip("Sit / Eat, optional: the other places of the table. The first free one is taken when the seat has someone on it.")]
        public List<Game.World.Seat> otherSeats = new List<Game.World.Seat>();

        // No world state loaded (a region played alone): every fact reads false.
        private static bool IsTrue(Game.Core.Fact fact) =>
            Game.Core.WorldStateManager.Instance != null && Game.Core.WorldStateManager.Instance.GetFact(fact);

        /// <summary>True while the block's facts allow it (none set = always). The hours are not looked at.</summary>
        public bool IsAllowed => (onlyIf == null || IsTrue(onlyIf)) && (unless == null || !IsTrue(unless));
    }

    /// <summary>Pure helpers for <see cref="NpcRoutine"/>. Tested by <c>NpcRoutineScheduleTests</c>.</summary>
    public static class NpcRoutineSchedule
    {
        /// <summary>
        /// Index of the first allowed block (<see cref="NpcRoutineBlock.IsAllowed"/>) containing <paramref name="hour"/>, or -1. Start inclusive, end exclusive,
        /// wraps midnight (21 → 6); start == end covers the whole day.
        /// </summary>
        public static int FindBlock(IReadOnlyList<NpcRoutineBlock> blocks, int hour)
        {
            if (blocks == null) return -1;
            for (int i = 0; i < blocks.Count; i++)
            {
                NpcRoutineBlock b = blocks[i];
                if (b != null && Game.Core.GameTime.IsHourInWindow(b.startHour, b.endHour, hour) && b.IsAllowed) return i;
            }
            return -1;
        }

        /// <summary>Index of the first all-day block (start == end), or -1. Used when no clock is loaded.</summary>
        public static int FindAllDayBlock(IReadOnlyList<NpcRoutineBlock> blocks)
        {
            if (blocks == null) return -1;
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i] != null && blocks[i].startHour == blocks[i].endHour && blocks[i].IsAllowed) return i;
            return -1;
        }

        /// <summary>
        /// Hour the NPC gets up: the end hour of the longest timed <see cref="NpcActivity.Sleep"/> block (the night, not a
        /// nap; first listed on a tie), or -1 when there is none (all-day Sleep blocks don't count). Starts a daily ration
        /// day (<c>DailyRationRules</c>).
        /// </summary>
        public static int FindSleepEndHour(IReadOnlyList<NpcRoutineBlock> blocks)
        {
            if (blocks == null) return -1;
            int best = -1, bestLength = 0;
            for (int i = 0; i < blocks.Count; i++)
            {
                NpcRoutineBlock b = blocks[i];
                if (b == null || b.activity != NpcActivity.Sleep || b.startHour == b.endHour) continue;
                int length = ((b.endHour - b.startHour) % 24 + 24) % 24;
                if (length > bestLength) { bestLength = length; best = b.endHour; }
            }
            return best;
        }

        /// <summary>
        /// Number of the night (or day) a block starting at <paramref name="startHour"/> belongs to at that world time: the same
        /// before and after midnight, so a bed picked by it doesn't change while he sleeps, nor on a load.
        /// </summary>
        public static int NightOf(double worldSeconds, int startHour) =>
            Math.Max(0, (int)Math.Floor((worldSeconds - startHour * Game.Core.GameTime.SECONDS_PER_HOUR) / Game.Core.GameTime.SECONDS_PER_DAY) + 1);

        /// <summary>Which of <paramref name="count"/> beds on that night: looks random, always the same for a night, never the night before's.</summary>
        public static int BedOfNight(int night, int count)
        {
            if (count <= 1) return 0;
            uint index = 0;
            for (uint n = 1; n <= night; n++)
            {
                uint hash = n * 2654435761u;
                hash ^= hash >> 15;
                index += 1u + hash % (uint)(count - 1);   // a step of 1 to count - 1: never back on the same bed
            }
            return (int)(index % (uint)count);
        }

        /// <summary>
        /// A routine walk stopped at the end of a partial path: true = walk on from here (ask for a new path). A long
        /// commute (over ~200 m) can come back partial from the path search limit, not from a gap, and the next path from
        /// its end goes through. Walks on while the spot is still beyond twice the arrival threshold and this stop is
        /// more than 1 m from the previous partial end (progress); the same end twice = really unreachable.
        /// </summary>
        public static bool ShouldWalkOnFromPartialEnd(float flatDistanceLeft, float arrivalThreshold,
            float flatDistanceFromLastPartialEnd)
            => flatDistanceLeft > arrivalThreshold * 2f && flatDistanceFromLastPartialEnd > 1f;

        /// <summary>Index of the point closest to <paramref name="from"/> on the XZ plane, or -1 when empty.</summary>
        public static int NearestIndex(IReadOnlyList<Vector3> points, Vector3 from)
        {
            if (points == null) return -1;
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                float dx = points[i].x - from.x;
                float dz = points[i].z - from.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr) { bestSqr = sqr; best = i; }
            }
            return best;
        }
    }
}
