using Game.Core;
using Game.Player;
using Game.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Pickpocket reach meter (spec-pickpocket-core, <c>UICanvas/Game/PickpocketMeter</c>), in the quest toast look: dark
    /// panel, brass caps "PICKPOCKET · NAME", the ornamental track whose length is the time until the mark notices, a torch
    /// fill for the hold, and one lozenge notch per pocket layer at the moment it is reached (brass → torch once reached;
    /// a notch past the notice is hidden — out of reach this time). The twitch tints fill, notches and track dried blood.
    /// Polls <see cref="PlayerPickpocket"/> in LateUpdate (continuous value, like <c>AimSpreadUI</c>); <c>_pickpocket</c> is
    /// a <c>Player.prefab</c> override. Own nested Canvas.
    /// </summary>
    public class PickpocketMeterUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [SerializeField] private PlayerPickpocket _pickpocket;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Image _track;
        [Tooltip("The span between the track's two rules; the fill and the notches are laid out inside it.")]
        [SerializeField] private RectTransform _fillArea;
        [Tooltip("Fill image, a child of _fillArea, pivot / anchors on the left; its anchorMax.x follows the hold.")]
        [SerializeField] private Image _fill;
        [Tooltip("One notch per possible step (3), children of _fillArea, centre-anchored at y 0.5.")]
        [SerializeField] private Image[] _notches = new Image[3];
        [Tooltip("Layer name under each notch.")]
        [SerializeField] private TMP_Text[] _notchLabels = new TMP_Text[3];

        [Header("Colours")]
        [SerializeField] private Color _trackColor = new Color(0.549f, 0.451f, 0.263f, 1f);        // brass
        [SerializeField] private Color _fillColor = new Color(0.878f, 0.639f, 0.353f, 1f);         // torch
        [SerializeField] private Color _notchColor = new Color(0.549f, 0.451f, 0.263f, 1f);        // brass
        [SerializeField] private Color _notchReachedColor = new Color(0.878f, 0.639f, 0.353f, 1f); // torch
        [SerializeField] private Color _twitchColor = new Color(0.659f, 0.271f, 0.227f, 1f);        // dried blood (quest failed)
        [SerializeField] private string _coinsLabel = "Coins";
        [SerializeField] private string _lightLabel = "Pouch";
        [SerializeField] private string _heavyLabel = "Deep";
        [SerializeField, Min(0.01f)] private float _fadeSpeed = 8f;

        private bool _wasAttempting;

        private void Awake()
        {
            if (_group == null || _fillArea == null || _fill == null || _track == null)
            {
                GameLog.Error(TAG, "PickpocketMeterUI: _group, _track, _fillArea or _fill not assigned");
                enabled = false;
                return;
            }
            if (_pickpocket == null) GameLog.Warn(TAG, "PickpocketMeterUI: _pickpocket not assigned — the meter stays hidden");
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void LateUpdate()
        {
            bool attempting = _pickpocket != null && _pickpocket.IsAttempting && CursorManager.IsLocked;
            // Fading out keeps the last frame's look (the outcome stays readable for a moment).
            _group.alpha = Mathf.MoveTowards(_group.alpha, attempting ? 1f : 0f, _fadeSpeed * Time.unscaledDeltaTime);
            if (!attempting)
            {
                _wasAttempting = false;
                return;
            }
            if (!_wasAttempting)
            {
                _wasAttempting = true;
                Layout();
            }

            float notice = Mathf.Max(0.0001f, _pickpocket.NoticeTime);
            float progress = Mathf.Clamp01(_pickpocket.HoldTime / notice);
            RectTransform fillRt = _fill.rectTransform;
            fillRt.anchorMax = new Vector2(progress, fillRt.anchorMax.y);
            bool twitched = _pickpocket.Twitched;
            _fill.color = twitched ? _twitchColor : _fillColor;
            _track.color = twitched ? _twitchColor : _trackColor;
            for (int i = 0; i < _notches.Length; i++)
            {
                if (_notches[i] == null || !_notches[i].gameObject.activeSelf) continue;
                bool reached = i < _pickpocket.StepsReached;
                _notches[i].color = twitched ? _twitchColor : reached ? _notchReachedColor : _notchColor;
            }
        }

        // Once per attempt: title, and each step's notch at the time it is reached (hidden past the notice).
        private void Layout()
        {
            if (_title != null) _title.text = $"PICKPOCKET · {_pickpocket.MarkName}".ToUpperInvariant();
            float notice = Mathf.Max(0.0001f, _pickpocket.NoticeTime);
            for (int i = 0; i < _notches.Length; i++)
            {
                Image notch = _notches[i];
                TMP_Text label = i < _notchLabels.Length ? _notchLabels[i] : null;
                float at = i < _pickpocket.StepCount
                    ? PickpocketRules.ReachTime(_pickpocket.GetStep(i), _pickpocket.StepTime) / notice : 1f;
                bool show = i < _pickpocket.StepCount && at < 1f;
                if (notch != null)
                {
                    notch.gameObject.SetActive(show);
                    RectTransform rt = notch.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Clamp01(at), 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                }
                if (label != null)
                {
                    label.gameObject.SetActive(show);
                    label.text = show ? LabelOf(_pickpocket.GetStep(i)) : string.Empty;
                    RectTransform lr = label.rectTransform;
                    lr.anchorMin = lr.anchorMax = new Vector2(Mathf.Clamp01(at), lr.anchorMin.y);
                }
            }
        }

        private string LabelOf(PocketLayer layer) => layer switch
        {
            PocketLayer.Coins => _coinsLabel,
            PocketLayer.Light => _lightLabel,
            _ => _heavyLabel,
        };
    }
}
