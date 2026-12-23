using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Ladder climbing (spec-climbable-ladders-arrival-towers), the same for the player and NPCs. The "Clip" block describes
    /// the two climb clips and is written by <c>Tools/Characters/Build Climb Clips</c>: don't tune it by hand, or hands
    /// and feet leave the rungs. Asset: <c>Data/Config/LadderConfig</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Ladder", fileName = "LadderConfig")]
    public class LadderConfigSO : ScriptableObject
    {
        [Header("Climbing")]
        [Tooltip("Metres per second going up.")]
        [Min(0.1f)] public float climbUpSpeed = 1.1f;
        [Tooltip("Metres per second going down.")]
        [Min(0.1f)] public float climbDownSpeed = 1.4f;
        [Tooltip("Seconds to slide from where the climber stands onto the ladder.")]
        [Min(0.05f)] public float mountTime = 0.3f;
        [Tooltip("Fastest slide (m/s) onto the ladder: from further away, getting on takes longer.")]
        [Min(0.5f)] public float mountSpeed = 3.5f;
        [Tooltip("Metres the player pushes off the rungs when letting go above another climber, so as not to land on him.")]
        [Min(0f)] public float letGoPush = 0.5f;
        [Tooltip("Seconds to step off onto the deck, or back onto the ladder from it.")]
        [Min(0.2f)] public float topStepTime = 1.25f;
        [Tooltip("Blend (s) into and between the climb clips.")]
        [Min(0f)] public float clipBlend = 0.18f;

        [Header("Walking up to it (player)")]
        [Tooltip("Longest walk (m) to the ladder's end before getting on. Further, or with no path, the player slides onto it.")]
        [Min(0f)] public float walkUpLongest = 5f;
        [Tooltip("Metres from a point of that walk that count as there.")]
        [Min(0.02f)] public float walkUpArriveDistance = 0.08f;
        [Tooltip("Degrees off the ladder's facing at which the player gets on.")]
        [Range(1f, 90f)] public float walkUpFacingAngle = 12f;
        [Tooltip("Seconds without getting closer before the walk counts as blocked.")]
        [Min(0.1f)] public float walkUpBlockedTime = 0.6f;
        [Tooltip("Metres that count as getting closer.")]
        [Min(0.01f)] public float walkUpLeastProgress = 0.1f;
        [Tooltip("Longest the walk may take in all (s), then it counts as blocked too.")]
        [Min(0.5f)] public float walkUpLongestTime = 5f;

        /// <summary>The block above, as <see cref="Game.World.WalkUp"/> takes it.</summary>
        public WalkUpSettings WalkUp => new WalkUpSettings
        {
            longest = walkUpLongest, arriveDistance = walkUpArriveDistance, facingAngle = walkUpFacingAngle,
            blockedTime = walkUpBlockedTime, leastProgress = walkUpLeastProgress, longestTime = walkUpLongestTime
        };

        [Header("Sharing a ladder")]
        [Tooltip("Least height (m) between the feet of two climbers.")]
        [Min(0.5f)] public float climberGap = 2.1f;

        [Header("NPCs")]
        [Tooltip("Path cost per metre of ladder (1 = as cheap as walking).")]
        [Min(1f)] public float npcPathCost = 3f;
        [Tooltip("Seconds an NPC stays stuck against a climber coming the other way before it goes back.")]
        [Min(0f)] public float npcBlockedTime = 1f;
        [Tooltip("Seconds an NPC queues at an end that is taken before it steps away.")]
        [Min(0f)] public float npcQueueTime = 3f;
        [Tooltip("Seconds an NPC leaves ladders alone after it stepped away from one.")]
        [Min(0.5f)] public float npcRetryTime = 3f;
        [Tooltip("Metres an NPC steps aside from a ladder's end while it gives way.")]
        [Min(0f)] public float npcAsideDistance = 1.2f;
        [Tooltip("Least walking speed (m/s) for the last steps from the rungs.")]
        [Min(0.1f)] public float npcWalkOffSpeed = 0.8f;
        [Tooltip("Downward acceleration (m/s²) of an NPC knocked off a ladder.")]
        [Min(1f)] public float npcDropGravity = 14f;
        [Tooltip("Speed (m/s) away from the rungs while it falls.")]
        [Min(0f)] public float npcDropBackSpeed = 2.5f;
        [Tooltip("Height difference (m) from which a spot or a target counts as on another level, reached by a ladder.")]
        [Min(0.5f)] public float otherLevelHeight = 1.5f;
        [Tooltip("Seconds between two tries of an NPC stopped below (or above) its routine spot.")]
        [Min(0.5f)] public float npcLevelRetry = 3f;
        [Tooltip("A chaser that can't climb waits at a ladder's end for a target standing within this (m) of the other end.")]
        [Min(0f)] public float waitBelowRadius = 5f;

        [Header("Clip (written by Tools/Characters/Build Climb Clips)")]
        [Tooltip("Height (m) climbed in one loop of the climb clip.")]
        [Min(0.1f)] public float loopHeight = 0.49f;
        [Tooltip("Distance (m) from the rungs to the climber's root.")]
        [Min(0.1f)] public float bodyDistance = 0.42f;
        [Tooltip("Height (m) from the climber's root to the deck when the step-off clip starts.")]
        [Min(0f)] public float topStepRise = 0.66f;
        [Tooltip("Distance (m) the step-off clip travels forward.")]
        [Min(0f)] public float topStepForward = 1.25f;
        [Tooltip("The step-off clip starts this far (m) below the place the step starts: the last loops, hands moving to the stringers.")]
        [Min(0f)] public float approachHeight = 1.47f;
        [Tooltip("Share of the step-off clip those last loops take.")]
        [Range(0f, 1f)] public float approachShare = 0.5798f;
    }
}
