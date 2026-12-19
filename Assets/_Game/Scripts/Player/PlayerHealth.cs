using Game.AI;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Progression;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Manages player health. Handles damage and death.
    /// On death: raises OnPlayerDied, then marks PlayerStateManager dead (blocks all actions, plays the death
    /// animation). The Player GameObject stays active — it hosts the UICanvas with the death screen.
    /// Revival happens through a save load (RestoreHealth).
    /// Attach to the Player prefab root.
    /// Story 2.9: Initial implementation.
    /// Story 7.3: Added Defense reduction via PlayerStats.Defense.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable, IKnockoutRecovery, IBloodSource, IExecutable, IExecutionVictim
    {
        private const string TAG = "[Combat]";

        [SerializeField] private CombatConfigSO _config;
        [SerializeField] private GameEventSO_Void _onPlayerDied;
        [Tooltip("Raised when a knockout starts (OnPlayerKnockedOut): open screens / dialogue close.")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        [SerializeField] private GameEventSO_Float _onPlayerHealthChanged;

        [Header("Audio")]
        [Tooltip("Hurt grunt (CombatAudioSO.playerHurt) on damage taken while alive. Empty = silent.")]
        [SerializeField] private CombatAudioSO _combatAudio;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;

        [Header("Hit effects")]
        [Tooltip("Tint of the flesh hit effects on the player (Blood_Human). Empty = the set's default red.")]
        [SerializeField] private BloodSO _blood;

        /// <inheritdoc />
        public BloodSO Blood => _blood;

        // Same-system reference — PlayerHealth and PlayerStats both in Scripts/Player/. No architecture violation.
        [SerializeField] private PlayerStats _playerStats;

        // Same-system reference (Game.Combat) — delegated to for block/dodge/perfect-block resolution.
        [SerializeField] private PlayerCombat _playerCombat;

        // Same-system reference — marks the player dead so every action gate closes.
        [SerializeField] private PlayerStateManager _playerStateManager;

        [Header("Level-up")]
        [Tooltip("Source of healthPerLevel — the permanent max-health gain per level-up.")]
        [SerializeField] private ProgressionConfigSO _progressionConfig;
        [Tooltip("OnLevelUp channel (LevelSystem raises it once per level gained).")]
        [SerializeField] private GameEventSO_Int _onLevelUp;

        private int _bonusMaxHealth;
        private FactionMember _factionMember;
        private float _unconsciousElapsed;
        private bool _gettingUp;
        // Downed by a murder witness (spec-murder-fight): lies at 0 HP with no recovery until executed or released.
        private bool _awaitingExecution;
        private Transform _executeBone;

        public float CurrentHealth { get; private set; }
        /// <summary>Changes on every applied hit, even if healing restores the lost health in the same frame.</summary>
        public uint DamageRevision { get; private set; }
        /// <summary>Config base health + permanent bonuses (first-meal bonuses), which are saved.</summary>
        public float MaxHealth => _config != null ? _config.baseHealth + _bonusMaxHealth : 0f;
        /// <summary>Permanent max-health bonus on top of the config base (saved by PlayerSaveAdapter).</summary>
        public int BonusMaxHealth => _bonusMaxHealth;
        public bool IsDead { get; private set; }

        /// <summary>
        /// Knocked out by a non-hostile humanoid (spec-unconscious-knockout): down, regaining health, then getting up.
        /// True until the get-up clip ends. Not saved — a load clears it.
        /// </summary>
        public bool IsUnconscious { get; private set; }

        /// <summary>The get-up clip has started (still <see cref="IsUnconscious"/>) — a robber gives up.</summary>
        public bool IsGettingUp => IsUnconscious && _gettingUp;

        private void Awake()
        {
            if (_config == null)
            {
                GameLog.Error(TAG, "CombatConfigSO not assigned — PlayerHealth disabled");
                enabled = false;
                return;
            }

            if (_onPlayerDied == null)
                GameLog.Warn(TAG, "OnPlayerDied event not assigned — death will not be broadcast");

            if (_playerStats == null)
                GameLog.Warn(TAG, "PlayerStats not assigned — damage will not be reduced by Defense");

            // Same-GO fallback so a missed Inspector wiring still self-heals (PlayerCombat is on the Player root).
            if (_playerCombat == null) _playerCombat = GetComponent<PlayerCombat>();
            if (_playerCombat == null)
                GameLog.Warn(TAG, "PlayerCombat not assigned and none on this GameObject — incoming hits will not check block/dodge");

            if (_playerStateManager == null) _playerStateManager = GetComponent<PlayerStateManager>();
            if (_playerStateManager == null)
                GameLog.Warn(TAG, "PlayerStateManager not assigned and none on this GameObject — death will not block input");

            _factionMember = GetComponent<FactionMember>();
            if (_factionMember == null)
                GameLog.Warn(TAG, "No FactionMember on the Player — every 0-HP blow will kill (no knockout)");

            if (_progressionConfig == null || _onLevelUp == null)
                GameLog.Warn(TAG, "ProgressionConfigSO or OnLevelUp not assigned — level-ups won't raise max health");

            CurrentHealth = _config.baseHealth;
        }

        private void OnEnable()
        {
            if (_onLevelUp != null) _onLevelUp.AddListener(HandleLevelUp);
        }

        private void OnDisable()
        {
            if (_onLevelUp == null) return; // Guard: Awake may disable before OnEnable runs
            _onLevelUp.RemoveListener(HandleLevelUp);
        }

        // One raise per level gained, so a multi-level jump stacks. The bonus is saved via BonusMaxHealth,
        // and save restores never raise OnLevelUp — no double grant on load.
        private void HandleLevelUp(int newLevel)
        {
            if (_progressionConfig == null || _progressionConfig.healthPerLevel <= 0) return;
            GameLog.Info(TAG, $"Level {newLevel} reached — max health +{_progressionConfig.healthPerLevel}");
            AddMaxHealthBonus(_progressionConfig.healthPerLevel);
        }

        // Unconscious: health climbs to the recovery fraction, then the get-up clip plays, then control comes back.
        private void Update()
        {
            if (!IsUnconscious || _awaitingExecution) return;

            float duration = _config.unconsciousDuration;
            float before = _unconsciousElapsed;
            _unconsciousElapsed += Time.deltaTime;
            float regained = KnockoutRules.RecoveryHealth(MaxHealth, _config.unconsciousRecoverHealthFraction, _unconsciousElapsed, duration)
                           - KnockoutRules.RecoveryHealth(MaxHealth, _config.unconsciousRecoverHealthFraction, before, duration);
            if (regained > 0f)
            {
                CurrentHealth = Mathf.Min(CurrentHealth + regained, MaxHealth);
                _onPlayerHealthChanged?.Raise(CurrentHealth);
            }

            if (!_gettingUp && _unconsciousElapsed >= duration)
            {
                _gettingUp = true;
                _playerStateManager?.BeginGetUp();
                GameLog.Info(TAG, $"Player is getting up — HP: {CurrentHealth:F0}/{MaxHealth:F0}");
            }
            if (_gettingUp && _unconsciousElapsed >= duration + _config.getUpDuration)
            {
                IsUnconscious = false;
                _gettingUp = false;
                _awaitingExecution = false;
                _playerStateManager?.SetUnconscious(false);
                GameLog.Info(TAG, "Player regained consciousness");
            }
        }

        private void Start()
        {
            // Raise after all OnEnable calls have run so subscribers (e.g. HealthBarUI) are already listening.
            _onPlayerHealthChanged?.Raise(CurrentHealth);
        }

        /// <summary>
        /// Applies damage of unknown type to the player, mitigated by the lowest Defense value
        /// (<see cref="DamageMath.Mitigate"/>). Triggers death when health reaches zero. Ignored if the player is already dead.
        /// </summary>
        public void TakeDamage(float amount) => ApplyDamage(amount, null, null);

        /// <summary>
        /// Damage from <paramref name="attacker"/>, reduced by Defense. At zero health a non-hostile humanoid attacker
        /// knocks the player out instead of killing (no death event); its hits on an unconscious player are ignored, any
        /// other hit (monster, hostile, unknown) still lands and can kill.
        /// </summary>
        public void TakeDamage(float amount, GameObject attacker, DamageType type) => ApplyDamage(amount, attacker, type);

        /// <summary>Shared damage path; a null <paramref name="type"/> is mitigated by the lowest defence.</summary>
        private void ApplyDamage(float amount, GameObject attacker, DamageType? type)
        {
            if (IsDead) return;
            // Disabled (no config): no Update would ever end the knockout — always lethal.
            FactionMember by = FactionMember.Of(attacker);
            bool knockout = enabled && FactionMember.IsKnockoutPair(by, _factionMember);
            if (IsUnconscious && knockout) return; // no finishing blow from a brawl opponent
            // Down (for execution, or knocked out by someone else): a murder witness's blow doesn't finish him — only the
            // stomp of the downed murderer does (spec-murder-fight).
            if (IsUnconscious && by != null && by.ReportsMurder) return;
            float defense = _playerStats != null ? DamageMath.DefenseAgainst(_playerStats.Defense, type) : 0f;
            float effective = DamageMath.Mitigate(amount, defense, _config != null ? _config.minDamageFraction : 0f);
            ApplyHealthLoss(effective);
            GameLog.Info(TAG, $"Player took {effective:F0} damage (raw {amount:F0} {type?.ToString() ?? "untyped"} - def {defense:F0}) — HP: {CurrentHealth:F0}/{MaxHealth:F0}");
            // A murder witness's 0-HP blow (spec-murder-fight): downed for its execution instead of killed (not in water,
            // not already down, never without a config).
            bool downForExecution = enabled && !knockout && !IsUnconscious && CurrentHealth <= 0f &&
                                    MurderFight.ShouldDownPlayerForExecution(by,
                                        _playerStateManager != null && _playerStateManager.IsSwimming);
            if (downForExecution)
            {
                FinishDamage(knockout: true);
                _awaitingExecution = IsUnconscious;
                if (_awaitingExecution) GameLog.Info(TAG, $"Player downed by {attacker.name} — awaiting execution");
                return;
            }
            FinishDamage(knockout);
        }

        /// <summary>
        /// Environmental damage that ignores Defense (fall damage, <c>PlayerFallDamage</c>). Unknown source: lethal at zero
        /// health, never a knockout. Same hurt sound / health event / death path as <see cref="TakeDamage(float, GameObject, DamageType)"/>.
        /// </summary>
        public void TakeUnmitigatedDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            ApplyHealthLoss(amount);
            GameLog.Info(TAG, $"Player took {amount:F0} unmitigated damage — HP: {CurrentHealth:F0}/{MaxHealth:F0}");
            FinishDamage(knockout: false);
        }

        private void ApplyHealthLoss(float amount)
        {
            CurrentHealth -= amount;
            unchecked { DamageRevision++; }
            CurrentHealth = Mathf.Max(CurrentHealth, 0f);
        }

        private void FinishDamage(bool knockout)
        {
            _onPlayerHealthChanged?.Raise(CurrentHealth);
            if (CurrentHealth > 0f && _onSfxRequested != null && _combatAudio != null) // no grunt on the killing blow
                _onSfxRequested.Play(_combatAudio.playerHurt, transform.position);
            if (CurrentHealth > 0f) return;
            if (knockout && !IsUnconscious) KnockOut();
            else Die();
        }

        // Non-lethal blow at zero health: actions interrupted, input locked, knocked down clip held. No death event.
        private void KnockOut()
        {
            CurrentHealth = 0f;
            IsUnconscious = true;
            _gettingUp = false;
            _unconsciousElapsed = 0f;
            _awaitingExecution = false; // a fresh knockout; a witness's downing sets it right after
            GameLog.Info(TAG, "Player knocked out");
            _playerCombat?.InterruptForStance();
            _playerStateManager?.SetUnconscious(true);
            if (_onPlayerKnockedOut != null) _onPlayerKnockedOut.Raise(true);
            else GameLog.Warn(TAG, "OnPlayerKnockedOut not assigned — open screens stay open during the knockout");
        }

        /// <summary>
        /// IDamageable entry point for AI attacks. Delegates block/dodge/perfect-block resolution
        /// to PlayerCombat, preserving all Defense/stamina logic. Returns NotBlocked if dead or unwired.
        /// </summary>
        public HitResult TryReceiveHit(GameObject attacker)
        {
            if (IsDead) return HitResult.NotBlocked;
            return _playerCombat != null ? _playerCombat.TryReceiveHit(attacker) : HitResult.NotBlocked;
        }

        /// <summary>
        /// Restores health by the given amount, capped at MaxHealth. Ignored if dead.
        /// Story 4.10: Added to support PotionItemSO.OnUse.
        /// </summary>
        public void Heal(float amount)
        {
            if (_config == null || IsDead) return;
            CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
            _onPlayerHealthChanged?.Raise(CurrentHealth);
            GameLog.Info(TAG, $"Player healed {amount} HP — HP: {CurrentHealth:F0}/{MaxHealth:F0}");
        }

        /// <summary>
        /// Permanently raises max health by <paramref name="amount"/> and current health by the same amount
        /// (first-meal bonus, level-up). Ignored if dead or the amount isn't positive.
        /// </summary>
        public void AddMaxHealthBonus(int amount)
        {
            if (_config == null)
            {
                GameLog.Warn(TAG, "AddMaxHealthBonus: CombatConfigSO not assigned — bonus ignored");
                return;
            }
            if (IsDead) return;
            if (amount <= 0)
            {
                GameLog.Warn(TAG, $"AddMaxHealthBonus called with non-positive amount ({amount}) — ignored");
                return;
            }
            _bonusMaxHealth += amount;
            CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
            _onPlayerHealthChanged?.Raise(CurrentHealth);
            GameLog.Info(TAG, $"Max health +{amount} — HP: {CurrentHealth:F0}/{MaxHealth:F0}");
        }

        /// <summary>
        /// Save/load: replaces the permanent max-health bonus (negative → 0). Raises nothing — call before
        /// <see cref="RestoreHealth"/>, which clamps to the new max and raises the health event.
        /// </summary>
        public void RestoreMaxHealthBonus(int bonus)
        {
            _bonusMaxHealth = Mathf.Max(0, bonus);
        }

        /// <summary>
        /// Save/load: sets health to the saved value (clamped to [1, MaxHealth]) and revives the player.
        /// Raises only the health-changed event.
        /// </summary>
        public void RestoreHealth(float health)
        {
            if (_config == null) return;
            CurrentHealth = Mathf.Clamp(health, 1f, MaxHealth);
            IsDead = false;
            _awaitingExecution = false;
            if (IsUnconscious)
            {
                // Loaded while knocked out: the unconscious state is not saved — stand up at once.
                IsUnconscious = false;
                _gettingUp = false;
                _playerStateManager?.SetUnconscious(false, resetAnimator: true);
            }
            _onPlayerHealthChanged?.Raise(CurrentHealth);
        }

        // ── Execution by a murder witness (spec-murder-fight) ─────────────────

        /// <inheritdoc />
        public bool IsAwaitingExecution => _awaitingExecution && IsUnconscious && !IsDead;

        /// <summary>Only while downed for execution: never a target of the player's own stomp code.</summary>
        public bool CanBeExecuted => IsAwaitingExecution;

        /// <summary>The lying body's chest (falls back to the hips, then the root).</summary>
        public Vector3 ExecutePoint
        {
            get
            {
                if (_executeBone == null)
                {
                    Animator animator = GetComponentInChildren<Animator>();
                    if (animator != null && animator.isHuman)
                    {
                        _executeBone = animator.GetBoneTransform(HumanBodyBones.Chest);
                        if (_executeBone == null) _executeBone = animator.GetBoneTransform(HumanBodyBones.Hips);
                    }
                }
                return _executeBone != null ? _executeBone.position : transform.position;
            }
        }

        /// <summary>The stomp lands (or nobody came in time): the downed player dies.</summary>
        public bool Execute(GameObject executor)
        {
            if (!CanBeExecuted) return false;
            GameLog.Info(TAG, $"Player executed by {(executor != null ? executor.name : "nobody in time")}");
            _awaitingExecution = false;
            CurrentHealth = 0f;
            _onPlayerHealthChanged?.Raise(CurrentHealth);
            Die();
            return true;
        }

        /// <inheritdoc />
        public void RecoverFromExecution()
        {
            if (!IsAwaitingExecution) return;
            _awaitingExecution = false;
            _unconsciousElapsed = 0f; // a normal knockout from now on
            GameLog.Info(TAG, "No one can execute the downed player — a normal knockout now");
        }

        private void Die()
        {
            IsDead = true;
            IsUnconscious = false; // SetDead clears the state manager's unconscious flag and animator bool
            _gettingUp = false;
            _awaitingExecution = false;
            GameLog.Info(TAG, "Player has died");

            // Raise event so the death screen / save system can react
            _onPlayerDied?.Raise(true);

            // Stay active (the UICanvas with the death screen is nested in the Player) — just block control.
            _playerStateManager?.SetDead(true);
        }

#if false // DISABLED: debug OnGUI — to be reworked
        private GUIStyle _guiStyle;

        private void OnGUI()
        {
            if (_config == null) return;
            if (_guiStyle == null) _guiStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            GUI.Label(new Rect(10, 250, 400, 26),
                $"PlayerHP: {CurrentHealth:F0}/{MaxHealth:F0} | Dead:{IsDead}",
                _guiStyle);
        }
#endif
    }
}
