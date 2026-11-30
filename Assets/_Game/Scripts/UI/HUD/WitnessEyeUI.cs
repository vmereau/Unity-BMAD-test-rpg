using Game.Core;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Witness eye under the crosshair (spec-pickpocket-core, <c>UICanvas/Game/WitnessEye</c>): shown only while the player
    /// sneaks; open and torch-tinted when some witness has the player in its theft sight, shut and dim otherwise. Polls
    /// <see cref="PlayerWitnessSense"/> in LateUpdate (continuous state, the accepted HUD exception like
    /// <c>AimSpreadUI</c>). <c>_sense</c> is a <c>Player.prefab</c> override. Own nested Canvas.
    /// </summary>
    public class WitnessEyeUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [SerializeField] private PlayerWitnessSense _sense;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _eye;
        [SerializeField] private Sprite _openSprite;
        [SerializeField] private Sprite _closedSprite;
        [Tooltip("Tint while a witness sees the player (torch).")]
        [SerializeField] private Color _seenColor = new Color(0.878f, 0.639f, 0.353f, 1f);
        [Tooltip("Tint while unseen (dim brass).")]
        [SerializeField] private Color _unseenColor = new Color(0.549f, 0.451f, 0.263f, 0.75f);
        [Tooltip("Alpha change per second when showing / hiding.")]
        [SerializeField, Min(0.01f)] private float _fadeSpeed = 6f;

        private bool _shownSeen;
        private bool _initialized;

        private void Awake()
        {
            if (_group == null || _eye == null)
            {
                GameLog.Error(TAG, "WitnessEyeUI: _group or _eye not assigned");
                enabled = false;
                return;
            }
            if (_sense == null) GameLog.Warn(TAG, "WitnessEyeUI: _sense not assigned — the eye stays hidden");
            _eye.raycastTarget = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void LateUpdate()
        {
            bool show = _sense != null && _sense.IsSneaking && CursorManager.IsLocked;
            _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, _fadeSpeed * Time.unscaledDeltaTime);
            if (!show) return;

            bool seen = _sense.IsSeen;
            if (_initialized && seen == _shownSeen) return;
            _initialized = true;
            _shownSeen = seen;
            _eye.sprite = seen ? _openSprite : _closedSprite;
            _eye.color = seen ? _seenColor : _unseenColor;
        }
    }
}
