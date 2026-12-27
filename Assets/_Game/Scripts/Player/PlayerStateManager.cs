using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Single source of truth for player action gating and state.
    /// Exposes: IsAirborne, IsBlocking, IsAttacking, IsDodging, IsBusy, IsInCombat, IsSneaking, IsDead,
    /// IsStaggered / IsKnockedDown (stance reaction, written by PlayerStance).
    /// All Can-do queries (CanAttack, CanBlock, CanDodge, CanJump, CanMove, CanSneak) live here.
    /// Animation side-effects are delegated to PlayerAnimator — this class never touches the Animator directly.
    /// State is written by PlayerCombat and DodgeController; state is read by any system needing action gates.
    /// Story 2.6: Initial implementation.
    /// Story 2.6 (refactor): Animator side-effects moved here from PlayerCombat.
    /// Refactor: Animator calls further delegated to PlayerAnimator; moved to Game.Player namespace.
    /// Attach to the Player prefab root alongside PlayerCombat, DodgeController, StaminaSystem, CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerAnimationDriver))]
    public class PlayerStateManager : MonoBehaviour, Game.Audio.IFootstepGate
    {
        private const string TAG = "[Player]";

        [Tooltip("Grace window after losing isGrounded before the player is considered airborne. " +
                 "Absorbs single-frame ungroundings on slope crests, step edges, and small ledges. " +
                 "Also enables coyote-jump.")]
        [SerializeField] private float _coyoteTime = 0.5f;

        private CharacterController _characterController;
        private PlayerAnimationDriver _playerAnimator;
        private float _lastGroundedTime;
        private int _seatEndFrame = -1;
        private int _climbEndFrame = -1; // the Jump that lets go of a ladder, at its foot too, isn't a jump as well

        /// <summary>
        /// True when the player is airborne after a coyote-time grace window.
        /// Reads as false for <c>_coyoteTime</c> seconds after <see cref="CharacterController.isGrounded"/>
        /// flips to false, so slope crests and small ledges don't trigger fall logic.
        /// Active jumps bypass the window via <see cref="NotifyJumpStarted"/>.
        /// </summary>
        public bool IsAirborne
        {
            get
            {
                if (_characterController == null) return false;
                if (IsSwimming || IsClimbing || _characterController.isGrounded) // floating or holding a ladder is never a fall
                {
                    _lastGroundedTime = Time.time;
                    return false;
                }
                return Time.time - _lastGroundedTime > _coyoteTime;
            }
        }

        /// <summary>
        /// Called by <c>PlayerController</c> when an active jump is initiated.
        /// Expires the coyote window so <see cref="IsAirborne"/> becomes true on the next frame,
        /// preventing the rising/fall animation from being delayed by the grace period.
        /// Coyote time is only meant to absorb passive ungroundings (slopes, ledges), not real jumps.
        /// </summary>
        public void NotifyJumpStarted()
        {
            _lastGroundedTime = float.MinValue;
            SetSneaking(false);
        }

        /// <summary>
        /// Sliding down ground too steep to stand on (<c>SlopeSlide</c>, written by <c>PlayerController</c> every frame it moves
        /// him): no jump, dodge or execution. Not airborne: the controller is grounded on any slope.
        /// </summary>
        public bool IsSliding { get; private set; }

        public void SetSliding(bool value) => IsSliding = value;

        /// <summary>
        /// True when the player cannot perform any action (dead, staggered / knocked down, cursor unlocked, or a dialogue
        /// closed this frame).
        /// </summary>
        public bool IsBusy => IsDead || IsIncapacitated || IsScriptedHold || IsExecuting || IsSeated || IsClimbing || !CursorManager.IsLocked
                              || DialogueEndedThisFrame;

        /// <summary>
        /// Sitting on a <c>Seat</c> (spec-npc-activities-seats): no movement or action until <c>PlayerSeating</c> stands him up
        /// on any move / action input. Part of <see cref="IsBusy"/>; the inventory and the other tabs stay open to him.
        /// Written through <see cref="SetSeated"/>. Not saved (a load stands him up).
        /// </summary>
        public bool IsSeated { get; private set; }

        /// <summary>Base <c>Activity_</c> state played while seated (the seat's clip); 0 when standing.</summary>
        public int SeatedStateHash { get; private set; }

        /// <summary>He got up from a seat this frame: the key that did it does nothing else.</summary>
        public bool StoodUpThisFrame => _seatEndFrame == Time.frameCount;

        /// <summary>Sits down (<paramref name="stateHash"/> = the seat's clip) or stands up. Sitting exits sneak.</summary>
        public void SetSeated(bool value, int stateHash = 0)
        {
            if (value) SetSneaking(false);
            if (IsSeated && !value) _seatEndFrame = Time.frameCount;
            IsSeated = value;
            SeatedStateHash = value ? stateHash : 0;
            GameLog.Info(TAG, $"IsSeated: {value}");
        }

        /// <summary>
        /// On a <c>Ladder</c> (spec-climbable-ladders-arrival-towers): no other movement or action until <c>PlayerClimbing</c>
        /// steps him off or lets go. Part of <see cref="IsBusy"/>. Not saved (a save records an end of the ladder).
        /// </summary>
        public bool IsClimbing { get; private set; }

        /// <summary>Written by <c>PlayerClimbing</c>. Climbing exits sneak. <paramref name="falling"/>: let go in mid-air.</summary>
        public void SetClimbing(bool value, bool falling = false)
        {
            if (IsClimbing == value) return;
            if (value) SetSneaking(false);
            IsClimbing = value;
            if (!value) _climbEndFrame = Time.frameCount;
            _lastGroundedTime = falling ? float.MinValue : Time.time; // let go: falling at once, no jump off thin air
            GameLog.Info(TAG, $"IsClimbing: {value}");
        }

        // A reaction takes the body off the ladder: its trigger can't cut the climb's own blend (PlayerClimbing lets go next).
        private void CutClimbPose()
        {
            if (IsClimbing && _playerAnimator != null) _playerAnimator.StopClimb(true);
        }

        /// <summary>
        /// Playing the execute stomp on an unconscious NPC (spec-execute-unconscious-npc). Written by <c>PlayerExecution</c>
        /// through <see cref="SetExecuting"/>. Part of <see cref="IsBusy"/>: no movement, action or interaction meanwhile.
        /// </summary>
        public bool IsExecuting { get; private set; }

        /// <summary>
        /// True when the player may keep an execute going: not dead, incapacitated, held, airborne or swimming (the align
        /// slide can leave a ledge), cursor locked. Unlike <see cref="IsBusy"/> it ignores <see cref="IsExecuting"/> itself.
        /// </summary>
        public bool CanContinueExecute => !IsDead && !IsIncapacitated && !IsScriptedHold && !IsAirborne && !IsSliding && !IsSwimming
                                          && CursorManager.IsLocked;

        /// <summary>
        /// Held in place by a story sequence (e.g. made to watch the arrival beating): no movement or action, camera free.
        /// Written through <see cref="SetScriptedHold"/>.
        /// </summary>
        public bool IsScriptedHold { get; private set; }

        public void SetScriptedHold(bool value) => IsScriptedHold = value;

        /// <summary>True from death until a save is loaded. Blocks every action through IsBusy.</summary>
        public bool IsDead { get; private set; }

        /// <summary>Footsteps muted while the body moves without walking (roll, attack lunge, stagger / knockdown, slide down a steep slope, death).</summary>
        public bool SuppressFootsteps => IsDead || IsDodging || IsAttacking || IsIncapacitated || IsSwimming || IsExecuting || IsClimbing || IsSliding;

        /// <summary>
        /// Stance reaction (spec-player-stance-stagger-knockdown), written by <c>PlayerStance</c> through
        /// <see cref="BeginStagger"/> / <see cref="BeginKnockDown"/> / <see cref="EndStanceReaction"/>. Blocks every
        /// action and movement through IsBusy.
        /// </summary>
        public bool IsStaggered { get; private set; }
        public bool IsKnockedDown { get; private set; }

        /// <summary>
        /// Knocked out by a non-hostile humanoid (spec-unconscious-knockout), written by <c>PlayerHealth</c> through
        /// <see cref="SetUnconscious"/>. True until the get-up clip ends. Part of <see cref="IsIncapacitated"/>.
        /// </summary>
        public bool IsUnconscious { get; private set; }
        public bool IsIncapacitated => IsStaggered || IsKnockedDown || IsUnconscious;

        // Written by PlayerCombat via SetBlocking / SetAttacking / SetDodging / SetInCombat
        public bool IsBlocking { get; private set; }
        public bool IsAttacking { get; private set; }
        /// <summary>
        /// The current attack step reached its <c>HitboxEnable</c> event: the swing is committed and the player no longer
        /// turns toward the move input (<see cref="CanSteerAttack"/>). Written by PlayerCombat via
        /// <see cref="SetAttackCommitted"/>; cleared by every <see cref="SetAttacking"/> call.
        /// </summary>
        public bool IsAttackCommitted { get; private set; }
        public bool IsDodging { get; private set; }
        public bool IsInCombat { get; private set; }

        /// <summary>
        /// True while any enemy (hostile or neutral brawler) is fighting the player: an active <c>EntityBrain</c> in
        /// Warning / Engaging / Attacking / Searching with the player as its target. Independent of
        /// <see cref="IsInCombat"/> (drawn weapon). Read-only, evaluated once per frame. Gates the aggro movement costs
        /// (<c>PlayerMovementStamina</c>).
        /// </summary>
        public bool IsAggroed
        {
            get
            {
                if (_aggroFrame != Time.frameCount)
                {
                    _aggroFrame = Time.frameCount;
                    _isAggroed = Game.AI.EntityBrain.IsAnyFighting(_factionMember);
                }
                return _isAggroed;
            }
        }

        private Game.AI.FactionMember _factionMember;
        private Game.Inventory.EquipmentVisuals _equipmentVisuals; // resolved lazily: swimming douses a held torch
        private int _aggroFrame = -1;
        private bool _isAggroed;

        /// <summary>
        /// True while a draw / sheathe clip runs, until its weapon swap happens. Locks R, Attack and Block.
        /// Written by PlayerCombat via <see cref="BeginWeaponSwitch"/> / <see cref="EndWeaponSwitch"/>.
        /// </summary>
        public bool IsSwitchingWeapon { get; private set; }

        /// <summary>
        /// True while the bow aim is held (right click with a bow drawn). Written by PlayerCombat via <see cref="SetAiming"/>.
        /// Read by PlayerController (face the camera, walk speed) and CameraController (OTS zoom).
        /// </summary>
        public bool IsAiming { get; private set; }

        /// <summary>
        /// True while in sneak stance. Written by <c>PlayerSneak</c>; cleared by dodge, jump, death and sprint
        /// (<see cref="ExitSneakToSprint"/>). Attacking and blocking keep it.
        /// </summary>
        public bool IsSneaking { get; private set; }

        /// <summary>
        /// True while in surface swim mode. Written by <c>PlayerSwimming</c>; cleared by death. Blocks attack, block, aim,
        /// draw / sheathe, dodge, jump and sneak. PlayerAnimationDriver pushes it to the Animator every frame.
        /// </summary>
        public bool IsSwimming { get; private set; }

        /// <summary>True while the player is in an active dialogue conversation.</summary>
        public bool IsInDialogue { get; private set; }

        /// <summary>
        /// Drinking a potion (spec-potion-drink-animation): written by <c>PlayerPotionDrinker</c>. Blocks attack, block, aim,
        /// dodge, jump, draw / sheathe, execute and sprint; walking stays free (UpperBody clip).
        /// </summary>
        public bool IsDrinking { get; private set; }

        /// <summary>Starts (true) or ends / interrupts (false) a drink and drives the IsDrinking animator bool.</summary>
        public void SetDrinking(bool value)
        {
            IsDrinking = value;
            if (_playerAnimator != null) _playerAnimator.SetDrinking(value);
        }

        /// <summary>
        /// True when a potion drink may start. The open inventory (cursor unlocked) is allowed — not <see cref="IsBusy"/>.
        /// </summary>
        public bool CanDrink() => !IsClimbing && EvaluateCanDrink(IsDead, IsIncapacitated, IsExecuting, IsScriptedHold, IsInDialogue,
            IsDrinking, IsAttacking, IsBlocking, IsDodging, IsAirborne, IsSwimming, IsSwitchingWeapon, IsAiming);

        /// <summary>Pure drink gate (tested in DrinkTimelineTests).</summary>
        public static bool EvaluateCanDrink(bool isDead, bool isIncapacitated, bool isExecuting, bool isScriptedHold,
            bool isInDialogue, bool isDrinking, bool isAttacking, bool isBlocking, bool isDodging, bool isAirborne,
            bool isSwimming, bool isSwitchingWeapon, bool isAiming) =>
            !isDead && !isIncapacitated && !isExecuting && !isScriptedHold && !isInDialogue && !isDrinking && !isAttacking
            && !isBlocking && !isDodging && !isAirborne && !isSwimming && !isSwitchingWeapon && !isAiming;

        /// <summary>
        /// True on the frame a dialogue closed. Dialogue keys fire in input callbacks before Update, so the key
        /// that closed it (E / Space / click) would otherwise also interact, jump or attack once the cursor relocks.
        /// </summary>
        public bool DialogueEndedThisFrame => _dialogueEndedFrame == Time.frameCount;

        private int _dialogueEndedFrame = -1;

        private void Awake()
        {
            _factionMember = GetComponent<Game.AI.FactionMember>();
            if (_factionMember == null)
                GameLog.Warn(TAG, "FactionMember not found on Player — IsAggroed always false");

            _characterController = GetComponent<CharacterController>();
            if (_characterController == null)
            {
                GameLog.Error(TAG, "CharacterController not found on Player — PlayerStateManager disabled");
                enabled = false;
                return;
            }

            _playerAnimator = GetComponent<PlayerAnimationDriver>();
            if (_playerAnimator == null)
            {
                GameLog.Error(TAG, "PlayerAnimationDriver not found on Player — PlayerStateManager disabled");
                enabled = false;
                return;
            }

            _lastGroundedTime = Time.time;
        }

        // ── State setters (called by PlayerCombat / DodgeController) ─────────

        /// <summary>
        /// Sets blocking state and drives the IsBlocking animator bool via PlayerAnimator; <paramref name="shieldInHand"/>
        /// picks the shield guard clip on a raise (spec-one-hand-braced-block).
        /// </summary>
        public void SetBlocking(bool value, bool shieldInHand)
        {
            IsBlocking = value;
            _playerAnimator.SetBlocking(value, shieldInHand);
        }

        /// <summary>
        /// Sets attacking state. When transitioning to true, optionally fires an animator trigger via PlayerAnimator.
        /// Pass the precomputed trigger hash to play the animation; pass 0 to update state only.
        /// Ending an attack also clears pending Attack_1/2/3 triggers — a trigger the Animator never took
        /// would otherwise stay latched and auto-chain (or misfire) the next attack.
        /// </summary>
        public void SetAttacking(bool value, int triggerHash = 0)
        {
            IsAttacking = value;
            IsAttackCommitted = false;
            if (value) _playerAnimator.SetAttackCancel(false); // a recovery cancel's flag must not cut the new swing
            if (value && triggerHash != 0)
                _playerAnimator.PlayAttack(triggerHash);
            else if (!value)
                _playerAnimator.ResetAttackTriggers();
        }

        /// <summary>
        /// Recovery cancel signal (<c>AttackCancel</c> bool): true lets the attack state leave early (restart or
        /// locomotion); cleared by <see cref="SetAttacking"/>(true) and by PlayerCombat on the next attack-state enter.
        /// </summary>
        public void SetAttackCancel(bool value)
        {
            if (_playerAnimator != null) _playerAnimator.SetAttackCancel(value);
        }

        /// <summary>
        /// Speed of the attack states (<c>AttackSpeed</c>, spec-arena-fights-2-fistfighting): written by PlayerCombat per punch
        /// phase, 1 for weapons, the kick and after every attack end.
        /// </summary>
        public void SetAttackSpeed(float value)
        {
            if (_playerAnimator != null) _playerAnimator.SetAttackSpeed(value);
        }

        /// <summary>True while the Base Layer blends out of an attack state into a non-attack state.</summary>
        public bool IsAttackBlendingOut => _playerAnimator != null && _playerAnimator.IsBaseLeavingAttack;

        /// <summary>Commits (true) or re-opens (false, next combo step entered) the wind-up steering of the current attack.</summary>
        public void SetAttackCommitted(bool value) => IsAttackCommitted = value && IsAttacking;

        /// <summary>Sets dodging state and fires the dodge animator trigger via PlayerAnimator.</summary>
        public void SetDodging(bool value, bool isBackwardRoll = false)
        {
            IsDodging = value;
            if (value)
            {
                SetSneaking(false);
                _playerAnimator.PlayDodge(isBackwardRoll);
            }
        }

        /// <summary>Starts (true) or ends / cancels (false) the execute stomp and drives the IsExecuting animator bool.</summary>
        public void SetExecuting(bool value)
        {
            IsExecuting = value;
            if (value) SetSneaking(false);
            if (_playerAnimator != null) _playerAnimator.SetExecuting(value);
        }

        /// <summary>Sets the InCombat state and drives the IsInCombat animator bool via PlayerAnimator.</summary>
        public void SetInCombat(bool value)
        {
            IsInCombat = value;
            if (_playerAnimator != null) _playerAnimator.SetInCombat(value);
            GameLog.Info(TAG, $"Combat stance: {(value ? "DRAWN" : "sheathed")}");
        }

        /// <summary>
        /// Starts a draw (true) or sheathe (false): locks switching and plays the clip at <paramref name="speed"/>, with the
        /// leg step under it when <paramref name="legStep"/> (<c>WeaponSwitchStepRule</c>, decided by PlayerCombat).
        /// </summary>
        public void BeginWeaponSwitch(bool draw, float speed, bool legStep = false)
        {
            IsSwitchingWeapon = true;
            if (_playerAnimator != null) _playerAnimator.PlayWeaponSwitch(draw, speed, legStep);
        }

        /// <summary>Ends the draw / sheathe lock and clears any trigger the Animator has not taken.</summary>
        public void EndWeaponSwitch()
        {
            IsSwitchingWeapon = false;
            if (_playerAnimator != null) _playerAnimator.ResetWeaponSwitchTriggers();
        }

        /// <summary>Starts / ends the bow aim and drives the IsAiming animator bool. Ending also clears a pending BowFire.</summary>
        public void SetAiming(bool value)
        {
            IsAiming = value;
            if (_playerAnimator == null) return;
            _playerAnimator.SetAiming(value);
            if (!value) _playerAnimator.ResetBowFireTrigger();
        }

        /// <summary>Plays the bow release clip (BowAim_State → BowFire_State → BowDrawArrow_State).</summary>
        public void PlayBowFire()
        {
            if (_playerAnimator != null) _playerAnimator.PlayBowFire();
        }

        /// <summary>Enters or leaves sneak stance and drives the IsSneaking animator bool. Called by PlayerSneak.</summary>
        public void SetSneaking(bool value)
        {
            if (IsSneaking == value) return;
            IsSneaking = value;
            if (_playerAnimator != null) _playerAnimator.SetSneaking(value);
            GameLog.Info(TAG, $"Sneak: {value}");
        }

        /// <summary>Enters or leaves swim mode. Entering clears sneak without a stand-up clip. Called by PlayerSwimming.</summary>
        public void SetSwimming(bool value)
        {
            if (IsSwimming == value) return;
            IsSwimming = value;
            if (value) SetSneaking(false);
            SyncTorchDoused();
            GameLog.Info(TAG, $"Swimming: {value}");
        }

        // Swimming or death douses a held torch (spec-torch-offhand-item): it stays in hand, flame and light off, relit on
        // leaving the water / reviving. Called on every IsSwimming / IsDead change, so it is never left doused.
        private void SyncTorchDoused()
        {
            if (_equipmentVisuals == null) _equipmentVisuals = GetComponentInChildren<Game.Inventory.EquipmentVisuals>(true);
            if (_equipmentVisuals != null) _equipmentVisuals.SetTorchDoused(IsSwimming || IsDead);
        }

        /// <summary>True while the crouched player has no room to stand up. Closes standing up, sprint-out, jump and dodge.</summary>
        public bool IsUnderLowRoof { get; private set; }

        /// <summary>Written by <c>PlayerCrouchBody</c> every frame.</summary>
        public void SetUnderLowRoof(bool value) => IsUnderLowRoof = value;

        /// <summary>Leaves sneak because the player started running — plays the sneak-to-sprint clip.</summary>
        public void ExitSneakToSprint()
        {
            if (!IsSneaking) return;
            IsSneaking = false;
            if (_playerAnimator != null) _playerAnimator.PlaySneakToSprint();
            GameLog.Info(TAG, "Sneak: false (sprint)");
        }

        /// <summary>
        /// Sets the IsInDialogue state. Called by DialogueSystem on open/close. Opening a conversation stands the
        /// player up (no sneaking while talking — neutral witnesses would otherwise react mid-dialogue). Other
        /// interactions (pickups, doors, containers) keep the sneak stance.
        /// </summary>
        public void SetInDialogue(bool value)
        {
            if (value) SetSneaking(false);
            else if (IsInDialogue) _dialogueEndedFrame = Time.frameCount;
            IsInDialogue = value;
            GameLog.Info(TAG, $"IsInDialogue: {value}");
        }

        /// <summary>Stance stagger: locks the player and plays stagger clip <paramref name="variant"/> (0/1). Exits sneak.</summary>
        public void BeginStagger(int variant)
        {
            if (IsDead) return;
            IsStaggered = true;
            SetSneaking(false);
            CutClimbPose();
            if (_playerAnimator != null) _playerAnimator.PlayStagger(variant);
        }

        /// <summary>Stance knockdown: locks the player and plays knocked down → getting up. Exits sneak.</summary>
        public void BeginKnockDown()
        {
            if (IsDead) return;
            IsStaggered = false;
            IsKnockedDown = true;
            SetSneaking(false);
            CutClimbPose();
            if (_playerAnimator != null) _playerAnimator.PlayKnockDown();
        }

        /// <summary>
        /// Ends the stance reaction and clears untaken triggers. <paramref name="resetAnimator"/> (load mid-reaction) also
        /// snaps the Animator out of the clip and re-applies the combat stance.
        /// </summary>
        public void EndStanceReaction(bool resetAnimator = false)
        {
            bool wasIncapacitated = IsIncapacitated;
            IsStaggered = false;
            IsKnockedDown = false;
            if (_playerAnimator == null) return;
            _playerAnimator.ClearStanceReaction();
            if (resetAnimator && wasIncapacitated && !IsDead)
            {
                _playerAnimator.ResetAfterRevive();
                _playerAnimator.SetInCombat(IsInCombat);
            }
        }

        /// <summary>
        /// Knockout (true): clears every action state, exits sneak and holds the knocked down clip — all gates close
        /// through <see cref="IsIncapacitated"/>. Back up (false): control returns; <paramref name="resetAnimator"/> (load
        /// while unconscious) snaps the Animator out of the clip and re-applies the combat stance.
        /// </summary>
        public void SetUnconscious(bool value, bool resetAnimator = false)
        {
            if (IsDead && value) return;
            bool was = IsUnconscious;
            IsUnconscious = value;
            if (was != value) GameLog.Info(TAG, $"IsUnconscious: {value}");
            if (value)
            {
                IsBlocking = false;
                IsAttacking = false;
                IsAttackCommitted = false;
                IsDodging = false;
                IsAiming = false;
                IsStaggered = false;   // the knockout overrides a stance reaction
                IsKnockedDown = false;
                SetSneaking(false);
            }
            if (_playerAnimator == null) return;
            if (value)
            {
                _playerAnimator.SetBlocking(false, false);
                _playerAnimator.SetAiming(false);
                _playerAnimator.ClearStanceReaction();
                CutClimbPose();
                _playerAnimator.SetUnconscious(true);
                return;
            }
            _playerAnimator.SetUnconscious(false);
            if (resetAnimator && was && !IsDead)
            {
                _playerAnimator.ResetAfterRevive();
                _playerAnimator.SetInCombat(IsInCombat);
            }
        }

        /// <summary>Unconscious time is over: the getting up clip plays; the player stays locked until SetUnconscious(false).</summary>
        public void BeginGetUp()
        {
            if (!IsUnconscious || _playerAnimator == null) return;
            _playerAnimator.SetUnconscious(false);
        }

        /// <summary>
        /// Called by PlayerHealth on death (true) and by the save system on revive (false). Death clears action
        /// states and plays the death animation; revive resets the Animator and re-applies the combat stance.
        /// </summary>
        public void SetDead(bool value)
        {
            if (IsDead == value) return;
            IsDead = value;
            SyncTorchDoused(); // a dead body's torch is out (even if it died swimming); a revive / load relights it
            GameLog.Info(TAG, $"IsDead: {value}");
            if (value)
            {
                IsBlocking = false;
                IsAttacking = false;
                IsAttackCommitted = false;
                IsDodging = false;
                IsSneaking = false;
                IsAiming = false;
                IsDrinking = false;
                IsSwimming = false;    // the body sinks under normal gravity
                IsStaggered = false;   // death overrides the stance reaction
                IsKnockedDown = false;
                IsUnconscious = false; // killed on the ground (monster hit)
                // IsSwitchingWeapon is kept: IsBusy already blocks R, and the PlayerCombat watchdog (or the load) still
                // has to move the weapon visual to match IsInCombat.
            }
            if (_playerAnimator == null) return;

            if (value)
            {
                _playerAnimator.SetBlocking(false, false);
                _playerAnimator.SetSneaking(false);
                _playerAnimator.SetAiming(false);
                _playerAnimator.SetDrinking(false);
                _playerAnimator.ClearStanceReaction(); // an untaken Stagger / KnockDown must not fire after Death
                _playerAnimator.SetUnconscious(false); // release the held knockdown; Death (AnyState) takes over
                CutClimbPose();
                _playerAnimator.PlayDeath();
            }
            else
            {
                _playerAnimator.ResetAfterRevive();
                _playerAnimator.SetInCombat(IsInCombat);
            }
        }

        // ── Can-do queries ────────────────────────────────────────────────────

        /// <summary>True when the player is allowed to start an attack.</summary>
        public bool CanAttack() => !IsSwimming && !IsDrinking && !IsBusy && !IsAirborne && !IsBlocking && !IsDodging && !IsSwitchingWeapon && IsInCombat;

        /// <summary>True when F may start an execute stomp (weapon drawn or not, idle enough to commit to the clip).</summary>
        public bool CanExecute() => !IsDrinking && !IsSliding && EvaluateCanExecute(IsBusy, IsAirborne, IsSwimming, IsAttacking, IsBlocking,
            IsAiming, IsDodging, IsSwitchingWeapon);

        /// <summary>Pure execute gate (tested in ExecuteTests). No drawn weapon needed (spec-npc-interaction-prompt-unify).</summary>
        public static bool EvaluateCanExecute(bool isBusy, bool isAirborne, bool isSwimming, bool isAttacking,
            bool isBlocking, bool isAiming, bool isDodging, bool isSwitchingWeapon) =>
            !isBusy && !isAirborne && !isSwimming && !isAttacking && !isBlocking && !isAiming && !isDodging
            && !isSwitchingWeapon;

        /// <summary>
        /// True when the player is allowed to raise a block.
        /// Blocking is permitted during an attack (block-cancel): PlayerCombat.OnBlockStarted cancels the swing.
        /// </summary>
        public bool CanBlock() => !IsSwimming && !IsDrinking && EvaluateCanBlock(IsBusy, IsAirborne, IsDodging, IsSwitchingWeapon, IsInCombat);

        /// <summary>Pure block gate (tested in PlayerStateManagerTests). Attacking is deliberately not an input (block-cancel).</summary>
        public static bool EvaluateCanBlock(bool isBusy, bool isAirborne, bool isDodging, bool isSwitchingWeapon,
            bool isInCombat) =>
            !isBusy && !isAirborne && !isDodging && !isSwitchingWeapon && isInCombat;

        /// <summary>True when R may start a draw / sheathe.</summary>
        public bool CanSwitchWeapon() =>
            !IsSwimming && !IsDrinking && EvaluateCanSwitchWeapon(IsBusy, IsAttacking, IsBlocking, IsDodging, IsAirborne, IsSwitchingWeapon, IsAiming);

        /// <summary>
        /// Pure draw / sheathe gate (tested in WeaponSwitchGateTests). Blocking, dodging and airborne are excluded because
        /// their AnyState transitions are held bools that would immediately pull the layer out of the clip;
        /// aiming because the bow aim states would fight the draw / sheathe clip (release the aim first).
        /// </summary>
        public static bool EvaluateCanSwitchWeapon(bool isBusy, bool isAttacking, bool isBlocking, bool isDodging,
            bool isAirborne, bool isSwitchingWeapon, bool isAiming) =>
            !isBusy && !isAttacking && !isBlocking && !isDodging && !isAirborne && !isSwitchingWeapon && !isAiming;

        /// <summary>
        /// True when an action-bar equip (swap) may start. Deliberately not gated by <see cref="IsBusy"/>: that is true
        /// while the cursor is unlocked, and clicking a bar slot with the inventory open must still equip. Dialogue /
        /// incapacitated / executing are gated by ActionBarSystem.TryUseSlot.
        /// </summary>
        public bool CanChangeEquipment() => !IsScriptedHold && !IsClimbing &&
            EvaluateCanChangeEquipment(IsDead, IsAttacking, IsBlocking, IsAiming, IsDodging, IsAirborne, IsSwitchingWeapon, IsDrinking);

        /// <summary>
        /// Pure equipment-change gate (tested in WeaponSwitchGateTests): no swap during an action (attack, block, aim,
        /// dodge, jump / fall, drink, draw / sheathe). Idle, walking, running, sneaking and swimming are allowed.
        /// </summary>
        public static bool EvaluateCanChangeEquipment(bool isDead, bool isAttacking, bool isBlocking, bool isAiming,
            bool isDodging, bool isAirborne, bool isSwitchingWeapon, bool isDrinking) =>
            !isDead && !isAttacking && !isBlocking && !isAiming && !isDodging && !isAirborne && !isSwitchingWeapon && !isDrinking;

        /// <summary>True when the player may start (or keep) a bow aim. Bow equipped is checked by PlayerCombat.</summary>
        public bool CanAim() =>
            !IsSwimming && !IsDrinking && EvaluateCanAim(IsBusy, IsAirborne, IsDodging, IsAttacking, IsBlocking, IsSwitchingWeapon, IsInCombat);

        /// <summary>
        /// Pure bow-aim gate (tested in BowAimGateTests). Same exclusions as blocking: drawn and on the ground. A block still
        /// raised (sword swapped for a bow mid-block) must be lowered first — Block_State would fight the aim states.
        /// </summary>
        public static bool EvaluateCanAim(bool isBusy, bool isAirborne, bool isDodging, bool isAttacking,
            bool isBlocking, bool isSwitchingWeapon, bool isInCombat) =>
            !isBusy && !isAirborne && !isDodging && !isAttacking && !isBlocking && !isSwitchingWeapon && isInCombat;

        /// <summary>True when the player is allowed to dodge (state gates only; stamina not checked here).</summary>
        public bool CanDodge() => !IsSliding && !IsUnderLowRoof && !IsSwimming && !IsDrinking && !IsBusy && !IsAirborne && !IsBlocking && !IsDodging;

        /// <summary>
        /// True when the player is allowed to jump (state gates only; isGrounded not checked here). Allowed during an attack
        /// (jump-cancel): PlayerCombat cancels the swing once airborne.
        /// </summary>
        public bool CanJump() => Time.frameCount != _climbEndFrame && !StoodUpThisFrame && !IsSliding && !IsUnderLowRoof && !IsSwimming && !IsDrinking && EvaluateCanJump(IsBusy, IsAirborne, IsDodging, IsBlocking);

        /// <summary>Pure jump gate (tested in PlayerStateManagerTests). Attacking is deliberately not an input (jump-cancel).</summary>
        public static bool EvaluateCanJump(bool isBusy, bool isAirborne, bool isDodging, bool isBlocking) =>
            !isBusy && !isAirborne && !isDodging && !isBlocking;

        /// <summary>True when the player may enter sneak stance. Attacking and blocking are allowed.</summary>
        public bool CanSneak() => !IsSwimming && EvaluateCanSneak(IsBusy, IsAirborne, IsDodging);

        /// <summary>Pure sneak gate (tested in PlayerStateManagerTests). Attacking / blocking are deliberately not inputs.</summary>
        public static bool EvaluateCanSneak(bool isBusy, bool isAirborne, bool isDodging) =>
            !isBusy && !isAirborne && !isDodging;

        /// <summary>
        /// True when the player is allowed to move (and turn, outside lock-on). Attacks play full-body: the swing moves the
        /// player through its attack step (<c>PlayerAttackStep</c>), not through move input.
        /// </summary>
        public bool CanMove() => EvaluateCanMove(IsBusy, IsAttacking);

        /// <summary>Pure move gate (tested in PlayerStateManagerTests).</summary>
        public static bool EvaluateCanMove(bool isBusy, bool isAttacking) => !isBusy && !isAttacking;

        /// <summary>True while an attack's wind-up may still turn the player toward the move input.</summary>
        public bool CanSteerAttack() => EvaluateCanSteerAttack(IsBusy, IsAttacking, IsAttackCommitted);

        /// <summary>Pure wind-up steering gate (tested in PlayerStateManagerTests): attacking and not committed yet.</summary>
        public static bool EvaluateCanSteerAttack(bool isBusy, bool isAttacking, bool isAttackCommitted) =>
            !isBusy && isAttacking && !isAttackCommitted;
    }
}
