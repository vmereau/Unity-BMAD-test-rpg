using Game.Audio;
using UnityEngine;

namespace Game.AI
{
    /// <summary>How one kind of farm animal passes its time (spec-ox-livestock): one asset per kind (ox, cow, calf).</summary>
    [CreateAssetMenu(menuName = "Game/AI/Livestock Config", fileName = "Livestock_")]
    public class LivestockConfigSO : ScriptableObject
    {
        [Header("Time spent (random seconds between x and y)")]
        [Tooltip("Standing between two activities. Must outlast the head-up clip (about 1.2 s), or it walks off head down.")]
        public Vector2 standSeconds = new Vector2(3f, 8f);
        public Vector2 grazeSeconds = new Vector2(12f, 35f);
        public Vector2 lookSeconds = new Vector2(3f, 6f);
        [Tooltip("Stands still this long after a hit.")]
        [Min(0f)] public float standAfterHit = 6f;

        [Header("What comes next (weights)")]
        [Min(0f)] public float grazeWeight = 6f;
        [Min(0f)] public float lookWeight = 2f;
        [Tooltip("Only for an animal with a roam radius (Livestock on the scene instance).")]
        [Min(0f)] public float walkWeight = 3f;

        [Header("Walk")]
        [Tooltip("Must match the walk clip's stride at this animal's size, or the hooves slide. Above 0.4 (the controller's walk threshold).")]
        [Min(0.41f)] public float walkSpeed = 0.7f;
        [Tooltip("Degrees per second while walking: it turns along an arc, never on the spot.")]
        [Min(1f)] public float turnSpeed = 35f;
        [Min(0.05f)] public float arriveDistance = 0.4f;
        [Tooltip("Shortest walk worth taking (m).")]
        [Min(0f)] public float minWalk = 1f;
        [Tooltip("A walk is given up after this long.")]
        [Min(1f)] public float maxWalkSeconds = 14f;
        [Tooltip("Room kept in front of the body before it stops for the player, a rail or another animal (m).")]
        [Min(0f)] public float clearance = 0.35f;
        [Tooltip("What stops it. Triggers and the terrain never do.")]
        public LayerMask obstacles = ~0;

        [Header("Sounds (empty = silent)")]
        public SoundCueSO callCue;
        public SoundCueSO snortCue;
        public SoundCueSO eatCue;
        public SoundCueSO deathCue;
        [Tooltip("Seconds between two calls or snorts.")]
        public Vector2 voiceSeconds = new Vector2(20f, 60f);
        [Tooltip("Share of those that are a snort instead of a call.")]
        [Range(0f, 1f)] public float snortShare = 0.6f;
        [Tooltip("Seconds between two chewing sounds while its head is down.")]
        public Vector2 eatSoundSeconds = new Vector2(3f, 7f);
    }
}
