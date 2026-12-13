using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The Faction page (spec-stats-skills-factions-slate-and-bone, UX pick 20B, DESIGN page): title, standing word (danger
    /// for Hostile / Shunned), then headed paragraphs from <see cref="FactionScreenModel.PageBlocks"/> — rank lines, the
    /// SHUNNED blocks, the unlocked lore. The page fits its content up to its max height, then scrolls.
    /// </summary>
    public class FactionPageUI : MonoBehaviour
    {
        private const string TAG = "[FactionPageUI]";

        [Tooltip("The framed page: hidden while nothing is shown.")]
        [SerializeField] private GameObject _page;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _standingText;
        [Tooltip("Parent of the headed paragraphs (under the scroll content).")]
        [SerializeField] private Transform _blocksRoot;
        [Tooltip("Inactive heading template under the blocks root (grey heading capitals), cloned per block.")]
        [SerializeField] private TMP_Text _headingTemplate;
        [Tooltip("Inactive paragraph template under the blocks root (prose 20), cloned per block.")]
        [SerializeField] private TMP_Text _paragraphTemplate;
        [Tooltip("Scroll content (top-anchored): reset to the top when another faction is shown.")]
        [SerializeField] private RectTransform _contentRoot;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        [Header("Height: the page fits its content, up to the max, then scrolls")]
        [SerializeField] private RectTransform _pageRect;
        [SerializeField, Min(0f)] private float _verticalPadding = 88f;
        [SerializeField, Min(0f)] private float _minHeight = 240f;
        [SerializeField, Min(0f)] private float _maxHeight = 960f;

        private readonly List<FactionPageBlock> _blocks = new();
        private readonly List<(TMP_Text heading, TMP_Text paragraph)> _views = new();
        private object _shown;
        private float _fittedContentHeight;
        private bool _warned;

        public void Show(FactionCardModel card)
        {
            if (card == null) { Hide(); return; }
            if (_titleText == null || _blocksRoot == null || _headingTemplate == null || _paragraphTemplate == null)
            {
                if (!_warned) GameLog.Warn(TAG, "Title, blocks root or templates not assigned — no faction page.");
                _warned = true;
                Hide(); // never leave another faction's page up beside the picked row
                return;
            }
            bool changed = !ReferenceEquals(card.faction, _shown);
            _shown = card.faction;
            if (_page != null) _page.SetActive(true);

            _titleText.text = card.name;
            _titleText.color = card.discovered ? UiSlate.Bone : UiSlate.Disabled;
            if (_standingText != null)
            {
                bool hasStanding = card.discovered && !string.IsNullOrEmpty(card.standingLabel);
                _standingText.gameObject.SetActive(hasStanding);
                if (hasStanding)
                {
                    _standingText.text = card.standingLabel;
                    _standingText.color = FactionScreenModel.IsDanger(card.standing) ? UiSlate.Danger : UiSlate.TextSecond;
                }
            }

            FactionScreenModel.PageBlocks(card, _blocks);
            bool madeNew = false;
            while (_views.Count < _blocks.Count)
            {
                var heading = Instantiate(_headingTemplate, _blocksRoot);
                var paragraph = Instantiate(_paragraphTemplate, _blocksRoot);
                _views.Add((heading, paragraph));
                madeNew = true;
            }
            for (int i = 0; i < _views.Count; i++)
            {
                var (heading, paragraph) = _views[i];
                bool used = i < _blocks.Count;
                var block = used ? _blocks[i] : default;
                heading.gameObject.SetActive(used && block.heading != null);
                // A lore entry with a title and no text shows its heading alone (no empty line under it).
                paragraph.gameObject.SetActive(used && !string.IsNullOrEmpty(block.text));
                if (!used) continue;
                if (block.heading != null)
                {
                    heading.text = block.heading;
                    heading.color = block.danger ? UiSlate.Danger : UiSlate.TextSecond;
                }
                paragraph.text = block.text;
            }
            if (madeNew && _textScaleGroup != null) _textScaleGroup.Refresh();

            FitHeight();
            if (changed) ScrollToTop();
        }

        /// <summary>Puts the page's scroll back at the top (the tab opening).</summary>
        public void ScrollToTop()
        {
            if (_contentRoot != null) _contentRoot.anchoredPosition = Vector2.zero; // top-anchored: zero = top
        }

        public void Hide()
        {
            _shown = null;
            if (_page != null) _page.SetActive(false);
        }

        /// <summary>Sizes the page to its content (clamped); public for the editor layout capture, where LateUpdate never runs.</summary>
        public void FitHeight()
        {
            if (_pageRect == null || _contentRoot == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);
            _fittedContentHeight = _contentRoot.rect.height;
            float height = LayoutUtility.GetPreferredHeight(_contentRoot) + _verticalPadding;
            _pageRect.sizeDelta = new Vector2(_pageRect.sizeDelta.x, Mathf.Clamp(height, _minHeight, Mathf.Max(_minHeight, _maxHeight)));
        }

        // The text size can change while the page is open (texts grow, the content fitter grows the content): fit again.
        private void LateUpdate()
        {
            if (_shown == null || _contentRoot == null) return;
            if (!Mathf.Approximately(_contentRoot.rect.height, _fittedContentHeight)) FitHeight();
        }
    }
}
