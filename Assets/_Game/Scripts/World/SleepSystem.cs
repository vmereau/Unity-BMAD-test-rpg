using System;
using Game.AI;
using Game.Core;
using Game.Player;
using Game.UI;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Player-side listener for <see cref="Bed"/> sleep requests (on Player.prefab, next to <c>CookingSystem</c>).
    /// Refuses while dead or with a hostile within <see cref="TimeConfigSO.sleepHostileRadius"/> (toast), otherwise
    /// opens the <see cref="SleepUI"/>. A chosen sleep is gated again, then — at the black of the fade — the
    /// <see cref="GameClock"/> skips to the wake time and the player is fully healed.
    /// <see cref="_gameClock"/> lives in Core.unity: it is a scene override on the Player instance there.
    /// </summary>
    public class SleepSystem : MonoBehaviour
    {
        private const string TAG = "[SleepSystem]";

        [SerializeField] private TimeConfigSO _config;
        [SerializeField] private GameClock _gameClock;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private FactionMember _factionMember;
        [SerializeField] private SleepUI _sleepUI;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Void _onSleepRequested;
        [SerializeField] private GameEventSO_String _onSleepRefused;

        private void Awake()
        {
            if (_config == null) GameLog.Warn(TAG, "TimeConfigSO not assigned — beds will refuse to work");
            if (_gameClock == null) GameLog.Warn(TAG, "GameClock not assigned — beds will refuse to work");
            if (_playerHealth == null) GameLog.Warn(TAG, "PlayerHealth not assigned — sleep won't heal");
            if (_factionMember == null) GameLog.Warn(TAG, "FactionMember not assigned — the nearby-hostile check is skipped");
            if (_sleepUI == null) GameLog.Warn(TAG, "SleepUI not assigned — beds will refuse to work");
            if (_onSleepRefused == null) GameLog.Warn(TAG, "_onSleepRefused not assigned — refusals will only be logged");
        }

        private void OnEnable()
        {
            if (_onSleepRequested == null)
            {
                GameLog.Warn(TAG, "No sleep request event assigned — SleepSystem will not respond");
                return;
            }
            _onSleepRequested.AddListener(HandleSleepRequested);
        }

        private void OnDisable()
        {
            if (_onSleepRequested == null) return;
            _onSleepRequested.RemoveListener(HandleSleepRequested);
        }

        private void HandleSleepRequested(bool _)
        {
            if (_config == null || _gameClock == null || _sleepUI == null)
            {
                GameLog.Warn(TAG, "Sleep requested but SleepSystem is not fully wired — ignored");
                return;
            }
            if (_sleepUI.IsOpen || !CanRest(SleepRules.MSG_HOSTILES_NEARBY)) return;
            _sleepUI.Open(_gameClock, HandleChoice);
        }

        // Re-gated: an enemy may have walked up while the panel was open.
        private void HandleChoice(int targetHour)
        {
            if (_gameClock == null || _config == null || !CanRest(SleepRules.MSG_HOSTILES_NEARBY))
            {
                if (_sleepUI != null) _sleepUI.Close();
                return;
            }
            // The wake time is fixed at the click: the clock keeps running during the fade, and recomputing it at the black
            // could cross the target hour and turn "06:00, under an hour" into a full day.
            double wake = SleepRules.WakeTime(targetHour, _gameClock.Now);
            if (_sleepUI != null) _sleepUI.PlaySleep(() => ApplySleep(targetHour, wake));
        }

        private void ApplySleep(int targetHour, double wake)
        {
            if (_gameClock == null || _config == null) return;
            // Already past it (the fade outlasted the gap): the time has passed anyway, so the rest still counts.
            if (wake > _gameClock.Now && !_gameClock.SkipTo(wake)) return;
            if (_playerHealth != null && !_playerHealth.IsDead)
                _playerHealth.Heal(_playerHealth.MaxHealth);
            GameLog.Info(TAG, $"Slept until {targetHour:00}:00 → {GameTime.Format(_gameClock.Now)}");
        }

        /// <summary>
        /// Hours spent on something else than sleep, behind the same fade and refusals (<see cref="WorkShift"/>): no healing. At the black the clock
        /// skips and <paramref name="atBlack"/> runs; see <see cref="SleepUI.PlayPassing"/> for the rest. False = nothing happens.
        /// </summary>
        public bool PassTime(float hours, float holdSeconds, Action atBlack, Action beforeLight, Action done)
        {
            if (_config == null || _gameClock == null || _sleepUI == null)
            {
                GameLog.Warn(TAG, "Can't pass time: SleepSystem is not fully wired");
                return false;
            }
            if (_sleepUI.IsOpen || !CanRest(SleepRules.MSG_WORK_HOSTILES_NEARBY)) return false;
            return _sleepUI.PlayPassing(holdSeconds, () =>
            {
                _gameClock.SkipTo(_gameClock.Now + hours * GameTime.SECONDS_PER_HOUR);
                atBlack?.Invoke();
            }, beforeLight, done);
        }

        /// <summary>False (and raises the refusal toast) while dead or with a live hostile nearby.</summary>
        private bool CanRest(string hostilesNearby)
        {
            if (_playerHealth != null && _playerHealth.IsDead)
            {
                Refuse(SleepRules.MSG_DEAD);
                return false;
            }
            if (_factionMember != null
                && TargetRegistry.FindClosestHostile(_factionMember.Faction, transform.position, _config.sleepHostileRadius) != null)
            {
                Refuse(hostilesNearby);
                return false;
            }
            return true;
        }

        private void Refuse(string message)
        {
            GameLog.Info(TAG, $"Sleep refused: {message}");
            _onSleepRefused?.Raise(message);
        }
    }
}
