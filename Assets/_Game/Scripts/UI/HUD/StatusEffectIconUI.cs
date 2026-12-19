using Game.StatusEffects;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One HUD status-effect entry (<c>StatusEffectIcon.prefab</c>): the effect icon (or its tint as a plain square),
    /// "×N" when stacked and the remaining time, converted to real time when the clock runs (game time otherwise).
    /// Painted by <see cref="StatusEffectBarUI"/>; labels are only rebuilt when their value changes.
    /// </summary>
    public class StatusEffectIconUI : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _timeLabel;
        [SerializeField] private TMP_Text _stackLabel;

        private StatusEffectSO _effect;
        private int _count = -1;
        private long _shownUnits = -1;

        /// <param name="remainingSeconds">Game seconds left.</param>
        /// <param name="clockRate">Game seconds per real second; ≤ 0 (no clock) shows game minutes.</param>
        public void Set(StatusEffectSO effect, int count, double remainingSeconds, double clockRate)
        {
            if (effect != _effect)
            {
                _effect = effect;
                if (_icon != null)
                {
                    _icon.sprite = effect != null ? effect.icon : null;
                    _icon.color = effect != null ? effect.iconTint : Color.white;
                }
            }
            if (count != _count)
            {
                _count = count;
                if (_stackLabel != null)
                {
                    _stackLabel.gameObject.SetActive(count > 1);
                    _stackLabel.text = "×" + count;
                }
            }
            // Real seconds and game minutes never share a cache: the sign keeps them apart (a clock appearing repaints).
            bool real = clockRate > 0d;
            double realSeconds = real ? StatusEffectMath.ToRealSeconds(remainingSeconds, clockRate) : 0d;
            long units = real ? StatusEffectMath.RemainingRealSeconds(realSeconds) : -2 - StatusEffectMath.RemainingMinutes(remainingSeconds);
            if (units != _shownUnits)
            {
                _shownUnits = units;
                if (_timeLabel != null)
                    _timeLabel.text = real ? StatusEffectMath.FormatRealRemaining(realSeconds) : StatusEffectMath.FormatRemaining(remainingSeconds);
            }
        }
    }
}
