using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Factions;
using Game.Inventory;
using Game.NPC;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

namespace _Game.ScriptableObjects.Entities
{
    [CreateAssetMenu(fileName = "", menuName = "", order = 0)]
    public class Entity : ScriptableObject
    {
        private const string TAG = "[Entity]";

        public string entityName;

        [Header("Faction")]
        [SerializeField] private FactionSO _faction;
        [Tooltip("Optional mutual-aid group: entities sharing one defend each other whatever their factions (spec-faction-mutual-defense).")]
        [SerializeField] private AidGroupSO _aidGroup;

        /// <summary>XP per creature level when <c>_xpOnKill</c> is negative (spec-stat-scaling-balance).</summary>
        public const int XP_PER_LEVEL = 10;

        [Header("Stats")]
        [Tooltip("Creature level: anchors its tier band (_bmad-output/balance.md) and its derived kill XP.")]
        [SerializeField, Min(1)] private int _level = 1;
        [Tooltip("Flat armor per damage type: damage taken = max(raw - defense[type], raw * CombatConfigSO.minDamageFraction), min 1.")]
        [SerializeField] private DamageDefense _defense;
        [SerializeField, FormerlySerializedAs("baseHealth")]   private float _baseHealth   = 50f;
        [SerializeField, FormerlySerializedAs("attackDamage")] private float _attackDamage = 10f;

        [Header("Detection")]
        [Tooltip("Detection / sight range. Also the vision-cone length for EntityPerception (shortened against a sneaking player). 0 = passive entity.")]
        [SerializeField, FormerlySerializedAs("detectionRange")]  private float _detectionRange  = 8f;
        [SerializeField, FormerlySerializedAs("disengageRange")]  private float _disengageRange  = 12f;

        [Tooltip("Inner radius. Player between WarningRange and DetectionRange triggers the warning telegraph. Must be below DetectionRange.")]
        [SerializeField] private float _warningRange = 5f;
        [Tooltip("Seconds the player may linger in the warning band before the entity escalates to Engaging.")]
        [SerializeField] private float _warningEngageTime = 3f;
        [Tooltip("Shortest warning, in seconds: noticed inside WarningRange, or crossing it during a warning, the player still gets this long before the attack. 0 = attacks at once there (humanoid NPCs).")]
        [SerializeField, Min(0f)] private float _closeWarningTime = 0f;
        [Tooltip("Degrees/second the entity rotates to face the player while warning.")]
        [SerializeField] private float _warningTurnSpeed = 540f;
        [Tooltip("Sound played once when the warning starts, used for nothing else (bestiary rule R5). Empty = silent (humanoid NPCs).")]
        [SerializeField] private SoundCueSO _warningCue;

        [Header("Perception")]
        [Tooltip("Full width of the vision cone, in degrees (360 = sees all around).")]
        [SerializeField] private float _viewAngle = 110f;
        [Tooltip("Height of the eyes above the entity's root, origin of the line-of-sight ray.")]
        [SerializeField] private float _eyeHeight = 1.6f;
        [Tooltip("360° radius inside which a visible target is always noticed, even from behind.")]
        [SerializeField] private float _proximityRadius = 2f;
        [Tooltip("360° radius inside which a walking player is heard (halved behind walls). 0 = deaf to walking.")]
        [SerializeField] private float _walkHearingRadius = 4f;
        [Tooltip("360° radius inside which a running player is heard (halved behind walls). Never below the walk radius.")]
        [SerializeField] private float _runHearingRadius = 9f;
        [Tooltip("Seconds to fill awareness from 0 to 1 at best visibility (close, on the cone axis, standing).")]
        [SerializeField] private float _awarenessFillTime = 1f;
        [Tooltip("Seconds without line of sight before an alerted entity gives up the chase and searches.")]
        [SerializeField] private float _loseSightTime = 2f;
        [Tooltip("Seconds spent looking around at the last seen position before returning to idle/patrol.")]
        [SerializeField] private float _searchDuration = 6f;

        [Header("Engage")]
        [SerializeField, FormerlySerializedAs("engageStoppingDistance")] private float _engageStoppingDistance = 1.5f;
        
        [Header("Movement")]
        [SerializeField, FormerlySerializedAs("patrolSpeed")] private float _baseSpeed   = 2f;
        [SerializeField, FormerlySerializedAs("engageSpeed")] private float _engageSpeed = 4f;

        [Header("Rewards")]
        [Tooltip("Negative = level × XP_PER_LEVEL. 0 or more = explicit override.")]
        [SerializeField] private int _xpOnKill = -1;

        [Header("Patrol")]
        [SerializeField, FormerlySerializedAs("waypointArrivalThreshold")] private float _waypointArrivalThreshold = 0.5f;
        [SerializeField, FormerlySerializedAs("patrolWaitTime")]           private float _patrolWaitTime           = 2f;

        [Header("Attack")]
        [SerializeField, FormerlySerializedAs("attackRange")]    private float _attackRange    = 1.8f;
        [SerializeField, FormerlySerializedAs("attackCooldown")] private float _attackCooldown = 2f;
        [Tooltip("Minimum hits per attack combo (1 = single attack).")]
        [SerializeField, Min(1)] private int _comboHitsMin = 1;
        [Tooltip("Maximum hits per attack combo; clamped by the animation driver's MaxComboSteps.")]
        [SerializeField, Min(1)] private int _comboHitsMax = 1;
        [Tooltip("Sound played on the first frame of each attack's wind-up, so the player can answer it (bestiary rule R6). Never the warning sound. Empty = silent (humanoid NPCs).")]
        [SerializeField] private SoundCueSO _attackCue;

        [Header("Stance")]
        [Tooltip("Hidden stance meter. Player hits drain it; it regenerates after a delay without stance damage.")]
        [SerializeField, Min(1f)] private float _maxStance = 100f;
        [Tooltip("Fraction of max stance at/below which a hit staggers (once per drain). 0 stance = knockdown.")]
        [SerializeField, Range(0f, 1f)] private float _staggerThreshold = 0.5f;
        [Tooltip("Seconds without stance damage before stance regenerates.")]
        [SerializeField, Min(0f)] private float _stanceRegenDelay = 2f;
        [Tooltip("Stance regenerated per second once regen starts.")]
        [SerializeField, Min(0f)] private float _stanceRegenRate = 20f;
        [Tooltip("Hyper-armor: fraction of stance damage ignored while in an attack state (0 = none, 1 = immune).")]
        [SerializeField, Range(0f, 1f)] private float _attackStanceResistance = 0f;
        [Tooltip("Stance damage taken when the player perfect-blocks this entity's attack (never below the threshold).")]
        [SerializeField, Min(0f)] private float _perfectBlockStanceDamage = 80f;
        [Tooltip("Seconds the entity is locked in a stagger (match the stagger clip length).")]
        [SerializeField, Min(0.1f)] private float _staggerDuration = 1.1f;
        [Tooltip("Seconds the entity is down: knocked down + getting up clips (match their combined length).")]
        [SerializeField, Min(0.1f)] private float _knockdownDuration = 4.6f;
        [Tooltip("Stance damage dealt per landed hit. Monsters: fixed. Humanoid NPCs: base, + equipped weapon stance.")]
        [SerializeField, Min(0f)] private float _attackStanceDamage = 15f;
        [Tooltip("Monsters: whether hits can knock down (take stance to 0). Humanoid NPCs use their weapon's flag instead.")]
        [SerializeField] private bool _attackCanKnockDown;

        [Header("Animation")]
        [SerializeField, FormerlySerializedAs("animatorOverride")] private AnimatorOverrideController _animatorOverride;

        [Header("Combat AI")]
        [Tooltip("Tactics once engaged (circling, attack tokens — EntityCombatTactics). Empty = plain chase-and-swing.")]
        [SerializeField] private Game.AI.CombatStyleSO _combatStyle;

        public Game.AI.CombatStyleSO CombatStyle => _combatStyle;

        public FactionSO Faction              => _faction;
        public AidGroupSO AidGroup            => _aidGroup;
        public float BaseHealth               => _baseHealth;
        public float AttackDamage             => _attackDamage;
        public float BaseSpeed                => _baseSpeed;
        public float EngageSpeed              => _engageSpeed;
        public int Level                      => _level;
        public DamageDefense Defense          => _defense;
        public int XpOnKill => _xpOnKill >= 0 ? _xpOnKill : Mathf.Max(1, _level) * XP_PER_LEVEL;
        
        public float DetectionRange           => _detectionRange;
        public float DisengageRange           => _disengageRange;
        public float WarningRange             => _warningRange;
        public float WarningEngageTime        => _warningEngageTime;
        public float CloseWarningTime         => _closeWarningTime;
        public float WarningTurnSpeed         => _warningTurnSpeed;
        public SoundCueSO WarningCue          => _warningCue;
        public float ViewAngle                => _viewAngle;
        public float EyeHeight                => _eyeHeight;
        public float ProximityRadius          => _proximityRadius;
        public float AwarenessFillTime        => _awarenessFillTime;
        public float WalkHearingRadius        => _walkHearingRadius;
        public float RunHearingRadius         => _runHearingRadius;
        public float LoseSightTime            => _loseSightTime;
        public float SearchDuration           => _searchDuration;
        public float EngageStoppingDistance   => _engageStoppingDistance;
        public float WaypointArrivalThreshold => _waypointArrivalThreshold;
        public float PatrolWaitTime           => _patrolWaitTime;
        public float AttackRange              => _attackRange;
        public float AttackCooldown           => _attackCooldown;
        public int ComboHitsMin               => _comboHitsMin;
        public int ComboHitsMax               => _comboHitsMax;
        public SoundCueSO AttackCue           => _attackCue;
        public float MaxStance                => _maxStance;
        public float StaggerThreshold         => _staggerThreshold;
        public float StanceRegenDelay         => _stanceRegenDelay;
        public float StanceRegenRate          => _stanceRegenRate;
        public float AttackStanceResistance   => _attackStanceResistance;
        public float PerfectBlockStanceDamage => _perfectBlockStanceDamage;
        public float StaggerDuration          => _staggerDuration;
        public float KnockdownDuration        => _knockdownDuration;
        public float AttackStanceDamage       => _attackStanceDamage;
        public bool AttackCanKnockDown        => _attackCanKnockDown;
        
        public AnimatorOverrideController AnimatorOverride => _animatorOverride;

        /// <summary>
        /// Witness behaviour against a sneaking, non-hostile player. Null for plain entities and monsters;
        /// <see cref="NPCEntity"/> returns its assigned profile.
        /// </summary>
        public virtual WitnessProfileSO WitnessProfile => null;

        /// <summary>
        /// Stance damage of combo hit <paramref name="step"/> (1-based) out of <paramref name="hits"/>. Default
        /// (monsters): the fixed <see cref="AttackStanceDamage"/> / <see cref="AttackCanKnockDown"/>.
        /// <see cref="NPCEntity"/> adds the weapon it wields (<paramref name="wielded"/>, null = fists) and the finisher
        /// multiplier; monsters ignore <paramref name="wielded"/>.
        /// </summary>
        public virtual float ResolveAttackStance(int step, int hits, WeaponSO wielded, out bool canKnockDown)
        {
            canKnockDown = _attackCanKnockDown;
            return _attackStanceDamage;
        }

        /// <summary>
        /// Called by EntityBrain each frame when idle and not pathfinding.
        /// Override in subclasses to implement entity-specific idle movement (wander, stand still, etc.).
        /// waitTimer is per-instance runtime state owned by EntityBrain, passed by ref so implementations
        /// can reset it when they pick a new destination.
        /// </summary>
        public virtual void ExecuteIdle(NavMeshAgent agent, Vector3 origin, ref float waitTimer)
        {
            // Default: stand still.
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_comboHitsMax < _comboHitsMin) _comboHitsMax = _comboHitsMin;
            if (_warningRange < 0f) _warningRange = 0f;
            // _detectionRange <= 0 means a passive entity that never detects — no warning band to validate.
            if (_detectionRange > 0f && _warningRange >= _detectionRange)
            {
                GameLog.Warn(TAG, $"'{name}': _warningRange ({_warningRange}) must be below _detectionRange ({_detectionRange}) — clamped.");
                _warningRange = Mathf.Max(0f, _detectionRange - 0.5f);
            }

            _viewAngle         = Mathf.Clamp(_viewAngle, 1f, 360f);
            _eyeHeight         = Mathf.Max(0f, _eyeHeight);
            _proximityRadius   = Mathf.Max(0f, _proximityRadius);
            _walkHearingRadius = Mathf.Max(0f, _walkHearingRadius);
            _runHearingRadius  = Mathf.Max(_walkHearingRadius, _runHearingRadius);
            _awarenessFillTime = Mathf.Max(0.05f, _awarenessFillTime);
            _loseSightTime     = Mathf.Max(0f, _loseSightTime);
            _searchDuration    = Mathf.Max(0f, _searchDuration);
            if (_detectionRange > 0f && _proximityRadius > _detectionRange)
            {
                GameLog.Warn(TAG, $"'{name}': _proximityRadius ({_proximityRadius}) must not exceed _detectionRange ({_detectionRange}) — clamped.");
                _proximityRadius = _detectionRange;
            }
        }
#endif
    }
}