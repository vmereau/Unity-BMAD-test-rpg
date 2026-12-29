using System.Collections.Generic;
using _Game.ScriptableObjects.Entities;
using Game.Animations;
using Game.Combat;
using Game.Core;
using Game.Dialogue;
using Game.Economy;
using Game.Factions;
using Game.Inventory;
using Game.NPC;
using Game.Stealth;
using Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

namespace Game.AI
{
    /// <summary>
    /// Generic entity state machine: Idle / Patrolling → (Suspicious) → Warning → Engaging ⇄ Attacking →
    /// (Searching) → Idle / Patrolling; Dead from any state. A restricted-area owner that heard a trespasser goes
    /// Suspicious → Searching (non-combat investigation of the last heard spot) once the trespasser falls silent.
    /// Stealth targets (the player) are acquired through the optional <see cref="EntityPerception"/> awareness
    /// meter (vision cone + line of sight); other hostiles through the TargetRegistry radius check. Without an
    /// active perception, every hostile is acquired by radius and Suspicious / Searching never happen.
    /// Taking damage while not engaged makes the entity engage the closest hostile. Implements
    /// <see cref="ISneakAttackTarget"/> (unaware = Idle / Patrolling / Suspicious and not fully aware).
    /// A non-hostile stealth target perceived in witness mode (neutral NPC with a <see cref="WitnessProfileSO"/>
    /// spotting the sneaking player) leads to Idle / Patrolling → (Suspicious) → Watching (stop, face the player, one
    /// warning speech bubble per cooldown) → back to Idle / Patrolling. Watching is neither combat nor unaware; a
    /// hostile spotted (radius scan) or a hostile hit while watching still triggers the normal combat reaction.
    /// Theft: a non-hostile witness that sees the player steal (<c>OnTheftCommitted</c>, cone + LOS) shouts an alert
    /// and goes Pursuing (non-combat chase); the first witness to catch the thief claims the incident
    /// (<see cref="TheftPursuitRegistry"/>) and goes Confronting (forced scold dialogue), the others give up. Escape
    /// (no LOS / too far / too long) → back to Idle / Patrolling.
    /// Trespass: an owner fully aware of the player inside its <see cref="RestrictedArea"/> (perception trespass mode)
    /// shouts a warning and runs the same Pursuing → Confronting flow on the area's incident (scold → area grace + one area warning), or —
    /// once the area warned enough (0 = on sight) — starts an armed brawl (knockout → gold looting, warnings reset).
    /// After a trespass scold with the player still inside, the catcher goes KeepingWatch (non-combat: follows at a
    /// distance, facing them) until they leave, it loses them, or the grace ends with them in sight (→ RespondToTrespasser).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class EntityBrain : MonoBehaviour, ICombatStateProvider, ISneakAttackTarget, IFightRecordParticipant
    {
        private const string TAG = "[AI]";

        private enum EntityState { Idle, Patrolling, Suspicious, Warning, Engaging, Attacking, Searching, Watching, Pursuing, Confronting, KeepingWatch, Looting, Intercepting, Sleeping, Dead, Fleeing, ExecutingPlayer }

        private const string DEFAULT_SCOLD_LINE = "Hey! What do you think you're doing?";

        private static readonly string[] STATE_NAMES = System.Enum.GetNames(typeof(EntityState));

        public bool IsInCombat { get; private set; }

        /// <summary>Progress of an intercept requested by <see cref="BeginIntercept"/> (e.g. a toll gate).</summary>
        public enum InterceptStatus { None, Approaching, Reached, Aborted }

        /// <summary>
        /// Approaching / Reached while intercepting; Aborted once the intercept ended any other way (hit, hostile, own
        /// knockout, target lost, timeout, death, disable) until the caller acknowledges it with <see cref="ClearIntercept"/>.
        /// </summary>
        public InterceptStatus Intercept =>
            _state == EntityState.Intercepting ? _interceptStatus
            : _interceptStatus == InterceptStatus.None ? InterceptStatus.None : InterceptStatus.Aborted;

        /// <summary>Idle or patrolling (on its routine): free for a new encounter.</summary>
        public bool IsInNonCombatRoutine => _state == EntityState.Idle || _state == EntityState.Patrolling;
        /// <summary>Lying asleep in its routine bed (NpcRoutine Sleep block): hears only, ignores thefts.</summary>
        public bool IsAsleep => _state == EntityState.Sleeping;
        /// <summary>
        /// Free to eat or drink after a fight (<see cref="EntityRecovery"/>): on its routine (idle / patrolling, so never
        /// asleep, chasing, fleeing or looting), out of combat and not talking to the player.
        /// </summary>
        public bool CanRecoverNow => IsInNonCombatRoutine && !IsInCombat && !IsSpeakerInDialogue &&
                                     !MurderFight.IsHunting(_selfFactionMember);

        /// <summary>True while fighting <paramref name="member"/> (engaging / attacking it).</summary>
        public bool IsFighting(FactionMember member) => member != null && IsInCombat && _currentTarget == member;

        /// <summary>
        /// True when any active brain <see cref="IsFighting"/> <paramref name="member"/>, whatever its faction (the
        /// player's <c>PlayerStateManager.IsAggroed</c>).
        /// </summary>
        public static bool IsAnyFighting(FactionMember member)
        {
            if (member == null) return false;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] != null && _active[i].IsFighting(member)) return true;
            return false;
        }

        /// <summary>
        /// <see cref="IsFighting"/>, or about to: a hit staggered / knocked it down and it engages
        /// <paramref name="member"/> once it recovers (read by player lock-on).
        /// </summary>
        public bool IsFightingOrEngaging(FactionMember member) =>
            IsFighting(member) || (member != null && _engageAfterRecovery && _currentTarget == member);

        /// <summary>
        /// True when <paramref name="member"/> dealt the hit being resolved this frame (set by <see cref="NotifyHitBy"/>,
        /// which every damage source calls right before <c>TakeDamage</c>), e.g. who delivered a knockout blow.
        /// </summary>
        public bool WasHitThisFrameBy(FactionMember member) =>
            member != null && _lastHitBy == member && _lastHitFrame == Time.frameCount;

        /// <summary>Current state name for the stealth debug views (no per-frame allocation); "/action" while tactics
        /// drive the fight, "/Guard" while the guard is up.</summary>
        public string DebugStateName =>
            UsesTactics && _tactics.IsActive && (_state == EntityState.Engaging || _state == EntityState.Attacking)
                ? _guard != null && _guard.IsRaised
                    ? (_state == EntityState.Engaging ? ENGAGING_GUARD_NAME : ATTACKING_GUARD_NAME)
                    : (_state == EntityState.Engaging ? ENGAGING_TACTIC_NAMES : ATTACKING_TACTIC_NAMES)[(int)_tactics.CurrentAction]
                : STATE_NAMES[(int)_state];

        private const string ENGAGING_GUARD_NAME = "Engaging/Guard";
        private const string ATTACKING_GUARD_NAME = "Attacking/Guard";

        private static readonly string[] ENGAGING_TACTIC_NAMES = TacticNames("Engaging/");
        private static readonly string[] ATTACKING_TACTIC_NAMES = TacticNames("Attacking/");

        private static string[] TacticNames(string prefix)
        {
            string[] actions = System.Enum.GetNames(typeof(CombatAction));
            for (int i = 0; i < actions.Length; i++) actions[i] = prefix + actions[i];
            return actions;
        }

        // Single writer for combat state. Keeps the readable flag and the animator in lockstep,
        // replacing the previously-scattered _animationDriver?.SetInCombat(...) calls. Idempotent.
        private void SetCombatState(bool inCombat)
        {
            // Leaving combat always ends a trespass aggression (disengage, search end, death, routine return).
            if (!inCombat && _meleeAttacker != null && _meleeAttacker.AggroTarget != null) _meleeAttacker.SetAggroTarget(null);
            if (!inCombat && _meleeAttacker != null) _meleeAttacker.SetPulledTarget(null); // sparring over: blows count again
            if (!inCombat) EndRefusalBrawl();
            if (!inCombat) EndTrespassFight();
            if (!inCombat) _soloFightTarget = null; // a solo brawl ends with the fight (disengage, looting, death)
            if (IsInCombat == inCombat) return;
            IsInCombat = inCombat;
            if (!inCombat && _drinker != null)
            {
                _drinker.Interrupt("left the fight"); // before the reset, or the drink's cooldown leaks into the next fight
                _drinker.ResetFight(); // drinks per fight start over next fight
            }
            // A fight ends: heal up (dead / down is refused there — getting up starts it instead). A fight starts: stop eating.
            if (_recovery != null)
            {
                if (inCombat) _recovery.Cancel("fight");
                else _recovery.Begin("fight over");
            }
            _animationDriver?.SetInCombat(inCombat);
            if (_armament != null) _armament.OnCombatStateChanged(inCombat); // draw / sheathe, fists request ends with the fight
        }

        [SerializeField] private PersistentID _persistentID;
        [FormerlySerializedAs("_animationBridge")]
        [FormerlySerializedAs("_entityAnimator")]
        [SerializeField] private AIAnimationDriver _animationDriver;
        [Tooltip("Resolves attack hits from animation-driven hit windows.")]
        [SerializeField] private EntityMeleeAttacker _meleeAttacker;

        [Header("Behavior")]
        [Tooltip("Skip the warning telegraph and engage the instant a target is detected.")]
        [SerializeField] private bool _engageImmediately = false;

        [Tooltip("Seconds between target-acquisition registry scans while Idle/Patrolling. Bounds per-frame scan cost.")]
        [SerializeField] private float _targetScanInterval = 0.25f;

        [Header("Perception")]
        [Tooltip("Optional. Vision-cone awareness of stealth targets (the player). Null → radius detection only.")]
        [SerializeField] private EntityPerception _perception;
        [Tooltip("Suspicious / searching tuning. Falls back to the perception's config when null.")]
        [SerializeField] private StealthConfigSO _stealthConfig;

        [Header("Witness")]
        [Tooltip("Raised for everything this NPC says in the world (OnSpeechRequested → NpcVoicePlayer: voice + subtitle).")]
        [SerializeField] private GameEventSO_SpeechRequest _onSpeechRequested;
        [Tooltip("Point the voice comes from (above the name tag).")]
        [SerializeField] private Transform _speechAnchor;
        [Tooltip("Height above the root used when _speechAnchor is unassigned.")]
        [SerializeField] private float _speechAnchorFallbackHeight = 2.8f;

        [Header("Warning")]
        [Tooltip("Raised with Entity.WarningCue when a warning starts (OnSfxRequested). Empty = silent.")]
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;

        [Header("Theft")]
        [Tooltip("Listened to — every NPC that sees a theft chases the thief.")]
        [SerializeField] private GameEventSO_TheftCommitted _onTheftCommitted;
        [Tooltip("Raised to confront a caught thief (forced dialogue).")]
        [SerializeField] private GameEventSO_NPCDialogueRequest _onDialogueRequested;
        [Tooltip("Listened to — the give-back / refuse choice of the theft-return topic (StealthConfigSO.theftReturnDialogue).")]
        [SerializeField] private GameEventSO_DialogueSignal _onDialogueSignal;
        [Tooltip("Raised to ask the caught (or knocked-out) thief for the stolen goods still carried, and to take them.")]
        [SerializeField] private GameEventSO_StolenGoodsRequest _onStolenGoodsRequested;

        [Header("Knockout loot")]
        [Tooltip("Raised to take gold from the player this NPC knocked out (tunables in EntityHealth's CombatConfigSO).")]
        [SerializeField] private GameEventSO_GoldTheftRequest _onGoldTheftRequested;

        private NavMeshAgent _agent;
        private InventorySystem _inventory; // same-GO, optional: receives the stolen gold
        private NpcArmament _armament; // same-GO, optional: equipped NPCs (weapon / fists, draw / sheathe, weapon loot)
        private EntityCombatTactics _tactics; // same-GO, optional: circling / attack tokens when the Entity has a CombatStyle
        private bool _tacticsSwingStarted; // tactics: the swing of this Attacking visit was triggered
        private EntityGuard _guard; // same-GO, optional: reactive blocking while tactics drive the fight (spec-ai-npc-blocking)
        private EntityPotionDrinker _drinker; // same-GO, optional: tactical potion drinking (spec-potion-drink-animation)
        private EntityRecovery _recovery; // same-GO, optional: eats / drinks back to health after a fight (spec-npc-post-fight-recovery)
        private FactionMember _lootVictim;
        private bool _lootArrived;
        private bool _lootResolved; // grab done — the clip just plays out
        private bool _lootClipStarted;
        private float _lootTimer; // seconds since the pick-up clip started
        private float _lootWait;  // seconds waiting for the clip to start after arrival
        private bool _warnedLootSetup;
        private InterceptStatus _interceptStatus;
        private FactionMember _lastHitBy;
        private int _lastHitFrame = -1;
        private FactionMember _interceptTarget;
        private float _interceptElapsed;
        private float _interceptTalkDistance;
        private float _interceptTimeout;
        private EntityHealth _entityHealth;
        private FactionMember _selfFactionMember; // same-GO FactionMember, resolved in Awake
        private FactionMember _currentTarget;
        // Target of a solo brawl (StartBrawl solo: true): while it is still _currentTarget, no one joins the fight.
        private FactionMember _soloFightTarget;
        private float _targetScanTimer;

        private EntityState _state = EntityState.Idle;
        private int _currentWaypoint;
        private float _waitTimer;
        private float _attackCooldownTimer;
        private float _warningElapsed;

        private float _searchTimer;
        private bool _searchArrived;
        // Suspicious stint of a restricted-area owner: last spot inside the area where the trespasser was sensed, once heard.
        private bool _hasTrespassHeardSpot;
        private Vector3 _trespassHeardSpot;
        // Searching started by TryInvestigateTrespassNoise: non-combat, theft-aware, pauses while a menu / dialogue is open.
        private bool _searchInvestigating;
        // Neither seen nor heard for this long before a Suspicious owner goes to check the spot (hearing flickers at radius edges).
        private const float TRESPASS_INVESTIGATE_DELAY = 0.5f;
        // Below this agent speed (m/s) a chasing witness counts as standing still (blocked, arrived) for its give-up timer.
        private const float PURSUIT_MIN_SPEED = 0.2f;
        private float _previousHealth;
        private bool _healthSubscribed;
        private EntityStance _stance;
        private MonsterRest _rest; // optional — lies at its spot while idle, gets up when it leaves Idle (spec-wolf-pair-meadow)
        private bool _restHeld;
        private bool _agentStoppedBeforeReaction;
        private bool _reactionAgentSaved;
        private bool _engageAfterRecovery;
        private bool _routineAfterRecovery;
        private FactionMember _pendingAttacker;
        private int _pendingAttackerFrame = -1;
        private float _lastDamagedTime = float.NegativeInfinity;

        private Vector3 _idleOrigin;

        // Routine (NpcRoutine): once driven, every non-combat return goes to the routine target (stand spot or patrol
        // route); without a routine the entity idles (wanders) around its idle origin.
        private bool _hasRoutine;
        private Transform _routineSpot;
        private readonly List<Transform> _route = new List<Transform>(); // empty = stand at _routineSpot / spawn spot
        private readonly List<Vector3> _routePositions = new List<Vector3>(); // scratch buffer for NearestWaypointIndex
        private bool _pickNearestWaypoint; // new route / snap: start at the waypoint nearest to where the route is applied
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private bool _routineWalk; // Idle anchored on a routine target: walk there, then face its rotation
        private bool _warnedPartialRoutinePath;
        private Vector3 _lastPartialRoutineEnd = Vector3.positiveInfinity; // where the last partial routine path ended
        // Sleep (spec-npc-routine-sleep): the routine's bed (Sleep block, spot = its approach), the bed lain in, and a
        // woken sleeper's wait for quiet before lying down again.
        private Game.World.Bed _routineBed;
        private Game.World.Bed _occupiedBed;
        private bool _sleepWaitQuiet;
        private float _sleepQuietTime;
        private bool _warnedBedTaken;
        private bool _agentUpdatesOffForSleep; // left off by a death in bed; restored on disable (respawn)
        private bool _started; // Start completed — routine requests before that (or after a failed setup) are stored only

        private float _watchLostTimer;
        private float _lastWarnTime = float.NegativeInfinity;
        private bool _warnedMissingBark;

        /// <summary>Warnings given to the player by this witness (runtime only, not saved) — hook for escalation.</summary>
        public int WarnedCount { get; private set; }

        private int _pursuitTheftId;
        private readonly List<int> _pursuitTheftIds = new List<int>(); // every theft adopted during this chase (no trespass)
        private readonly List<int> _refusedTheftIds = new List<int>(); // incidents this NPC brawls the thief over
        private readonly List<StolenItemCount> _goodsScratch = new List<StolenItemCount>();
        private bool _confrontReturnOffered; // the scold opened the give-back / refuse topic
        private bool _confrontResolved;      // goods given back (or refused explicitly)
        private bool _confrontRefused;
        private bool _warnedReturnSetup;
        private NPCPresence _presence; // same-GO, optional: opens the theft-return topic with full dialogue context
        private FactionMember _confrontThief; // who was offered the return (the target may change if this NPC is hit)
        private TheftKind _pursuitKind;
        private bool _pursuitOwnGoods; // an adopted theft took this NPC's own goods (the chase's end spends its suspicion openers)
        private RestrictedArea _pursuitArea; // trespass pursuit only
        private RestrictedArea _trespassFightArea; // escalation brawl: the area whose warnings a knockout resets
        private float _pursuitElapsed;
        private float _pursuitNoSightTimer;
        private float _pursuitLosTimer;
        private bool _pursuitHasLos;
        private Vector3 _pursuitLastSeen;
        private float _confrontTimer;
        private bool _confrontOpened;
        private bool _watchHolding; // KeepingWatch: stopped facing the trespasser (walks again past the resume margin)
        private int _lastScoldBarkIndex = -1; // dialogue-window scolds; world barks are picked by NpcVoicePlayer
        private bool _warnedMissingScold;

        /// <summary>Thefts this NPC saw and chased (runtime only, not saved) — hook for future consequences.</summary>
        public int TheftsWitnessed { get; private set; }

        // Pickpocket catches (spec-pickpocket-core, runtime only): count + game time of the latest, expiring like trespass
        // warnings; the glare holds an Idle / Patrolling NPC facing the thief after a catch.
        private int _pickpocketCatches;
        private double _lastPickpocketCatchAt;
        private const int PICKPOCKET_CATCHES_BEFORE_FIGHT = 1; // the second catch inside the window starts the brawl
        private FactionMember _pickpocketGlareTarget;
        private float _pickpocketGlareUntil;
        private bool _conversing; // stopped by TickConversation: the agent must be released
        private Transform _turnGoal; // what TurnTo last faced: its spot (or itself = the spawn facing), or a target

        /// <summary>Trespassers this owner spotted in its restricted areas (runtime only, not saved) — escalation hook.</summary>
        public int TrespassersSpotted { get; private set; }

        // Player relationship (spec-player-relationship-tiers).
        private static readonly List<EntityBrain> _active = new List<EntityBrain>(); // enabled brains (friendly assist scan)
        // Assist only within this fraction of the NPC's DisengageRange, so the joined fight isn't dropped at once.
        private const float ASSIST_DISENGAGE_MARGIN = 0.9f;
        private float _assistScanTimer;
        private float _friendlyGraceUntil = float.NegativeInfinity;
        private float _friendlyWarnTime = float.NegativeInfinity;
        private float _lastHostileBarkTime = float.NegativeInfinity;
        private float _lastAssistBarkTime = float.NegativeInfinity;
        private bool _warnedRelationshipBark;

        // Mutual defense (spec-faction-mutual-defense).
        private float _defendScanTimer;
        private float _lastDefendBarkTime = float.NegativeInfinity;

        // Crowd (spec-camp-brawl-response): a spectator watches, never joins a fight (set and cleared by CrowdGathering).
        private bool _spectating;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActiveBrains() => _active.Clear();

        /// <summary>Every enabled brain (read-only; the brawl crowd picks its spectators from it).</summary>
        public static IReadOnlyList<EntityBrain> Active => _active;

        private bool PerceptionActive => _perception != null && _perception.IsActive;
        private StealthConfigSO StealthConfig => _stealthConfig != null ? _stealthConfig : _perception.Config;

        // How long a hit keeps the entity alert for sneak-attack purposes. Without a config: forever.
        private float DamageAlertDuration
        {
            get
            {
                if (_stealthConfig != null) return _stealthConfig.damageAlertDuration;
                if (_perception != null && _perception.Config != null) return _perception.Config.damageAlertDuration;
                return float.PositiveInfinity;
            }
        }

        // Interface refs need the UnityEngine.Object cast so a destroyed health component reads as null.
        private static bool IsLive(FactionMember m) =>
            m != null && m.Damageable != null && (Object)m.Damageable != null && !m.Damageable.IsDead;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null)
            {
                GameLog.Error(TAG, "NavMeshAgent not found — EntityBrain disabled");
                enabled = false;
                return;
            }

            if (_persistentID.Entity == null)
            {
                GameLog.Error(TAG, $"Entity SO not assigned on {gameObject.name} — EntityBrain disabled");
                enabled = false;
                return;
            }

            _entityHealth = GetComponent<EntityHealth>();
            if (_entityHealth == null)
            {
                GameLog.Error(TAG, "EntityHealth not found on same GameObject — EntityBrain disabled");
                enabled = false;
                return;
            }

            _selfFactionMember = GetComponent<FactionMember>();
            if (_selfFactionMember == null)
            {
                GameLog.Error(TAG, $"{gameObject.name}: FactionMember not found on same GameObject — EntityBrain disabled");
                enabled = false;
                return;
            }

            // Hard switch: damage only flows through hit windows. Missing attacker → attacks still
            // animate but deal no damage (no hitscan fallback). The brain keeps running.
            if (_meleeAttacker == null) _meleeAttacker = GetComponent<EntityMeleeAttacker>();
            // Passive entities (DetectionRange <= 0) never attack — stay silent for them.
            if (_meleeAttacker == null && _persistentID.Entity.DetectionRange > 0f)
                GameLog.Error(TAG, $"{gameObject.name}: no EntityMeleeAttacker — attacks will deal no damage");

            if (_perception == null) _perception = GetComponent<EntityPerception>();
            _stance = GetComponent<EntityStance>(); // optional — no stance = never staggered
            _ladders = GetComponent<NpcLadderUser>();
            _rest = GetComponent<MonsterRest>(); // optional — no rest = wanders in Idle as before
            _inventory = GetComponent<InventorySystem>(); // optional — no inventory = never loots a knocked-out player
            _armament = GetComponent<NpcArmament>(); // optional — no armament = unarmed humanoid / monster
            _tactics = GetComponent<EntityCombatTactics>(); // optional — none (or no CombatStyle) = plain chase-and-swing
            _guard = GetComponent<EntityGuard>(); // optional — none (or blockChance 0) = never blocks
            _drinker = GetComponent<EntityPotionDrinker>(); // optional — none (or drinkHealthThreshold 0) = never drinks
            _recovery = GetComponent<EntityRecovery>(); // optional — none (monsters) = never heals after a fight
            _presence = GetComponent<NPCPresence>(); // optional — no presence = scold line only (no give-back choice)

            if (_speechAnchor == null) _speechAnchor = transform.Find("SpeechAnchor");
            if (_speechAnchor == null && WitnessProfileSO.IsEnabled(_persistentID.Entity.WitnessProfile))
                GameLog.Warn(TAG, $"{gameObject.name}: no SpeechAnchor child — witness bubbles use the {_speechAnchorFallbackHeight} m fallback height");
        }

        private void OnEnable()
        {
            if (!_active.Contains(this)) _active.Add(this);
            FightRecord.Register(this); // a fight with the player is saved and re-engaged on load (EntityBrain.FightRecord.cs)
            _friendlyGraceUntil = float.NegativeInfinity; // respawn: no grace carried over from a previous life
            _friendlyWarnTime = float.NegativeInfinity;
            _spectating = false; // a crowd releases its men before they are re-enabled; never carry it over
            _defendScanTimer = Random.Range(0f, _targetScanInterval); // stagger the O(n) defend scans across brains
            if (_onTheftCommitted != null) _onTheftCommitted.AddListener(HandleTheftCommitted);
            if (_onDialogueSignal != null) _onDialogueSignal.AddListener(HandleDialogueSignal);
            if (_entityHealth == null) return; // Awake failed before resolving it
            ClearStanceReaction(); // disabled mid-reaction (respawn): no Recovered was raised
            _previousHealth = _entityHealth.CurrentHealth;
            _entityHealth.HealthChanged += HandleHealthChanged;
            _entityHealth.KnockedOut += HandleKnockedOut;
            _entityHealth.RegainedConsciousness += HandleRegainedConsciousness;
            if (_stance != null)
            {
                _stance.Staggered += HandleStanceBroken;
                _stance.KnockedDown += HandleStanceBroken;
                _stance.Recovered += HandleStanceRecovered;
            }
            _healthSubscribed = true;
            // Re-enabled (respawn, deactivated GO): a request stored while disabled is applied now — NpcRoutine only
            // re-sends on a block change, so an all-day patrol would otherwise never resume.
            if (_started && _hasRoutine) ApplyRoutineRequest(false);
        }

        private void OnDisable()
        {
            _active.Remove(this);
            FightRecord.Unregister(this);
            if (_animationDriver != null) _animationDriver.SetSpeaking(false, Vector3.zero);
            if (_state == EntityState.Sleeping) ExitSleepPose(true); // unload / respawn: OnEnable re-applies the routine
            ExitSeatPose(true); // same for a seat
            RestoreAgentUpdates(); // died in bed: a respawned body must move with its agent again
            EndTactics(); // brain disabled alone: no token or disabled agent rotation left behind
            if (_onTheftCommitted != null) _onTheftCommitted.RemoveListener(HandleTheftCommitted);
            if (_onDialogueSignal != null) _onDialogueSignal.RemoveListener(HandleDialogueSignal);
            if (_state == EntityState.Looting)
            {
                // Disabled mid-robbery (unload, respawn): drop it, so OnEnable resumes the routine instead.
                StopLooting();
                _currentTarget = null;
                _state = EntityState.Idle;
            }
            if (_state == EntityState.KeepingWatch)
            {
                // Disabled mid-watch (hidden by a fact, unload): the watch is over; OnEnable resumes the routine.
                _currentTarget = null;
                _pursuitArea = null;
                _watchHolding = false;
                _state = EntityState.Idle;
            }
            if (_state == EntityState.Intercepting)
            {
                // Disabled mid-intercept: reported as Aborted to the caller; OnEnable resumes the routine.
                _currentTarget = null;
                _interceptTarget = null;
                _state = EntityState.Idle;
            }
            if (_state == EntityState.Fleeing)
            {
                // Disabled mid-flight (unload, respawn): OnEnable resumes the routine; re-detection runs it again.
                _currentTarget = null;
                _state = EntityState.Idle;
            }
            if (_state == EntityState.ExecutingPlayer) CleanupExecutingPlayer(); // back to Idle: the next fighter comes
            ClearKnockedOutVictim();
            if (_refusedTheftIds.Count > 0)
            {
                // Disabled mid refusal brawl (unload, respawn): the matter is closed, nobody recovers the goods later.
                StolenGoodsLedger.Clear(_refusedTheftIds);
                _refusedTheftIds.Clear();
            }
            _confrontReturnOffered = false;
            if (!_healthSubscribed) return; // Guard: Awake may disable before OnEnable runs
            _entityHealth.HealthChanged -= HandleHealthChanged;
            _entityHealth.KnockedOut -= HandleKnockedOut;
            _entityHealth.RegainedConsciousness -= HandleRegainedConsciousness;
            if (_stance != null)
            {
                _stance.Staggered -= HandleStanceBroken;
                _stance.KnockedDown -= HandleStanceBroken;
                _stance.Recovered -= HandleStanceRecovered;
            }
            _healthSubscribed = false;
        }

        private void Start()
        {
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            // FactionMember.Awake has run by now (all Awakes precede any Start). If it failed to resolve a
            // faction it disabled itself but GetComponent still found it, leaving the brain silently passive —
            // surface that here instead of running forever with no possible target.
            if (_selfFactionMember.Faction == null)
            {
                GameLog.Error(TAG, $"{gameObject.name}: FactionMember resolved no faction — brain can never acquire a target. Disabling.");
                enabled = false;
                return;
            }

            // Runtime guard: OnValidate only clamps in-editor. An un-migrated SO with
            // WarningRange >= DetectionRange has an empty warning band, so the entity will
            // always instant-engage and the telegraph silently never fires. Warn once.
            if (!_engageImmediately &&
                _persistentID.Entity.DetectionRange > 0f &&
                _persistentID.Entity.WarningRange >= _persistentID.Entity.DetectionRange)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: WarningRange ({_persistentID.Entity.WarningRange}) >= DetectionRange ({_persistentID.Entity.DetectionRange}) — warning band empty; entity will instant-engage. Check the Entity SO.");
            }

            // ComboHitsMax above what the driver can animate is silently clamped by EntityMeleeAttacker — surface it.
            int maxComboSteps = _animationDriver != null ? _animationDriver.MaxComboSteps : 1;
            if (_persistentID.Entity.ComboHitsMax > maxComboSteps)
                GameLog.Warn(TAG, $"{gameObject.name}: ComboHitsMax ({_persistentID.Entity.ComboHitsMax}) exceeds the animation driver's MaxComboSteps ({maxComboSteps}) — combos clamped. Check the Entity SO.");

            // Idle wander until an NpcRoutine (DefaultExecutionOrder 100 → its Start runs after this one) sends a target.
            TransitionToIdle(transform.position);
            _started = true;
        }

        private void Update()
        {
            PushSpeaking();

            // Any exit from an own-goods chase spends the openers — including the ones that bypass EndPursuit
            // (a hit or knockout mid-chase, a hostile taking over).
            if (_pursuitOwnGoods && !IsChasingThief) SpendWitnessedOpeners();

            if (_entityHealth.IsDead && _state != EntityState.Dead)
            {
                EndTactics();
                TransitionToDead();
                TickActivity();
                return;
            }

            // Unconscious: no perception, no state logic; RegainedConsciousness resumes the routine.
            if (_entityHealth.IsUnconscious)
            {
                EndTactics();
                TickActivity(); // off the seat, tool dropped
                HoldAgentForReaction();
                HandleCooldowns();
                if (_animationDriver != null) _animationDriver.DriveLocomotion(_agent);
                return;
            }

            if (_state != EntityState.Dead && PerceptionActive)
                _perception.Tick(Time.deltaTime, IsAlertedOnStealthTarget());

            // Rest cycle before the stance gate, so a hit that takes a lying monster out of Idle stands it up at once.
            bool resting = HasRest;
            if (resting && _state != EntityState.Dead)
                _rest.Tick(_state == EntityState.Idle, IsAtRestSpot(), Time.deltaTime);

            // Staggered / knocked down: state logic paused (no move, turn or attack); the state resumes on recovery.
            if (_state != EntityState.Dead && _stance != null && _stance.IsIncapacitated)
            {
                EndTactics(); // token released; the fight resumes with a fresh decision on recovery
                TickActivity(); // off the seat, tool dropped
                HoldAgentForReaction(); // also covers an agent that was off the NavMesh when the reaction began
                HandleCooldowns();
                if (_animationDriver != null) _animationDriver.DriveLocomotion(_agent);
                return;
            }

            // Getting up from rest: the state already chosen (Warning, Engaging...) waits for the get-up clip.
            if (resting && _rest.IsHolding && _state != EntityState.Dead)
            {
                EndTactics();
                HoldAgentForReaction();
                _restHeld = true;
                HandleCooldowns();
                if (_animationDriver != null) _animationDriver.DriveLocomotion(_agent);
                return;
            }
            if (_restHeld) ReleaseRestHold();

            // On a ladder (NpcLadderUser moves the body): the state waits — no swing, block, turn or new path.
            if (IsOnLadder && _state != EntityState.Dead)
            {
                EndTactics();
                HandleCooldowns();
                if (_animationDriver != null) _animationDriver.DriveLocomotion(_agent);
                return;
            }

            // A glare cut short by another state (theft chase, fight, sleep...) is dropped; that state drives the agent.
            if (_pickpocketGlareTarget != null && _state != EntityState.Idle && _state != EntityState.Patrolling)
                _pickpocketGlareTarget = null;
            // Same for a conversation: the state that took over drives the agent.
            if (_state != EntityState.Idle && _state != EntityState.Patrolling)
            {
                _conversing = false;
                if (_state != EntityState.Searching) _givingWay = false;
            }
            switch (_state)
            {
                case EntityState.Idle:       if (!TickConversation() && !TickPickpocketGlare()) HandleIdle();   break;
                case EntityState.Patrolling: if (!TickConversation() && !TickPickpocketGlare()) HandlePatrol(); break;
                case EntityState.Suspicious: HandleSuspicious(); break;
                case EntityState.Warning:    HandleWarning();    break;
                case EntityState.Engaging:   HandleEngage();     break;
                case EntityState.Attacking:  HandleAttack();     break;
                case EntityState.Searching:  HandleSearching();  break;
                case EntityState.Watching:   HandleWatching();   break;
                case EntityState.Pursuing:   HandlePursuing();   break;
                case EntityState.Confronting: HandleConfronting(); break;
                case EntityState.KeepingWatch: HandleKeepingWatch(); break;
                case EntityState.Looting:    HandleLooting();    break;
                case EntityState.Intercepting: HandleIntercepting(); break;
                case EntityState.Sleeping:   HandleSleeping();   break;
                case EntityState.Dead:       HandleDead();       break;
                case EntityState.Fleeing:    HandleFleeing();    break;
                case EntityState.ExecutingPlayer: HandleExecutingPlayer(); break;
            }

            // Single release point: any exit from the fight (disengage, search, looting, routine, death...) ends tactics.
            if (_state != EntityState.Engaging && _state != EntityState.Attacking) EndTactics();
            // Guard (spec-ai-npc-blocking): only while tactics drive the fight; released with them (EndTactics).
            else if (_guard != null)
            {
                if (_tactics != null && _tactics.IsActive) _guard.Tick(_currentTarget);
                else _guard.End();
            }

            TickActivity(); // routine activity look (spec-npc-activities-seats); stands a sitter up whose seat no longer applies
            HandleCooldowns();
            if (_animationDriver != null) _animationDriver.DriveLocomotion(_agent);
        }

        private void HandleCooldowns()
        {
            if (_attackCooldownTimer > 0f)
                _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);
        }

        // --- Shared detection helpers ---

        // Throttled wrapper for the Idle/Patrol acquisition path so a crowd of idle entities does not
        // each run a full registry scan every frame. Bounded to one scan per _targetScanInterval.
        private bool TryAcquireTargetThrottled()
        {
            _targetScanTimer -= Time.deltaTime;
            if (_targetScanTimer > 0f) return false;
            _targetScanTimer = _targetScanInterval;
            return TryAcquireTarget();
        }

        // Queries the registry for the closest hostile within detection range and caches it.
        // With an active perception, stealth targets are skipped — they are acquired through awareness instead.
        private bool TryAcquireTarget()
        {
            if (_selfFactionMember.Faction == null) return false;
            _currentTarget = TargetRegistry.FindClosestHostile(
                _selfFactionMember.Faction,
                transform.position,
                _persistentID.Entity.DetectionRange,
                skipStealthTargets: PerceptionActive);
            return _currentTarget != null;
        }

        // Idle / Patrolling detection: full awareness → react; partial awareness → Suspicious; else radius scan.
        private bool TryDetectFromNonCombat()
        {
            if (PerceptionActive)
            {
                if (TryTakePerceptionTarget()) { RespondToDetectedTarget(); return true; }
                if (_perception.IsSuspicious) { TransitionToSuspicious(); return true; }
            }
            if (TryAcquireTargetThrottled()) { RespondToDetectedTarget(); return true; }
            return TryJoinNearbyFight();
        }

        // Fully aware of a live stealth target → it becomes the current target.
        private bool TryTakePerceptionTarget()
        {
            if (!PerceptionActive || !_perception.IsFullyAware) return false;
            FactionMember target = _perception.Target;
            if (!IsLive(target)) return false;
            _currentTarget = target;
            return true;
        }

        // Non-combat Searching of a restricted-area owner checking where it heard a trespasser.
        private bool IsInvestigating => _state == EntityState.Searching && _searchInvestigating;

        private bool IsAlertedState() =>
            _state == EntityState.Warning || _state == EntityState.Engaging || _state == EntityState.Attacking;

        // True while alerted on (or watching) a stealth target: perception tracks it 360° and holds awareness at 1.
        private bool IsAlertedOnStealthTarget() =>
            (IsAlertedState() || _state == EntityState.Watching || _state == EntityState.Fleeing) &&
            _currentTarget != null && _currentTarget.StealthTarget != null;

        private bool IsTrackingPerceptionTarget() =>
            PerceptionActive && _currentTarget != null && _currentTarget == _perception.Target;

        // Alerted on the perception target but it has been out of sight for LoseSightTime.
        private bool HasLostSightOfTarget() =>
            IsTrackingPerceptionTarget() && _perception.TimeSinceSeen >= _persistentID.Entity.LoseSightTime;

        // A brawl opponent lying unconscious is no longer a target: the fight is won (no finishing blow). Monsters and
        // hostiles keep attacking a downed target - their hits still kill.
        private bool HasValidTarget() =>
            _currentTarget != null && _currentTarget.Damageable != null && !_currentTarget.Damageable.IsDead &&
            !(_currentTarget.Damageable.IsUnconscious && FactionMember.IsKnockoutPair(_selfFactionMember, _currentTarget)) &&
            !IsDownedMurderer(_currentTarget); // a murder witness leaves the downed player to the executioner

        // --- State handlers ---

        private void HandleIdle()
        {
            if (TryDetectFromNonCombat()) return;

            if (TickGiveWay() || _agent.pathPending) return;

            if (_routineWalk) { HandleRoutineArrival(); return; }

            if (HasRest) { HandleRestIdle(); return; }

            _persistentID.Entity.ExecuteIdle(_agent, _idleOrigin, ref _waitTimer);
        }

        // --- Monster rest (spec-wolf-pair-meadow) ---

        private bool HasRest => _rest != null && _rest.isActiveAndEnabled;

        private NpcLadderUser _ladders; // optional: only humanoid NPCs climb
        private float _nextLevelRetry;

        /// <summary>Climbing, stepping off or falling from a ladder: no decision, talk or action meanwhile.</summary>
        public bool IsOnLadder => _ladders != null && _ladders.IsOnLadder;

        private bool _givingWay;
        private Vector3 _giveWayDestination;

        // It gave up on a ladder someone was on: stand aside from its end until ladders are open again, then go on. Without
        // this its next path, made without ladders, runs to the reachable point nearest its goal (outside the fence). For
        // the states that set their goal once; those that ask every frame get the same from Ladder.ChasePoint.
        private bool TickGiveWay()
        {
            if (_ladders == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return false;
            if (_ladders.IsGivingWay)
            {
                if (_givingWay) return true;
                _givingWay = true;
                _giveWayDestination = _agent.destination;
                _agent.isStopped = false;
                _agent.SetDestination(_ladders.AsidePoint);
                return true;
            }
            if (!_givingWay) return false;
            _givingWay = false;
            _agent.isStopped = false;
            _agent.SetDestination(_giveWayDestination);
            return true;
        }

        // Stopped under (or over) a spot on another floor because the ladder was taken: ask for the way again now and then.
        private bool ShouldRetryOtherLevel()
        {
            if (_ladders == null || !_ladders.WantsLadders || Time.time < _nextLevelRetry
                || !LadderRules.IsOtherLevel(_idleOrigin.y, transform.position.y, _ladders.Config.otherLevelHeight)) return false;
            _nextLevelRetry = Time.time + _ladders.Config.npcLevelRetry;
            return true;
        }

        private bool IsAtRestSpot()
        {
            if (_rest == null || _agent.pathPending) return false;
            return FlatDistance(transform.position, _rest.Spot) <= Mathf.Max(_persistentID.Entity.WaypointArrivalThreshold, 0.5f);
        }

        // Idle with a rest: no wander — walk back to the rest spot, then stand (MonsterRest lies it down after its delay).
        private void HandleRestIdle()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;
            if (IsAtRestSpot())
            {
                if (_agent.isStopped) return;
                _agent.isStopped = true;
                _agent.ResetPath();
                return;
            }
            if (_rest.IsResting)
            {
                // Lying well away from its spot (a save loaded it elsewhere): up, then back. A nudge does not count.
                if (FlatDistance(transform.position, _rest.Spot) > REST_SPOT_LEAVE_DISTANCE) _rest.Disturb();
                return;
            }
            _agent.isStopped = false;
            if (!_agent.hasPath || FlatDistance(_agent.destination, _rest.Spot) > 0.5f)
                _agent.SetDestination(_rest.Spot);
        }

        private const float REST_SPOT_LEAVE_DISTANCE = 1.5f;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // The get-up hold is over: the agent gets back the isStopped it had before (the state handlers move it on).
        private void ReleaseRestHold()
        {
            _restHeld = false;
            if (_stance != null && _stance.IsIncapacitated) return; // the stance reaction owns the saved agent now
            if (_reactionAgentSaved && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.isStopped = _agentStoppedBeforeReaction;
            _reactionAgentSaved = false;
        }

        // Walking to (or standing at) the routine target: stop on arrival, then turn to the target's facing.
        private void HandleRoutineArrival()
        {
            if (_seatedIn != null)
            {
                // Seated (the agent stays at the approach point): nothing to walk back to.
                _routineArrivedFrame = Time.frameCount;
                return;
            }
            float threshold = _persistentID.Entity.WaypointArrivalThreshold;
            if (_agent.isStopped)
            {
                // Pushed off the spot after arriving (player, avoidance) → walk back.
                Vector3 offset = _idleOrigin - transform.position;
                offset.y = 0f;
                if ((offset.magnitude > threshold * 2f || ShouldRetryOtherLevel()) && _agent.isOnNavMesh)
                {
                    _agent.isStopped = false;
                    _agent.SetDestination(_idleOrigin);
                    return;
                }
            }
            else if (_agent.remainingDistance > threshold) return;

            if (_agent.pathStatus == NavMeshPathStatus.PathPartial && _agent.isOnNavMesh)
            {
                // A long commute can come back partial from the path search limit: walk on from its end while that
                // makes progress (NpcRoutineSchedule.ShouldWalkOnFromPartialEnd); the same end twice = unreachable.
                Vector3 left = _idleOrigin - transform.position;
                left.y = 0f;
                Vector3 fromLastEnd = transform.position - _lastPartialRoutineEnd;
                fromLastEnd.y = 0f;
                if (NpcRoutineSchedule.ShouldWalkOnFromPartialEnd(left.magnitude, threshold, fromLastEnd.magnitude))
                {
                    _lastPartialRoutineEnd = transform.position;
                    _agent.SetDestination(_idleOrigin);
                    return;
                }
            }
            if (_agent.pathStatus != NavMeshPathStatus.PathComplete && !_warnedPartialRoutinePath)
            {
                _warnedPartialRoutinePath = true;
                GameLog.Warn(TAG, $"{gameObject.name}: routine spot {_idleOrigin} only partly reachable — stopped at {transform.position}");
            }
            _agent.isStopped = true;
            if (_routineBed != null && _routineBed.IsNpcBed && HandleBedArrival()) return;
            _routineArrivedFrame = Time.frameCount; // settled for a routine activity (TickActivity)
            if (HandleSeatArrival()) return;
            // Talking with NPCs at nearby Talk spots: face the group instead of the spot.
            if (_routineActivity == NpcActivity.Talk && _activityPerformer != null
                && _activityPerformer.TryGetTalkFacing(out Vector3 toGroup))
            {
                TurnTo(toGroup, _routineSpot != null ? _routineSpot : transform, false, _persistentID.Entity.WarningTurnSpeed);
                return;
            }
            Quaternion facing = _routineSpot != null ? _routineSpot.rotation : _spawnRotation;
            facing = Quaternion.Euler(0f, facing.eulerAngles.y, 0f);
            TurnTo(facing * Vector3.forward, _routineSpot != null ? _routineSpot : transform, false, _persistentID.Entity.WarningTurnSpeed);
        }

        private void HandlePatrol()
        {
            if (TryDetectFromNonCombat()) return;

            if (TickGiveWay() || _agent.pathPending) return;

            if (_agent.remainingDistance <= _persistentID.Entity.WaypointArrivalThreshold)
            {
                _waitTimer -= Time.deltaTime;
                if (_waitTimer <= 0f)
                    AdvanceToNextWaypoint();
                else
                    _agent.isStopped = true;
            }
        }

        // Decide how to react to first contact: watch (non-hostile witness), instant engage,
        // or warn - except up close, where an entity without a CloseWarningTime engages.
        private void RespondToDetectedTarget()
        {
            if (TryRespondAsMurderWitness()) return; // spec-murder-fight: engage / run at once, never a warning
            if (IsTrespassTarget()) { RespondToTrespasser(_perception.TrespassArea); return; }
            if (IsWitnessTarget()) { TransitionToWatching(); return; }
            TryHostileSightBark();
            if (_engageImmediately) { TransitionToEngaging(); return; }
            float dist = Vector3.Distance(transform.position, _currentTarget.Transform.position);
            if (WarningRules.ShouldWarn(dist, _persistentID.Entity.WarningRange, _persistentID.Entity.CloseWarningTime)) TransitionToWarning();
            else TransitionToEngaging();
        }

        // Partially aware: stand still and turn toward where the target was last seen. No combat state.
        private void HandleSuspicious()
        {
            if (!PerceptionActive) { ResumeNonCombat(); return; }
            if (TryTakePerceptionTarget()) { RespondToDetectedTarget(); return; }
            if (TryAcquireTargetThrottled()) { RespondToDetectedTarget(); return; } // non-stealth hostile
            if (TryJoinNearbyFight()) return;
            // Before the awareness check: a perception mode switch (trespasser left the area) resets the meter to 0.
            if (TryInvestigateTrespassNoise()) return;
            if (_perception.Awareness <= 0f)
            {
                GameLog.Info(TAG, $"{gameObject.name} no longer suspicious — resuming");
                ResumeNonCombat();
                return;
            }
            if (_perception.HasLastSeenPosition)
            {
                // Out of scan range the target is dropped, its last seen spot isn't: still the same goal.
                Transform goal = _perception.Target != null ? _perception.Target.Transform : _turnGoal;
                TurnTo(_perception.LastSeenPosition - transform.position, goal, true, StealthConfig.suspiciousTurnSpeed);
            }
        }

        // Owner that heard a trespasser: records the last in-area spot it sensed them at; once they are neither seen nor
        // heard (out of range, sneaking, standing still, left the area) it walks there and looks around (non-combat).
        private bool TryInvestigateTrespassNoise()
        {
            bool trespass = _perception.IsTrespassing && _perception.TrespassArea != null && _perception.Target != null;
            bool sensed = trespass && (_perception.CanSeeTarget || _perception.CanHearTarget);
            if (sensed && (_hasTrespassHeardSpot || _perception.CanHearTarget))
            {
                Vector3 position = _perception.Target.Transform.position;
                if (_perception.TrespassArea.Contains(position))
                {
                    _trespassHeardSpot = position;
                    _hasTrespassHeardSpot = true;
                }
                return false;
            }
            if (!_hasTrespassHeardSpot || sensed) return false;
            if (_perception.Target != null && !_perception.IsTrespassing && !_perception.IsWitnessing) return false; // hostile now: normal rules
            if (_perception.TimeSinceSeen < TRESPASS_INVESTIGATE_DELAY) return false;
            TransitionToSearching(investigate: true);
            return true;
        }

        private void HandleWarning()
        {
            if (!HasValidTarget()) { CancelWarning(); return; }
            if (HasLostSightOfTarget()) { TransitionToSearching(); return; }
            float dist = Vector3.Distance(transform.position, _currentTarget.Transform.position);
            if (dist > _persistentID.Entity.DetectionRange) { CancelWarning(); return; }      // target escaped
            FaceTarget();
            _warningElapsed += Time.deltaTime;
            if (WarningRules.ShouldAttack(dist, _persistentID.Entity.WarningRange, _warningElapsed,
                    _persistentID.Entity.WarningEngageTime, _persistentID.Entity.CloseWarningTime))
                TransitionToEngaging();
        }

        // Y-only rotation to face the target. Manual because the agent is stopped while warning,
        // so NavMeshAgent auto-rotation does not apply.
        private void FaceTarget() =>
            FacePoint(_currentTarget.Transform.position, _persistentID.Entity.WarningTurnSpeed);

        // Turns on the spot, out of combat (spec-npc-turn-in-place-outside-dialogue): asked every frame, it steps round with a
        // turn clip and the root follows the feet. Without clips (monsters) the root turns at degPerSecond. goal = the thing
        // faced: another one drops a running turn. tracking = it moves about: the NPC waits until it is well off its facing.
        private void TurnTo(Vector3 direction, Transform goal, bool tracking, float degPerSecond)
        {
            // NpcDoorUser walks it out of the doorway and turns it: it faces its goal on the far side. Waiting below a ladder
            // it stands on a link too, but nothing moves it.
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnOffMeshLink
                && (_ladders == null || !_ladders.IsQueueing)) return;
            if (goal != _turnGoal) EndTurn();
            _turnGoal = goal;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            if (_animationDriver != null && _animationDriver.TryTurnInPlace(
                    Vector3.SignedAngle(transform.forward, direction, Vector3.up), tracking && !IsSpeakerInDialogue, out float yaw))
            {
                if (_animationDriver.IsTurning) StopCoasting();
                if (yaw != 0f) transform.Rotate(0f, yaw, 0f, Space.World);
                return;
            }
            FacePoint(transform.position + direction, degPerSecond);
        }

        // A stopped agent still coasts for ~0.15 s and turns the root along that drift: added to a clip measured at its start,
        // the NPC ended up to 11° past its goal.
        private void StopCoasting()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh || !_agent.isStopped) return;
            if (_agent.velocity.sqrMagnitude < PURSUIT_MIN_SPEED * PURSUIT_MIN_SPEED) _agent.velocity = Vector3.zero;
        }

        private void TurnToTarget(FactionMember target, bool tracking, float degPerSecond) =>
            TurnTo(target.Transform.position - transform.position, target.Transform, tracking, degPerSecond);

        private void EndTurn()
        {
            if (_animationDriver != null) _animationDriver.EndTurn();
        }

        private void FacePoint(Vector3 point, float degPerSecond)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degPerSecond * Time.deltaTime);
        }

        private void HandleEngage()
        {
            if (!HasValidTarget())
            {
                if (StandDownFromMurderer()) return;
                if (TryStartLooting()) return;
                GameLog.Warn(TAG, "Target lost — disengaging");
                DisengageFromCombat();
                return;
            }

            if (HasLostSightOfTarget()) { TransitionToSearching(); return; }

            float distToTarget = Vector3.Distance(transform.position, _currentTarget.Transform.position);

            if (distToTarget > _persistentID.Entity.DisengageRange)
            {
                DisengageFromCombat();
                return;
            }

            // Out of sight (before the lose-sight timeout): chase where the target was last seen.
            bool chaseLastSeen = IsTrackingPerceptionTarget() && !_perception.CanSeeTarget && _perception.HasLastSeenPosition;

            bool tacticalTarget = UsesTactics && !IsPassiveTarget(_currentTarget);
            // A drink in progress finishes even if the target slips out of sight (spec-potion-drink-animation): handing
            // back to the plain chase would end tactics and waste the potion. A long loss still ends in Searching.
            bool drinking = _drinker != null && _drinker.IsDrinking;
            if (tacticalTarget && (!chaseLastSeen || drinking))
            {
                // Tactics (spec-ai-combat-tactics-foundation): circle / approach / back off; swing only with a token.
                // Same 3D distance as the brain's range checks (a flat one never matches on slopes / stairs).
                _tactics.Tick(_currentTarget, distToTarget, IsAttackReady());
                if (HoldsAttackToken() && distToTarget <= _persistentID.Entity.AttackRange) TransitionToAttacking();
                return;
            }
            if (_tactics != null && _tactics.IsActive)
            {
                // Tactics hand back to the plain chase: restore its agent settings (not the strafe speed / ring stop).
                EndTactics();
                ResumeEngageAgent();
            }

            // A tactical fighter never swings out of sight (no token): it only chases the last seen position.
            if (!tacticalTarget && distToTarget <= _persistentID.Entity.AttackRange)
            {
                TransitionToAttacking();
                return;
            }

            _agent.SetDestination(chaseLastSeen ? Ladder.ChasePoint(_perception.LastSeenPosition, transform, _ladders)
                : Ladder.ChasePoint(_currentTarget.Transform, transform, _ladders));
        }

        private bool UsesTactics => _tactics != null && _tactics.IsAvailable;

        private FactionMember _passiveCheckTarget;
        private bool _passiveCheckResult;

        // A target that never fights back (passive entity, e.g. Fabien in the arrival beating) gets no circling — just the
        // plain chase-and-swing. The player is never passive. Cached per target (no per-frame GetComponent).
        private bool IsPassiveTarget(FactionMember target)
        {
            if (target != _passiveCheckTarget)
            {
                _passiveCheckTarget = target;
                PersistentID id = target != null && !target.IsPlayer ? target.GetComponent<PersistentID>() : null;
                _passiveCheckResult = id != null && id.Entity != null && id.Entity.DetectionRange <= 0f;
            }
            return _passiveCheckResult;
        }

        // Cooldown elapsed, weapon in hand, no attack state still playing.
        private bool IsAttackReady() =>
            _attackCooldownTimer <= 0f
            && (_armament == null || (!_armament.IsSwitchingWeapon && !_armament.IsRanged)) // bow in hand: shots only
            && (_meleeAttacker == null || !_meleeAttacker.IsInAttackState)
            && (_guard == null || !_guard.IsRaised) // IsBlocking would cancel the swing (block-cancel transition)
            && (_drinker == null || !_drinker.IsDrinking); // drinking: no swing (the opening)

        // Tactics drive this fight and hold an attack token on the current target (not a stale one from before a retarget).
        private bool HoldsAttackToken() => UsesTactics && _tactics.WantsAttackOn(_currentTarget);

        // Back to Engaging after a tactical swing (or tactics ending): the agent moves again with the plain chase settings;
        // tactics override them on their next decision.
        private void ResumeEngageAgent()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            _agent.speed = _persistentID.Entity.EngageSpeed;
            _agent.stoppingDistance = _persistentID.Entity.EngageStoppingDistance;
        }

        private void EndTactics()
        {
            _tacticsSwingStarted = false;
            if (_tactics != null) _tactics.End();
            if (_guard != null) _guard.End();
            if (_drinker != null) _drinker.Interrupt("left the fight"); // stagger, knockout, death, disengage...
        }

        private void HandleAttack()
        {
            if (!HasValidTarget())
            {
                if (StandDownFromMurderer()) return;
                if (TryStartLooting()) return;
                DisengageFromCombat();
                return;
            }

            // Fighter tools (spec-arena-fights-3-fighter-ai): keep reading the target's guard / retreat through the swing.
            if (UsesTactics) _tactics.Observe(_currentTarget);

            // Mid-swing (spec-ai-attack-root-and-step): the player's rules — rooted until the last attack state exits (the
            // swing and its combo finish even if the target backs off; EntityAttackStep does the forward step), turning toward
            // the target only during the wind-up, until a hit window opens.
            if (_meleeAttacker != null && _meleeAttacker.IsInSwing)
            {
                if (_agent.isActiveAndEnabled && _agent.isOnNavMesh && !_agent.isStopped) _agent.isStopped = true;
                if (!_meleeAttacker.IsAttackCommitted) FaceTarget();
                return;
            }

            // Tactics: the swing is over — release the token and go back to circling (no standing out the cooldown).
            if (_tacticsSwingStarted)
            {
                _tacticsSwingStarted = false;
                if (UsesTactics) _tactics.NotifySwingEnded();
                _state = EntityState.Engaging;
                ResumeEngageAgent();
                return;
            }

            // A tactical fighter swings only with a token on this target: none after a stance reaction (tactics ended and
            // released it) or a retarget → back to Engaging, where tactics decide again.
            if (UsesTactics && !IsPassiveTarget(_currentTarget) && !HoldsAttackToken())
            {
                _state = EntityState.Engaging;
                ResumeEngageAgent();
                return;
            }

            if (HasLostSightOfTarget()) { TransitionToSearching(); return; }

            float distToTarget = Vector3.Distance(transform.position, _currentTarget.Transform.position);

            if (distToTarget > _persistentID.Entity.DisengageRange)
            {
                DisengageFromCombat();
                return;
            }

            if (distToTarget > _persistentID.Entity.AttackRange)
            {
                TransitionToEngaging();
                return;
            }

            // Agent is stopped while attacking, so NavMeshAgent auto-rotation does not apply — hits are
            // spatial now, so keep the attack pointed at the target.
            FaceTarget();

            if (_meleeAttacker != null && _meleeAttacker.IsInAttackState) return; // a cancelled swing still blending out
            if (_armament != null && _armament.IsSwitchingWeapon) return; // drawing: the weapon isn't in hand yet
            // A bow has no melee swing (spec-ai-ranged-combat-style): a fight the tactics don't drive (passive target, last-seen
            // chase) asks for the melee weapon instead of standing next to the target forever.
            if (_armament != null && _armament.IsRanged)
            {
                _armament.SetRanged(false);
                return;
            }
            if (_attackCooldownTimer > 0f) return;
            if (_guard != null && _guard.IsRaised) return; // guarding: swing once it lowers (IsBlocking cancels attacks)

            // Fighter tools (spec-arena-fights-3-fighter-ai): a tactical swing at a guard held long enough is a kick when the
            // style says so. A refused kick (cooldown, no hitbox) falls back to the combo.
            if (HoldsAttackToken() && _meleeAttacker != null && _tactics.ShouldKick(_meleeAttacker.KickReady) && TryKick())
            {
                GameLog.Info(TAG, $"{gameObject.name}: the kick answers a guard held {_tactics.GuardHeldTime:0.0} s");
                return;
            }

            ExecuteAttack();
            _tacticsSwingStarted = HoldsAttackToken();
        }

        // Alerted but lost the target: walk to the last seen position, look around, then stand down.
        private void HandleSearching()
        {
            if (!PerceptionActive) { EndSearch(); return; }
            if (TryTakePerceptionTarget())
            {
                if (TryRespondAsMurderWitness()) return;
                // Re-sighted: no warning telegraph for a hostile, or for the trespasser this owner is already fighting.
                if (IsTrespassTarget() && (_meleeAttacker == null || _meleeAttacker.AggroTarget != _currentTarget))
                {
                    // Searching after another fight: the area's own rules apply (warn / chase / scold, or attack).
                    SetCombatState(false);
                    RespondToTrespasser(_perception.TrespassArea);
                    return;
                }
                // A non-hostile trespasser whose area stopped being restricted (grace / hours, before the next rescan)
                // is not a fight unless it is this owner's aggro target.
                bool calmTrespasser = _perception.IsTrespassing &&
                                      (_meleeAttacker == null || _meleeAttacker.AggroTarget != _currentTarget);
                if (!IsWitnessTarget() && !calmTrespasser) { TransitionToEngaging(); return; }
                _currentTarget = null;
            }
            if (TryAcquireTargetThrottled()) { TransitionToEngaging(); return; } // non-stealth hostile
            if (_searchInvestigating)
            {
                if (TryJoinNearbyFight()) return;
                if (!CursorManager.IsLocked)
                {
                    // Talking to it / a menu open: wait where it stands, the search resumes afterwards.
                    if (_agent.isOnNavMesh) _agent.isStopped = true;
                    if (IsSpeakerInDialogue) FaceConversationPartner();
                    return;
                }
                if (!_searchArrived && _agent.isOnNavMesh) _agent.isStopped = false;
            }

            if (!_searchArrived)
            {
                if (TickGiveWay() || _agent.pathPending) return;
                bool arrived = _agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                               _agent.remainingDistance <= _persistentID.Entity.WaypointArrivalThreshold;
                if (!arrived) return;
                _searchArrived = true;
                _agent.isStopped = true;
                GameLog.Info(TAG, $"{gameObject.name} reached the last seen position — searching");
            }

            transform.Rotate(0f, StealthConfig.searchTurnSpeed * Time.deltaTime, 0f);
            _searchTimer -= Time.deltaTime;
            if (_searchTimer <= 0f) EndSearch();
        }

        private void EndSearch()
        {
            bool huntedEnemy = !_searchInvestigating;
            _searchInvestigating = false;
            SetCombatState(false);
            if (huntedEnemy && _recovery != null) _recovery.HoldAfterSearch();
            GameLog.Info(TAG, $"{gameObject.name} gave up the search");
            ResumeNonCombat();
        }

        // The current target is a non-hostile stealth target inside a restricted area this entity owns.
        private bool IsTrespassTarget() =>
            PerceptionActive && _perception.IsTrespassing && _perception.TrespassArea != null &&
            _perception.TrespassArea.IsRestrictedNow && _currentTarget != null && _currentTarget == _perception.Target;

        // Owner fully aware of a trespasser: already warned (or attack on sight) → armed brawl, else warning bark + chase → scold.
        private void RespondToTrespasser(RestrictedArea area)
        {
            FactionMember trespasser = _currentTarget;
            if (trespasser != null && trespasser.Damageable != null && trespasser.Damageable.IsUnconscious)
            {
                // Lying unconscious in the area: nothing to chase or fight (no bark, not counted).
                if (_perception != null) _perception.ResetPerception();
                ResumeNonCombat();
                return;
            }
            TrespassersSpotted++;

            // Already warned enough here (or attack on sight): armed brawl instead of warn / chase / scold. An owner that
            // can't brawl (passive, no attacker) falls through to the chase.
            float expiryHours = StealthConfig.trespassWarningExpiryHours;
            if (area.ShouldFightTrespasser(expiryHours))
            {
                WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
                bool repeat = area.ActiveWarnings(expiryHours) > 0;
                if (StartBrawl(trespasser)) // armed; ForceAware tracks at DisengageRange, not the witness range
                {
                    _trespassFightArea = area;
                    RaiseAlertBark(repeat ? BarkKind.TrespassPunish : BarkKind.TrespassAlert,
                        profile == null ? null : repeat ? profile.TrespassPunishBarks : profile.TrespassAlertBarks);
                    GameLog.Info(TAG, $"{gameObject.name} attacks trespasser {trespasser.Transform.name} in {area.DebugName}" +
                        (repeat ? " (already warned)" : ""));
                    return;
                }
            }

            // Owners of one area share its open incident: the first catcher scolds, the others give up.
            int incident = area.OpenIncidentId != 0 && !TheftPursuitRegistry.IsClaimed(area.OpenIncidentId)
                ? area.OpenIncidentId
                : area.OpenIncident();
            GameLog.Info(TAG, $"{gameObject.name} spotted trespasser {trespasser.Transform.name} in {area.DebugName} (#{TrespassersSpotted})");
            TransitionToPursuing(trespasser, new TheftCommittedData
            {
                theftId = incident,
                thief = trespasser.Transform,
                position = trespasser.Transform.position,
                kind = TheftKind.Trespass,
                objectName = area.DebugName,
            }, area);
        }

        // The current target is the non-hostile stealth target the perception is witnessing.
        private bool IsWitnessTarget() =>
            PerceptionActive && _perception.IsWitnessing && _currentTarget != null && _currentTarget == _perception.Target;

        // Witness: stand still facing the player until they leave WitnessWatchRange or stay out of sight too long.
        private void HandleWatching()
        {
            if (!PerceptionActive || !IsLive(_currentTarget) || !_perception.IsWitnessing) { EndWatching(); return; }

            // A hostile (non-stealth, radius scan) showing up takes over: normal warning / engage reaction.
            FactionMember watched = _currentTarget;
            if (TryAcquireTargetThrottled())
            {
                GameLog.Info(TAG, $"{gameObject.name} stops watching — hostile {_currentTarget.Transform.name} spotted");
                _perception.ResetPerception();
                RespondToDetectedTarget();
                return;
            }
            _currentTarget = watched; // TryAcquireTarget clears it when nothing is found
            if (TryJoinNearbyFight()) return; // a Friendly witness joins the player's fight; a guard defends a colleague

            // Watched (fully aware, perception not rescanning) and now inside one of this owner's restricted areas.
            if (_perception.CanSeeTarget && RestrictedArea.TryFindTrespassedArea(_currentTarget.Transform.position,
                    _persistentID.Entity as NPCEntity, _selfFactionMember.Faction, out RestrictedArea trespassed))
            {
                RespondToTrespasser(trespassed);
                return;
            }

            Vector3 toTarget = _currentTarget.Transform.position - transform.position;
            toTarget.y = 0f;
            float watchRange = _perception.WitnessWatchRange;
            if (toTarget.sqrMagnitude > watchRange * watchRange) { EndWatching(); return; }

            if (_perception.CanSeeTarget)
            {
                _watchLostTimer = 0f;
            }
            else
            {
                _watchLostTimer += Time.deltaTime;
                if (_watchLostTimer >= StealthConfig.witnessLoseSightTime) { EndWatching(); return; }
            }
            TurnToTarget(_currentTarget, true, StealthConfig.witnessTurnSpeed);
        }

        private void EndWatching()
        {
            _currentTarget = null;
            if (_perception != null) _perception.ResetPerception();
            GameLog.Info(TAG, $"{gameObject.name} stops watching — resuming");
            ResumeNonCombat();
        }

        // One warning bubble per witnessWarnCooldown; detections inside the cooldown watch silently.
        private void TryWarn()
        {
            if (Time.time - _lastWarnTime < StealthConfig.witnessWarnCooldown) return;
            _lastWarnTime = Time.time;

            WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
            if (!RaiseBark(BarkKind.SneakWarning, profile != null ? profile.Barks : null,
                    StealthConfig.witnessBubbleDuration, StealthConfig.witnessBubblePriority))
            {
                if (!_warnedMissingBark)
                {
                    _warnedMissingBark = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: witness warning has no bark line or no speech channel — watching silently");
                }
                return;
            }

            WarnedCount++; // a warning lost in a group reaction (NpcVoicePlayer) still counts
            GameLog.Info(TAG, $"{gameObject.name} warns the player (#{WarnedCount})");
        }

        /// <summary>
        /// Scripted line of this NPC (story sequences), picked from <paramref name="barks"/>: never lost in a group reaction.
        /// <paramref name="duration"/> ≤ 0 = the default. False when there is no line or no speech channel.
        /// </summary>
        public bool Say(BarkSetSO barks, float duration, int priority = 0) =>
            RaiseSpeech(barks, default, duration, priority, story: true);

        /// <summary>
        /// An ambient line of this NPC from <paramref name="barks"/> (the arena crowd, spec-arena-fights-7-crowd): it goes
        /// through the group rules of <c>NpcVoicePlayer</c> like any reaction, so it may be dropped. False without a line.
        /// </summary>
        public bool Bark(BarkSetSO barks, float duration, int priority = 0) =>
            RaiseSpeech(barks, default, duration, priority);

        /// <summary>
        /// Plays a crowd clip (an UpperBody <c>Crowd_</c> state, spec-arena-fights-7-crowd) over the idle: only while
        /// standing in a non-combat routine, awake and not talking to the player. False otherwise or without the state.
        /// </summary>
        public bool PlayCrowdClip(int stateHash, float blendTime)
        {
            if (!IsInNonCombatRoutine || _animationDriver == null) return false;
            if (_entityHealth != null && (_entityHealth.IsDead || _entityHealth.IsUnconscious)) return false;
            if (IsSpeakerInDialogue) return false;
            return _animationDriver.PlayCrowdClip(stateHash, blendTime);
        }

        // Every ambient bark: this NPC's own lines for the situation, else the shared ones. False when nothing can be said.
        private bool RaiseBark(BarkKind kind, BarkSetSO shared, float duration, int priority) =>
            RaiseSpeech(NPCEntity.ResolveBarks(_persistentID != null ? _persistentID.Entity : null, kind, shared),
                default, duration, priority);

        // One line: a random one of barks (picked by NpcVoicePlayer), or the given line when barks is null.
        private bool RaiseSpeech(BarkSetSO barks, SpokenLine line, float duration, int priority, bool story = false)
        {
            if (_onSpeechRequested == null || (barks != null ? barks.Count == 0 : !line.HasText)) return false;
            _onSpeechRequested.Raise(new SpeechRequest
            {
                speaker = SpeechSource,
                npc = _persistentID != null ? _persistentID.Entity as NPCEntity : null,
                barks = barks,
                line = line,
                duration = duration,
                priority = priority,
                anchorHeight = _speechAnchor != null ? 0f : _speechAnchorFallbackHeight,
                story = story,
            });
            return true;
        }

        /// <summary>Where this NPC's voice comes from.</summary>
        public Transform SpeechSource => _speechAnchor != null ? _speechAnchor : transform;

        // --- Theft ---

        // Every NPC with a witness profile that sees the theft right now chases the thief (non-combat).
        private void HandleTheftCommitted(TheftCommittedData data)
        {
            // A pickpocketed mark never notices its own loss (spec-pickpocket-core: no delayed discovery); only
            // bystanders react, like an item theft.
            if (data.kind == TheftKind.Pickpocket &&
                (data.ownerObject != null ? data.ownerObject == transform
                    : data.owner != null && _persistentID != null && data.owner == _persistentID.Entity)) return;
            if (!PolicesTheftNow) return; // cheap guards before the thief lookup
            FactionMember thief = data.thief != null ? data.thief.GetComponentInParent<FactionMember>() : null;
            if (!WouldWitnessTheft(thief)) return;

            if (_state == EntityState.Pursuing)
            {
                // Already chasing: follow the newest incident and restart the give-up timers.
                TheftsWitnessed++;
                StartPursuitTimers(thief, data, _pursuitArea);
                GameLog.Info(TAG, $"{gameObject.name} saw theft #{data.theftId} — still chasing");
                return;
            }
            TransitionToPursuing(thief, data);
        }

        /// <summary>
        /// True when this brain would witness a theft by <paramref name="thief"/> right now: a state that polices thefts,
        /// not incapacitated / unconscious, an active witness perception, a live non-hostile thief, and
        /// <see cref="EntityPerception.CanSeeTheft"/>. Shared by the theft channel and the player's witness eye.
        /// </summary>
        public bool WouldWitnessTheft(FactionMember thief)
        {
            if (!PolicesTheftNow) return false;
            if (!IsLive(thief)) return false;
            // Hostiles don't police theft (their own hostile behaviour already applies).
            if (_selfFactionMember.Faction != null && thief.Faction != null &&
                PlayerRelationship.IsHostileTo(_selfFactionMember.Faction, thief.Faction)) return false;
            return _perception.CanSeeTheft(thief);
        }

        // State-only part of WouldWitnessTheft (no thief needed). _started: a brain whose setup failed stays out (its
        // OnEnable still adds it to _active).
        private bool PolicesTheftNow
        {
            get
            {
                if (!_started || _entityHealth == null || _selfFactionMember == null) return false;
                if (_state != EntityState.Idle && _state != EntityState.Patrolling && _state != EntityState.Suspicious &&
                    _state != EntityState.Watching && _state != EntityState.Pursuing &&
                    _state != EntityState.KeepingWatch && !IsInvestigating) return false;
                if (_stance != null && _stance.IsIncapacitated) return false; // staggered / knocked down: misses the theft
                if (_entityHealth.IsUnconscious) return false;
                return PerceptionActive && _perception.CanWitness;
            }
        }

        /// <summary>True when any enabled brain would witness a theft by <paramref name="thief"/> right now (the
        /// player's witness eye, spec-pickpocket-core).</summary>
        public static bool AnyWitnessSees(FactionMember thief)
        {
            if (!IsLive(thief)) return false;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] != null && _active[i].WouldWitnessTheft(thief)) return true;
            return false;
        }

        // --- Murder witness (spec-faction-5-witnessed-murder-and-fine) ---

        /// <summary>
        /// True when this brain sees <paramref name="killer"/> murder <paramref name="victim"/> right now: not the victim,
        /// set up, alive, conscious, not staggered / knocked down, an active witness perception (awake) and the theft sight
        /// geometry (<see cref="EntityPerception.CanSeeTheft"/>). Unlike a theft, any state counts, combat included.
        /// </summary>
        public bool WouldWitnessMurder(FactionMember killer, EntityHealth victim)
        {
            if (!_started || _entityHealth == null || _selfFactionMember == null) return false;
            if (_entityHealth == victim || _entityHealth.IsDead || _entityHealth.IsUnconscious) return false;
            if (_stance != null && _stance.IsIncapacitated) return false;
            if (!IsLive(killer)) return false;
            return PerceptionActive && _perception.CanWitness && _perception.CanSeeTheft(killer);
        }

        /// <summary>
        /// Adds to <paramref name="into"/> the factions (combat + service) of every enabled brain that witnesses the murder
        /// (<see cref="WouldWitnessMurder"/>). Returns the number of witnesses.
        /// </summary>
        public static int CollectMurderWitnessFactions(FactionMember killer, EntityHealth victim, HashSet<FactionSO> into)
        {
            int witnesses = 0;
            if (into == null) return 0;
            for (int i = 0; i < _active.Count; i++)
            {
                EntityBrain brain = _active[i];
                if (brain == null || !brain.WouldWitnessMurder(killer, victim)) continue;
                witnesses++;
                if (brain._selfFactionMember.Faction != null) into.Add(brain._selfFactionMember.Faction);
                if (brain._persistentID != null && brain._persistentID.Entity is NPCEntity npc && npc.ServiceFaction != null)
                    into.Add(npc.ServiceFaction);
                GameLog.Info(TAG, $"{brain.gameObject.name} witnessed the murder of {(victim != null ? victim.name : "?")}");
            }
            return witnesses;
        }

        private void StartPursuitTimers(FactionMember thief, TheftCommittedData data, RestrictedArea area)
        {
            _currentTarget = thief;
            _pursuitArea = area;
            _pursuitTheftId = data.theftId;
            if (data.kind != TheftKind.Trespass && !_pursuitTheftIds.Contains(data.theftId)) _pursuitTheftIds.Add(data.theftId);
            if ((data.kind == TheftKind.Item || data.kind == TheftKind.Container) &&
                data.owner != null && _persistentID != null &&
                data.owner == _persistentID.Entity)
                _pursuitOwnGoods = true;
            _pursuitKind = data.kind;
            _pursuitElapsed = 0f;
            _pursuitNoSightTimer = 0f;
            _pursuitLosTimer = 0f;
            _pursuitHasLos = true;
            _pursuitLastSeen = thief.Transform.position;
        }

        private void TransitionToPursuing(FactionMember thief, TheftCommittedData data, RestrictedArea area = null)
        {
            _state = EntityState.Pursuing;
            _perception.ResetPerception();
            _pursuitTheftIds.Clear(); // a new chase: only the thefts adopted from now on
            _pursuitOwnGoods = false;
            _confrontReturnOffered = false;
            _confrontThief = null;
            StartPursuitTimers(thief, data, area);
            _agent.isStopped = false;
            _agent.speed = _persistentID.Entity.EngageSpeed;
            _agent.stoppingDistance = StealthConfig.theftCatchDistance * 0.8f;
            _agent.SetDestination(Ladder.ChasePoint(thief.Transform, transform, _ladders));
            // No SetCombatState: chasing a thief is not combat (dialogue stays possible).

            WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
            bool trespass = data.kind == TheftKind.Trespass;
            if (!trespass) TheftsWitnessed++;
            RaiseAlertBark(trespass ? BarkKind.TrespassAlert : BarkKind.TheftAlert,
                profile == null ? null : trespass ? profile.TrespassAlertBarks : profile.TheftAlertBarks);

            GameLog.Info(TAG, trespass
                ? $"{gameObject.name} chases the trespasser (incident #{data.theftId})"
                : $"{gameObject.name} saw theft #{data.theftId} — chasing (#{TheftsWitnessed})");
        }

        // Theft and trespass lines. No line = silent.
        private void RaiseAlertBark(BarkKind kind, BarkSetSO shared) =>
            RaiseBark(kind, shared, StealthConfig.theftBubbleDuration, StealthConfig.theftAlertBubblePriority);

        // --- Pickpocketing (spec-pickpocket-core) ---

        /// <summary>
        /// The mark's state for a pickpocket attempt: Asleep in its bed, Standing / Walking while Idle or Patrolling
        /// (agent speed above <paramref name="walkingSpeed"/>), Alert otherwise (reacting to something, glaring after a catch,
        /// incapacitated, down or dead). Suspicion is the caller's check (<see cref="EntityPerception.IsSuspicious"/>).
        /// </summary>
        public PickpocketMarkState GetPickpocketMarkState(float walkingSpeed)
        {
            if (!_started || !isActiveAndEnabled || _state == EntityState.Dead) return PickpocketMarkState.Alert;
            if (_entityHealth.IsDead || _entityHealth.IsUnconscious) return PickpocketMarkState.Alert;
            if (_stance != null && _stance.IsIncapacitated) return PickpocketMarkState.Alert;
            if (_state == EntityState.Sleeping) return PickpocketMarkState.Asleep;
            if (_state != EntityState.Idle && _state != EntityState.Patrolling) return PickpocketMarkState.Alert;
            if (_pickpocketGlareTarget != null && Time.time < _pickpocketGlareUntil) return PickpocketMarkState.Alert;
            float speed = _agent != null && _agent.isActiveAndEnabled ? _agent.velocity.magnitude : 0f;
            return speed > walkingSpeed ? PickpocketMarkState.Walking : PickpocketMarkState.Standing;
        }

        /// <summary>True when this NPC's own theft sight covers <paramref name="thief"/> right now (pickpocket gate and the
        /// mid-attempt catch). No witness perception → false.</summary>
        public bool SeesTheftBy(FactionMember thief) =>
            PerceptionActive && _perception.CanWitness && IsLive(thief) && _perception.CanSeeTheft(thief);

        /// <summary>
        /// The player was caught pickpocketing this NPC (nothing taken). Friendly through its own override (Fabien): a warning
        /// bark, nothing recorded; Friendly from standing doesn't count.
        /// Otherwise the catch is recorded; a sleeper wakes (<see cref="WakeByPlayer"/>), an awake mark scolds and glares.
        /// A catch while an earlier one is still inside <see cref="PickpocketConfigSO.repeatWindowHours"/> starts a brawl
        /// when this NPC can fight. Runtime only, like <see cref="TheftsWitnessed"/>.
        /// </summary>
        public void HandlePickpocketCaught(FactionMember thief, PickpocketConfigSO config)
        {
            if (!IsLive(thief) || _state == EntityState.Dead || _entityHealth.IsDead || _entityHealth.IsUnconscious) return;
            bool asleep = _state == EntityState.Sleeping;
            // A caught sleeper gets up (no trespass response here: the catch decides the reaction) and then reacts awake.
            if (asleep)
            {
                ExitSleepPose(true);
                StartWaitingForQuiet();
                _currentTarget = null;
                if (_perception != null) _perception.ResetPerception();
                ResumeNonCombat();
            }
            // Only a personal friend lets it go (spec-faction-7): Friendly from the player's standing (a fellow member)
            // reacts like anyone else.
            if (PlayerRelationship.IsFriendlyByOverride(_selfFactionMember))
            {
                CombatConfigSO combat = _entityHealth.CombatConfig;
                if (combat != null) RaiseRelationshipBark(BarkKind.FriendlyWarn, combat.friendlyWarnBarks);
                StartPickpocketGlare(thief, config);
                GameLog.Info(TAG, $"{gameObject.name} (friendly) caught the player pickpocketing — let off");
                return;
            }

            GameClock clock = GameClock.Active;
            bool hasClock = clock != null;
            double now = hasClock ? clock.Now : 0d;
            float window = config != null ? config.repeatWindowHours : 0f;
            int active = RestrictedAreaRules.ActiveWarnings(_pickpocketCatches, hasClock, now, _lastPickpocketCatchAt, window);
            bool repeat = RestrictedAreaRules.ShouldFight(active, PICKPOCKET_CATCHES_BEFORE_FIGHT);
            _pickpocketCatches = active + 1;
            _lastPickpocketCatchAt = now;

            if (repeat && StartBrawl(thief))
            {
                RaisePickpocketScold(config);
                GameLog.Info(TAG, $"{gameObject.name} caught the player pickpocketing again — brawl");
                return;
            }
            RaisePickpocketScold(config);
            StartPickpocketGlare(thief, config);
            GameLog.Info(TAG, $"{gameObject.name} caught the player pickpocketing (catch {_pickpocketCatches})");
        }

        private void RaisePickpocketScold(PickpocketConfigSO config)
        {
            WitnessProfileSO profile = _persistentID != null && _persistentID.Entity != null
                ? _persistentID.Entity.WitnessProfile : null;
            float duration = config != null ? config.scoldBubbleDuration : StealthConfig.theftBubbleDuration;
            int priority = StealthConfig.theftAlertBubblePriority;
            if (!RaiseBark(BarkKind.PickpocketScold, profile != null ? profile.PickpocketScoldBarks : null, duration, priority))
                RaiseSpeech(null, SpokenLine.Unvoiced(DEFAULT_SCOLD_LINE), duration, priority);
        }

        private void StartPickpocketGlare(FactionMember thief, PickpocketConfigSO config)
        {
            _pickpocketGlareTarget = thief;
            _pickpocketGlareUntil = Time.time + (config != null ? config.scoldBubbleDuration : StealthConfig.theftBubbleDuration);
        }

        /// <summary>This NPC is the one the player talks to (or trades with) right now.</summary>
        private bool IsSpeakerInDialogue => DialogueStage.IsStaged && DialogueStage.Speaker == SpeechSource;

        // Every state talks (toll, scold, pursuit held by the talk): the gesture of the line on screen follows from here.
        private void PushSpeaking()
        {
            if (_animationDriver == null) return;
            bool speaking = IsSpeakerInDialogue;
            Vector3 toPlayer = Vector3.zero;
            FactionMember player = speaking ? TargetRegistry.Player : null;
            if (player != null) toPlayer = player.Transform.position - transform.position;
            toPlayer.y = 0f;
            _animationDriver.SetSpeaking(speaking, toPlayer);
        }

        // Idle / Patrolling while the player talks to it (spec-dialogue-staging-camera-and-facing): stand and turn to the
        // player; the route, the wait at a waypoint or the spot resumes afterwards. A detection ends it at once. True while
        // talking (the routine handler is skipped).
        private bool TickConversation()
        {
            bool talking = IsSpeakerInDialogue;
            if (!talking && !_conversing) return false;
            bool agentLive = _agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh;
            // Release the agent first, as the glare does: the routine, or a state a detection switches to, starts moving.
            if (agentLive) _agent.isStopped = false;
            _conversing = false;
            if (!talking) return false;
            if (TryDetectFromNonCombat()) return true; // the detection handled this tick
            _conversing = true;
            if (agentLive) _agent.isStopped = true;
            FaceConversationPartner();
            return true;
        }

        private void FaceConversationPartner()
        {
            FactionMember player = TargetRegistry.Player;
            if (player == null || _seatedIn != null) return; // a sitter talks from its seat
            DialogueStagingConfigSO config = DialogueStage.Config;
            TurnToTarget(player, false, config != null ? config.npcTurnSpeed : _persistentID.Entity.WarningTurnSpeed);
        }

        // Idle / Patrolling after a pickpocket catch: stand and face the thief until the glare ends. A detection (hostile,
        // witness) ends it at once. True while glaring (the routine handler is skipped).
        private bool TickPickpocketGlare()
        {
            if (_pickpocketGlareTarget == null) return false;
            bool agentLive = _agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh;
            // Release the agent first: whatever runs next (the routine, or a state a detection switches to) starts moving.
            if (agentLive) _agent.isStopped = false;
            if (Time.time >= _pickpocketGlareUntil || !IsLive(_pickpocketGlareTarget))
            {
                _pickpocketGlareTarget = null;
                return false;
            }
            if (TryDetectFromNonCombat())
            {
                _pickpocketGlareTarget = null;
                return true; // the detection handled this tick
            }
            if (agentLive) _agent.isStopped = true;
            TurnToTarget(_pickpocketGlareTarget, true, _persistentID.Entity.WarningTurnSpeed);
            return true;
        }

        private void HandlePursuing()
        {
            if (!IsLive(_currentTarget)) { EndPursuit("thief lost"); return; }
            // A knocked-out thief can't be scolded (no dialogue while down) — the chase ends.
            if (_currentTarget.Damageable.IsUnconscious) { EndPursuit("thief knocked out"); return; }
            if (TheftPursuitRegistry.IsClaimed(_pursuitTheftId)) { EndPursuit("another witness caught the thief"); return; }

            // A hostile (non-stealth, radius scan) showing up takes over: normal warning / engage reaction.
            FactionMember thief = _currentTarget;
            if (TryAcquireTargetThrottled())
            {
                GameLog.Info(TAG, $"{gameObject.name} stops chasing the thief — hostile {_currentTarget.Transform.name} spotted");
                _perception.ResetPerception();
                RespondToDetectedTarget();
                return;
            }
            _currentTarget = thief; // TryAcquireTarget clears it when nothing is found

            // Trespass chase: the player left the area (or it stopped being restricted) — let them go.
            if (_pursuitKind == TheftKind.Trespass && _pursuitArea != null)
            {
                Vector3 trespasserPos = _currentTarget.Transform.position;
                bool restricted = _pursuitArea.IsRestrictedNow;
                bool inside = _pursuitArea.Contains(trespasserPos);
                // Crossed into another restricted area this owner also owns: keep chasing under that area.
                if ((!restricted || !inside) && RestrictedArea.TryFindTrespassedArea(trespasserPos,
                        _persistentID.Entity as NPCEntity, _selfFactionMember.Faction, out RestrictedArea next))
                {
                    _pursuitArea = next;
                    restricted = inside = true;
                }
                if (TheftDetection.ShouldStopTrespassChase(true, true, restricted, inside))
                {
                    WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
                    RaiseAlertBark(BarkKind.TrespassFled, profile != null ? profile.TrespassFledBarks : null);
                    EndPursuit(inside
                        ? $"{_pursuitArea.DebugName} is no longer restricted"
                        : $"trespasser left {_pursuitArea.DebugName}");
                    return;
                }
            }

            // It noticed the theft or trespass while the player talks to it: no catch can happen before the talk closes, so it
            // stands and faces the player (timers held) instead of running around its own conversation.
            bool agentLive = _agent.isActiveAndEnabled && _agent.isOnNavMesh;
            if (IsSpeakerInDialogue)
            {
                if (agentLive) _agent.isStopped = true;
                FaceConversationPartner();
                return;
            }
            if (agentLive && _agent.isStopped) _agent.isStopped = false;

            StealthConfigSO config = StealthConfig;
            float dt = Time.deltaTime;
            Vector3 targetPos = _currentTarget.Transform.position;

            _pursuitLosTimer -= dt;
            if (_pursuitLosTimer <= 0f)
            {
                _pursuitLosTimer = config.losCheckInterval;
                _pursuitHasLos = _perception.HasLineOfSightTo(_perception.GetVisibilityPoint(_currentTarget));
            }
            // Heard counts like seen (perception holding the thief in trespass / hostile mode — a theft outside an owned
            // area is witness mode, which never hears): the pursuer follows the noise, e.g. down into a cellar it can't
            // see through the floor. Standing still without the catch (unreachable spot, floor above, ledge) runs the timer.
            bool heard = _perception.Target == _currentTarget && _perception.CanHearTarget;
            bool sensed = _pursuitHasLos || heard;
            if (sensed) _pursuitLastSeen = targetPos;
            _pursuitNoSightTimer = TheftDetection.NextNoSightTime(_pursuitNoSightTimer, dt, sensed, IsWalkingToPursuitSpot());
            _pursuitElapsed += dt;

            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (TheftDetection.ShouldGiveUp(_pursuitNoSightTimer, config.theftChaseLoseSightTime, distance,
                    config.theftChaseMaxDistance, _pursuitElapsed, config.theftChaseMaxDuration))
            {
                EndPursuit("thief escaped");
                return;
            }

            // Same level and in sight: a guard on the floor above (flat distance ≈ 0) or behind a wall walks round instead.
            if (TheftDetection.CanCatch(distance, config.theftCatchDistance, targetPos.y - transform.position.y,
                    config.theftCatchMaxHeight, _pursuitHasLos, CursorManager.IsLocked) &&
                TheftPursuitRegistry.TryClaim(_pursuitTheftId))
            {
                TransitionToConfronting();
                return;
            }

            // Unchanged last spot: no re-request every frame (a re-queued path would keep pathPending true).
            Vector3 destination = sensed ? Ladder.ChasePoint(_currentTarget.Transform, transform, _ladders) : Ladder.ChasePoint(_pursuitLastSeen, transform, _ladders);
            if (sensed || (_agent.destination - destination).sqrMagnitude > 0.01f) _agent.SetDestination(destination);
        }

        // Making headway on the chase: a path being computed, or more than half a metre past the stopping distance left
        // and actually moving (a blocked agent, an Infinity remaining distance or the end of a partial path don't count).
        private bool IsWalkingToPursuitSpot() =>
            _agent.isOnNavMesh && (_agent.pathPending ||
                                   (_agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance + 0.5f &&
                                    _agent.velocity.sqrMagnitude > PURSUIT_MIN_SPEED * PURSUIT_MIN_SPEED));

        private void TransitionToConfronting()
        {
            _state = EntityState.Confronting;
            _agent.isStopped = true;
            _confrontTimer = 0f;
            _confrontOpened = false;

            WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
            Entity self = _persistentID.Entity;
            BarkSetSO set;
            if (_pursuitKind == TheftKind.Trespass)
                set = NPCEntity.ResolveBarks(self, BarkKind.TrespassScold, profile != null ? profile.TrespassScoldBarks : null);
            else
            {
                set = _pursuitKind == TheftKind.Item || _pursuitKind == TheftKind.Pickpocket
                    ? NPCEntity.ResolveBarks(self, BarkKind.ItemTheftScold, profile != null ? profile.ItemTheftScoldBarks : null)
                    : null;
                if (set == null)
                    set = NPCEntity.ResolveBarks(self, BarkKind.TheftScold, profile != null ? profile.TheftScoldBarks : null);
            }
            SpokenLine line = set != null ? set.GetRandomLine(ref _lastScoldBarkIndex) : default;
            if (!line.HasText)
            {
                if (!_warnedMissingScold)
                {
                    _warnedMissingScold = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: no theft scold line on the witness profile — using the default line");
                }
                line = SpokenLine.Unvoiced(DEFAULT_SCOLD_LINE);
            }

            // Grace from the catch on: no other owner re-detects during the scold (held while it is open, restarted when
            // it closes). Before the channel check, so a misconfigured owner can't loop chase → catch forever.
            if (_pursuitArea != null) _pursuitArea.StartGrace(StealthConfig.trespassGraceDuration);

            if (_onDialogueRequested == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: _onDialogueRequested not assigned — cannot confront the thief");
                EndPursuit("no dialogue channel");
                return;
            }

            GameLog.Info(TAG, $"{gameObject.name} caught the thief (theft #{_pursuitTheftId}) — confronting");
            _confrontReturnOffered = false;
            _confrontResolved = false;
            _confrontRefused = false;
            if (TryOfferReturn(line)) return;
            _onDialogueRequested.Raise(new NPCDialogueRequestData
            {
                npcName = _persistentID.Entity.entityName,
                forcedLine = line,
                npcEntity = self as NPCEntity,
                speaker = SpeechSource,
            });
        }

        // Stands facing the thief while the scold dialogue is open; resumes once it closes (cursor locked again),
        // or after theftConfrontOpenTimeout if it never opened (e.g. another dialogue was already open).
        private void HandleConfronting()
        {
            if (!IsLive(_currentTarget)) { EndPursuit("thief lost"); return; }
            if (!_confrontOpened && _currentTarget.Damageable.IsUnconscious) { EndPursuit("thief knocked out"); return; }
            TurnToTarget(_currentTarget, false, StealthConfig.witnessTurnSpeed);
            _confrontTimer += Time.deltaTime;
            if (_pursuitArea != null) _pursuitArea.HoldGrace(StealthConfig.trespassGraceDuration);
            if (!CursorManager.IsLocked)
            {
                // The scold really opened: it counts as one warning of the area (next sighting here = fight). Not when the
                // area already warned enough (a passive owner that can't brawl must not keep the warnings from expiring).
                if (!_confrontOpened && _pursuitArea != null &&
                    !_pursuitArea.ShouldFightTrespasser(StealthConfig.trespassWarningExpiryHours))
                    _pursuitArea.RecordWarning(StealthConfig.trespassWarningExpiryHours);
                _confrontOpened = true;
            }
            else if (_confrontOpened || _confrontTimer >= StealthConfig.theftConfrontOpenTimeout)
            {
                if (_pursuitArea != null) _pursuitArea.StartGrace(StealthConfig.trespassGraceDuration);
                // Return offered and the dialogue closed without the goods coming back = refusal (Escape included).
                if (_confrontReturnOffered && _confrontOpened && !_confrontResolved)
                {
                    RefuseReturn();
                    return;
                }
                if (ShouldKeepWatch()) { TransitionToKeepingWatch(); return; }
                EndPursuit("scolded the thief");
            }
        }

        /// <summary>True while chasing or scolding a thief / trespasser (Pursuing, Confronting).</summary>
        public bool IsChasingThief => _state == EntityState.Pursuing || _state == EntityState.Confronting;

        // A chase over this NPC's own goods (an item / container theft) ended, by any exit: EndPursuit (scolded, gave up,
        // claimed by another), the refused-return brawl, or the Update check (hit, knockout, hostile takeover). It saw who
        // did it, so a later "someone went through my things" opener would ring false.
        private void SpendWitnessedOpeners()
        {
            if (_pursuitOwnGoods && _presence != null) _presence.MarkWitnessedOpenersPlayed();
            _pursuitOwnGoods = false;
        }

        private void EndPursuit(string reason)
        {
            _currentTarget = null;
            _pursuitArea = null;
            _pursuitTheftIds.Clear();
            SpendWitnessedOpeners();
            _confrontReturnOffered = false;
            _confrontThief = null;
            if (_perception != null) _perception.ResetPerception();
            GameLog.Info(TAG, $"{gameObject.name} ends the theft chase — {reason}");
            ResumeNonCombat();
        }

        // --- Keeping watch after a trespass scold (spec-trespass-owner-watch-after-scold) ---

        // The scolded trespasser is still inside the scolded area, the area is restricted apart from the grace, and the
        // grace runs (a 0 s grace would make the first watch tick respond at once: scold after scold).
        private bool ShouldKeepWatch() =>
            _pursuitKind == TheftKind.Trespass && _pursuitArea != null && IsLive(_currentTarget) &&
            !_currentTarget.Damageable.IsUnconscious && _pursuitArea.IsInGrace &&
            _pursuitArea.IsRestrictedIgnoringGrace && _pursuitArea.Contains(_currentTarget.Transform.position);

        // Non-combat: _currentTarget = the trespasser, _pursuitArea = the scolded area; reuses the pursuit sight timers.
        private void TransitionToKeepingWatch()
        {
            _state = EntityState.KeepingWatch;
            _pursuitTheftIds.Clear();
            SpendWitnessedOpeners();
            _confrontReturnOffered = false;
            _confrontThief = null;
            if (_perception != null) _perception.ResetPerception();
            _pursuitNoSightTimer = 0f;
            _pursuitLosTimer = 0f;
            _pursuitHasLos = true;
            _pursuitLastSeen = _currentTarget.Transform.position;
            _watchHolding = false;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.speed = _persistentID.Entity.BaseSpeed;
            _agent.stoppingDistance = StealthConfig.trespassWatchFollowDistance;

            WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
            RaiseAlertBark(BarkKind.TrespassWatch, profile != null ? profile.TrespassWatchBarks : null);
            GameLog.Info(TAG, $"{gameObject.name} keeps watch over {_currentTarget.Transform.name} in {_pursuitArea.DebugName}");
        }

        private void HandleKeepingWatch()
        {
            if (!IsLive(_currentTarget) || _pursuitArea == null) { EndKeepingWatch("trespasser lost"); return; }
            if (_currentTarget.Damageable.IsUnconscious) { EndKeepingWatch("trespasser knocked out"); return; }

            // A hostile (non-stealth, radius scan) showing up takes over: normal warning / engage reaction.
            FactionMember watched = _currentTarget;
            if (TryAcquireTargetThrottled())
            {
                GameLog.Info(TAG, $"{gameObject.name} stops keeping watch — hostile {_currentTarget.Transform.name} spotted");
                _pursuitArea = null;
                _perception.ResetPerception();
                RespondToDetectedTarget();
                return;
            }
            _currentTarget = watched; // TryAcquireTarget clears it when nothing is found

            StealthConfigSO config = StealthConfig;
            Vector3 targetPos = _currentTarget.Transform.position;
            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            bool dialogueOpen = !CursorManager.IsLocked;

            // Own sight check: during the grace the perception isn't in trespass mode (no hearing, no awareness).
            _pursuitLosTimer -= Time.deltaTime;
            if (_pursuitLosTimer <= 0f)
            {
                _pursuitLosTimer = config.losCheckInterval;
                _pursuitHasLos = _perception.HasLineOfSightTo(_perception.GetVisibilityPoint(_currentTarget));
            }
            bool sensed = _pursuitHasLos && distance <= config.theftChaseMaxDistance;
            if (!dialogueOpen)
            {
                if (sensed) _pursuitLastSeen = targetPos;
                _pursuitNoSightTimer = sensed ? 0f : _pursuitNoSightTimer + Time.deltaTime;
            }

            RestrictedArea area = _pursuitArea;
            // A dialogue / menu open mid-watch holds the grace, like the scold: the full grace starts when it closes
            // (no other owner chases the player mid-conversation, no reaction the moment it ends).
            if (dialogueOpen && area.IsInGrace) area.HoldGrace(config.trespassGraceDuration);
            switch (TheftDetection.TrespassWatchStep(area.Contains(targetPos), area.IsRestrictedIgnoringGrace,
                        area.IsInGrace, sensed, _pursuitNoSightTimer, config.theftChaseLoseSightTime, dialogueOpen))
            {
                case TrespassWatchOutcome.Release:
                    EndKeepingWatch(area.IsRestrictedIgnoringGrace
                        ? $"trespasser left {area.DebugName}"
                        : $"{area.DebugName} is no longer restricted");
                    return;
                case TrespassWatchOutcome.Lost:
                    EndKeepingWatch("lost sight of the trespasser");
                    return;
                case TrespassWatchOutcome.GraceOverUnseen:
                    EndKeepingWatch("grace over, trespasser out of sight");
                    return;
                case TrespassWatchOutcome.Respond:
                    GameLog.Info(TAG, $"{gameObject.name}: grace over in {area.DebugName}, trespasser still in sight");
                    _pursuitArea = null;
                    RespondToTrespasser(area); // brawl if warned enough, else alert + chase → scold
                    return;
            }

            // Continue: stand facing them while a dialogue is open or once within the follow distance; else follow.
            float follow = config.trespassWatchFollowDistance;
            if (dialogueOpen ||
                (sensed && distance <= (_watchHolding ? follow + config.trespassWatchResumeMargin : follow)))
            {
                _watchHolding = true;
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                TurnToTarget(_currentTarget, true, config.witnessTurnSpeed);
                return;
            }
            _watchHolding = false;
            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            // Seen: stop at the follow distance. Lost from view: walk right up to the last seen spot to look again, paced
            // by the distance to that spot (not to where the unseen player really is).
            Vector3 destination = sensed ? Ladder.ChasePoint(_currentTarget.Transform, transform, _ladders) : Ladder.ChasePoint(_pursuitLastSeen, transform, _ladders);
            Vector3 toDestination = destination - transform.position;
            toDestination.y = 0f;
            _agent.speed = TheftDetection.ShouldWatchRun(toDestination.magnitude, config.trespassWatchRunDistance)
                ? _persistentID.Entity.EngageSpeed
                : _persistentID.Entity.BaseSpeed;
            _agent.stoppingDistance = sensed ? follow : 0f;
            if (sensed || (_agent.destination - destination).sqrMagnitude > 0.01f) _agent.SetDestination(destination);
            // The path ends short of the follow distance (player on a crate / ledge): still face them. Not while it sets off
            // after them: a turn would start just to be dropped.
            if (sensed && !_agent.pathPending && _agent.remainingDistance <= follow + _persistentID.Entity.WaypointArrivalThreshold
                && _agent.velocity.sqrMagnitude < PURSUIT_MIN_SPEED * PURSUIT_MIN_SPEED)
                TurnToTarget(_currentTarget, true, config.witnessTurnSpeed);
        }

        private void EndKeepingWatch(string reason)
        {
            _currentTarget = null;
            _pursuitArea = null;
            _watchHolding = false;
            if (_perception != null) _perception.ResetPerception();
            GameLog.Info(TAG, $"{gameObject.name} stops keeping watch — {reason}");
            ResumeNonCombat();
        }

        // --- Theft return (spec-theft-return-or-fight) ---

        // The thief still carries goods from the thefts of this chase: the scold line opens the shared give-back / refuse
        // topic instead of a lone line. False = no goods left / not set up → the caller scolds as before.
        private bool TryOfferReturn(SpokenLine scoldLine)
        {
            // Incidents another NPC is already brawling the thief over are its business, not this catcher's.
            _pursuitTheftIds.RemoveAll(StolenGoodsLedger.IsRefused);
            if (_pursuitTheftIds.Count == 0 || !StolenGoodsLedger.HasGoods(_pursuitTheftIds)) return false;
            StealthConfigSO config = StealthConfig;
            if (config.theftReturnDialogue == null || config.theftReturnSignal == null || _presence == null ||
                _onStolenGoodsRequested == null || _onDialogueSignal == null || _inventory == null)
            {
                if (!_warnedReturnSetup)
                {
                    _warnedReturnSetup = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: can't offer the stolen goods back (needs StealthConfigSO theft-return " +
                        "dialogue / signal, an NPCPresence, an InventorySystem, _onStolenGoodsRequested and _onDialogueSignal) — scold only");
                }
                return false;
            }

            int gold = StolenGoodsLedger.Collect(_pursuitTheftIds, _goodsScratch);
            var query = new StolenGoodsRequest(_currentTarget.Transform.gameObject, _goodsScratch, gold, take: false);
            _onStolenGoodsRequested.Raise(query);
            if (!query.HasAny)
            {
                GameLog.Info(TAG, $"{gameObject.name}: the thief no longer carries the stolen goods — scold only");
                return false;
            }
            if (!_presence.RequestForcedTopic(config.theftReturnDialogue, scoldLine)) return false;
            _confrontReturnOffered = true;
            _confrontThief = _currentTarget;
            GameLog.Info(TAG, $"{gameObject.name} asks for the stolen goods back (thefts: {_pursuitTheftIds.Count})");
            return true;
        }

        // Give-back / refuse choice picked in the theft-return topic this NPC opened.
        private void HandleDialogueSignal(DialogueSignalData data)
        {
            // Not gated on Confronting: a hit that starts a fight closes the dialogue (DialogueSystem staging), but a choice
            // picked before it closes still counts.
            if (!_confrontReturnOffered || _confrontResolved || data.signal == null) return;
            if (_persistentID == null || _persistentID.Entity == null || data.npcName != _persistentID.Entity.entityName) return;
            StealthConfigSO config = StealthConfig;
            if (data.signal == config.theftReturnSignal)
            {
                _confrontResolved = true;
                int taken = TakeStolenGoods(_confrontThief, _pursuitTheftIds);
                StolenGoodsLedger.Clear(_pursuitTheftIds);
                GameLog.Info(TAG, $"{gameObject.name} got {taken} stolen unit(s) back");
            }
            else if (data.signal == config.theftRefuseSignal)
            {
                _confrontRefused = true; // the brawl starts when the dialogue closes
                GameLog.Info(TAG, $"{gameObject.name}: the thief refuses to give the goods back");
            }
        }

        // The thief closed the return topic without giving the goods back: armed brawl (the knockout winner recovers them).
        private void RefuseReturn()
        {
            FactionMember thief = _confrontThief != null ? _confrontThief : _currentTarget;
            _scratchIds.Clear();
            _scratchIds.AddRange(_pursuitTheftIds);
            if (IsLive(thief) && thief.Damageable.IsUnconscious)
            {
                // Knocked out mid-dialogue by someone else: no brawl — that knockout winner recovers the goods.
                StolenGoodsLedger.MarkRefused(_scratchIds);
                EndPursuit("thief knocked out during the confrontation");
                return;
            }
            _pursuitArea = null;
            _pursuitTheftIds.Clear();
            SpendWitnessedOpeners();
            _confrontReturnOffered = false;
            if (_perception != null) _perception.ResetPerception();
            if (StartBrawl(thief)) // armed: no fists request
            {
                StolenGoodsLedger.MarkRefused(_scratchIds);
                _refusedTheftIds.AddRange(_scratchIds);
                GameLog.Info(TAG, $"{gameObject.name}: goods refused{(_confrontRefused ? "" : " (dialogue closed)")} — fighting the thief");
                return;
            }
            StolenGoodsLedger.Clear(_scratchIds);
            EndPursuit("goods refused, but it can't fight the thief");
        }

        private readonly List<int> _scratchIds = new List<int>();

        // Leaving combat: a refusal brawl the player won or fled ends the matter (they keep the goods); a player lying
        // knocked out leaves the refused goods for the knockout winner's loot.
        // A trespass escalation fight ended: the player lying knocked out = punished, the area starts over with a warning.
        // Won / fled → the warnings stay (next sighting fights again).
        private void EndTrespassFight()
        {
            if (_trespassFightArea == null) return;
            FactionMember player = TargetRegistry.Player;
            if (IsLive(player) && player.Damageable.IsUnconscious) _trespassFightArea.ClearWarnings();
            _trespassFightArea = null;
        }

        private void EndRefusalBrawl()
        {
            if (_refusedTheftIds.Count == 0) return;
            FactionMember player = TargetRegistry.Player;
            bool playerDown = IsLive(player) && player.Damageable.IsUnconscious;
            if (!playerDown) StolenGoodsLedger.Clear(_refusedTheftIds);
            _refusedTheftIds.Clear();
        }

        // Knockout loot: the stolen goods the player refused to give back (and still carries) go to this NPC.
        private void RecoverRefusedGoods()
        {
            if (!StolenGoodsLedger.HasRefused || _onStolenGoodsRequested == null || _inventory == null) return;
            StolenGoodsLedger.CopyRefused(_recoverIds);
            int taken = TakeStolenGoods(_lootVictim, _recoverIds);
            StolenGoodsLedger.Clear(_recoverIds);
            GameLog.Info(TAG, $"{gameObject.name} recovered {taken} refused stolen unit(s) from the knocked-out player");
        }

        private readonly List<GameObject> _returnOwners = new List<GameObject>();
        private readonly List<int> _keptIds = new List<int>();
        private readonly List<int> _ownerIds = new List<int>();
        private readonly List<int> _recoverIds = new List<int>();

        // Goods with a return target (pickpocketing: the robbed NPC) go back to it, quest items to the container they were
        // stolen from; the rest stay with this NPC.
        private int TakeStolenGoods(FactionMember thief, List<int> theftIds)
        {
            int moved = ReturnQuestItems(thief, theftIds);
            StolenGoodsLedger.SplitByReturnTarget(theftIds, _returnOwners, _keptIds);
            for (int o = 0; o < _returnOwners.Count; o++)
            {
                GameObject owner = _returnOwners[o];
                StolenGoodsLedger.IdsReturningTo(theftIds, owner, _ownerIds);
                int ownerGold = StolenGoodsLedger.Collect(_ownerIds, _goodsScratch);
                moved += TakeGoods(thief, _goodsScratch, ownerGold, owner.GetComponent<InventorySystem>(),
                    owner.GetComponent<GoldSystem>());
                GameLog.Info(TAG, $"{gameObject.name} returns the goods of {_ownerIds.Count} theft(s) to {owner.name}");
            }
            int gold = StolenGoodsLedger.Collect(_keptIds, _goodsScratch);
            return moved + TakeGoods(thief, _goodsScratch, gold, _inventory, null);
        }

        // In the catcher's bag a quest item could only be had back by robbing the catcher: the quest would be stuck. With its
        // container gone, better in the thief's bag than in nobody's reach.
        private int ReturnQuestItems(FactionMember thief, List<int> theftIds)
        {
            int moved = 0;
            for (int i = 0; i < theftIds.Count; i++)
            {
                if (!StolenGoodsLedger.TakeOutQuestItems(theftIds[i], _goodsScratch, out InventorySystem container)) continue;
                if (container == null)
                {
                    GameLog.Warn(TAG, $"{gameObject.name}: the container of a stolen quest item is gone — the player keeps {_goodsScratch.Count} item(s)");
                    continue;
                }
                int returned = TakeGoods(thief, _goodsScratch, 0, container, null);
                moved += returned;
                GameLog.Info(TAG, $"{gameObject.name} puts {returned} stolen quest item(s) back in {container.name}");
            }
            return moved;
        }

        // Asks the thief's inventory / gold holder to give up these goods, then stores what came back in
        // <paramref name="toInventory"/>; gold goes to <paramref name="toPurse"/>, else into the inventory as
        // CombatConfigSO.knockoutLootGold coins. Returns the units moved (gold counted per coin).
        private int TakeGoods(FactionMember thief, List<StolenItemCount> items, int gold, InventorySystem toInventory,
            GoldSystem toPurse)
        {
            if (!IsLive(thief) || _onStolenGoodsRequested == null) return 0;
            if (toInventory == null && toPurse == null) return 0;
            if (toInventory == null) items.Clear(); // nowhere to put items: leave them with the thief
            if (items.Count == 0 && gold <= 0) return 0;
            var request = new StolenGoodsRequest(thief.Transform.gameObject, items, gold, take: true);
            _onStolenGoodsRequested.Raise(request);
            int moved = 0;
            for (int i = 0; i < request.Items.Count; i++)
            {
                int n = request.ItemResult(i);
                if (n > 0) moved += toInventory.AddItems(request.Items[i].item, n);
            }
            if (request.GoldResult > 0)
            {
                if (toPurse != null)
                {
                    toPurse.Add(request.GoldResult);
                    moved += request.GoldResult;
                }
                else
                {
                    ItemSO coin = _entityHealth != null && _entityHealth.CombatConfig != null ? _entityHealth.CombatConfig.knockoutLootGold : null;
                    if (coin != null && toInventory != null) moved += toInventory.AddItems(coin, request.GoldResult);
                    else GameLog.Warn(TAG, $"{gameObject.name}: {request.GoldResult} stolen gold taken but no CombatConfigSO.knockoutLootGold — coins lost");
                }
            }
            return moved;
        }

        private void HandleDead()
        {
            // No-op: death animation and ragdoll handled by the AIAnimationDriver.
        }

        // --- Knockout loot (spec-knockout-gold-looting) ---

        // The target just went down from this NPC's own blow and it is the player: rob the body instead of leaving.
        private bool TryStartLooting()
        {
            FactionMember victim = _meleeAttacker != null ? _meleeAttacker.TakeKnockedOutVictim() : null;
            if (victim == null || victim != _currentTarget || !victim.IsPlayer || !IsLyingUnconscious(victim)) return false;

            // A Friendly NPC never robs the player it just knocked out: it is disappointed and goes back to its routine.
            if (PlayerRelationship.Of(_selfFactionMember) == RelationshipTier.Friendly)
            {
                CombatConfigSO friendlyConfig = _entityHealth.CombatConfig;
                RaiseRelationshipBark(BarkKind.FriendlyDisappointed,
                    friendlyConfig != null ? friendlyConfig.friendlyDisappointedBarks : null);
                GameLog.Info(TAG, $"{gameObject.name} (friendly) knocked the player out — disappointed, not looting");
                StolenGoodsLedger.ClearRefused(); // nobody recovers them
                DisengageFromCombat(); // handled here: the caller would log a misleading "target lost" warning
                return true;
            }

            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null || config.knockoutLootGold == null || _inventory == null || _onGoldTheftRequested == null)
            {
                if (!_warnedLootSetup)
                {
                    _warnedLootSetup = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: knocked the player out but can't loot (needs CombatConfigSO.knockoutLootGold, an InventorySystem and _onGoldTheftRequested)");
                }
                StolenGoodsLedger.ClearRefused(); // nobody recovers them
                return false;
            }

            _animationDriver?.SetWarning(false);
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            SetCombatState(false); // also drops the brawl aggro target
            if (_perception != null) _perception.ResetPerception();
            _state = EntityState.Looting;
            _lootVictim = victim;
            _currentTarget = victim;
            _lootArrived = false;
            _lootResolved = false;
            _lootClipStarted = false;
            _lootTimer = 0f;
            _lootWait = 0f;
            _agent.stoppingDistance = config.knockoutLootReachDistance * 0.8f;
            _agent.speed = _persistentID.Entity.BaseSpeed;
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.SetDestination(victim.Transform.position); // the body doesn't move: one path is enough
            }
            RaiseLootBark(BarkKind.KnockoutTaunt, config.knockoutLootTauntBarks);
            GameLog.Info(TAG, $"{gameObject.name} knocked out {victim.Transform.name} — going to loot the body");
            return true;
        }

        // Unconscious and not yet getting up (a victim without IKnockoutRecovery counts as lying until it wakes).
        private static bool IsLyingUnconscious(FactionMember victim) =>
            IsLive(victim) && victim.Damageable.IsUnconscious &&
            !(victim.Damageable is IKnockoutRecovery recovery && recovery.IsGettingUp);

        // Seconds to wait for the animator to enter PickUp (e.g. an attack clip still blending out) before timing anyway.
        private const float LOOT_CLIP_START_TIMEOUT = 1.5f;
        // A partial path that ends this close (× reach) to the body still counts as arrived.
        private const float LOOT_PARTIAL_PATH_REACH_FACTOR = 2f;

        // Walk to the body → pickup clip → grab at knockoutLootGrabTime into the clip (if still lying) → routine at its end.
        private void HandleLooting()
        {
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null) { EndLooting("no combat config"); return; }

            // A hostile showing up (e.g. a wolf on the downed player) takes over, like Watching / Pursuing.
            if (TryAcquireTargetThrottled())
            {
                GameLog.Info(TAG, $"{gameObject.name} stops looting — hostile {_currentTarget.Transform.name} spotted");
                StopLooting();
                RespondToDetectedTarget();
                return;
            }
            _currentTarget = _lootVictim; // TryAcquireTarget clears it when nothing is found

            if (!_lootResolved && !IsLyingUnconscious(_lootVictim))
            {
                EndLooting("the player got up before the grab"); // also blends a started clip out
                return;
            }

            if (!_lootArrived)
            {
                if (!TryArriveAtBody(config)) return;
                _lootArrived = true;
                if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
                {
                    _agent.isStopped = true;
                    _agent.velocity = Vector3.zero;
                }
                _animationDriver?.TriggerPickUp();
            }

            if (!_lootResolved) FacePoint(_lootVictim.Transform.position, _persistentID.Entity.WarningTurnSpeed);

            // Time from the clip's actual start, so the grab lines up with the bend-down.
            if (!_lootClipStarted)
            {
                _lootWait += Time.deltaTime;
                if (_animationDriver == null || _animationDriver.IsPickingUp || _lootWait >= LOOT_CLIP_START_TIMEOUT)
                    _lootClipStarted = true;
                else return;
            }

            _lootTimer += Time.deltaTime;
            if (!_lootResolved && _lootTimer >= config.knockoutLootGrabTime)
            {
                _lootResolved = true;
                StealGold(config);
                RecoverRefusedGoods(); // + the stolen goods the player refused to give back (after the usual cut)
            }
            // Never walk off mid-conversation (the player may be up and talking to the robber by now).
            if (_lootTimer >= Mathf.Max(config.knockoutLootClipDuration, config.knockoutLootGrabTime) && CursorManager.IsLocked)
                EndLooting("done");
        }

        // Within reach of the body, or at the end of a partial path close to it. False = keep walking (or gave up).
        private bool TryArriveAtBody(CombatConfigSO config)
        {
            Vector3 toBody = _lootVictim.Transform.position - transform.position;
            toBody.y = 0f;
            float distance = toBody.magnitude;
            if (distance <= config.knockoutLootReachDistance) return true;
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh || _agent.pathPending) return false;
            if (_agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                EndLooting("the body is unreachable");
                return false;
            }
            if (_agent.pathStatus == NavMeshPathStatus.PathPartial && _agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
            {
                if (distance <= config.knockoutLootReachDistance * LOOT_PARTIAL_PATH_REACH_FACTOR) return true;
                EndLooting("the body is unreachable");
            }
            return false;
        }

        private void StealGold(CombatConfigSO config)
        {
            float min = Mathf.Min(config.knockoutLootFractionMin, config.knockoutLootFractionMax);
            float max = Mathf.Max(config.knockoutLootFractionMin, config.knockoutLootFractionMax);
            var request = new GoldTheftRequest(_lootVictim.Transform.gameObject, config.knockoutLootBaseGold, Random.Range(min, max));
            _onGoldTheftRequested.Raise(request);
            if (!request.Handled)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: gold theft not handled — is the player's GoldSystem listening to OnGoldTheftRequested?");
                return;
            }

            // GoldItemSO.GoldValue = 1: one unit per coin. NPC inventories have no capacity limit.
            if (request.Taken > 0) _inventory.AddItems(config.knockoutLootGold, request.Taken);

            bool enough = request.Taken > 0 && request.GoldBefore >= config.knockoutLootBaseGold;
            RaiseLootBark(enough ? BarkKind.KnockoutThanks : BarkKind.KnockoutPoor,
                enough ? config.knockoutLootThanksBarks : config.knockoutLootPoorBarks);
            GameLog.Info(TAG, $"{gameObject.name} took {request.Taken} gold from the player (had {request.GoldBefore})");
        }

        private void EndLooting(string reason)
        {
            StopLooting();
            _currentTarget = null;
            GameLog.Info(TAG, $"{gameObject.name} stops looting — {reason}");
            ResumeNonCombat();
        }

        // Leaving Looting by any path: drop a pending / playing pick-up clip and the victim. Safe outside Looting.
        private void StopLooting()
        {
            if (_state == EntityState.Looting)
            {
                _animationDriver?.CancelPickUp();
                // Recovered at the grab, or the robbery ended without it (player up, hit, …): refusals are settled.
                StolenGoodsLedger.ClearRefused();
            }
            _lootVictim = null;
        }

        // Works without perception / stealth config (default subtitle duration and priority then).
        private bool RaiseLootBark(BarkKind kind, BarkSetSO shared)
        {
            StealthConfigSO config = _stealthConfig != null ? _stealthConfig : _perception != null ? _perception.Config : null;
            return RaiseBark(kind, shared, config != null ? config.theftBubbleDuration : 0f,
                config != null ? config.theftAlertBubblePriority : 0);
        }

        // --- Player relationship (spec-player-relationship-tiers) ---

        // A hostile NPC (never a monster) reacting to the player shouts once per cooldown.
        private void TryHostileSightBark()
        {
            if (_currentTarget == null || !_currentTarget.IsPlayer || !(_persistentID.Entity is NPCEntity)) return;
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null || Time.time - _lastHostileBarkTime < config.relationshipBarkCooldown) return;
            if (PlayerRelationship.Of(_selfFactionMember) != RelationshipTier.Hostile) return;
            _lastHostileBarkTime = Time.time;
            RaiseRelationshipBark(BarkKind.HostileSight, config.hostileSightBarks);
        }

        // Friendly + hit by the player outside a grace window → warn and open one. Hits within friendlyWarnLockout of the
        // warning (the rest of the same combo) are absorbed. A later hit inside the window closes it and lets the normal
        // damage reaction run (brawl). A passive friendly never fights back, so it keeps the window open (one bubble per
        // window). Returns true when the hit is absorbed (no reaction).
        private bool TryFriendlyWarn()
        {
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null || PlayerRelationship.Of(_selfFactionMember) != RelationshipTier.Friendly) return false;
            if (Time.time <= _friendlyGraceUntil)
            {
                bool passive = _persistentID.Entity.DetectionRange <= 0f;
                if (passive || Time.time - _friendlyWarnTime < config.friendlyWarnLockout) return true;
                _friendlyGraceUntil = float.NegativeInfinity;
                GameLog.Info(TAG, $"{gameObject.name} (friendly) hit again inside the grace window — fighting back");
                return false;
            }
            _friendlyWarnTime = Time.time;
            _friendlyGraceUntil = Time.time + config.friendlyGraceDuration;
            RaiseRelationshipBark(BarkKind.FriendlyWarn, config.friendlyWarnBarks);
            GameLog.Info(TAG, $"{gameObject.name} (friendly) hit by the player — warning, {config.friendlyGraceDuration}s grace");
            return true;
        }

        // Friendly, non-passive and free: join against the closest live opponent of the player it can fight (never one in a
        // solo fight with the player — arena, scripted beats), within friendlyAssistRange (capped below its own DisengageRange so it doesn't engage and drop out at once). Throttled
        // like the target scan. A non-hostile opponent is fought as a brawl (aggro target).
        private bool TryAssistPlayer()
        {
            _assistScanTimer -= Time.deltaTime;
            if (_assistScanTimer > 0f) return false;
            _assistScanTimer = _targetScanInterval;

            if (_meleeAttacker == null || _persistentID.Entity.DetectionRange <= 0f) return false;
            FactionMember player = TargetRegistry.Player;
            if (!IsLive(player) || player.Damageable.IsUnconscious) return false;
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null || PlayerRelationship.Of(_selfFactionMember) != RelationshipTier.Friendly) return false;

            float range = Mathf.Min(config.friendlyAssistRange, _persistentID.Entity.DisengageRange * ASSIST_DISENGAGE_MARGIN);
            FactionMember opponent = FindPlayerOpponent(player, range, out bool hostile);
            if (opponent == null) return false;

            if (_perception != null) _perception.ResetPerception(); // drop a witness / suspicion on the player
            _currentTarget = opponent;
            _meleeAttacker.SetAggroTarget(hostile ? null : opponent);
            if (Time.time - _lastAssistBarkTime >= config.relationshipBarkCooldown)
            {
                _lastAssistBarkTime = Time.time;
                RaiseRelationshipBark(BarkKind.FriendlyAssist, config.friendlyAssistBarks);
            }
            GameLog.Info(TAG, $"{gameObject.name} (friendly) joins the player's fight against {opponent.Transform.name}");
            TransitionToEngaging();
            return true;
        }

        // Free NPC: help the player (Friendly tier) first, else defend a fellow member's fight. Each scan has its own throttle.
        // A crowd spectator never joins a fight with the player (spec-camp-brawl-response); he still defends against others.
        // A murder witness never assists the player (spec-murder-fight).
        private bool TryJoinNearbyFight() =>
            (!_spectating && _murderRole == MurderRole.Out && TryAssistPlayer()) || TryDefendMember();

        /// <summary>
        /// Crowd spectator (spec-camp-brawl-response): while set, this NPC never joins a fight with the player (no friendly
        /// assist, no defense against him); it still defends against anyone else (a monster). Its own damage reaction is
        /// unchanged. Runtime only; set and cleared by the crowd.
        /// </summary>
        public void SetSpectating(bool spectating) => _spectating = spectating;

        /// <summary>True while a crowd holds this NPC as a spectator.</summary>
        public bool IsSpectating => _spectating;

        /// <summary>
        /// True when this NPC would step into <paramref name="opponent"/>'s brawl with the player (spec-camp-brawl-response),
        /// by the same filters as the join scans: non-passive and either it defends that brain (mutual, aid group or area
        /// law; never for the player's personal friend) or it is Friendly to the player and could assist him against it. A
        /// crowd never takes such an NPC as a spectator.
        /// </summary>
        public bool WouldJoinPlayerFight(EntityBrain opponent)
        {
            if (opponent == null || opponent == this || _selfFactionMember == null || _persistentID == null ||
                _persistentID.Entity == null) return false;
            if (_meleeAttacker == null || _persistentID.Entity.DetectionRange <= 0f) return false;
            FactionMember member = opponent._selfFactionMember;
            if (member == null || opponent._persistentID == null || opponent._persistentID.Entity == null) return false;
            FactionSO own = _selfFactionMember.Faction;
            bool personalFriend = PlayerRelationship.IsFriendlyByOverride(_selfFactionMember);
            if (!personalFriend && FactionSO.Defends(own, _persistentID.Entity.AidGroup, member.Faction,
                    opponent._persistentID.Entity.AidGroup, false, AreaLaw.CurrentLaw)) return true;
            if (PlayerRelationship.Of(_selfFactionMember) != RelationshipTier.Friendly) return false;
            return CanAssistAgainst(member, own, personalFriend ? null : AreaLaw.CurrentLaw);
        }

        /// <summary>
        /// Fills <paramref name="into"/> with every active brain in a brawl with the player (spec-camp-brawl-response):
        /// fighting him as a knockout pair (non-lethal), not in a solo fight (arena, scripted beats). Cleared first.
        /// </summary>
        public static void CollectPlayerBrawlOpponents(FactionMember player, List<EntityBrain> into)
        {
            if (into == null) return;
            into.Clear();
            if (player == null) return;
            for (int i = 0; i < _active.Count; i++)
            {
                EntityBrain brain = _active[i];
                if (brain == null || !brain.IsFighting(player)) continue;
                if (IsSoloFight(brain._soloFightTarget, player)) continue;
                if (!FactionMember.IsKnockoutPair(brain._selfFactionMember, player)) continue;
                into.Add(brain);
            }
        }

        // Non-passive and free: join the closest fight a member it defends (FactionSO.Defends) is in, against that member's
        // opponent, within memberDefendRange of the opponent (capped below DisengageRange). Throttled like the target scan.
        private bool TryDefendMember()
        {
            _defendScanTimer -= Time.deltaTime;
            if (_defendScanTimer > 0f) return false;
            _defendScanTimer = _targetScanInterval;

            if (_meleeAttacker == null || _persistentID.Entity.DetectionRange <= 0f) return false;
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config == null) return false;

            float range = Mathf.Min(config.memberDefendRange, _persistentID.Entity.DisengageRange * ASSIST_DISENGAGE_MARGIN);
            FactionMember opponent = FindMemberOpponent(range, out bool hostile, out EntityBrain defended);
            if (opponent == null) return false;

            // Match the colleague's fistfight (toll / trespass brawl): no blade drawn into a fistfight.
            if (_armament != null)
                _armament.SetFists(!hostile && defended._armament != null && defended._armament.FistsRequested);

            if (_perception != null) _perception.ResetPerception(); // drop a witness / suspicion; ForceAware below if stealth
            _currentTarget = opponent;
            _meleeAttacker.SetAggroTarget(hostile ? null : opponent);
            if (PerceptionActive && opponent.StealthTarget != null) _perception.ForceAware(opponent);
            if (_persistentID.Entity is NPCEntity && Time.time - _lastDefendBarkTime >= config.relationshipBarkCooldown)
            {
                _lastDefendBarkTime = Time.time;
                RaiseRelationshipBark(BarkKind.MemberDefend, config.memberDefendBarks);
            }
            GameLog.Info(TAG, $"{gameObject.name} defends {defended.name} against {opponent.Transform.name}" +
                              (hostile ? string.Empty : " (brawl)"));
            TransitionToEngaging();
            return true;
        }

        // Closest opponent (to this NPC) of a live brain it defends (mutual, aid group or area law). Skips opponents it defends itself, the player when this
        // NPC is the player's personal friend (IsFriendlyByOverride), and opponents it can't fight (neither faction-hostile nor a knockout pair).
        private FactionMember FindMemberOpponent(float range, out bool hostile, out EntityBrain defended)
        {
            hostile = false;
            defended = null;
            FactionSO own = _selfFactionMember.Faction;
            AidGroupSO ownGroup = _persistentID.Entity.AidGroup;
            FactionSO law = AreaLaw.CurrentLaw; // the area's law defends anyone it isn't hostile to (spec-camp-brawl-response)
            bool friendlyToPlayer = false, friendlyChecked = false;
            float bestSqr = range * range;
            FactionMember best = null;
            for (int i = 0; i < _active.Count; i++)
            {
                EntityBrain brain = _active[i];
                // Actually fighting (a Warning also sets IsInCombat: a warned target keeps its grace).
                if (brain == null || brain == this || !brain.IsInCombat ||
                    (brain._state != EntityState.Engaging && brain._state != EntityState.Attacking)) continue;
                FactionMember member = brain._selfFactionMember;
                FactionMember opponent = brain._currentTarget;
                if (IsSoloFight(brain._soloFightTarget, opponent)) continue; // scripted fight, closed to defenders
                if (!IsLive(member) || member.Damageable.IsUnconscious) continue;
                if (!IsLive(opponent) || opponent.Damageable.IsUnconscious || opponent.Faction == null) continue;
                if (opponent == _selfFactionMember) continue;
                if (_spectating && opponent.IsPlayer) continue; // a crowd spectator stays out of the player's fights
                if (member.ReportsMurder && opponent.IsPlayer) continue; // a murder fight is the witnesses' alone
                AidGroupSO memberGroup = brain._persistentID.Entity.AidGroup;
                if (!FactionSO.Defends(own, ownGroup, member.Faction, memberGroup, false, law)) continue;
                // The law steps into a brawl with the player, never into a lethal fight (a hostile gang member's attack).
                if (opponent.IsPlayer && !FactionSO.Defends(own, ownGroup, member.Faction, memberGroup) &&
                    !FactionMember.IsKnockoutPair(member, opponent)) continue;
                float sqr = (opponent.Transform.position - transform.position).sqrMagnitude;
                if (sqr > bestSqr) continue;
                AidGroupSO opponentGroup = opponent.Entity != null ? opponent.Entity.AidGroup : null;
                if (FactionSO.Defends(own, ownGroup, opponent.Faction, opponentGroup, opponent.IsPlayer, law)) continue;
                if (opponent.IsPlayer)
                {
                    if (!friendlyChecked)
                    {
                        friendlyChecked = true;
                        // Only a personal friend stays out: membership is no exemption (spec-camp-brawl-response).
                        friendlyToPlayer = PlayerRelationship.IsFriendlyByOverride(_selfFactionMember);
                    }
                    if (friendlyToPlayer) continue; // stays out of a fight between its colleague and the player
                }
                bool opponentHostile = own != null && PlayerRelationship.IsHostileTo(own, opponent.Faction); // no faction: aid group only, brawl
                if (!opponentHostile && !FactionMember.IsKnockoutPair(_selfFactionMember, opponent)) continue;
                bestSqr = sqr;
                best = opponent;
                defended = brain;
                hostile = opponentHostile;
            }
            return best;
        }

        // Closest brain fighting the player that this NPC can fight: not Friendly to the player, not its own / an allied
        // faction, and either faction-hostile (same one-way rule as the melee filter) or a knockout pair (brawl).
        private FactionMember FindPlayerOpponent(FactionMember player, float range, out bool hostile)
        {
            hostile = false;
            FactionSO own = _selfFactionMember.Faction;
            if (own == null) return null;
            // A law member Friendly by standing never helps the player against someone it defends by law; a personal
            // friend still does (spec-camp-brawl-response).
            FactionSO law = PlayerRelationship.IsFriendlyByOverride(_selfFactionMember) ? null : AreaLaw.CurrentLaw;
            float bestSqr = range * range;
            FactionMember best = null;
            for (int i = 0; i < _active.Count; i++)
            {
                EntityBrain brain = _active[i];
                if (brain == null || brain == this || !brain.IsFighting(player)) continue;
                if (IsSoloFight(brain._soloFightTarget, player)) continue; // scripted fight (arena), closed to the player's friends too
                FactionMember member = brain._selfFactionMember;
                if (!IsLive(member) || member.Damageable.IsUnconscious) continue;
                float sqr = (member.Transform.position - transform.position).sqrMagnitude;
                if (sqr > bestSqr) continue;
                if (!CanAssistAgainst(member, own, law)) continue;
                bool memberHostile = PlayerRelationship.IsHostileTo(own, member.Faction);
                bestSqr = sqr;
                best = member;
                hostile = memberHostile;
            }
            return best;
        }

        // A friend of the player (combat faction own) may fight member at his side: not its own or an allied faction, not
        // defended by the law it keeps (null when a personal friend), faction-hostile or a knockout pair, never another
        // friendly of the player. Shared by the assist scan and WouldJoinPlayerFight.
        private bool CanAssistAgainst(FactionMember member, FactionSO own, FactionSO law)
        {
            if (own == null || member == null || member.Faction == null) return false;
            if (member.Faction == own || own.IsAlliedWith(member.Faction) || member.Faction.IsAlliedWith(own)) return false;
            if (FactionSO.IsLawDefended(own, member.Faction, law)) return false;
            if (!PlayerRelationship.IsHostileTo(own, member.Faction) && !FactionMember.IsKnockoutPair(_selfFactionMember, member))
                return false;
            return PlayerRelationship.Of(member) != RelationshipTier.Friendly; // never against another friendly
        }

        // Same subtitle time and priority as a loot bark. Missing line or channel → silent, one warning.
        private void RaiseRelationshipBark(BarkKind kind, BarkSetSO shared)
        {
            if (RaiseLootBark(kind, shared) || _warnedRelationshipBark) return;
            _warnedRelationshipBark = true;
            GameLog.Warn(TAG, $"{gameObject.name}: relationship bark has no line or no speech channel — silent");
        }

        // --- Intercept (spec-racket-guard-exit-toll) ---

        /// <summary>
        /// Walks up to <paramref name="target"/> (non-combat, <c>EngageSpeed</c>) and stops facing it once within
        /// <paramref name="talkDistance"/> with the cursor locked → <see cref="Intercept"/> = Reached. The caller opens the
        /// conversation, then calls <see cref="EndIntercept"/> or <see cref="StartBrawl"/>. Gives up (Aborted) after
        /// <paramref name="timeout"/> seconds without reaching it. False when the brain isn't free (not on its routine, down,
        /// staggered) or the target isn't a live, conscious member.
        /// </summary>
        public bool BeginIntercept(FactionMember target, float talkDistance, float timeout)
        {
            if (!_started || !isActiveAndEnabled || !IsInNonCombatRoutine) return false;
            if (_entityHealth.IsDead || _entityHealth.IsUnconscious || (_stance != null && _stance.IsIncapacitated)) return false;
            if (!IsLive(target) || target.Damageable.IsUnconscious) return false;
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return false;

            _state = EntityState.Intercepting;
            _interceptStatus = InterceptStatus.Approaching;
            _interceptTarget = target;
            _currentTarget = target;
            _interceptElapsed = 0f;
            _interceptTalkDistance = Mathf.Max(0.5f, talkDistance);
            _interceptTimeout = timeout;
            _routineWalk = false;
            if (_perception != null) _perception.ResetPerception();
            _agent.isStopped = false;
            _agent.speed = _persistentID.Entity.EngageSpeed;
            _agent.stoppingDistance = _interceptTalkDistance * 0.8f;
            _agent.SetDestination(Ladder.ChasePoint(target.Transform, transform, _ladders));
            GameLog.Info(TAG, $"{gameObject.name} intercepts {target.Transform.name}");
            return true;
        }

        /// <summary>Ends a Reached / Approaching intercept peacefully: back to the routine. Clears the status.</summary>
        public void EndIntercept()
        {
            bool wasIntercepting = _state == EntityState.Intercepting;
            ClearIntercept();
            if (!wasIntercepting) return;
            _currentTarget = null;
            GameLog.Info(TAG, $"{gameObject.name} ends the intercept");
            ResumeNonCombat();
        }

        /// <summary>Acknowledges an Aborted (or finished) intercept so <see cref="Intercept"/> reads None again.</summary>
        public void ClearIntercept()
        {
            _interceptStatus = InterceptStatus.None;
            _interceptTarget = null;
        }

        /// <summary>
        /// Starts a non-lethal brawl with a non-hostile humanoid (melee aggro target + forced awareness + Engaging), like an
        /// trespass escalation fight. Ends any intercept. False when it can't fight (passive, no attacker, down, dead,
        /// target not live / conscious). An equipped NPC fights with its weapon unless <paramref name="useFists"/> (until
        /// this fight ends). <paramref name="solo"/>: closed to defenders (mutual defense skips it) while
        /// <paramref name="target"/> stays this brain's target — a scripted beat (see <see cref="IsSoloFight"/>).
        /// <paramref name="pullBlows"/>: training (spec-arena-sparring): this brain's blows on the target take no health, and
        /// a real hit from anyone ends the brawl before the normal reaction to it.
        /// </summary>
        public bool StartBrawl(FactionMember target, bool useFists = false, bool solo = false, bool pullBlows = false)
        {
            if (!_started || !isActiveAndEnabled || _state == EntityState.Dead) return false;
            if (_entityHealth.IsDead || _entityHealth.IsUnconscious) return false;
            if (_meleeAttacker == null || _persistentID.Entity.DetectionRange <= 0f) return false;
            if (!IsLive(target) || target.Damageable.IsUnconscious) return false;

            if (_state == EntityState.Sleeping) { ExitSleepPose(true); StartWaitingForQuiet(); }
            ClearIntercept();
            StopLooting();
            if (_armament != null) _armament.SetFists(useFists);
            _currentTarget = target;
            _soloFightTarget = solo ? target : null;
            _meleeAttacker.SetAggroTarget(target);
            _meleeAttacker.SetPulledTarget(pullBlows ? target : null);
            if (PerceptionActive && target.StealthTarget != null) _perception.ForceAware(target);
            GameLog.Info(TAG, $"{gameObject.name} starts a {(solo ? "solo " : string.Empty)}brawl with {target.Transform.name}");
            if (_stance != null && _stance.IsIncapacitated)
            {
                // Mid-reaction: already in combat (leaves Intercepting); the agent moves once recovered.
                _state = EntityState.Engaging;
                SetCombatState(true);
                _engageAfterRecovery = true;
                return true;
            }
            TransitionToEngaging();
            return true;
        }

        /// <summary>
        /// Ends a fight with <paramref name="target"/> (e.g. a story sequence calling off a scripted brawl): disengages to the
        /// routine. No-op when not fighting that target.
        /// </summary>
        public void EndBrawl(FactionMember target)
        {
            if (!IsFighting(target) || _state == EntityState.Dead) return;
            GameLog.Info(TAG, $"{gameObject.name} ends its brawl with {target.Transform.name}");
            DisengageFromCombat();
        }

        private void HandleIntercepting()
        {
            FactionMember target = _interceptTarget;
            if (!IsLive(target) || target.Damageable.IsUnconscious) { AbortIntercept("target lost"); return; }

            // A hostile showing up takes over, like Watching / Pursuing / Looting.
            if (TryAcquireTargetThrottled())
            {
                GameLog.Info(TAG, $"{gameObject.name} stops the intercept — hostile {_currentTarget.Transform.name} spotted");
                _interceptStatus = InterceptStatus.Aborted;
                _interceptTarget = null;
                RespondToDetectedTarget();
                return;
            }
            _currentTarget = target; // TryAcquireTarget clears it when nothing is found

            if (_interceptStatus == InterceptStatus.Reached)
            {
                TurnToTarget(target, false, _persistentID.Entity.WarningTurnSpeed);
                return;
            }

            _interceptElapsed += Time.deltaTime;
            if (_interceptElapsed >= _interceptTimeout) { AbortIntercept("could not reach the target in time"); return; }

            Vector3 toTarget = target.Transform.position - transform.position;
            toTarget.y = 0f;
            // Waits while a menu / another dialogue is open (the caller opens one once reached).
            if (toTarget.sqrMagnitude <= _interceptTalkDistance * _interceptTalkDistance && CursorManager.IsLocked)
            {
                _interceptStatus = InterceptStatus.Reached;
                if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
                {
                    _agent.isStopped = true;
                    _agent.velocity = Vector3.zero;
                }
                GameLog.Info(TAG, $"{gameObject.name} reached {target.Transform.name}");
                return;
            }
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh && !_agent.pathPending)
            {
                if (_agent.pathStatus == NavMeshPathStatus.PathInvalid) { AbortIntercept("target unreachable"); return; }
                _agent.SetDestination(Ladder.ChasePoint(target.Transform, transform, _ladders));
            }
        }

        private void AbortIntercept(string reason)
        {
            _interceptStatus = InterceptStatus.Aborted;
            _interceptTarget = null;
            _currentTarget = null;
            GameLog.Info(TAG, $"{gameObject.name} aborts the intercept — {reason}");
            ResumeNonCombat();
        }

        // --- Damage reaction ---

        // A hit while not engaged (e.g. from outside the cone) makes the entity engage its attacker.
        // EntityHealth is on this GameObject (same system), so a direct C# event is fine.
        private void HandleHealthChanged(float current, float max)
        {
            bool decreased = current < _previousHealth;
            _previousHealth = current;
            if (!decreased || current <= 0f || _entityHealth.IsDead) return;

            _lastDamagedTime = Time.time; // ends sneak-attack eligibility, even for passive / neutral entities
            // A hit on a lying monster gets it up even when the brain stays Idle (no attacker it can see or fight).
            if (_rest != null) _rest.Disturb();
            if (_state == EntityState.Sleeping)
            {
                // Hit in bed: up at once (beside the bed, routine target), then the normal reaction below.
                ExitSleepPose(true);
                StartWaitingForQuiet();
                ResumeNonCombat();
            }
            FactionMember attacker = _pendingAttackerFrame == Time.frameCount ? _pendingAttacker : null;
            _pendingAttacker = null;
            if (_entityHealth.IsUnconscious) return; // hit while down (monster): no reaction until it gets up
            // Pulled blows take no health, so this hit is a real one: the spar is over, react as at rest.
            if (_meleeAttacker != null && _meleeAttacker.PulledTarget != null)
            {
                GameLog.Info(TAG, $"{gameObject.name} stops sparring — really hit");
                DisengageFromCombat();
            }
            if (_state == EntityState.ExecutingPlayer) AbortExecutingPlayer("hit"); // then the normal reaction below

            // Murder witness hit by the player (spec-murder-fight): fights back to the death, or runs; no grace.
            if (attacker != null && attacker.IsPlayer && _murderRole != MurderRole.Out && IsLive(attacker))
            {
                ReactToMurdererHit(attacker);
                return;
            }

            // Friendly NPC hit by the player: the first hit only warns (grace window); a hit inside it falls through.
            if (attacker != null && attacker.IsPlayer && !IsInCombat && TryFriendlyWarn()) return;

            if (_persistentID.Entity.DetectionRange <= 0f) return; // passive entities never fight back
            if (_state != EntityState.Idle && _state != EntityState.Patrolling && _state != EntityState.Suspicious &&
                _state != EntityState.Searching && _state != EntityState.Warning && _state != EntityState.Watching &&
                _state != EntityState.Pursuing && _state != EntityState.Confronting && _state != EntityState.Looting &&
                _state != EntityState.Intercepting && _state != EntityState.KeepingWatch &&
                _state != EntityState.Fleeing) return;
            FactionSO faction = _selfFactionMember.Faction;
            if (faction == null) return;

            FactionMember candidate;
            bool brawl = false;
            if (attacker != null)
            {
                // Known attacker: fight back only if it is hostile — never redirect onto a bystander.
                if (!IsLive(attacker) || attacker.Faction == null) return;
                if (!PlayerRelationship.IsHostileTo(faction, attacker.Faction))
                {
                    // Brawl (spec-unconscious-knockout): a humanoid fights back a non-hostile humanoid attacker, with it
                    // as melee aggro target (the faction filter would skip it). Knockouts end it, never kills.
                    if (!FactionMember.IsKnockoutPair(attacker, _selfFactionMember) || attacker.Damageable.IsUnconscious) return;
                    brawl = true;
                }
                candidate = attacker;
            }
            else
            {
                // Unknown source: the hostile stealth target only if it is in sight (never a witnessed, non-hostile
                // one), else the closest radius hostile.
                candidate = PerceptionActive && !_perception.IsWitnessing && !_perception.IsTrespassing &&
                            _perception.CanSeeTarget && IsLive(_perception.Target)
                    ? _perception.Target
                    : TargetRegistry.FindClosestHostile(faction, transform.position,
                        _persistentID.Entity.DisengageRange, skipStealthTargets: PerceptionActive);
            }
            if (candidate == null) return;

            if (PerceptionActive && candidate.StealthTarget != null) _perception.ForceAware(candidate);
            StopLooting(); // hit while robbing the player: fight back instead (the clip blends out)
            _currentTarget = candidate;
            if (_trespassFightArea != null && candidate != TargetRegistry.Player)
                _trespassFightArea = null; // no longer the trespass fight: a later knockout of the player isn't its punishment
            if (_meleeAttacker != null)
            {
                if (brawl) _meleeAttacker.SetAggroTarget(candidate);
                else if (_meleeAttacker.AggroTarget != null && _meleeAttacker.AggroTarget != candidate)
                    _meleeAttacker.SetAggroTarget(null); // fighting someone else now: stray swings must not hit the trespasser
            }
            if (_stance != null && _stance.IsIncapacitated)
            {
                // Engaging now would restart the agent mid-stagger — engage once recovered.
                _engageAfterRecovery = true;
                return;
            }
            GameLog.Info(TAG, $"{gameObject.name} was hit — engaging {candidate.Transform.name}{(brawl ? " (brawl)" : string.Empty)}");
            TransitionToEngaging();
        }

        // --- Stance (EntityStance, same GO) ---

        // Stagger or knockdown: the swing is cut (hitboxes closed, queued combo dropped) and the agent halts.
        // A knockdown during a stagger keeps the agent state saved at the stagger.
        private void HandleStanceBroken()
        {
            if (_state == EntityState.Dead) return;
            if (_state == EntityState.ExecutingPlayer)
            {
                // Staggered on the way / mid-stomp: the execute is given up; the next fighter comes.
                GameLog.Info(TAG, $"{gameObject.name} gives up the execute — staggered");
                CleanupExecutingPlayer();
                _routineAfterRecovery = true;
            }
            if (_state == EntityState.Sleeping)
            {
                // Staggered / knocked down in bed: off the bed first; the routine target is walked to once recovered.
                ExitSleepPose(true);
                StartWaitingForQuiet();
                _routineAfterRecovery = true;
            }
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            HoldAgentForReaction();
        }

        // Saves the agent's isStopped once per reaction, then keeps it halted.
        private void HoldAgentForReaction()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;
            if (!_reactionAgentSaved)
            {
                _agentStoppedBeforeReaction = _agent.isStopped;
                _reactionAgentSaved = true;
            }
            if (_agent.isStopped) return;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        private void HandleStanceRecovered()
        {
            bool restore = _reactionAgentSaved;
            bool engage = _engageAfterRecovery;
            bool routine = _routineAfterRecovery;
            ClearStanceReaction();
            if (_state == EntityState.Dead || _entityHealth.IsDead) return;
            if (restore && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = _agentStoppedBeforeReaction;
            if (engage && HasValidTarget()) TransitionToEngaging();
            else
            {
                // A brawl retaliation stored mid-reaction whose target is gone / knocked out: drop its aggro.
                if (engage && !IsInCombat && _meleeAttacker != null) _meleeAttacker.SetAggroTarget(null);
                if (routine) ApplyRoutineRequest(false); // walk to it — never snap out of a reaction
            }
        }

        // --- Unconscious (EntityHealth, same GO — spec-unconscious-knockout) ---

        // Knocked out: every flow ends (fight, chase, witness) and the agent holds until the entity is back up.
        private void HandleKnockedOut()
        {
            if (_state == EntityState.Dead) return;
            if (_state == EntityState.ExecutingPlayer) CleanupExecutingPlayer();
            if (_state == EntityState.Sleeping) { ExitSleepPose(true); StartWaitingForQuiet(); }
            _animationDriver?.SetWarning(false);
            StopLooting();
            ClearKnockedOutVictim();
            _currentTarget = null;
            _pursuitArea = null; // a theft / trespass chase ends with the knockout
            _confrontReturnOffered = false; // a pending give-back offer dies with it
            SetCombatState(false);
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            if (_armament != null) _armament.OnDowned(); // the weapon goes into the lootable inventory
            if (_perception != null) _perception.ResetPerception();
            ClearStanceReaction();
            HoldAgentForReaction();
            _state = EntityState.Idle; // resumed by ResumeNonCombat once up — never a stale combat / chase state
            GameLog.Info(TAG, $"{gameObject.name} knocked out — brain paused");
        }

        // Back on its feet: the fight is over — back to the routine (or idle), never a re-attack.
        private void HandleRegainedConsciousness()
        {
            ClearStanceReaction();
            if (_state == EntityState.Dead || _entityHealth.IsDead) return;
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = false;
            _lastDamagedTime = Time.time; // just out of a fight: no sneak-attack bonus on the next punch
            GameLog.Info(TAG, $"{gameObject.name} back up — resuming its routine");
            if (_armament != null) _armament.OnWokeUp(); // re-equips the weapon if it wasn't looted, else fists
            ResumeNonCombat();
            // The knockout already left combat (no fight-end Begin), so getting up starts the recovery itself.
            if (_recovery != null) _recovery.Begin("got up");
        }

        // Drops the per-reaction bookkeeping (recovery, death, re-enable).
        private void ClearStanceReaction()
        {
            _reactionAgentSaved = false;
            _engageAfterRecovery = false;
            _routineAfterRecovery = false;
        }

        // --- ISneakAttackTarget ---

        public bool IsUnawareOf(GameObject attacker)
        {
            if (_state != EntityState.Idle && _state != EntityState.Patrolling && _state != EntityState.Suspicious &&
                _state != EntityState.Sleeping && !IsInvestigating)
                return false;
            if (Time.time - _lastDamagedTime < DamageAlertDuration) return false; // already hit recently
            return !(PerceptionActive && _perception.IsFullyAware);
        }

        public void NotifyHitBy(GameObject attacker)
        {
            _pendingAttacker = null;
            if (attacker == null) return;
            if (!attacker.TryGetComponent(out FactionMember member))
                member = attacker.GetComponentInParent<FactionMember>();
            _pendingAttacker = member;
            _pendingAttackerFrame = Time.frameCount;
            _lastHitBy = member; // not consumed by HandleHealthChanged (read by TollGate on a knockout)
            _lastHitFrame = Time.frameCount;
        }

        // --- Combat ---

        /// <summary>
        /// NPC kick tool (spec-arena-fights-1-kick): kicks the current target now — in a fight (Engaging / Attacking), within
        /// <c>AttackRange</c>, in melee mode, not mid-swing, guarding, drinking or reacting to a hit. Counts as a swing (cooldown,
        /// attack token) but does not wait for the cooldown: when to kick is the caller's decision (fighter AI, dev tools).
        /// Damage = <c>Entity.AttackDamage</c> × <c>kickDamageMultiplier</c> (no weapon bonus: the kick is the same in every
        /// mode). False = nothing started.
        /// </summary>
        public bool TryKick()
        {
            if (!IsInCombat || _currentTarget == null || _meleeAttacker == null || _persistentID == null ||
                _persistentID.Entity == null) return false;
            if (_state != EntityState.Engaging && _state != EntityState.Attacking) return false;
            if (_stance != null && _stance.IsIncapacitated) return false;
            if (_meleeAttacker.IsInSwing || _meleeAttacker.IsInAttackState) return false;
            if (_armament != null && (_armament.IsSwitchingWeapon || _armament.IsRanged)) return false;
            if (_guard != null && _guard.IsRaised) return false;
            if (_drinker != null && _drinker.IsDrinking) return false;
            if (Vector3.Distance(transform.position, _currentTarget.Transform.position) > _persistentID.Entity.AttackRange)
                return false;

            Entity entity = _persistentID.Entity;
            if (!_meleeAttacker.BeginKick(entity.AttackDamage, _currentTarget.Transform)) return false;
            if (_state != EntityState.Attacking) TransitionToAttacking();
            _attackCooldownTimer = entity.AttackCooldown;
            _tacticsSwingStarted = HoldsAttackToken();
            GameLog.Info(TAG, $"{gameObject.name} kicks {_currentTarget.Transform.name}");
            return true;
        }

        // Range check only starts the attack — damage is resolved by EntityMeleeAttacker when the
        // clip's hit window overlaps a hostile hurtbox.
        private void ExecuteAttack()
        {
            Entity entity = _persistentID.Entity;
            // Rolled within what the attack can play (3 with a weapon: no Attack_4 mapping), so the spread stays uniform.
            int cap = AttackComboPlan.MaxSteps(_animationDriver != null ? _animationDriver.MaxComboSteps : 1,
                _meleeAttacker != null && _meleeAttacker.WieldedWeapon != null);
            int maxHits = Mathf.Max(1, Mathf.Min(entity.ComboHitsMax, cap));
            int hits = Random.Range(Mathf.Min(entity.ComboHitsMin, maxHits), maxHits + 1);
            // Armed NPC: + the wielded weapon's damage bonus (fists / monsters: 0).
            float damage = entity.AttackDamage + (_armament != null ? _armament.DamageBonus : 0f);
            if (_meleeAttacker != null) _meleeAttacker.BeginAttack(damage, hits, _currentTarget.Transform);
            _animationDriver?.TriggerAttack();
            _attackCooldownTimer = entity.AttackCooldown;
            GameLog.Info(TAG, $"{gameObject.name} attacks {_currentTarget.Transform.name} ({hits}-hit combo)");
        }

        // --- Movement helpers ---

        private void AdvanceToNextWaypoint()
        {
            if (_route.Count == 0) return;
            _currentWaypoint = (_currentWaypoint + 1) % _route.Count;
            if (!PrepareRoute()) { ApplyRoutineTarget(); return; } // every waypoint destroyed → stand
            WalkToCurrentWaypoint();
        }

        // Requires PrepareRoute() == true (current waypoint alive).
        private void WalkToCurrentWaypoint()
        {
            _state = EntityState.Patrolling;
            _routineWalk = false;
            _agent.isStopped = false;
            _agent.stoppingDistance = 0f;
            _agent.speed = _persistentID.Entity.BaseSpeed;
            if (_agent.isOnNavMesh) _agent.SetDestination(_route[_currentWaypoint].position);
            _waitTimer = _persistentID.Entity.PatrolWaitTime;
        }

        // --- Routine ---

        /// <summary>
        /// Routine target from <see cref="NpcRoutine"/>: a non-empty <paramref name="route"/> = patrol it (looping), else
        /// stand at <paramref name="spot"/> (position + facing; null = the spawn spot). Applied now while Idle / Patrolling,
        /// otherwise on the next non-combat return. <paramref name="snap"/> warps there instead of walking (load / time
        /// skip) — for a route, to its nearest waypoint. A new route starts at its nearest waypoint; resending the same
        /// route keeps the current one.
        /// </summary>
        public void SetRoutineTarget(Transform spot, IReadOnlyList<Transform> route, bool snap) =>
            SetRoutineTarget(spot, route, snap, null);

        /// <summary>
        /// As above, with a <paramref name="bed"/> to sleep in (NpcRoutine Sleep block, <paramref name="spot"/> = its
        /// approach): on arrival the NPC lies down in it. Null = no sleep.
        /// </summary>
        public void SetRoutineTarget(Transform spot, IReadOnlyList<Transform> route, bool snap, Game.World.Bed bed) =>
            SendRoutineTarget(spot, route, snap, bed, NpcActivity.Stand, default, null, null, false);

        private void SetRoutineTargetCore(Transform spot, IReadOnlyList<Transform> route, bool snap, Game.World.Bed bed)
        {
            _hasRoutine = true;
            _givingWay = false;
            if (snap && _ladders != null) _ladders.StopGivingWay();
            _routineSpot = spot;
            Game.World.Bed newBed = bed != null && bed.IsNpcBed ? bed : null;
            // Time skip / load or another block: whatever woke it is long gone (a resend of the same bed keeps the wait).
            if (snap || newBed != _routineBed) _sleepWaitQuiet = false;
            _routineBed = newBed;
            bool newRoute = !SameRoute(route);
            if (newRoute)
            {
                _route.Clear();
                if (route != null)
                    foreach (Transform waypoint in route)
                        if (waypoint != null) _route.Add(waypoint);
            }
            // Picked when actually applied (now, or after combat / dialogue / a stagger), from where the NPC stands then.
            if (_route.Count > 0 && (newRoute || snap)) _pickNearestWaypoint = true;
            ApplyRoutineRequest(snap);
        }

        // Drops destroyed waypoints and resolves a pending nearest-waypoint pick. False = no live waypoint left (route
        // cleared, one warning) → the caller stands at the spot / spawn spot instead.
        private bool PrepareRoute()
        {
            if (_route.Count == 0) return false;
            for (int i = _route.Count - 1; i >= 0; i--)
            {
                if (_route[i] != null) continue;
                _route.RemoveAt(i);
                if (i < _currentWaypoint) _currentWaypoint--;
            }
            if (_route.Count == 0)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: every patrol waypoint was destroyed — standing instead");
                return false;
            }
            if (_currentWaypoint < 0 || _currentWaypoint >= _route.Count) _currentWaypoint = 0;
            if (_pickNearestWaypoint)
            {
                _pickNearestWaypoint = false;
                _currentWaypoint = NearestWaypointIndex();
            }
            return true;
        }

        // Same live waypoints in the same order (destroyed entries skipped on both sides).
        private bool SameRoute(IReadOnlyList<Transform> route)
        {
            int own = 0;
            if (route != null)
                foreach (Transform waypoint in route)
                {
                    if (waypoint == null) continue;
                    while (own < _route.Count && _route[own] == null) own++;
                    if (own >= _route.Count || _route[own] != waypoint) return false;
                    own++;
                }
            while (own < _route.Count && _route[own] == null) own++;
            return own == _route.Count;
        }

        // Only called by PrepareRoute (route already free of destroyed waypoints).
        private int NearestWaypointIndex()
        {
            _routePositions.Clear();
            foreach (Transform waypoint in _route) _routePositions.Add(waypoint.position);
            return Mathf.Max(0, NpcRoutineSchedule.NearestIndex(_routePositions, transform.position));
        }

        // Applies the stored routine target, or stores it for later (not started, dead, incapacitated, busy).
        private void ApplyRoutineRequest(bool snap)
        {
            // Store only: setup failed / brain disabled (Awake, Start, death components) or a corpse (incl. restored ones).
            if (!_started || !isActiveAndEnabled || _entityHealth.IsDead || _state == EntityState.Dead) return;
            // Unconscious: stored; RegainedConsciousness walks to it (ResumeNonCombat).
            if (_entityHealth.IsUnconscious) return;
            if (_stance != null && _stance.IsIncapacitated)
            {
                // A warp / new path mid-reaction would slide the body: apply (walking) once recovered.
                _routineAfterRecovery = true;
                return;
            }

            // A time skip outlasts a witness flow: drop it and warp. Combat / theft flows apply the target on their exit.
            if (snap && (_state == EntityState.Suspicious || _state == EntityState.Watching ||
                         _state == EntityState.KeepingWatch))
            {
                _currentTarget = null;
                _pursuitArea = null;
                if (_perception != null) _perception.ResetPerception();
                _state = EntityState.Idle;
            }
            if (_state == EntityState.Sleeping)
            {
                if (_routineBed != null && _routineBed == _occupiedBed) return; // same bed: sleeps on
                ExitSleepPose(true); // new block (morning): up, then walk to it
            }
            if (_state != EntityState.Idle && _state != EntityState.Patrolling) return;
            // Another seat / no seat, or a warp (load, time skip): up first; the same seat is sat on again on arrival.
            if (_seatedIn != null && (snap || _seatedIn != _routineSeat)) ExitSeatPose(true);
            if (snap) SnapToRoutineTarget();
            ApplyRoutineTarget();
        }

        private void SnapToRoutineTarget()
        {
            Transform routeWaypoint = PrepareRoute() ? _route[_currentWaypoint] : null;
            Vector3 position = routeWaypoint != null ? routeWaypoint.position
                : _routineSpot != null ? _routineSpot.position : _spawnPosition;
            if (!_agent.isActiveAndEnabled || !_agent.Warp(position))
            {
                GameLog.Warn(TAG, $"{gameObject.name}: could not warp to its routine target {position} — walking instead");
                return;
            }
            EndTurn(); // the warp sets the facing: a running turn would add to it
            if (routeWaypoint != null)
            {
                // Warped onto the nearest waypoint: the loop continues with the following one.
                _currentWaypoint = (_currentWaypoint + 1) % _route.Count;
                return;
            }
            Quaternion rotation = _routineSpot != null ? _routineSpot.rotation : _spawnRotation;
            transform.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
        }

        // Non-combat state for the current routine target: patrol the route, or Idle walking to the stand spot.
        private void ApplyRoutineTarget()
        {
            SetCombatState(false);
            if (PrepareRoute())
            {
                WalkToCurrentWaypoint();
                return;
            }
            Vector3 target = _routineSpot != null ? _routineSpot.position : _spawnPosition;
            TransitionToIdle(target);
            _routineWalk = true;
            _lastPartialRoutineEnd = Vector3.positiveInfinity;
            if (_agent.isOnNavMesh && !_agent.SetDestination(target))
                GameLog.Warn(TAG, $"{gameObject.name}: routine spot {target} is unreachable");
        }

        // --- Sleep (spec-npc-routine-sleep) ---

        // Standing at the bed's approach point. True = handled (lay down, or a woken sleeper still waits for quiet facing
        // the player); false = the caller turns to the spot's facing.
        private bool HandleBedArrival()
        {
            if (_sleepWaitQuiet)
            {
                FactionMember player = TargetRegistry.Player;
                bool absent = !IsLive(player);
                float distance = 0f;
                if (!absent)
                {
                    Vector3 offset = player.Transform.position - transform.position;
                    offset.y = 0f;
                    distance = offset.magnitude;
                }
                float walkRadius = _perception != null ? _perception.WalkHearingRadius : _persistentID.Entity.WalkHearingRadius;
                if (NpcSleepRules.IsQuiet(absent, distance, walkRadius)) _sleepQuietTime += Time.deltaTime;
                else _sleepQuietTime = 0f;
                if (!NpcSleepRules.ShouldLieDown(true, _sleepQuietTime, StealthConfig.sleepResumeDelay))
                {
                    // Still grumpy: keeps an eye on the player until lying down again.
                    if (absent) return false;
                    TurnToTarget(player, true, _persistentID.Entity.WarningTurnSpeed);
                    return true;
                }
            }
            return LieDown();
        }

        // Onto the bed's sleep anchor: the agent stays at the approach point (position / rotation updates off) and the
        // perception keeps only hearing. False when another NPC holds the bed (stands instead, one warning).
        private bool LieDown()
        {
            Game.World.Bed bed = _routineBed;
            if (!bed.TryOccupy(gameObject))
            {
                if (!_warnedBedTaken)
                {
                    _warnedBedTaken = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: bed {bed.name} is taken by {bed.Occupant.name} — standing instead");
                }
                return false;
            }
            _occupiedBed = bed;
            _sleepWaitQuiet = false;
            _sleepQuietTime = 0f;
            _routineWalk = false;
            _currentTarget = null;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _agentUpdatesOffForSleep = true;
            Transform anchor = bed.NpcSleepAnchor;
            transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            _animationDriver?.SetSleeping(true);
            if (_perception != null) _perception.SetAsleep(true);
            _state = EntityState.Sleeping;
            GameLog.Info(TAG, $"{gameObject.name} lies down in {bed.name}");
            return true;
        }

        // Asleep: hearing only. Full awareness wakes it: a trespasser in its area gets the trespass response, a hostile
        // the normal one, anyone else a grumble. A non-stealth hostile within the radius (a monster) wakes it too.
        private void HandleSleeping()
        {
            if (TryTakePerceptionTarget())
            {
                bool trespass = IsTrespassTarget();
                RestrictedArea area = _perception.TrespassArea;
                bool witness = IsWitnessTarget();
                ExitSleepPose(true);
                StartWaitingForQuiet();
                GameLog.Info(TAG, $"{gameObject.name} woken by {_currentTarget.Transform.name}");
                if (trespass) RespondToTrespasser(area);
                // Witnessed, or trespassing while the area is in grace (not restricted now): non-hostile → grumble only.
                else if (witness || _perception.IsTrespassing) WakeGrumbling();
                else RespondToDetectedTarget();
                return;
            }
            // Re-sent every tick: an armament rebuild (controller swap) resets the animator parameters.
            _animationDriver?.SetSleeping(true);
            if (TryAcquireTargetThrottled())
            {
                ExitSleepPose(true);
                StartWaitingForQuiet();
                RespondToDetectedTarget();
            }
        }

        /// <summary>
        /// The player wakes this sleeper by hand (NPCPresence "Wake"): grumble bubble, stands by the bed, lies down again
        /// once the player has left it alone. False when not asleep.
        /// </summary>
        public bool WakeByPlayer()
        {
            if (_state != EntityState.Sleeping) return false;
            ExitSleepPose(true);
            StartWaitingForQuiet();
            GameLog.Info(TAG, $"{gameObject.name} woken by the player");
            // Woken by hand inside its own restricted area (Hobb's hut): the trespass response, not a grumble.
            FactionMember player = TargetRegistry.Player;
            if (PerceptionActive && IsLive(player) && RestrictedArea.TryFindTrespassedArea(player.Transform.position,
                    _persistentID.Entity as NPCEntity, _selfFactionMember.Faction, out RestrictedArea area))
            {
                _currentTarget = player;
                RespondToTrespasser(area);
                return true;
            }
            WakeGrumbling();
            return true;
        }

        // Woken by a non-hostile, non-trespassing player: grumble, forget the noise (else Idle would re-detect it as a
        // witness at once), stand by the bed waiting for quiet.
        private void WakeGrumbling()
        {
            WitnessProfileSO profile = _persistentID.Entity.WitnessProfile;
            RaiseBark(BarkKind.Woken, profile != null ? profile.WokenBarks : null,
                StealthConfig.wokenBubbleDuration, StealthConfig.wokenBubblePriority);
            _currentTarget = null;
            if (_perception != null) _perception.ResetPerception();
            ResumeNonCombat();
        }

        private void StartWaitingForQuiet()
        {
            _sleepWaitQuiet = true;
            _sleepQuietTime = 0f;
        }

        // Leaves the sleep pose: animation and perception back to awake, bed freed. With warp, the agent updates come
        // back on and the body is set at the bed's approach point (death passes false: the ragdoll takes the body where
        // it lies). State Sleeping → Idle; the caller decides what follows. No-op while not lying.
        private void ExitSleepPose(bool warp)
        {
            if (_state != EntityState.Sleeping && _occupiedBed == null) return;
            Game.World.Bed bed = _occupiedBed;
            _occupiedBed = null;
            _animationDriver?.SetSleeping(false);
            if (_perception != null) _perception.SetAsleep(false);
            if (warp)
            {
                Transform approach = bed != null ? bed.NpcApproach : null;
                bool agentLive = _agent != null && _agent.isActiveAndEnabled;
                Vector3 position = approach != null ? approach.position
                    : agentLive ? _agent.nextPosition : transform.position;
                RestoreAgentUpdates();
                if (agentLive && !WarpOutOfPose(position))
                    GameLog.Warn(TAG, $"{gameObject.name}: could not warp out of bed to {position}");
                transform.position = position;
                if (approach != null) transform.rotation = Quaternion.Euler(0f, approach.eulerAngles.y, 0f);
            }
            if (bed != null) bed.Release(gameObject);
            if (_state == EntityState.Sleeping) _state = EntityState.Idle;
        }

        // Warps the agent to a bed / seat exit point; false = no NavMesh at the point although one is loaded (an approach
        // authored off the mesh: the caller warns). No NavMesh loaded within 50 m = a region unload or Play stopping (the
        // surface's data goes before the NPC's OnDisable; isOnNavMesh still reads true that frame): no warp, no warning,
        // since Warp would only log "Failed to create agent". The caller places the body either way.
        private bool WarpOutOfPose(Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out _, 1f, NavMesh.AllAreas)) return _agent.Warp(position);
            return !NavMesh.SamplePosition(position, out _, 50f, NavMesh.AllAreas);
        }

        // Agent position / rotation updates back on after the sleep pose turned them off.
        private void RestoreAgentUpdates()
        {
            if (!_agentUpdatesOffForSleep || _agent == null) return;
            _agentUpdatesOffForSleep = false;
            _agent.updatePosition = true;
            _agent.updateRotation = true;
        }

        // --- State transitions ---

        private void TransitionToIdle(Vector3 origin)
        {
            _state = EntityState.Idle;
            _idleOrigin = origin;
            _routineWalk = false;
            _waitTimer = 0f; // pick a wander target immediately on first HandleIdle tick
            _agent.isStopped = false;
            _agent.stoppingDistance = 0f;
            _agent.speed = _persistentID.Entity.BaseSpeed;
            SetCombatState(false);
            GameLog.Info(TAG, $"{gameObject.name} transitioned to Idle at {origin}");
        }

        private void TransitionToWarning()
        {
            _state = EntityState.Warning;
            _agent.isStopped = true;
            _warningElapsed = 0f;
            _animationDriver?.SetWarning(true);
            // No emitter: creatures of a group that warn together share the cue's cooldown, so it is heard once.
            // Silent when HandleWarning is about to cancel: perception detects on flat distance, the warning is held on 3D
            // distance, so a player well above or below is noticed again and again.
            if (_onSfxRequested != null && IsWarningHeld())
                _onSfxRequested.Play(_persistentID.Entity.WarningCue, transform.position);
            SetCombatState(true);
            GameLog.Info(TAG, $"{gameObject.name} detected target — warning");
        }

        private bool IsWarningHeld() => HasValidTarget()
            && Vector3.Distance(transform.position, _currentTarget.Transform.position) <= _persistentID.Entity.DetectionRange;

        private void CancelWarning()
        {
            _animationDriver?.SetWarning(false);
            SetCombatState(false);
            // Target escaped the detection range: drop the held awareness, otherwise Idle would re-detect at once.
            if (_perception != null) _perception.ResetPerception();
            GameLog.Info(TAG, $"{gameObject.name} lost target during warning — standing down");
            if (_hasRoutine) ApplyRoutineTarget();
            else TransitionToIdle(_idleOrigin);
        }

        private void TransitionToEngaging()
        {
            _animationDriver?.SetWarning(false);
            SetCombatState(true);
            _state = EntityState.Engaging;
            _agent.isStopped = false;
            _agent.stoppingDistance = _persistentID.Entity.EngageStoppingDistance;
            _agent.speed = _persistentID.Entity.EngageSpeed;
            _agent.SetDestination(Ladder.ChasePoint(_currentTarget.Transform, transform, _ladders));
            GameLog.Info(TAG, $"{gameObject.name} engaged {_currentTarget.Transform.name}");
        }

        private void TransitionToAttacking()
        {
            _tacticsSwingStarted = false;
            _state = EntityState.Attacking;
            _agent.isStopped = true;
            SetCombatState(true);
            GameLog.Info(TAG, $"{gameObject.name} entering attack range — switching to Attacking");
        }

        private void TransitionToSuspicious()
        {
            _state = EntityState.Suspicious;
            _agent.isStopped = true;
            _hasTrespassHeardSpot = false;
            GameLog.Info(TAG, $"{gameObject.name} is suspicious ({_perception.Awareness * 100f:0}% aware)");
        }

        // Non-hostile witness spotted the sneaking player: stop and watch. No combat state (dialogue stays open).
        private void TransitionToWatching()
        {
            _state = EntityState.Watching;
            _agent.isStopped = true;
            _watchLostTimer = 0f;
            GameLog.Info(TAG, $"{gameObject.name} is watching {_currentTarget.Transform.name}");
            TryWarn();
        }

        // investigate: a Suspicious restricted-area owner checking the last spot it heard a trespasser at — not combat,
        // walking speed, destination = that spot.
        private void TransitionToSearching(bool investigate = false)
        {
            _animationDriver?.SetWarning(false);
            if (!investigate) SetCombatState(true); // still alert while searching
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            _state = EntityState.Searching;
            _searchInvestigating = investigate;
            _givingWay = false; // a new goal
            _currentTarget = null;
            _agent.isStopped = false;
            _agent.stoppingDistance = 0f;
            _agent.speed = investigate ? _persistentID.Entity.BaseSpeed : _persistentID.Entity.EngageSpeed;
            _searchTimer = _persistentID.Entity.SearchDuration;
            Vector3 destination = investigate ? _trespassHeardSpot
                : _perception.HasLastSeenPosition ? _perception.LastSeenPosition : transform.position;
            destination = Ladder.ChasePoint(destination, transform, _ladders);
            _hasTrespassHeardSpot = false;
            // Unreachable last seen position → search from where we stand.
            _searchArrived = !_agent.isOnNavMesh || !_agent.SetDestination(destination);
            if (_searchArrived) _agent.isStopped = true;
            // An investigation keeps the meter as it is (it may be higher, or already belong to another target).
            if (!investigate) _perception.SetAwareness(StealthConfig.searchStartAwareness);
            GameLog.Info(TAG, investigate
                ? $"{gameObject.name} heard a trespasser — checking the spot"
                : $"{gameObject.name} lost sight of its target — searching last seen position");
        }

        // Back to the pre-alert behaviour: the routine target (a patrol resumes its current waypoint), else Idle.
        private void ResumeNonCombat()
        {
            SetCombatState(false);
            if (_hasRoutine) ApplyRoutineTarget();
            else TransitionToIdle(_idleOrigin);
        }

        private void TransitionToDead()
        {
            if (_rest != null) _rest.Clear();
            ExitSleepPose(false); // dies where it lies; the ragdoll takes the body
            ExitSeatPose(false);  // same on a seat
            if (_state == EntityState.ExecutingPlayer) CleanupExecutingPlayer();
            _animationDriver?.SetWarning(false);
            _confrontReturnOffered = false;
            StopLooting();
            ClearKnockedOutVictim();
            SetCombatState(false);
            _state = EntityState.Dead;
            // Guarded: a corpse restored from a save may have an agent that is off the NavMesh.
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            if (_armament != null) _armament.OnDowned(); // the weapon goes into the corpse inventory, armor stays on
            if (_perception != null) _perception.ResetPerception();
            ClearStanceReaction();
            GameLog.Info(TAG, $"{gameObject.name} transitioned to Dead state");
        }

        // A knockout this NPC delivered but didn't act on (left the fight, died, was knocked out) must not make it loot a
        // later knockout by someone else.
        private void ClearKnockedOutVictim()
        {
            if (_meleeAttacker != null) _meleeAttacker.TakeKnockedOutVictim();
        }

        /// <summary>
        /// A brain's fight is solo (closed to defenders) while its solo brawl target is still its current target: a
        /// retarget (e.g. the player hits it) reopens it. Pure.
        /// </summary>
        internal static bool IsSoloFight(object soloTarget, object currentTarget) =>
            soloTarget != null && ReferenceEquals(soloTarget, currentTarget);

        private void DisengageFromCombat()
        {
            ClearKnockedOutVictim();
            _currentTarget = null;
            SetCombatState(false);
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            if (_perception != null) _perception.ResetPerception();
            if (_hasRoutine && _stance != null && _stance.IsIncapacitated)
            {
                // Called off mid-stagger or on the ground (EndBrawl): walking now would slide the body.
                GameLog.Info(TAG, $"{gameObject.name} disengaged — back to its routine once recovered");
                _state = EntityState.Idle;
                _routineAfterRecovery = true;
                return;
            }
            if (_hasRoutine)
            {
                GameLog.Info(TAG, $"{gameObject.name} disengaged — returning to its routine");
                ApplyRoutineTarget();
            }
            else
            {
                GameLog.Info(TAG, $"{gameObject.name} disengaged — resuming Idle at origin");
                TransitionToIdle(_idleOrigin);
            }
        }
    }
}
