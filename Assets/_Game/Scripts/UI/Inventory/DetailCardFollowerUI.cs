using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Keeps the framed detail card of a two-list slate screen (container, trade, give —
    /// spec-two-list-screens-slate-and-bone) level with the picked row of either list. Lives on the screen root
    /// (full screen, so it keeps running while the card is hidden). The host calls <see cref="Follow"/> when a row
    /// is picked, <see cref="Clear"/> when the selection goes, and <see cref="MarkLayoutDirty"/> after it rebuilt
    /// rows or repainted the card. <c>InventoryUI</c> keeps its own placement (it also places equipped items). The Stats and
    /// Skills tabs follow a <see cref="HubCardUI"/> the same way (spec-stats-skills-factions-slate-and-bone).
    /// </summary>
    public class DetailCardFollowerUI : MonoBehaviour
    {
        [Tooltip("The card that wraps the detail panel (its x is set by the layout builder; only its y moves).")]
        [SerializeField] private RectTransform _card;
        [SerializeField] private ItemDetailPanelUI _panel;
        [Tooltip("Hub tabs (Stats, Skills): the card is shown while this card is (instead of an item panel).")]
        [SerializeField] private HubCardUI _hubCard;
        [Tooltip("Give window: the card stays up with nothing picked (it then holds the hint) at the top of the list.")]
        [SerializeField] private bool _alwaysShown;
        [Tooltip("Visible list area the card sits at the top of when nothing is followed (always-shown card only).")]
        [SerializeField] private RectTransform _restViewport;
        [SerializeField] private float _minTop = 20f;
        [SerializeField] private float _maxBottom = 1060f;

        private RectTransform _row;
        private RectTransform _viewport;
        private bool _dirty = true;
        private readonly Vector3[] _corners = new Vector3[4];

        public RectTransform Card => _card;

        /// <summary>Follow <paramref name="row"/> (a row of the list shown through <paramref name="viewport"/>).</summary>
        public void Follow(RectTransform row, RectTransform viewport)
        {
            _row = row;
            _viewport = viewport;
            _dirty = true;
        }

        public void Clear()
        {
            _row = null;
            _viewport = null;
            _dirty = true;
        }

        public void MarkLayoutDirty() => _dirty = true;

        private void OnEnable()
        {
            UiScaleSettings.TextScaleChanged += HandleTextScaleChanged;
            _dirty = true;
        }

        private void OnDisable()
        {
            UiScaleSettings.TextScaleChanged -= HandleTextScaleChanged;
        }

        private void HandleTextScaleChanged(float scale) => _dirty = true;

        /// <summary>Hides the card at once (screen closing), whatever the panel state.</summary>
        public void HideCard()
        {
            Clear();
            if (_card != null) _card.gameObject.SetActive(false);
        }

        // Layout follow, not game-state polling: the card tracks the picked row through scrolling and repaints.
        private void LateUpdate() => Place();

        /// <summary>Shows / hides the card and puts it level with the followed row; public for the layout preview.</summary>
        public void Place()
        {
            if (_card == null) return;
            bool show = _alwaysShown || (_panel != null && _panel.IsShown) || (_hubCard != null && _hubCard.IsShown);
            if (_card.gameObject.activeSelf != show)
            {
                _card.gameObject.SetActive(show);
                _dirty = true;
            }
            if (!show) return;

            // LateUpdate runs before the canvas layout pass: new rows still sit at their prefab position and the card
            // still has its previous height, so lay both out now or the card jumps for one frame.
            if (_dirty)
            {
                _dirty = false;
                if (_row != null && _row.parent is RectTransform content) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                // Lays the card out; at a large text size, steps its text down (never under 100 %) until it fits.
                UiTextScaleGroup.FitTreeToHeight(_card, _maxBottom - _minTop);
            }

            float height = _card.rect.height;
            float top;
            if (_row != null && _viewport != null)
            {
                float rowTop = TopOf(_row, out _);
                float listTop = TopOf(_viewport, out float listBottom);
                top = ItemRowRules.CardTop(rowTop, height, listTop, listBottom, _minTop, _maxBottom);
            }
            else
            {
                float rest = _restViewport != null ? TopOf(_restViewport, out _) : _minTop;
                top = ItemRowRules.CardTop(rest, height, rest, rest, _minTop, _maxBottom);
            }
            _card.anchoredPosition = new Vector2(_card.anchoredPosition.x, -top);
        }

        /// <summary>Top (and bottom) edge of a rect in pixels down from the top of this screen's root.</summary>
        private float TopOf(RectTransform rect, out float bottom)
        {
            var root = (RectTransform)transform;
            rect.GetWorldCorners(_corners); // 0 = bottom-left, 1 = top-left
            float rootTop = root.rect.yMax;
            bottom = rootTop - root.InverseTransformPoint(_corners[0]).y;
            return rootTop - root.InverseTransformPoint(_corners[1]).y;
        }
    }
}
