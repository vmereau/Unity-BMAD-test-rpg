using Game.Core;
using Game.Player;
using Game.Progression;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Manages the player's stamina pool. All combat actions call Consume() before executing.
    /// Stamina regenerates automatically after a configurable delay since the last consumption.
    /// Attach to the Player prefab root alongside PlayerController.
    /// </summary>
    public class StaminaSystem : MonoBehaviour
    {
        private const string TAG = "[Combat]";

        [SerializeField] private CombatConfigSO _config;

        // TODO(Epic4-tech-debt): Cross-system direct refs (Game.Combat → Game.Player/Progression).
        // Prototype exception per Story 3.6 dev notes. Replace with a StatBonusProvider event channel.
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private ProgressionConfigSO _progressionConfig;
        [SerializeField] private GameEventSO_Float _onPlayerStaminaChanged;

        private float _currentStamina;
        private float _regenCooldown;

        /// <summary>Current stamina value in range [0, MaxStamina].</summary>
        public float CurrentStamina => _currentStamina;

        /// <summary>Maximum stamina pool — base from config plus Endurance bonus (Story 3.6).</summary>
        public float MaxStamina
        {
            get
            {
                // Clamp bonus to 0 — negative Endurance delta (future debuff/penalty system) must not reduce MaxStamina below base.
                float bonus = (_playerStats != null && _progressionConfig != null)
                    ? Mathf.Max(0f, (_playerStats.Endurance - _progressionConfig.baseEndurance) * _progressionConfig.staminaPerEndurance)
                    : 0f;
                return _config.baseStaminaPool + bonus;
            }
        }

        private void Awake()
        {
            if (_config == null)
            {
                GameLog.Error(TAG, "CombatConfigSO not assigned — StaminaSystem disabled");
                enabled = false;
                return;
            }
            if (_playerStats == null)
                GameLog.Warn(TAG, "PlayerStats not assigned — Endurance stamina bonus inactive");
            if (_progressionConfig == null)
                GameLog.Warn(TAG, "ProgressionConfigSO not assigned — Endurance stamina bonus inactive");

            _currentStamina = MaxStamina;  // Use dynamic MaxStamina so save/load with upgraded stats initializes correctly.
            GameLog.Info(TAG, $"StaminaSystem initialized. Pool: {_config.baseStaminaPool}");
        }

        private void Update()
        {
            if (_config == null) return;

            if (_regenCooldown > 0f)
            {
                _regenCooldown -= Time.deltaTime;
                return;
            }

            float max = MaxStamina;
            if (_currentStamina < max)
            {
                float prev = _currentStamina;
                _currentStamina = Mathf.Min(
                    _currentStamina + _config.staminaRegenRate * Time.deltaTime,
                    max);
                if (!Mathf.Approximately(_currentStamina, prev))
                    RaiseStaminaChanged();
            }
        }

        /// <summary>
        /// Attempts to consume <paramref name="amount"/> stamina.
        /// Returns true if stamina was consumed; false if insufficient (stamina unchanged).
        /// Resets the regen cooldown on successful consumption.
        /// </summary>
        public bool Consume(float amount)
        {
            if (amount <= 0f) return true;

            if (_currentStamina < amount)
            {
                GameLog.Warn(TAG, $"Insufficient stamina: needed {amount}, had {_currentStamina:F1}");
                return false;
            }

            _currentStamina -= amount;
            _currentStamina = Mathf.Max(_currentStamina, 0f);  // safety clamp
            _regenCooldown = _config.staminaRegenDelay;
            GameLog.Info(TAG, $"Stamina consumed: -{amount}. Remaining: {_currentStamina:F1}");
            RaiseStaminaChanged();
            return true;
        }

        /// <summary>
        /// Stamina taken by an outside blow (a kick, spec-arena-fights-1-kick): unlike <see cref="Consume"/> it never fails —
        /// it takes what is left down to 0 — and restarts the regen delay. Returns the amount actually taken.
        /// </summary>
        public float Drain(float amount)
        {
            if (amount <= 0f || _config == null) return 0f;
            float taken = Mathf.Min(amount, _currentStamina);
            _currentStamina -= taken;
            _regenCooldown = _config.staminaRegenDelay;
            GameLog.Info(TAG, $"Stamina drained: -{taken:F1}. Remaining: {_currentStamina:F1}");
            RaiseStaminaChanged();
            return taken;
        }

        /// <summary>Save/load: fills the pool to the current MaxStamina (restore stats first).</summary>
        public void RefillToMax()
        {
            if (_config == null) return;
            _currentStamina = MaxStamina;
            _regenCooldown = 0f;
            RaiseStaminaChanged();
        }

        private void RaiseStaminaChanged()
        {
            float max = MaxStamina;
            float ratio = max > 0f ? _currentStamina / max : 0f;
            _onPlayerStaminaChanged?.Raise(ratio);
        }

        /// <summary>Returns true if the player has at least <paramref name="amount"/> stamina.</summary>
        public bool HasEnough(float amount) => _currentStamina >= amount;

#if false // DISABLED: debug OnGUI — to be reworked
        private GUIStyle _guiStyle;

        private void OnGUI()
        {
            if (_config == null) return;
            if (_guiStyle == null) _guiStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            GUI.Label(new Rect(10, 50, 300, 20),
                $"Stamina: {_currentStamina:F0} / {MaxStamina:F0}", _guiStyle);
        }
#endif
    }
}
