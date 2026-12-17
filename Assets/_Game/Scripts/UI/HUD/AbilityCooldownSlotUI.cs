using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One ability cooldown slot in <c>UICanvas/Game/Vitals</c> (spec-hud-kick-cooldown-icon), right of the bars: a well
    /// with the ability glyph that refills clockwise while cooling, the whole seconds left in the middle. Hidden (alpha 0)
    /// while the ability is not learned. **Polls** <see cref="_source"/> in LateUpdate (continuous value, the accepted
    /// HUD exception like <c>AimSpreadUI</c>); the label is written only when the whole seconds change. Built by
    /// <c>HudSlateLayoutBuilder.BuildAbilitySlot</c>; <c>_source</c> is a <c>Player.prefab</c> override.
    /// </summary>
    public class AbilityCooldownSlotUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [SerializeField] private AbilityCooldownSource _source;
        [SerializeField] private CanvasGroup _group;
        [Tooltip("Filled (radial) copy of the glyph over the dim base glyph: refills as the cooldown runs out.")]
        [SerializeField] private Image _fillGlyph;
        [SerializeField] private TMP_Text _label;
        [Tooltip("Fill tint when ready (bone).")]
        [SerializeField] private Color _readyColor = new Color(0.894f, 0.863f, 0.784f, 1f);
        [Tooltip("Fill tint while cooling, dimmer so the seconds read over it.")]
        [SerializeField] private Color _coolingColor = new Color(0.655f, 0.663f, 0.675f, 0.6f);
        [Tooltip("Alpha change per second when showing / hiding.")]
        [SerializeField, Min(0.01f)] private float _fadeSpeed = 6f;

        private int _shownSeconds = -1;
        private int _shownCooling = -1; // -1 unknown, 0 ready, 1 cooling

        public AbilityCooldownSource Source => _source;

        private void Awake()
        {
            if (_group == null || _fillGlyph == null || _label == null)
            {
                GameLog.Error(TAG, $"AbilityCooldownSlotUI ({name}): _group, _fillGlyph or _label not assigned");
                if (_group != null) _group.alpha = 0f;
                enabled = false;
                return;
            }
            if (_source == null) GameLog.Warn(TAG, $"AbilityCooldownSlotUI ({name}): _source not assigned — the slot stays hidden");
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void LateUpdate()
        {
            bool unlocked = _source != null && _source.IsUnlocked;
            float target = unlocked ? 1f : 0f;
            if (_group.alpha != target)
                _group.alpha = Mathf.MoveTowards(_group.alpha, target, _fadeSpeed * Time.unscaledDeltaTime);
            if (!unlocked) return; // a fading-out slot keeps what it showed

            float remaining = _source.CooldownRemaining;
            float duration = _source.CooldownDuration;
            float refill = AbilityCooldownRules.Refill(remaining, duration);
            if (!Mathf.Approximately(_fillGlyph.fillAmount, refill)) _fillGlyph.fillAmount = refill;

            int cooling = AbilityCooldownRules.IsCooling(true, remaining, duration) ? 1 : 0;
            if (cooling != _shownCooling)
            {
                _shownCooling = cooling;
                _fillGlyph.color = cooling == 1 ? _coolingColor : _readyColor;
            }

            int seconds = AbilityCooldownRules.WholeSeconds(remaining);
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _label.text = AbilityCooldownRules.Label(seconds);
        }
    }
}
