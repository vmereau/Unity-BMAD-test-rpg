using Game.Audio;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>Result of a hit attempt against the player.</summary>
    public enum HitResult { PerfectBlock, Blocked, NotBlocked, Dodged }

    /// <summary>
    /// Handles player combat input and enforces stamina gating.
    /// Story 2.2: Stamina gate.
    /// Story 2.3: Timed 3-hit combo system.
    /// Story 2.4: Manual block input and gate.
    /// Story 2.5: Perfect block timing window and TryReceiveHit API.
    /// Story 2.6: PlayerStateManager integration; airborne gates; attacking state tracking.
    /// Story 2.6 (refactor): Direct Animator calls removed — all animation driven via PlayerStateManager setters.
    /// Story 2.9: ExecuteHitDetection() added — sphere overlap on attack to apply damage to EntityHealth components.
    /// Story 3.6 / spec-stat-scaling-balance: ComputeEffectiveDamage() — weapon damage + its scaling stat, more on a combo's last blow.
    /// Attach to the Player prefab root alongside StaminaSystem and PlayerStateManager.
    /// </summary>
    [RequireComponent(typeof(StaminaSystem))]
    [RequireComponent(typeof(PlayerStateManager))]
    public class PlayerCombat : MonoBehaviour, IMeleeThreat, IBowAimSource, IBlockGear, ICombatTells
    {
        private const string TAG = "[Combat]";

        // Trigger hashes — passed to PlayerStateManager.SetAttacking(true, hash) to fire the animation
        private static readonly int Attack1Hash = Animator.StringToHash("Attack_1");
        private static readonly int Attack2Hash = Animator.StringToHash("Attack_2");
        private static readonly int Attack3Hash = Animator.StringToHash("Attack_3");
        private static readonly int Attack4Hash = Animator.StringToHash("Attack_4"); // cross punch, Fistfighting Expert
        private static readonly int KickHash = Animator.StringToHash("Kick");

        [SerializeField] private CombatConfigSO _config;

        // TODO(Epic4-tech-debt): Cross-system direct refs (Game.Combat → Game.Player/Game.Progression).
        // Prototype exception per Story 3.6 dev notes. Replace with a StatBonusProvider/SkillEffectRegistry event channel.
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private ProgressionConfigSO _progressionConfig;

        // TODO(Epic7-tech-debt): Cross-system direct ref (Game.Combat → Game.Inventory).
        // Prototype exception per Story 7.3 dev notes. Same pattern as existing _playerStats ref.
        [SerializeField] private EquipmentSystem _equipmentSystem;

        // Story 7.9: Weapon hitbox binding — direct ref acceptable (prototype exception, same boundary as _equipmentSystem)
        [SerializeField] private EquipmentVisuals _equipmentVisuals;
        [SerializeField] private GameEventSO_Void _onVisualsRefreshed;

        [SerializeField] private GameObject _unarmedHitbox;
        [Tooltip("Left-hand unarmed hitbox (spec-unarmed-combo-rework). The hand of each unarmed step comes from " +
                 "CombatConfigSO.unarmedAttacks; _unarmedHitbox is the right hand.")]
        [SerializeField] private GameObject _unarmedHitboxLeft;
        [Tooltip("Kick hitbox on the kicking (right) foot (spec-arena-fights-1-kick). Bound once, in every mode: the kick " +
                 "is the same with fists, a weapon or a bow.")]
        [SerializeField] private GameObject _kickHitbox;

        // TODO(Epic7-tech-debt): Cross-system direct ref (Game.Combat → Game.Inventory) — bow ammo is consumed from the
        // player inventory. Same prototype exception as _equipmentSystem.
        [SerializeField] private InventorySystem _inventory;
        [Tooltip("Toast channel for combat feedback (e.g. \"Out of arrows\").")]
        [SerializeField] private GameEventSO_String _onCombatNotification;

        [Tooltip("Action bar → equip a weapon / shield while drawn: sheathe, equip at the sheathe's end, then draw " +
                 "(spec-action-bar-equip-swap).")]
        [SerializeField] private GameEventSO_Item _onEquipSwapRequested;

        [Header("Audio")]
        [SerializeField] private CombatAudioSO _combatAudio;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;

        [Header("Hit feedback")]
        [Tooltip("Melee contact (hit / block / parry) → hit-stop + camera impulse (CombatImpactFeedback). Empty = none.")]
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;
        [Tooltip("Hit effect (blood / sparks) at the contact point, raised with the hit sound — melee and arrows " +
                 "(HitEffectPlayer in Core.unity). Empty = none.")]
        [SerializeField] private GameEventSO_HitEffectRequest _onHitEffectRequested;

        private StaminaSystem _staminaSystem;
        private PlayerStateManager _stateManager;
        private InputSystem_Actions _input;

        // Combo state
        private int _comboStep = 0;            // 0 = ready, 1 = after hit 1, 2 = after hit 2
        private bool _comboWindowOpen = false;

        // Attack lifecycle as the Animator plays it (active attack states, queued step, stall watchdog)
        private readonly PlayerAttackTracker _attackTracker = new();
        // A combo press made before the window opened, fired by OnComboWindowOpen (CombatConfigSO.comboPressBufferTime)
        private readonly ComboPressBuffer _pressBuffer = new();

        // Story 7.10: cached weapon SO — set when visuals refresh, cleared on unequip
        private WeaponSO _currentWeaponSO;

        // Perfect block timing state (owned by PlayerCombat, not PlayerStateManager)
        private bool _isPerfectBlockWindowOpen = false;
        private float _perfectBlockWindowTimer = 0f;
        // Shield the raised block uses (null = unshielded block, spec-unshielded-blocking) and the stamina cost per absorbed
        // hit snapshotted at the raise (the shield's, else CombatConfigSO.unshieldedBlockStaminaCost).
        private ShieldSO _blockShield;
        private float _blockStaminaCost;

        // Hit detection — pre-allocated buffer; reused per attack to avoid per-frame allocation
        private readonly Collider[] _hitBuffer = new Collider[10];

        // Bow aiming / firing
        private const string OUT_OF_AMMO_MESSAGE = "Out of arrows";
        private const float FALLBACK_LAUNCH_HEIGHT = 1.4f; // chest height when no bow visual / camera exists
        private const float MIN_AIM_DIRECTION_SQR = 0.0001f;
        private readonly RaycastHit[] _aimBuffer = new RaycastHit[32];
        private int _aimLayers;
        private int _hurtboxLayer;
        private Camera _cachedCamera;     // crosshair ray (cached — Camera.main is a lookup; re-resolved if destroyed)
        private float _nextBowShotTime;   // fire cooldown
        // Bow aim (PlayerStateManager.IsAiming): a shot needs the arrow nocked — set when BowAim_State is entered
        // (SMB_BowAimState), cleared by a shot (Fire arrow → Draw arrow play before the next one) and on aim start.
        private bool _arrowNocked;
        private float _nockWaitStartTime; // nock watchdog
        private bool _nockForced;         // nocked by the watchdog, not by the aim state
        // Aim spread: 0 = full cone (aimSpreadMaxAngle), 1 = perfect shot. Shrinks only while nocked and still, widens
        // back while moving; reset on aim start and after every shot.
        private float _aimProgress;
        private CharacterController _characterController; // movement check for the spread (optional)
        private PlayerAttackStep _attackStep;             // forward step of each swing (optional)
        private ActionRootMotion _actionRootMotion;       // clip-driven travel of attacks with a rootMotionScale (optional)
        private PlayerStance _stance;                     // takes the stance hit when an NPC parries (optional)
        private HitStopBody _hitStop;                     // hit-stop freeze; its LocalTime drives the attack timers (optional)

        private WeaponHitbox _activeHitbox;
        // Unarmed: both hands are bound (owner + OnHit); _activeHitbox is the hand of the current step.
        private WeaponHitbox _unarmedRight;
        private WeaponHitbox _unarmedLeft;
        private bool _unarmedBound;
        private bool _warnedMissingHand;
        private int _currentAttackIndex;       // attack state the Animator last entered (1..3), 0 = none yet
        // The kick (spec-arena-fights-1-kick): its foot hitbox, bound in OnEnable whatever the weapon, and whether the
        // attack in progress is a kick (set on Q, cleared by EndAttack) — decides which window opens and how a hit resolves.
        private WeaponHitbox _kick;
        private bool _isKick;
        private float _lastKickTime = float.NegativeInfinity; // AttackClock at the last kick's start (kickCooldown)
        private PlayerSkills _skills;          // the kick needs CombatConfigSO.kickSkillId learned (optional: none = no kick)

        // Draw / sheathe in flight (PlayerStateManager.IsSwitchingWeapon): direction and start time for the watchdog
        private bool _pendingDraw;
        private float _weaponSwitchStartTime;

        // Action-bar swap in flight: equipped once the sheathe completed (_swapSheathed) and the player is free, then drawn.
        // Any other equipment change clears it.
        private ItemSO _pendingEquip;
        private bool _swapSheathed;

        private void Awake()
        {
            if (_config == null)
            {
                GameLog.Error(TAG, "CombatConfigSO not assigned — PlayerCombat disabled");
                enabled = false;
                return;
            }

            _staminaSystem = GetComponent<StaminaSystem>();
            if (_staminaSystem == null)
            {
                GameLog.Error(TAG, "StaminaSystem not found on Player — PlayerCombat disabled");
                enabled = false;
                return;
            }

            _stateManager = GetComponent<PlayerStateManager>();
            if (_stateManager == null)
            {
                GameLog.Error(TAG, "PlayerStateManager not found on Player — PlayerCombat disabled");
                enabled = false;
                return;
            }

            if (_playerStats == null)
                GameLog.Warn(TAG, "PlayerStats not assigned — Strength damage bonus inactive");
            if (_progressionConfig == null)
                GameLog.Warn(TAG, "ProgressionConfigSO not assigned — all stat bonuses inactive");
            if (_equipmentSystem == null)
                GameLog.Warn(TAG, "EquipmentSystem not assigned — weapon damage bonus inactive");
            if (_equipmentVisuals == null)
                GameLog.Warn(TAG, "EquipmentVisuals not assigned — draw/sheathe will have no visual effect");
            if (_unarmedHitbox == null)
                GameLog.Warn(TAG, "Unarmed hitbox not assigned — unarmed attacks cannot hit");
            if (_unarmedHitboxLeft == null)
                GameLog.Warn(TAG, "Left unarmed hitbox not assigned — left-hand unarmed steps use the right hand");
            if (_inventory == null)
                GameLog.Warn(TAG, "InventorySystem not assigned — bows cannot fire");
            if (_onCombatNotification == null)
                GameLog.Warn(TAG, "_onCombatNotification not assigned — 'Out of arrows' will only be logged");

            _aimLayers = LayerMask.GetMask(GameConstants.DEFAULT_LAYER_NAME, GameConstants.CHARACTER_HITBOX_LAYER_NAME);
            _hurtboxLayer = LayerMask.NameToLayer(GameConstants.CHARACTER_HITBOX_LAYER_NAME);
            _cachedCamera = Camera.main;
            if (_cachedCamera == null)
                GameLog.Warn(TAG, "Camera.main not found — bows aim along the player's forward");

            _characterController = GetComponent<CharacterController>();
            if (_characterController == null)
                GameLog.Warn(TAG, "CharacterController not found — moving won't widen the bow aim spread");

            _attackStep = GetComponent<PlayerAttackStep>();
            if (_attackStep == null)
                GameLog.Warn(TAG, "PlayerAttackStep not found — swings stay in place");
            _actionRootMotion = GetComponent<ActionRootMotion>(); // optional: without it every attack uses the scripted step

            _stance = GetComponent<PlayerStance>();
            if (_stance == null)
                GameLog.Warn(TAG, "PlayerStance not found — NPC parries cost the player no stance");
            _hitStop = GetComponent<HitStopBody>(); // optional: without it the attack timers run on Time.time

            _skills = GetComponent<PlayerSkills>();
            if (_skills == null)
                GameLog.Warn(TAG, "PlayerSkills not found — the kick can never be used");
            if (_kickHitbox != null) _kick = _kickHitbox.GetComponent<WeaponHitbox>();
            if (_kick == null)
                GameLog.Warn(TAG, "Kick hitbox not assigned (or has no WeaponHitbox) — kicks cannot hit");

            _input = new InputSystem_Actions();
        }

        private void OnEnable()
        {
            if (_config == null || _staminaSystem == null || _stateManager == null) return;
            if (_input == null) _input = new InputSystem_Actions();
            _input.Player.Enable();
            _input.Player.Attack.started += OnAttackStarted;
            _input.Player.Block.started += OnBlockStarted;
            _input.Player.Block.canceled += OnBlockCanceled;
            _input.Player.DrawWeapon.started += OnDrawWeaponStarted;
            _input.Player.Kick.started += OnKickStarted;
            if (_kick != null)
            {
                _kick.SetOwner(transform);
                _kick.OnHit -= OnKickHit; // never twice
                _kick.OnHit += OnKickHit;
            }
            // Story 7.9: subscribe to OnVisualsRefreshed SO — raised at the END of
            // EquipmentVisuals.Refresh(), so ActiveWeaponGO is valid when HandleVisualsRefreshed runs.
            _onVisualsRefreshed?.AddListener(HandleVisualsRefreshed);
            _onEquipSwapRequested?.AddListener(HandleEquipSwapRequested);
            BindUnarmedHitbox();
        }

        private void OnDisable()
        {
            // Story 7.9: clean up hitbox binding before input
            _onVisualsRefreshed?.RemoveListener(HandleVisualsRefreshed);
            _onEquipSwapRequested?.RemoveListener(HandleEquipSwapRequested);
            ClearPendingEquip(); // before CompleteWeaponSwitch: a disabled player must not equip and start a draw
            CompleteWeaponSwitch(); // no Update watchdog while disabled
            StopAim();
            UnbindWeaponHitbox();
            if (_kick != null)
            {
                _kick.Disable();
                _kick.OnHit -= OnKickHit;
            }
            if (_input == null) return; // Guard: Awake may disable before OnEnable runs
            _input.Player.Attack.started -= OnAttackStarted;
            _input.Player.Block.started -= OnBlockStarted;
            _input.Player.Block.canceled -= OnBlockCanceled;
            _input.Player.DrawWeapon.started -= OnDrawWeaponStarted;
            _input.Player.Kick.started -= OnKickStarted;
            _input.Player.Disable();
            _input.Dispose();
            _input = null;
        }

        private void Update()
        {
#if false // DISABLED: debug OnGUI — to be reworked
            DrawAttackRangeDebug();
#endif
            // Perfect block window countdown — independent of combo state, runs every frame. Paused by a hit-stop freeze
            // (spec-perfect-parry-moment): the frozen pose must not eat the window.
            if (_isPerfectBlockWindowOpen && _perfectBlockWindowTimer > 0f)
            {
                _perfectBlockWindowTimer -= Time.deltaTime * (_hitStop != null ? _hitStop.TimeFactor : 1f);
                if (_perfectBlockWindowTimer <= 0f)
                {
                    _isPerfectBlockWindowOpen = false;
                    GameLog.Info(TAG, "Perfect block window closed — regular block mode");
                }
            }
            // Story 7.10: Combo window open/close is now driven by Animation Events via
            // AnimationEventReceiver → OnComboWindowOpen() / OnComboWindowClose().
            // No timer phases needed here.

            // Watchdog: an attack trigger the Animator never took (or a lost OnStateExit) leaves IsAttacking on
            // with no callback ever arriving — force the end instead of locking every further attack.
            if (_attackTracker.IsStalled(_stateManager.IsAttacking, AttackClock, _config.attackStallTimeout))
            {
                GameLog.Warn(TAG, $"Attack stalled ({_config.attackStallTimeout:F2}s without attack state or event) — forcing end");
                _attackTracker.Reset();
                EndAttack();
            }

            UpdateRecoveryMoveCancel();

            // Jump-cancel (or walking off a ledge mid-swing): the Base Layer's AnyState jump / fall transitions already
            // left the clip — end the attack so the hitbox closes and move input comes back.
            if (_stateManager.IsAttacking && _stateManager.IsAirborne)
            {
                GameLog.Info(TAG, "Attack cancelled — airborne");
                CancelAttack();
            }

            if (_stateManager.IsSwimming || _stateManager.IsClimbing) SheatheAtOnce();

            UpdateBowAim();
            UpdatePendingEquipSwap();

            if (_stateManager.IsSwitchingWeapon)
            {
                // A dodge / jump / stance reaction during R plays full-body (UpperBody weight 0, so the draw / sheathe clip
                // is hidden and its WeaponSwap may never arrive) — finish the swap now instead of replaying it afterwards.
                if (_stateManager.IsDodging || _stateManager.IsAirborne || _stateManager.IsIncapacitated)
                {
                    CompleteWeaponSwitch();
                }
                // Watchdog: a draw / sheathe whose WeaponSwap event and state exit never arrived (trigger not taken,
                // controller swapped mid-clip) would lock R, Attack and Block forever. Scaled with the clip speed.
                else
                {
                    float timeout = _config.weaponSwitchTimeout / _config.weaponSwitchAnimSpeed;
                    if (Time.time - _weaponSwitchStartTime > timeout)
                    {
                        GameLog.Warn(TAG, $"Weapon switch stalled ({timeout:F2}s without WeaponSwap event or state exit) — forcing swap");
                        CompleteWeaponSwitch();
                    }
                }
            }
        }

        // Recovery cancel (spec-attack-recovery-cancel): after the step's combo window closed, move input ends the swing.
        // AttackCancel takes the Base Layer Attack_N → LockOn Locomotion; CancelAttack frees movement this frame.
        private void UpdateRecoveryMoveCancel()
        {
            if (!_stateManager.IsAttacking || !_attackTracker.IsRecoveryOpen || _input == null) return;
            if (_input.Player.Move.ReadValue<Vector2>().sqrMagnitude <
                _config.recoveryCancelMoveThreshold * _config.recoveryCancelMoveThreshold) return;
            GameLog.Info(TAG, "Attack recovery cancelled by movement");
            _stateManager.SetAttackCancel(true);
            CancelAttack();
        }

        private void OnAttackStarted(InputAction.CallbackContext ctx)
        {
            TryAttack();
        }

        private void OnKickStarted(InputAction.CallbackContext ctx)
        {
            TryKick();
        }

        /// <summary>
        /// Q (spec-arena-fights-1-kick): a standalone kick in any drawn mode — fists, any weapon, the bow (the aim stops).
        /// Unlearned it does nothing. Same gates as an attack; refused mid-swing until the swing's recovery opens, where it
        /// cancels the swing like the recovery restart. Costs <c>CombatConfigSO.kickStaminaCost</c>.
        /// </summary>
        private void TryKick()
        {
            if (_skills == null || !_skills.HasSkill(_config.kickSkillId))
            {
                GameLog.Info(TAG, "Kick input ignored — kick not learned");
                return;
            }
            float cooldown = KickCooldownRemaining;
            if (cooldown > 0f)
            {
                GameLog.Info(TAG, $"Kick input ignored — cooldown {cooldown:F1} s");
                return;
            }
            if (!_stateManager.CanAttack())
            {
                string reason = AttackRefusalReason(_stateManager.IsBusy, _stateManager.IsInCombat,
                    _stateManager.IsSwimming, _stateManager.IsDrinking, _stateManager.IsAirborne, _stateManager.IsBlocking,
                    _stateManager.IsDodging, _stateManager.IsSwitchingWeapon);
                if (reason != null) GameLog.Warn(TAG, $"Cannot kick — {reason}");
                return;
            }
            if (_stateManager.IsAttacking && !_attackTracker.IsRecoveryOpen && !_stateManager.IsAttackBlendingOut)
            {
                GameLog.Info(TAG, "Kick input ignored — a swing is playing (kick from its recovery)");
                return;
            }
            if (!_staminaSystem.HasEnough(_config.kickStaminaCost))
            {
                GameLog.Warn(TAG, "Cannot kick: insufficient stamina");
                return;
            }
            if (!_staminaSystem.Consume(_config.kickStaminaCost))
            {
                GameLog.Error(TAG, "Consume() returned false after HasEnough() passed — StaminaSystem inconsistency");
                return;
            }

            StopAim(); // bow: the kick replaces the aim (no-op otherwise)
            // From a swing's recovery: full reset of that swing first. Its state still plays, so the press counts as a chain
            // step and the outgoing exit can't end the kick. AnyState → Kick_State takes the Base Layer.
            if (_stateManager.IsAttacking) CancelAttack();
            _isKick = true;
            _lastKickTime = AttackClock;
            _stateManager.SetAttacking(true, KickHash);
            _attackTracker.Press(AttackClock, isChainStep: _attackTracker.ActiveStates > 0);
            GameLog.Info(TAG, "Kick");
        }

        // R: flips IsInCombat now and plays the draw / sheathe clip; the weapon visual moves at the clip's WeaponSwap
        // event (or the state-exit / watchdog safety nets) — see CompleteWeaponSwitch.
        private void OnDrawWeaponStarted(InputAction.CallbackContext ctx)
        {
            // R ends a bow aim, then draws / sheathes (the switch gate itself refuses while aiming).
            StopAim();
            if (!_stateManager.CanSwitchWeapon()) return;
            ClearPendingEquip(); // R while a swap waits to finish: the player's own draw / sheathe wins
            bool entering = !_stateManager.IsInCombat;
            _pendingDraw = entering;
            _weaponSwitchStartTime = Time.time;
            _stateManager.SetInCombat(entering);
            _stateManager.BeginWeaponSwitch(entering, _config.weaponSwitchAnimSpeed, WantsSwitchStep());
        }

        private void OnBlockStarted(InputAction.CallbackContext ctx)
        {
            // A bow can't block: the Block input (right click) is hold-to-aim instead.
            if (EquippedBow != null)
            {
                StartAim();
                return;
            }

            if (!_stateManager.CanBlock())
            {
                // Right clicks in a menu / dialogue or with the weapon sheathed are expected: refused silently.
                string reason = BlockRefusalReason(_stateManager.IsBusy, _stateManager.IsInCombat,
                    _stateManager.IsSwimming, _stateManager.IsDrinking, _stateManager.IsAirborne, _stateManager.IsDodging,
                    _stateManager.IsSwitchingWeapon);
                if (reason != null) GameLog.Warn(TAG, $"Cannot block — {reason}");
                return;
            }

            // Any melee mode blocks (spec-unshielded-blocking): a shield in hand sets the values, else the weaker
            // unshielded ones (fists, two-hander, one-hander alone).
            ShieldSO shield = HeldShield();
            (float staminaCost, float window) = ResolveBlockValues(shield, _config);

            if (!_staminaSystem.HasEnough(staminaCost))
            {
                GameLog.Warn(TAG, "Cannot block: insufficient stamina");
                return;
            }

            // Block-cancel: any melee swing, at any moment (hitbox closed, combo reset; IsBlocking takes the Base Layer
            // out of the attack state and the UpperBody AnyState → Block_State raises the guard).
            if (_stateManager.IsAttacking)
            {
                GameLog.Info(TAG, "Attack cancelled by block");
                CancelAttack();
            }

            _blockShield = shield; // before SetBlocking: anything reacting to the raise sees the shield
            _blockStaminaCost = staminaCost;
            _stateManager.SetBlocking(true, shield != null); // also drives animator IsBlocking + ShieldInHand (clip)

            // Open perfect block window (a 0 s window never opens — the countdown only runs while > 0)
            _isPerfectBlockWindowOpen = window > 0f;
            _perfectBlockWindowTimer = window;
            GameLog.Info(TAG, $"Perfect block window opened ({window:F2}s, {(shield != null ? shield.itemName : "unshielded")})");

            // Reset any in-progress combo — cannot combo mid-block
            ResetAttackCombo();

            GameLog.Info(TAG, "Block raised");
        }

        private void OnBlockCanceled(InputAction.CallbackContext ctx)
        {
            StopAim(); // no-op unless aiming; a block raised before a bow was equipped still lowers below
            if (!_stateManager.IsBlocking) return; // Block was never raised (stamina denied entry)
            LowerBlock();
            GameLog.Info(TAG, "Block lowered");
        }

        // Clears the block state (animator bool, perfect-block window, shield snapshot).
        private void LowerBlock()
        {
            _stateManager.SetBlocking(false, false); // also drives animator IsBlocking bool (ShieldInHand kept for the exit)
            _isPerfectBlockWindowOpen = false;
            _perfectBlockWindowTimer = 0f;
            _blockShield = null;
            _blockStaminaCost = 0f;
        }

        /// <summary>
        /// Stamina per absorbed hit and perfect-block window of a block raised with <paramref name="shield"/> in hand (its own
        /// values), or without a shield (null: <c>CombatConfigSO.unshielded*</c>) — spec-unshielded-blocking.
        /// </summary>
        public static (float staminaCost, float perfectWindow) ResolveBlockValues(ShieldSO shield, CombatConfigSO config)
        {
            if (shield != null) return (shield.blockStaminaCost, shield.perfectBlockWindow);
            return config != null ? (config.unshieldedBlockStaminaCost, config.unshieldedPerfectBlockWindow) : (0f, 0f);
        }

        // The block source no longer matches the raise: shield gained / lost / swapped, or a bow now equipped (no block).
        private bool BlockSourceChanged() => HeldShield() != _blockShield || EquippedBow != null;

        // The equipped shield when it is held in the offhand (drawn one-handed melee weapon), else null.
        private ShieldSO HeldShield()
        {
            if (_equipmentSystem == null || _equipmentVisuals == null || !_equipmentVisuals.ShieldInHand) return null;
            return _equipmentSystem.EquippedShield;
        }

        /// <summary>
        /// Why a refused attack press is worth a warning (spec-quiet-refused-attack-warning): null when the press was an
        /// expected non-attack (player busy — cursor unlocked, dialogue, scripted hold, down, executing — or weapon
        /// sheathed), else the first failing condition of <c>PlayerStateManager.CanAttack</c>; null when none fails.
        /// Does not gate anything: <c>CanAttack()</c> stays the only gate.
        /// </summary>
        public static string AttackRefusalReason(bool busy, bool inCombat, bool swimming, bool drinking, bool airborne,
            bool blocking, bool dodging, bool switchingWeapon)
        {
            if (busy || !inCombat) return null;
            if (swimming) return "swimming";
            if (drinking) return "drinking";
            if (airborne) return "airborne";
            if (blocking) return "blocking";
            if (dodging) return "dodging";
            if (switchingWeapon) return "drawing / sheathing";
            return null;
        }

        /// <summary>
        /// Why a refused block press is worth a warning, same rule as <see cref="AttackRefusalReason"/>: null when the press
        /// was expected (player busy or weapon sheathed), else the first failing condition of
        /// <c>PlayerStateManager.CanBlock</c>; null when none fails. Does not gate anything.
        /// </summary>
        public static string BlockRefusalReason(bool busy, bool inCombat, bool swimming, bool drinking, bool airborne,
            bool dodging, bool switchingWeapon)
        {
            if (busy || !inCombat) return null;
            if (swimming) return "swimming";
            if (drinking) return "drinking";
            if (airborne) return "airborne";
            if (dodging) return "dodging";
            if (switchingWeapon) return "drawing / sheathing";
            return null;
        }

        private void TryAttack()
        {
            if (!_stateManager.CanAttack())
            {
                // Clicks in a menu / dialogue or with the weapon sheathed are expected: refused silently.
                string reason = AttackRefusalReason(_stateManager.IsBusy, _stateManager.IsInCombat,
                    _stateManager.IsSwimming, _stateManager.IsDrinking, _stateManager.IsAirborne, _stateManager.IsBlocking,
                    _stateManager.IsDodging, _stateManager.IsSwitchingWeapon);
                if (reason != null) GameLog.Warn(TAG, $"Cannot attack — {reason}");
                return;
            }

            // Ranged weapon: no combo, no melee hitbox. A shot needs the aim held and the arrow nocked (no hip-fire).
            BowSO bow = EquippedBow;
            if (bow != null)
            {
                // A melee swing still playing (weapon swapped mid-combo) finishes first.
                if (_stateManager.IsAttacking) return;
                if (!_stateManager.IsAiming || !_arrowNocked) return;
                if (!TryFireBow(bow)) return; // refused shot: nothing spent, arrow stays nocked
                _arrowNocked = false;
                _aimProgress = 0f;
                _nockWaitStartTime = Time.time;
                // Fire arrow → Draw arrow → BowAim_State re-nocks. A watchdog-forced nock means the layer is not in
                // BowAim_State: a BowFire set now would latch and replay the release (and re-nock) on its next enter.
                if (!_nockForced) _stateManager.PlayBowFire();
                _nockForced = false;
                return;
            }

            if (IsMaxCombo())
            {
                GameLog.Info(TAG, "Attack input ignored — Max combo");
                return;
            }

            // Story 7.10: If we're attacking but the window has not opened yet (AnimationEvent
            // ComboWindowOpen hasn't fired), ignore new input to prevent re-triggering Attack_1.
            // IsAttacking is true from SetAttacking(true) until SetAttacking(false) or animation exit.
            // Recovery (window closed): a press restarts the combo at Attack_1 instead of being ignored.
            bool isRecoveryRestart = _stateManager.IsAttacking && _attackTracker.IsRecoveryOpen;
            // The kick chains into nothing: a press before its recovery is dropped (it has no combo window to buffer for).
            if (_isKick && _stateManager.IsAttacking && !isRecoveryRestart && !_stateManager.IsAttackBlendingOut)
            {
                GameLog.Info(TAG, "Attack input ignored — kicking");
                return;
            }
            // Already blending out at exit time: Attack_N's own transitions (the restart) are no longer evaluated. End the
            // swing now and take the fresh-press path instead — AnyState → Attack_1 interrupts the blend-out.
            if (isRecoveryRestart && _stateManager.IsAttackBlendingOut)
            {
                CancelAttack();
                isRecoveryRestart = false;
            }
            if (_stateManager.IsAttacking && !_comboWindowOpen && !isRecoveryRestart)
            {
                // A swing is playing and its window is still closed: remember the press, OnComboWindowOpen fires it.
                if (_config != null && _config.comboPressBufferTime > 0f && _attackTracker.ActiveStates > 0)
                {
                    _pressBuffer.Store(AttackClock);
                    GameLog.Info(TAG, "Attack input buffered — fires when the combo window opens");
                }
                else GameLog.Info(TAG, "Attack input ignored — waiting for combo window (animation event)");
                return;
            }

            float staminaCost = MeleeAttackStaminaCost();
            if (!_staminaSystem.HasEnough(staminaCost))
            {
                GameLog.Warn(TAG, $"Cannot attack: insufficient stamina (combo step {_comboStep})");
                ResetAttackCombo();
                return;
            }

            bool consumed = _staminaSystem.Consume(staminaCost);
            if (!consumed)
            {
                GameLog.Error(TAG, "Consume() returned false after HasEnough() passed — StaminaSystem inconsistency");
                EndAttack();
                return;
            }

            if (isRecoveryRestart)
            {
                // Full reset (hitbox closed, combo 0), then a fresh Attack_1 while the old state still plays: the press
                // counts as a chain step so the outgoing state's exit doesn't end the new attack. AttackCancel (set after
                // SetAttacking(true), which clears it) takes the Base Layer Attack_N → Attack_1.
                GameLog.Info(TAG, "Attack recovery — restarting combo");
                CancelAttack();
                ExecuteAttack();
                ManageComboStep();
                _attackTracker.Press(AttackClock, isChainStep: true);
                _stateManager.SetAttackCancel(true);
                return;
            }

            ExecuteAttack();
            ManageComboStep();
            // A cancelled swing (move / block / dodge) may still be blending out: its exit is still to come, so keep it
            // counted — a resync to 0 would let that exit end this new attack.
            _attackTracker.Press(AttackClock, isChainStep: _comboStep > 1 || _attackTracker.ActiveStates > 0);
        }

        private void ExecuteAttack()
        {
            int triggerHash = _comboStep switch
            {
                0 => Attack1Hash,
                1 => Attack2Hash,
                2 => Attack3Hash,
                // Attack_4 (the cross punch) is fists only: no weapon override maps it, so a weapon step past 3 re-fires Attack_3.
                _ => IsUnarmed() ? Attack4Hash : Attack3Hash,
            };
            
            // SetAttacking(true, triggerHash) sets state and fires the animator trigger atomically.
            _stateManager.SetAttacking(true, triggerHash);

            // Story 7.11: hitbox enabled/disabled by HitboxEnable/HitboxDisable animation events.
            // No hitbox bound (e.g. _unarmedHitbox unassigned) — this attack cannot deal damage.
            if (_activeHitbox == null)
                GameLog.Warn(TAG, $"Warning: No active hitbox");
        }

        // Clock of the attack lifecycle (stall watchdog, tracker, combo press buffer): scaled time minus hit-stop freezes, so
        // a freeze never ages an attack or a buffered press (spec-hit-stop-camera-impulse).
        private float AttackClock => _hitStop != null ? _hitStop.LocalTime : Time.time;

        private bool IsMaxCombo()
        {
            // Story 7.10: query combo steps from equipped weapon SO (weapon > 0 overrides archetype); unarmed uses the config
            // Fists: 3, or 4 with Fistfighting Expert (the cross punch takes the finisher from the uppercut).
            int maxSteps = _currentWeaponSO != null ? _currentWeaponSO.ResolvedComboSteps
                : IsUnarmed() ? FistfightingRules.ComboSteps(_config, CurrentFistTier) : _config.unarmedComboSteps;
            return _comboStep == maxSteps;
        }

        private void ManageComboStep()
        {
            if (IsMaxCombo())
            {
                return;
            }
            
            IncreaseAttackCombo();
        }

        private void IncreaseAttackCombo()
        {
            _comboStep++;
            _comboWindowOpen = false;
            // Story 7.10: window timing is now driven by ComboWindowOpen animation event
        }

        private void ResetAttackCombo()
        {
            _comboStep = 0;
            _comboWindowOpen = false;
            _pressBuffer.Clear(); // window closed, attack ended or cancelled: a stored press must not fire later
        }

        private void ExitAttack()
        {
            _stateManager.SetAttacking(false); // also clears pending Attack_1/2/3/4 triggers
            CloseHitWindows();
        }

        // Full end of an attack: combo reset, IsAttacking off, hitbox closed, queued step forgotten.
        private void EndAttack()
        {
            _attackTracker.ClearQueue();
            ResetAttackCombo();
            ExitAttack();
            // No step is playing: a stale hit from a clip still blending out must not use the last step's multipliers.
            _currentAttackIndex = 0;
            _isKick = false;
            _stateManager.SetAttackSpeed(1f); // every end path: a quicker-punch trial speed must not reach the next swing
        }

        /// <summary>
        /// Cancels any attack in progress (dodge). The attack states still exit on their own through the SMB;
        /// those exits are then harmless no-ops.
        /// </summary>
        public void CancelAttack()
        {
            if (!_stateManager.IsAttacking && _comboStep == 0) return;
            EndAttack();
        }

        /// <summary>
        /// Player stance reaction started (PlayerStance): ends the attack and combo, lowers the block (perfect-block
        /// window closed) and ends a bow aim. A held right click does not raise the block again.
        /// </summary>
        public void InterruptForStance()
        {
            if (_stateManager == null) return;
            CancelAttack();
            StopAim();
            if (!_stateManager.IsBlocking) return;
            LowerBlock();
        }

        // No clip: swimming and climbing play full-body, which hides the UpperBody sheathe, so the weapon moves at once.
        private void SheatheAtOnce()
        {
            InterruptForStance();
            if (!_stateManager.IsInCombat && !_stateManager.IsSwitchingWeapon) return;
            ClearPendingEquip(); // the swap's sheathe is cut short without CompleteWeaponSwitch
            _stateManager.EndWeaponSwitch();
            _stateManager.SetInCombat(false);
            if (_equipmentVisuals != null) _equipmentVisuals.SetCombatState(false);
        }

        // Story 7.9: weapon hitbox helpers -------------------------------------------

        // Called by OnVisualsRefreshed GameEventSO — raised at the END of EquipmentVisuals.Refresh(),
        // guaranteeing ActiveWeaponGO is already set before we try to bind.
        private void HandleVisualsRefreshed(bool _)
        {
            // Any equipment change (inventory equip, load, the swap's own Equip — cleared before it) drops a pending swap.
            ClearPendingEquip();
            // Refresh() reassigns runtimeAnimatorController, which resets the Animator without any SMB exit: a swing in
            // flight (equip mid-swing, load) would stay IsAttacking — rooted, no move input — until the watchdog.
            CancelAttack();
            // Equipment changed mid draw / sheathe: the new visual (and animator override) replace the clip in flight.
            CompleteWeaponSwitch();
            // The controller reset below drops the aim states; the player presses aim again.
            StopAim();
            // Refresh() reassigns runtimeAnimatorController, which resets every animator parameter — re-push the
            // stance, or a drawn player stays in LockOn Locomotion and Attack_1 (only taken from CombatIdle) latches.
            if (_stateManager != null) _stateManager.SetInCombat(_stateManager.IsInCombat);
            // The block's source changed under a raised block (shield gained / lost / swapped, bow equipped): lower it, the
            // next press snapshots the new values.
            if (_stateManager != null && _stateManager.IsBlocking && BlockSourceChanged())
            {
                LowerBlock();
                GameLog.Info(TAG, "Block lowered — shield in hand changed or bow equipped");
            }
            // Same source (e.g. fists → two-hander, no shield): the block stays, but the controller reset cleared IsBlocking.
            else if (_stateManager != null && _stateManager.IsBlocking)
                _stateManager.SetBlocking(true, _blockShield != null);
            UnbindWeaponHitbox();
            // Story 7.10: cache weapon SO for comboSteps query
            BindWeaponHitbox();
        }

        private void BindWeaponHitbox()
        {
            _currentWeaponSO = _equipmentSystem?.GetEquipped(EquipmentSlot.Weapon) as WeaponSO;
            if (_equipmentVisuals == null) return;
            var weaponGO = _equipmentVisuals.ActiveWeaponGO;
            if (weaponGO == null)
            {
                BindUnarmedHitbox(); // Unarmed — no weapon visual, bind unarmed hitbox
                return;
            }
            // includeInactive: true — Drawn child may be inactive when weapon is equipped while sheathed
            _activeHitbox = weaponGO.GetComponentInChildren<WeaponHitbox>(true);
            if (_activeHitbox != null)
            {
                _activeHitbox.SetOwner(transform);
                if (_currentWeaponSO != null && _currentWeaponSO.archetype != null)
                    _activeHitbox.DamageType = _currentWeaponSO.archetype.damageType;
                _activeHitbox.OnHit += OnWeaponHit;
            }
            else
                BindUnarmedHitbox(); // Weapon visual exists but has no WeaponHitbox — fallback
        }

        private void BindUnarmedHitbox()
        {
            if (_unarmedHitbox == null && _unarmedHitboxLeft == null)
            {
                GameLog.Warn(TAG, "Unarmed hitbox not assigned — unarmed attacks cannot hit");
                _activeHitbox = null;
                return;
            }
            if (_unarmedBound) UnbindUnarmedHands(); // never subscribe OnHit twice
            _unarmedRight = BindUnarmedHand(_unarmedHitbox);
            _unarmedLeft = BindUnarmedHand(_unarmedHitboxLeft);
            _unarmedBound = true;
            _activeHitbox = _unarmedRight != null ? _unarmedRight : _unarmedLeft;
        }

        private WeaponHitbox BindUnarmedHand(GameObject hitboxGO)
        {
            if (hitboxGO == null) return null;
            hitboxGO.SetActive(true);
            WeaponHitbox hitbox = hitboxGO.GetComponent<WeaponHitbox>();
            if (hitbox == null) return null;
            hitbox.SetOwner(transform);
            hitbox.OnHit += OnWeaponHit;
            return hitbox;
        }

        private void UnbindUnarmedHands()
        {
            UnbindUnarmedHand(_unarmedRight);
            UnbindUnarmedHand(_unarmedLeft);
            _unarmedRight = null;
            _unarmedLeft = null;
            _unarmedBound = false;
            _activeHitbox = null;
        }

        private void UnbindUnarmedHand(WeaponHitbox hitbox)
        {
            if (hitbox == null) return;
            hitbox.Disable();
            hitbox.OnHit -= OnWeaponHit;
        }

        private void UnbindWeaponHitbox()
        {
            _currentWeaponSO = null; // Story 7.10: clear cached weapon SO on unbind
            if (_unarmedBound) UnbindUnarmedHands();
            if (_unarmedHitbox != null) _unarmedHitbox.SetActive(false);
            if (_unarmedHitboxLeft != null) _unarmedHitboxLeft.SetActive(false);
            if (_activeHitbox == null) return;
            _activeHitbox.Disable();
            _activeHitbox.OnHit -= OnWeaponHit;
            _activeHitbox = null;
        }

        // Closes the hit window. Unarmed closes both hands: only the step's hand is ever opened, but no end-of-attack
        // path may depend on which one that was.
        private void CloseHitWindows()
        {
            if (_activeHitbox != null) _activeHitbox.Disable();
            if (_kick != null) _kick.Disable();
            if (!_unarmedBound) return;
            if (_unarmedRight != null) _unarmedRight.Disable();
            if (_unarmedLeft != null) _unarmedLeft.Disable();
        }

        // No weapon equipped. Read the equipment, not _currentWeaponSO (only set by OnVisualsRefreshed — startup race).
        private bool IsUnarmed() => _equipmentSystem != null
            ? !(_equipmentSystem.GetEquipped(EquipmentSlot.Weapon) is WeaponSO)
            : _currentWeaponSO == null;

        // Data of the unarmed step the Animator is playing (hand, forward step, multipliers).
        private UnarmedAttack ResolveUnarmedAttack(int attackIndex) => UnarmedAttack.Resolve(
            _config.unarmedAttacks, attackIndex, UnarmedAttack.Fallback(_config.defaultAttackStep));

        // Unarmed: _activeHitbox becomes the hand of this step. Call with the hit window closed.
        private void SelectUnarmedHand(int attackIndex)
        {
            if (!_unarmedBound || !IsUnarmed()) return;
            bool left = ResolveUnarmedAttack(attackIndex).hand == WeaponHand.Left;
            WeaponHitbox wanted = left ? _unarmedLeft : _unarmedRight;
            if (wanted == null)
            {
                wanted = left ? _unarmedRight : _unarmedLeft;
                if (!_warnedMissingHand)
                {
                    _warnedMissingHand = true;
                    GameLog.Warn(TAG, $"No {(left ? "left" : "right")}-hand unarmed hitbox — using the other hand");
                }
            }
            _activeHitbox = wanted;
        }

        // The foot hitbox only opens on a kick; the kick's damage, stance and rule (KickRules) are the same in every mode.
        private void OnKickHit(IDamageable target, HitboxContact contact)
        {
            if (!_isKick) return;
            float damage = DamageMath.WeaponRaw(_config.unarmedDamage, ScalingStatValue(StatType.Strength))
                           * Mathf.Max(0f, _config.kickDamageMultiplier);
            float strengthDelta = _playerStats != null && _progressionConfig != null
                ? _playerStats.Strength - _progressionConfig.baseStrength : 0f;
            float stance = StanceMath.ComputeMeleeStanceDamage(_config.kickStanceDamage, strengthDelta,
                _config.stancePerStrength, 1f);
            ResolveHit(target, contact.Point, damage, stance, canKnockDown: true, melee: true, contact.DamageType,
                contact.Velocity, kick: true);
        }

        private void OnWeaponHit(IDamageable target, HitboxContact contact)
        {
            float damage = ComputeEffectiveDamage();
            ResolveHit(target, contact.Point, damage, ComputeMeleeStanceDamage(), MeleeCanKnockDown(), melee: true,
                contact.DamageType, contact.Velocity);
        }

        // Mirrors EntityBrain.ExecuteAttack: TryReceiveHit first, damage only when NotBlocked.
        // Shared by melee hitboxes and arrows (arrow damage is snapshotted at fire time). Melee contacts raise the hit-stop.
        // The hit effect is raised with the hit sound (spec-combat-hit-effects); velocity = the hitbox's (melee) or the
        // arrow's flight velocity (arrows).
        private void ResolveHit(IDamageable target, Vector3 hitPoint, float damage, float stanceDamage, bool canKnockDown,
            bool melee, DamageType damageType, Vector3 velocity, bool kick = false)
        {
            if (this == null) return; // arrow landing after the player was destroyed
            if (target == null || target.IsDead) return;
            HitResult result = target.TryReceiveHit(gameObject);
            PlayHitSound(result, hitPoint);
            HitEffectRaiser.Raise(_onHitEffectRequested, result, damageType, gameObject, target, hitPoint, velocity);
            // A kick on a regular block (spec-arena-fights-1-kick): no health damage, but the full stance damage, knockdown
            // included — the kick breaks the guard. Parries and dodges go the usual way below.
            if (kick && result == HitResult.Blocked)
            {
                StanceReaction blockedReaction = StanceReaction.None;
                if (KickRules.Resolve(result).DealsStanceDamage && target is Component kickedBlocker &&
                    kickedBlocker.TryGetComponent(out IStanceTarget kickedStance))
                    blockedReaction = kickedStance.ApplyStanceDamage(stanceDamage, canKnockDown);
                RaiseImpact(target, result,
                    (blockedReaction != StanceReaction.None ? CombatImpactFlags.Stagger : CombatImpactFlags.None) |
                    CombatImpactFlags.Kick);
                GameLog.Info(TAG, $"Kick through the guard at {hitPoint} — stance reaction {blockedReaction}");
                return;
            }
            if (result != HitResult.NotBlocked)
            {
                if (melee) RaiseImpact(target, result, kick ? CombatImpactFlags.Kick : CombatImpactFlags.None);
                GameLog.Info(TAG, $"Weapon hit {result} at {hitPoint}");
                // An NPC guard (spec-ai-npc-blocking): a block costs the blocker stance, a parry costs ours.
                if (result == HitResult.Blocked && target is Component blocker &&
                    blocker.TryGetComponent(out IStanceTarget blockerStance))
                    blockerStance.ApplyBlockedStanceDamage(stanceDamage);
                else if (result == HitResult.PerfectBlock && _stance != null)
                    _stance.ApplyParriedStanceDamage(_config.parriedStanceDamage);
                return;
            }
            // Sneak attack: an entity that hasn't noticed the player takes bonus damage. The hit itself alerts it
            // (engage, or a damage-alert window for passive / neutral entities), so only the opening hit gets it.
            if (target is Component targetComponent &&
                targetComponent.TryGetComponent(out ISneakAttackTarget sneakTarget))
            {
                if (sneakTarget.IsUnawareOf(gameObject))
                {
                    damage *= _config.sneakAttackDamageMultiplier;
                    GameLog.Info(TAG, $"Sneak attack x{_config.sneakAttackDamageMultiplier}");
                }
                sneakTarget.NotifyHitBy(gameObject);
            }
            bool wasUnconscious = target.IsUnconscious;
            target.TakeDamage(damage, gameObject, damageType);
            GameLog.Info(TAG, $"Weapon hit landed at {hitPoint} ({damage} dmg)");
            // Stance after health: the damage reaction acquires the attacker first; a lethal or knockout hit skips stance.
            StanceReaction reaction = StanceReaction.None;
            if (!target.IsDead && !target.IsUnconscious && target is Component stanceComponent &&
                stanceComponent.TryGetComponent(out IStanceTarget stanceTarget))
                reaction = stanceTarget.ApplyStanceDamage(stanceDamage, canKnockDown);
            if (!melee) return;
            CombatImpactFlags flags = kick ? CombatImpactFlags.Kick : CombatImpactFlags.None;
            if (IsMaxCombo()) flags |= CombatImpactFlags.Finisher;
            if (reaction != StanceReaction.None) flags |= CombatImpactFlags.Stagger;
            if (target.IsDead || (!wasUnconscious && target.IsUnconscious)) flags |= CombatImpactFlags.Kill;
            RaiseImpact(target, result, flags);
        }

        // Hit-stop / camera impulse of a melee contact (CombatImpactFeedback). Dodged raises nothing.
        private void RaiseImpact(IDamageable target, HitResult result, CombatImpactFlags flags)
        {
            if (_onCombatImpact == null || target is not Component victim || victim == null) return;
            if (!CombatImpact.TryKindOf(result, out CombatImpactKind kind)) return;
            _onCombatImpact.Raise(new CombatImpact(gameObject, victim.gameObject, kind, flags));
        }

        // Bow ------------------------------------------------------------------------

        // Gate order: cooldown → stamina → ammo → consume stamina → consume ammo → fire. Nothing is spent on a
        // refused shot (ammo is checked before stamina is consumed, and consumed only after it succeeded).
        // Returns true when an arrow was fired.
        private bool TryFireBow(BowSO bow)
        {
            if (Time.time < _nextBowShotTime) return false;

            if (!bow.IsConfigured)
            {
                GameLog.Error(TAG, $"Bow '{bow.name}' has no ammoItem or projectilePrefab — cannot fire");
                return false;
            }
            if (_inventory == null)
            {
                GameLog.Error(TAG, "InventorySystem not assigned — bow cannot fire");
                return false;
            }

            if (!_staminaSystem.HasEnough(_config.attackStaminaCost))
            {
                GameLog.Warn(TAG, "Cannot fire: insufficient stamina");
                return false;
            }

            if (_inventory.CountOf(bow.ammoItem) <= 0)
            {
                GameLog.Info(TAG, "Cannot fire: out of ammo");
                _onCombatNotification?.Raise(OUT_OF_AMMO_MESSAGE);
                return false;
            }

            if (!_staminaSystem.Consume(_config.attackStaminaCost))
            {
                GameLog.Error(TAG, "Consume() returned false after HasEnough() passed — StaminaSystem inconsistency");
                return false;
            }
            _inventory.TryConsume(bow.ammoItem);
            _nextBowShotTime = Time.time + bow.fireCooldown;
            FireArrow(bow);
            return true;
        }

        /// <summary><see cref="IMeleeThreat"/>: a melee swing (never a bow shot) an NPC guard can read.</summary>
        /// <summary>
        /// Seconds before Q can kick again (<c>CombatConfigSO.kickCooldown</c> from the last kick's start, on
        /// <see cref="AttackClock"/>); 0 = ready. Read by the HUD.
        /// </summary>
        public float KickCooldownRemaining => _config == null ? 0f
            : KickRules.CooldownRemaining(AttackClock, _lastKickTime, _config.kickCooldown);

        public bool IsMeleeAttacking => _stateManager != null && _stateManager.IsAttacking && (EquippedBow == null || _isKick);

        /// <summary><see cref="IMeleeThreat"/>: the current step's hit window opened (re-opens per combo step).</summary>
        public bool IsMeleeCommitted => _stateManager != null && _stateManager.IsAttackCommitted;

        /// <summary><see cref="ICombatTells"/>: the guard is up (read by NPC fighters that kick a held guard).</summary>
        public bool IsGuarding => _stateManager != null && _stateManager.IsBlocking;

        /// <summary><see cref="ICombatTells"/>: a potion is being drunk (read by NPC fighters that press a healing target).</summary>
        public bool IsHealing => _stateManager != null && _stateManager.IsDrinking;

        // Equipped bow — read from the equipment, not _currentWeaponSO (that cache is only set by OnVisualsRefreshed and
        // is null after a disable/enable). Null for melee / unarmed.
        private BowSO EquippedBow =>
            _equipmentSystem != null ? _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as BowSO : null;

        // Right click with a bow drawn: Draw arrow → Aim Overdraw (loop); the arrow is nocked at BowAim_State enter.
        private void StartAim()
        {
            if (_stateManager.IsAiming || !_stateManager.CanAim()) return;
            _arrowNocked = false;
            _nockForced = false;
            _aimProgress = 0f;
            _nockWaitStartTime = Time.time;
            _stateManager.SetAiming(true);
            GameLog.Info(TAG, "Bow aim started");
        }

        private void StopAim()
        {
            if (_stateManager == null || !_stateManager.IsAiming) return;
            _stateManager.SetAiming(false);
            _arrowNocked = false;
            GameLog.Info(TAG, "Bow aim ended");
        }

        // Any interrupt (dodge, jump, R, menu / dialogue, death, sheathed, bow unequipped) ends the aim for good: a
        // still-held right click does not resume it (Block.started only fires on a new press).
        private void UpdateBowAim()
        {
            if (!_stateManager.IsAiming) return;
            if (!_stateManager.CanAim() || EquippedBow == null)
            {
                StopAim();
                return;
            }
            // Watchdog: a lost BowAim_State enter (trigger not taken, controller swapped) would lock every shot.
            if (!_arrowNocked && Time.time - _nockWaitStartTime > _config.bowNockTimeout)
            {
                GameLog.Warn(TAG, $"Bow nock stalled ({_config.bowNockTimeout:F2}s without BowAim_State enter) — forcing nock");
                _arrowNocked = true;
                _nockForced = true;
            }
            // Spread: full until the nock, then shrinks while still / widens back while moving.
            if (_arrowNocked)
                _aimProgress = BowSpreadMath.StepProgress(_aimProgress, Time.deltaTime, _config.aimSpreadShrinkDuration,
                    IsMovingForSpread(), _config.aimMoveWidenMultiplier);
        }

        private bool IsMovingForSpread()
        {
            if (_characterController == null) return false;
            Vector3 velocity = _characterController.velocity;
            velocity.y = 0f;
            float threshold = _config.aimMoveSpeedThreshold;
            return velocity.sqrMagnitude > threshold * threshold;
        }

        // Crosshair camera, re-resolved after a reload (the camera may also appear after this Awake).
        private Camera _camera
        {
            get
            {
                if (_cachedCamera == null) _cachedCamera = Camera.main;
                return _cachedCamera;
            }
        }

        /// <summary>The camera the crosshair ray (and so the spread cone) is cast from; null when there is none.</summary>
        public Camera AimCamera => _camera;

        /// <summary>
        /// Current aim spread cone half-angle (degrees) for the HUD ring. False when not aiming a bow or without a
        /// camera (the ring is hidden).
        /// </summary>
        public bool TryGetAimSpread(out float angleDeg)
        {
            angleDeg = 0f;
            if (_config == null || _stateManager == null || !_stateManager.IsAiming || _camera == null) return false;
            if (EquippedBow == null) return false;
            angleDeg = BowSpreadMath.SpreadAngle(_arrowNocked ? _aimProgress : 0f, _config.aimSpreadMaxAngle);
            return true;
        }

        private void FireArrow(BowSO bow)
        {
            Vector3 origin = GetLaunchOrigin();
            // The shot goes through a uniformly random point of the current spread cone around the crosshair ray.
            float spread = BowSpreadMath.SpreadAngle(_aimProgress, _config.aimSpreadMaxAngle);
            Vector3 direction = GetAimPoint(bow.maxAimDistance, spread) - origin;
            if (direction.sqrMagnitude < MIN_AIM_DIRECTION_SQR) direction = transform.forward;
            if (spread > 0f)
            {
                // A sampled ray grazing a near edge the centre ray missed would bend the shot (bow → near point) far
                // beyond the cone: keep it within the spread of the bow → crosshair point direction.
                Vector3 centre = GetAimPoint(bow.maxAimDistance) - origin;
                if (centre.sqrMagnitude >= MIN_AIM_DIRECTION_SQR)
                    direction = BowSpreadMath.ClampToCone(centre, direction, spread);
            }

            GameObject go = Instantiate(bow.projectilePrefab, origin, Quaternion.LookRotation(direction));
            if (!go.TryGetComponent(out ArrowProjectile projectile))
            {
                GameLog.Error(TAG, $"Projectile prefab '{bow.projectilePrefab.name}' has no ArrowProjectile");
                Destroy(go);
                return;
            }

            float damage = ComputeRangedDamage(bow);
            float stanceDamage = bow.ResolvedStanceDamage; // snapshotted like damage; no Strength / finisher
            bool canKnockDown = bow.ResolvedCanKnockDown;
            projectile.Launch(transform, direction, bow.projectileSpeed, bow.projectileLifetime,
                (target, point) => ResolveHit(target, point, damage, stanceDamage, canKnockDown, melee: false,
                    DamageType.Pierce, ArrowFlightVelocity(origin, point, bow.projectileSpeed)),
                bow.ammoItem.worldItemPrefab, bow.gravityScale, bow.gravityDelay, bow.gravityRampTime);
            GameLog.Info(TAG, $"Arrow fired ({damage} dmg, spread {spread:F1}°), {_inventory.CountOf(bow.ammoItem)} left");
        }

        // Equipped bow (hand socket while drawn); falls back to chest height in front of the player.
        private Vector3 GetLaunchOrigin()
        {
            GameObject weapon = _equipmentVisuals != null ? _equipmentVisuals.ActiveWeaponGO : null;
            return weapon != null ? weapon.transform.position : transform.position + Vector3.up * FALLBACK_LAUNCH_HEIGHT;
        }

        /// <summary>
        /// Crosshair aim point for the equipped bow (same ray as the shot). False when no bow is equipped or there is
        /// no camera (the fallback point follows the body facing, not the crosshair).
        /// </summary>
        public bool TryGetAimPoint(out Vector3 point)
        {
            BowSO bow = EquippedBow;
            if (bow == null || _camera == null)
            {
                point = default;
                return false;
            }
            point = GetAimPoint(bow.maxAimDistance);
            return true;
        }

        /// <summary><see cref="IBowAimSource"/>: the bow aim is up (BowAimCorrection blends in).</summary>
        public bool IsBowAiming => _stateManager != null && _stateManager.IsAiming;

        /// <summary><see cref="IBowAimSource"/>: the crosshair aim point, on the camera's forward ray.</summary>
        public bool TryGetBowAim(out Vector3 point, out Ray viewRay)
        {
            viewRay = default;
            if (!TryGetAimPoint(out point)) return false;
            Transform cam = _camera.transform;
            viewRay = new Ray(cam.position, cam.forward);
            return true;
        }

        // Crosshair (viewport centre) ray, skipping the player's own colliders and everything between the camera and
        // the player (a wall behind the OTS camera, an NPC behind the player); nothing hit → max range.
        // spreadDeg > 0 → the ray goes through a uniformly random point of that cone around the crosshair ray.
        private Vector3 GetAimPoint(float maxDistance, float spreadDeg = 0f)
        {
            Camera cam = _camera;
            if (cam == null)
            {
                Vector3 forward = spreadDeg > 0f
                    ? BowSpreadMath.SampleCone(transform.forward, spreadDeg, Random.value, Random.value)
                    : transform.forward;
                return transform.position + Vector3.up * FALLBACK_LAUNCH_HEIGHT + forward * maxDistance;
            }

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (spreadDeg > 0f)
                ray.direction = BowSpreadMath.SampleCone(ray.direction, spreadDeg, Random.value, Random.value);
            float minDistance = Mathf.Max(0f, Vector3.Dot(transform.position - ray.origin, ray.direction));
            int count = Physics.RaycastNonAlloc(ray, _aimBuffer, maxDistance, _aimLayers,
                QueryTriggerInteraction.Collide);
            float best = maxDistance;
            for (int i = 0; i < count; i++)
            {
                Collider col = _aimBuffer[i].collider;
                if (col.transform.IsChildOf(transform)) continue;
                if (_aimBuffer[i].distance < minDistance) continue;
                // Zones / interaction triggers don't stop the aim — only solid colliders and hurtboxes do.
                if (col.isTrigger && col.gameObject.layer != _hurtboxLayer) continue;
                if (_aimBuffer[i].distance < best) best = _aimBuffer[i].distance;
            }
            return ray.GetPoint(best);
        }

        /// <summary>Bow damage: bow damage + its scaling stat (Dexterity), 1:1.</summary>
        private float ComputeRangedDamage(BowSO bow) => DamageMath.WeaponRaw(bow.damageBonus, ScalingStatValue(bow.scalingStat));

        private int ScalingStatValue(StatType stat) => _playerStats != null ? _playerStats.GetStat(stat) : 0;

        // Story 7.10: public methods called by AnimationEventReceiver ----------------

        public void OnComboWindowOpen()
        {
            // Guard: after a cancel (dodge) or a forced end, the outgoing clip keeps firing events while it
            // blends out. A stale ComboWindowOpen must be ignored, otherwise _comboWindowOpen becomes true
            // while IsAttacking is false, allowing TryAttack() to start a new chain mid-animation.
            _attackTracker.Event(AttackClock);
            if (!_stateManager.IsAttacking) return;
            _comboWindowOpen = true;
            GameLog.Info(TAG, $"Combo window opened — step {_comboStep} ready");
            // A press made during the swing fires now, so a buffered chain always starts at the window open.
            if (_config != null && _pressBuffer.Consume(AttackClock, _config.comboPressBufferTime)) TryAttack();
        }

        public void OnComboWindowClose()
        {
            _attackTracker.Event(AttackClock);
            // Next step queued, or this is the OUTGOING clip's close event firing during the crossfade
            // (e.g. Uppercut's 0.93 inside the Attack_2 → Attack_3 blend) — not an expired window.
            if (_attackTracker.ShouldIgnoreWindowClose) return;
            ResetAttackCombo();
            // Recovery: move input or a new press may now cancel the swing (Update / TryAttack).
            if (_stateManager != null && _stateManager.IsAttacking) _attackTracker.OpenRecovery();
            GameLog.Info(TAG, "Combo window closed");
        }

        public void OnHitboxEnable()
        {
            _attackTracker.Event(AttackClock);
            // Same guard as OnComboWindowOpen: a cancelled / force-ended attack still blending out must not
            // reopen the hit window (phantom hits during the dodge).
            if (!_stateManager.IsAttacking) return;
            _stateManager.SetAttackCommitted(true); // the swing is committed: wind-up steering ends
            ApplyPunchSpeed(PunchPhase.Strike);
            if (_isKick)
            {
                if (_kick != null) _kick.Enable();
            }
            else if (_activeHitbox != null) _activeHitbox.Enable();
            // Emitter = this: the swing's cooldown is the player's own, so an NPC whoosh can't swallow it (spec-npc-swing-whooshes).
            PlaySfx(SwingCue(), transform.position, this);
        }

        public void OnHitboxDisable()  // Story 7.11
        {
            _attackTracker.Event(AttackClock);
            CloseHitWindows();
            if (_stateManager != null && _stateManager.IsAttacking) ApplyPunchSpeed(PunchPhase.Recovery);
        }

        /// <summary>Fistfighting tier the player has learned (spec-arena-fights-2-fistfighting); None without PlayerSkills.</summary>
        public FistTier CurrentFistTier => _skills == null || _config == null ? FistTier.None
            : FistfightingRules.Tier(_skills.HasSkill(_config.fistBeginnerSkillId), _skills.HasSkill(_config.fistExpertSkillId));

        // Quicker-punch trial: the Animator's AttackSpeed for this phase of an unarmed punch; 1 for weapons and the kick.
        private void ApplyPunchSpeed(PunchPhase phase)
        {
            if (_stateManager == null || _config == null) return;
            float speed = !_isKick && IsUnarmed()
                ? FistfightingRules.AttackSpeed(_config.unarmedSpeedMode, phase, _config.unarmedRecoverySpeed, _config.unarmedClipSpeed)
                : 1f;
            _stateManager.SetAttackSpeed(speed);
        }

        /// <summary>
        /// Called by SMB_AttackState.OnStateEnter — animator confirmed this attack state started.
        /// Guarantees hitbox is disabled at state entry (safety net for back-to-back attacks
        /// where the exit cleanup was skipped because we transitioned directly to this state).
        /// Does NOT set IsAttacking — that is owned by input (ExecuteAttack).
        /// </summary>
        public void OnAttackStateEntered(int attackIndex)
        {
            _attackTracker.Enter(AttackClock);
            CloseHitWindows();
            _comboWindowOpen = false;
            _pressBuffer.Clear(); // a press belongs to the swing it was made in
            if (_stateManager == null || _config == null) return; // Awake disabled us; SMBs still call in
            _stateManager.SetAttackCancel(false); // a restart's flag must not cut this step through its AttackCancel exit
            if (!_stateManager.IsAttacking) return; // stale enter after a cancel: no steering, no step
            _currentAttackIndex = attackIndex;
            SelectUnarmedHand(attackIndex); // window closed above, so the hand can change
            _stateManager.SetAttackCommitted(false);   // new combo step: its wind-up can steer again
            BeginAttackMovement(ResolveAttackStep(attackIndex));
            ApplyPunchSpeed(PunchPhase.WindUp);
        }

        // One owner per attack state: the clip's root motion (step.rootMotionScale > 0) or the scripted step. Starting one
        // stops the other, so a combo step never inherits the previous step's movement.
        private void BeginAttackMovement(AttackStep step)
        {
            // Begin is told about every attack state: scale 0 stops it and records that this attack is scripted, which
            // decides whether the next crossfade's root motion is applied. False = scripted step, or it can't run.
            bool useRootMotion = _actionRootMotion != null && _actionRootMotion.Begin(step.rootMotionScale);
            if (_attackStep != null) _attackStep.Begin(useRootMotion ? default : step);
        }

        // Forward step of attack state attackIndex (1..3) — shared rule with AI humanoids (CombatConfigSO.ResolveAttackStep).
        // Read the equipment, not _currentWeaponSO: that cache is only set by OnVisualsRefreshed (startup race).
        private AttackStep ResolveAttackStep(int attackIndex)
        {
            WeaponSO weapon = _equipmentSystem != null ? _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as WeaponSO : null;
            return _config.ResolveAttackStep(weapon, attackIndex);
        }

        /// <summary>
        /// Called by SMB_AttackState.OnStateExit for every attack state. The attack ends only when no attack
        /// state is left (a combo crossfade enters the next state before the previous one exits). Guarantees
        /// hitbox off and combo reset for interrupts (dodge/stagger/death) and for presses the Animator
        /// never took (e.g. during the uninterruptible blend-out to CombatIdle).
        /// </summary>
        public void OnAttackStateExited()
        {
            if (!_attackTracker.Exit(AttackClock)) return; // chain in flight
            EndAttack();
        }

        /// <summary>WeaponSwap clip event — the hand reached the hilt / sheath: move the weapon visual now.</summary>
        public void OnWeaponSwapEvent()
        {
            // Draw / sheathe sound only on the real clip event (not the interrupt nets / watchdog), armed, non-bow.
            WeaponSO weapon = EquippedWeapon();
            if (_stateManager != null && _stateManager.IsSwitchingWeapon && weapon != null &&
                weapon is not BowSO && _combatAudio != null)
                PlaySfx(_stateManager.IsInCombat ? _combatAudio.draw : _combatAudio.sheathe, transform.position);
            CompleteWeaponSwitch();
        }

        /// <summary>Called by SMB_BowAimState.OnStateEnter — the aim pose is reached: the arrow is nocked.</summary>
        public void OnBowAimEntered()
        {
            if (_stateManager == null || !_stateManager.IsAiming) return; // stale enter after a release
            _arrowNocked = true;
            _nockForced = false;
        }

        /// <summary>
        /// Called by SMB_WeaponSwitchState.OnStateExit — safety net when the clip was interrupted before its event.
        /// Only the state matching the switch in flight completes it: after R is re-pressed, the previous state still
        /// blending out must not finish the new switch early.
        /// </summary>
        public void OnWeaponSwitchStateExited(bool drawState)
        {
            if (drawState != _pendingDraw) return;
            CompleteWeaponSwitch();
        }

        // ----------------------------------------------------------------------------

        // Audio ----------------------------------------------------------------------

        // Read live, not _currentWeaponSO: that cache is only set on visuals refresh (startup race, see ResolveAttackStep).
        private WeaponSO EquippedWeapon() =>
            _equipmentSystem != null ? _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as WeaponSO : null;

        /// <summary>A block / parry shows sparks: a shield in hand or a melee weapon equipped (fists → thud).</summary>
        public bool HasBlockGear => HitEffectRules.HasBlockGear(HeldShield() != null, EquippedWeapon() != null, EquippedBow != null);

        /// <summary>Approximate arrow velocity at impact for the pierce jet: launch → hit point at the launch speed.</summary>
        public static Vector3 ArrowFlightVelocity(Vector3 launch, Vector3 hit, float speed)
        {
            Vector3 path = hit - launch;
            return path.sqrMagnitude > 1e-6f ? path.normalized * speed : Vector3.zero;
        }

        // Equipped weapon's archetype swing, unarmed swing when no weapon.
        private SoundCueSO SwingCue()
        {
            WeaponSO weapon = EquippedWeapon();
            if (weapon != null) return weapon.archetype != null ? weapon.archetype.swingSound : null;
            return _combatAudio != null ? _combatAudio.unarmedSwing : null;
        }

        private void PlayHitSound(HitResult result, Vector3 hitPoint)
        {
            if (_combatAudio == null) return;
            PlaySfx(_combatAudio.ForHit(result), hitPoint);
        }

        private void PlaySfx(SoundCueSO cue, Vector3 position, Object emitter = null)
        {
            if (_onSfxRequested != null) _onSfxRequested.Play(cue, position, emitter);
        }

        // Moves the weapon visual to match IsInCombat and releases the switch lock. No-op when no switch is in flight
        // (late events / exits, or a load that already forced the sheathed stance).
        private void CompleteWeaponSwitch()
        {
            if (_stateManager == null || !_stateManager.IsSwitchingWeapon) return;
            _stateManager.EndWeaponSwitch(); // lock released first — a throwing visual must not leave R locked
            if (_equipmentVisuals != null) _equipmentVisuals.SetCombatState(_stateManager.IsInCombat); // Unity null: may be destroyed on unload
            if (_pendingEquip == null) return;
            if (_stateManager.IsInCombat) { _pendingEquip = null; return; } // a draw completed: not the swap's sheathe
            _swapSheathed = true; // finished from Update: never inside an animation callback, never mid-dodge / knockdown
        }

        private void UpdatePendingEquipSwap()
        {
            if (_pendingEquip == null || !_swapSheathed) return;
            if (_stateManager.IsDead) { ClearPendingEquip(); return; }
            // Interrupted (dodge, jump, stagger, knockdown...): wait until the player is free, then equip and draw with the clip.
            if (!_stateManager.CanChangeEquipment() || _stateManager.IsIncapacitated || _stateManager.IsExecuting
                || _stateManager.IsInDialogue) return;
            FinishEquipSwap();
        }

        private void ClearPendingEquip()
        {
            _pendingEquip = null;
            _swapSheathed = false;
        }

        // Action bar, weapon drawn (spec-action-bar-equip-swap): sheathe → equip at the sheathe's end → draw. With fists
        // drawn (no weapon) there is nothing to sheathe: a weapon is equipped and drawn at once, a shield just equipped.
        private void HandleEquipSwapRequested(ItemSO item)
        {
            if (item == null || _equipmentSystem == null || _stateManager == null) return;
            if (!_stateManager.CanChangeEquipment() || _stateManager.IsIncapacitated || _stateManager.IsExecuting)
            {
                GameLog.Info(TAG, $"Equip swap refused — player busy ({item.itemName})");
                return;
            }
            StopAim();
            if (!_stateManager.IsInCombat)
            {
                _equipmentSystem.Equip(item); // sheathed meanwhile: no clip needed
                return;
            }
            if (_equipmentSystem.GetEquipped(EquipmentSlot.Weapon) == null)
            {
                if (item is not WeaponSO)
                {
                    _equipmentSystem.Equip(item); // fists never hold the shield: it goes on the back
                    return;
                }
                // Drop the fists stance silently (no visual to move), equip, then play only the draw.
                _stateManager.SetInCombat(false);
                if (_equipmentVisuals != null) _equipmentVisuals.SetCombatState(false);
                _equipmentSystem.Equip(item);
                BeginDraw(legStep: false); // the legs already stand in the combat stance: no step from the standing pose
                return;
            }
            _pendingEquip = item;
            _swapSheathed = false;
            _pendingDraw = false;
            _weaponSwitchStartTime = Time.time;
            _stateManager.SetInCombat(false);
            _stateManager.BeginWeaponSwitch(false, _config.weaponSwitchAnimSpeed, WantsSwitchStep());
            GameLog.Info(TAG, $"Equip swap: sheathing before equipping {item.itemName}");
        }

        // The swap's sheathe is done (clip event or a net): equip, then draw — after Equip returns, since its visuals refresh
        // swaps the animator controller and resets every trigger.
        private void FinishEquipSwap()
        {
            ItemSO item = _pendingEquip;
            ClearPendingEquip();
            if (!InventoryContains(item))
            {
                GameLog.Warn(TAG, $"Equip swap: {item.itemName} is no longer in the inventory — staying sheathed");
                return;
            }
            _equipmentSystem.Equip(item);
            // A shield that pushed a bow / two-hander back leaves no weapon: fists never draw it — stay sheathed.
            if (_equipmentSystem.GetEquipped(EquipmentSlot.Weapon) != null) BeginDraw();
        }

        private void BeginDraw(bool legStep = true)
        {
            _pendingDraw = true;
            _weaponSwitchStartTime = Time.time;
            _stateManager.SetInCombat(true);
            _stateManager.BeginWeaponSwitch(true, _config.weaponSwitchAnimSpeed, legStep && WantsSwitchStep());
        }

        // Leg step under the draw / sheathe (spec-sword-drawn-animation-polish): the equipped weapon's family stands in its
        // own stance (sword) and the player is standing still on the ground.
        private bool WantsSwitchStep()
        {
            WeaponSO weapon = _equipmentSystem != null ? _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as WeaponSO : null;
            bool ownStance = weapon != null && weapon.archetype != null && weapon.archetype.fullBodyCombatLocomotion;
            bool moving = _input != null
                && _input.Player.Move.ReadValue<Vector2>().sqrMagnitude > WeaponSwitchStepRule.MOVE_INPUT_SQR;
            return WeaponSwitchStepRule.ShouldStep(ownStance, moving, _stateManager.IsAirborne, _stateManager.IsSneaking,
                _stateManager.IsSwimming);
        }

        private bool InventoryContains(ItemSO item)
        {
            if (_inventory == null) return true; // let Equip report it
            var items = _inventory.Items;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Item == item) return true;
            return false;
        }

        // ----------------------------------------------------------------------------

        /// <summary>
        /// Raw melee damage: weapon damage + its scaling stat, 1:1, × CombatConfigSO.weaponFinisherDamageMultiplier on the
        /// combo's last blow. Fists are a weapon too, with their own multiplier per blow:
        /// (CombatConfigSO.unarmedDamage + Strength) × the combo step's multiplier. No allocations.
        /// </summary>
        private float ComputeEffectiveDamage()
        {
            WeaponSO weapon = EquippedWeapon();
            return weapon != null
                ? DamageMath.WeaponBlow(weapon.damageBonus, ScalingStatValue(weapon.scalingStat), IsMaxCombo(),
                    _config.weaponFinisherDamageMultiplier)
                : DamageMath.WeaponRaw(_config.unarmedDamage, ScalingStatValue(StatType.Strength))
                  * Mathf.Max(0f, ResolveUnarmedAttack(_currentAttackIndex).damageMultiplier)
                  * FistfightingRules.DamageMultiplier(_config, CurrentFistTier);
        }

        /// <summary>
        /// Melee stance damage: equipped weapon's resolved value (unarmed: config) + Strength bonus, × finisher
        /// multiplier on the last combo step. See StanceMath.ComputeMeleeStanceDamage.
        /// </summary>
        private float ComputeMeleeStanceDamage()
        {
            bool unarmed = IsUnarmed();
            float baseStance = !unarmed && _currentWeaponSO != null ? _currentWeaponSO.ResolvedStanceDamage : _config.unarmedStanceDamage;
            float strengthDelta = _playerStats != null && _progressionConfig != null
                ? _playerStats.Strength - _progressionConfig.baseStrength : 0f;
            // Unarmed: each step carries its own multiplier (finisher > 1), replacing the global finisher one.
            if (unarmed)
                return StanceMath.ComputeMeleeStanceDamage(baseStance, strengthDelta, _config.stancePerStrength,
                    ResolveUnarmedAttack(_currentAttackIndex).stanceMultiplier);
            return StanceMath.ComputeMeleeStanceDamage(baseStance, strengthDelta, _config.stancePerStrength,
                IsMaxCombo(), _config.finisherStanceMultiplier);
        }

        /// <summary>Melee swing cost: config cost × the equipped weapon's archetype multiplier (fists: × the Fistfighting tier's).</summary>
        private float MeleeAttackStaminaCost() => _config.attackStaminaCost
            * (_currentWeaponSO != null ? _currentWeaponSO.ResolvedAttackStaminaMultiplier
                : IsUnarmed() ? FistfightingRules.StaminaMultiplier(_config, CurrentFistTier) : 1f);

        // Unarmed never knocks down.
        private bool MeleeCanKnockDown() => _currentWeaponSO != null && _currentWeaponSO.ResolvedCanKnockDown;

        /// <summary>
        /// Called by enemy attack code when a hit connects with the player.
        /// Returns PerfectBlock (no stamina cost, stagger attacker), Blocked (stamina consumed),
        /// or NotBlocked (apply full damage). Story 2.7 implements the caller.
        /// A block covers only the front arc (<c>CombatConfigSO.playerBlockArcHalfAngle</c>, spec-player-block-front-arc).
        /// </summary>
        /// <param name="attacker">Who landed the hit (an arrow's shooter): its position decides whether the block covers it.
        /// Null can't be blocked.</param>
        public HitResult TryReceiveHit(GameObject attacker)
        {
            if (_stateManager.IsDodging)
            {
                GameLog.Info(TAG, "Dodge i-frame — hit missed");
                return HitResult.Dodged;
            }

            if (!_stateManager.IsBlocking)
            {
                GameLog.Info(TAG, "Hit received — not blocking");
                StopAim(); // a landed hit breaks the bow aim
                return HitResult.NotBlocked;
            }

            // Fail closed: a block whose source changed since the raise (shield / bow) absorbs nothing.
            if (BlockSourceChanged())
            {
                LowerBlock();
                GameLog.Warn(TAG, "Hit received — block lowered, shield in hand changed or bow equipped");
                return HitResult.NotBlocked;
            }

            // From outside the front arc the hit lands and takes nothing from the block: still up, no stamina, window kept.
            if (attacker == null || !BlockArc.IsInFrontArc(transform.forward,
                    attacker.transform.position - transform.position, _config.playerBlockArcHalfAngle))
            {
                GameLog.Info(TAG, "Hit received — outside the block's front arc");
                return HitResult.NotBlocked;
            }

            if (_isPerfectBlockWindowOpen)
            {
                _isPerfectBlockWindowOpen = false;
                _perfectBlockWindowTimer = 0f;
                GameLog.Info(TAG, "PERFECT BLOCK — no stamina cost, attacker staggers");
                return HitResult.PerfectBlock;
            }

            // Regular block — consume the cost snapshotted at the raise (shield or unshielded)
            bool consumed = _staminaSystem.Consume(_blockStaminaCost);
            if (!consumed)
            {
                // Block broken by hit — stamina exhausted; SetBlocking also clears the animator bool
                LowerBlock();
                GameLog.Warn(TAG, "Block broken by hit — stamina depleted");
                return HitResult.NotBlocked;
            }

            GameLog.Info(TAG, "Block absorbed hit — stamina consumed");
            return HitResult.Blocked;
        }

#if false // DISABLED: debug OnGUI — to be reworked
        private GUIStyle _guiStyle;

        private void DrawAttackRangeDebug()
        {
            if (_config == null) return;
            const int segments = 32;
            float r = _config.attackHitRange;
            Vector3 center = transform.position;
            for (int i = 0; i < segments; i++)
            {
                float a1 = i * Mathf.PI * 2f / segments;
                float a2 = (i + 1) * Mathf.PI * 2f / segments;
                Debug.DrawLine(
                    center + new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r),
                    center + new Vector3(Mathf.Cos(a2) * r, 0f, Mathf.Sin(a2) * r),
                    Color.yellow);
            }
        }

        private void OnGUI()
        {
            if (_config == null || _staminaSystem == null || _stateManager == null) return;
            if (_guiStyle == null) _guiStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            var style = _guiStyle;
            bool canAttack = _staminaSystem.HasEnough(EquippedBow != null ? _config.attackStaminaCost : MeleeAttackStaminaCost());
            string state = canAttack ? "Ready" : "STAMINA EMPTY";
            GUI.Label(new Rect(10, 70, 400, 26), $"Combat: [{state}]", style);
            string windowState = _comboWindowOpen ? "OPEN (animation-event)" : "closed";
            GUI.Label(new Rect(10, 100, 400, 26), $"Combo: step {_comboStep} | {windowState}", style);
            string pbWindow = _isPerfectBlockWindowOpen ? $"PB: {_perfectBlockWindowTimer:F2}s" : "PB: closed";
            GUI.Label(new Rect(10, 130, 400, 26), $"Block: {(_stateManager.IsBlocking ? "RAISED" : "lowered")} | {pbWindow}", style);
            GUI.Label(new Rect(10, 160, 500, 26),
                $"State: Airborne:{_stateManager.IsAirborne} | Blocking:{_stateManager.IsBlocking} | Attacking:{_stateManager.IsAttacking} | InCombat:{_stateManager.IsInCombat}",
                style);
            GUI.Label(new Rect(10, 410, 300, 26), $"DMG: {ComputeEffectiveDamage():F1}", style);
        }
#endif
    }
}
