using Game.Audio;
using UnityEngine;

namespace Game.AI
{
    /// <summary>How one kind of wild animal lives and takes fright (spec-area-1-nordic-mountains): one asset per kind (hare).</summary>
    [CreateAssetMenu(menuName = "Game/AI/Skittish Config", fileName = "Skittish_")]
    public class SkittishConfigSO : ScriptableObject
    {
        [Header("Fright (distance to the player, m)")]
        [Tooltip("It sits up and watches him from here. Below his bow's reach when he sneaks, or it could never be shot.")]
        public ScareRange notice = new ScareRange { sneaking = 9f, still = 15f, walking = 20f, running = 30f };
        [Tooltip("It bolts from here.")]
        public ScareRange flee = new ScareRange { sneaking = 4f, still = 7f, walking = 12f, running = 20f };
        [Tooltip("It runs until he is this far.")]
        [Min(1f)] public float safeDistance = 32f;
        [Tooltip("It runs at least this long, and gives up after the longest (cornered).")]
        public Vector2 fleeSeconds = new Vector2(2f, 9f);
        [Tooltip("Watched this long without being chased, it moves off.")]
        [Min(0f)] public float alertSeconds = 6f;

        [Header("Time spent (random seconds between x and y)")]
        public Vector2 standSeconds = new Vector2(1.2f, 4f);
        public Vector2 nibbleSeconds = new Vector2(4f, 12f);
        [Min(0f)] public float nibbleWeight = 5f;
        [Min(0f)] public float hopWeight = 4f;

        [Header("Moving")]
        [Tooltip("Must match the hop clip's stride (make_hare.py).")]
        [Min(0.41f)] public float hopSpeed = 0.85f;
        [Tooltip("Above the player's run (6), or he catches it.")]
        [Min(3.6f)] public float runSpeed = 7.5f;
        [Min(1f)] public float acceleration = 22f;
        [Tooltip("Degrees per second.")]
        [Min(1f)] public float hopTurn = 140f;
        [Min(1f)] public float runTurn = 420f;
        [Tooltip("Steepest ground it takes, degrees.")]
        [Range(5f, 60f)] public float maxSlope = 40f;
        [Tooltip("Seconds between two changes of heading in flight.")]
        public Vector2 zigzagSeconds = new Vector2(0.45f, 1f);
        [Tooltip("How far a zigzag leaves the straight way out, degrees.")]
        [Range(0f, 80f)] public float zigzagAngle = 38f;
        [Tooltip("What stops it, and what it can stand on. Triggers never do.")]
        public LayerMask obstacles = ~0;

        [Tooltip("With the player farther than this it stands still and costs nothing (m).")]
        [Min(20f)] public float sleepDistance = 110f;

        [Header("Sounds (empty = silent)")]
        public SoundCueSO boltCue;
        public SoundCueSO deathCue;
    }
}
