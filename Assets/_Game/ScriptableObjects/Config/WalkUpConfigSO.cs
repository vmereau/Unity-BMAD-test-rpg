using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The player walking up to a door or a seat, and what he does there (spec-door-and-seat-walk-up). Ladders keep their own
    /// walk tuning in <see cref="LadderConfigSO"/>. Asset: <c>Data/Config/WalkUpConfig</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Walk Up", fileName = "WalkUpConfig")]
    public class WalkUpConfigSO : ScriptableObject
    {
        [Header("The walk")]
        public WalkUpSettings walk = new WalkUpSettings
        {
            longest = 3.5f, arriveDistance = 0.08f, facingAngle = 12f, blockedTime = 0.5f, leastProgress = 0.1f, longestTime = 3.5f
        };

        [Header("Opening a door (Activity_open door)")]
        [Tooltip("Metres from the leaf's face to the body's root: the hand reaches the leaf from here.")]
        [Min(0.2f)] public float doorStandDistance = 0.42f;
        [Tooltip("Metres from the leaf's free edge to where the hand pushes.")]
        [Min(0f)] public float doorHandleInset = 0.14f;
        [Tooltip("Metres to the side of the body the clip's hand reaches at.")]
        [Min(0f)] public float doorHandSide = 0.22f;
        [Tooltip("Seconds into the clip at which the hand pushes: the leaf starts to move.")]
        [Min(0f)] public float doorPushTime = 0.86f;
        [Tooltip("Seconds of the clip played before he is let go.")]
        [Min(0.1f)] public float doorClipTime = 1.15f;
        [Tooltip("Blend (s) into the clip.")]
        [Min(0f)] public float doorBlend = 0.15f;

        [Header("Sitting down (Activity_stand to sit)")]
        [Tooltip("Seconds of the sit-down clip (its hips are down at 1.6) before the seat's own clip takes over.")]
        [Min(0.1f)] public float sitDownTime = 1.7f;
        [Tooltip("Seconds into the clip at which the body starts to move onto the seat.")]
        [Min(0f)] public float sitMoveStart = 0.4f;
        [Tooltip("Fastest (m/s) the body slides onto the seat: from further away, it takes longer.")]
        [Min(0.2f)] public float sitMoveSpeed = 1.5f;
    }
}
