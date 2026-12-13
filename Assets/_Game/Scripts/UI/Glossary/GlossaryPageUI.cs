using System;
using System.Collections.Generic;
using Game.Core;
using Game.Glossary;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The Glossary page (UX pick 16B, DESIGN page): name, "group · role" line, the note paragraphs, then APPEARS IN with
    /// one link per quest the Journal lists (people only; hidden when there is none). Hidden while nothing is picked.
    /// Content comes from <see cref="GlossaryModel"/>.
    /// </summary>
    public class GlossaryPageUI : MonoBehaviour
    {
        private const string TAG = "[GlossaryPageUI]";

        [Tooltip("The framed page: hidden while nothing is picked.")]
        [SerializeField] private GameObject _page;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _lineText;
        [Tooltip("All note paragraphs in one text, one per line (spacing from the text's paragraph spacing).")]
        [SerializeField] private TMP_Text _noteText;
        [Tooltip("Hairline + APPEARS IN + the quest links; hidden when no quest is shown.")]
        [SerializeField] private GameObject _appearsBlock;
        [SerializeField] private Transform _questRoot;
        [SerializeField] private GlossaryQuestLinkUI _questLinkPrefab;
        [Tooltip("Scroll content (top-anchored): reset to the top when another entry is shown.")]
        [SerializeField] private RectTransform _contentRoot;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        [Header("Height: the page fits its content (a short note makes a short page), up to the max, then scrolls")]
        [SerializeField] private RectTransform _pageRect;
        [Tooltip("Top + bottom padding around the content.")]
        [SerializeField, Min(0f)] private float _verticalPadding = 88f;
        [SerializeField, Min(0f)] private float _minHeight = 240f;
        [SerializeField, Min(0f)] private float _maxHeight = 960f;

        private GlossaryEntrySO _shown;
        private float _fittedContentHeight;
        private readonly List<string> _paragraphs = new List<string>();
        private readonly List<QuestSO> _quests = new List<QuestSO>();
        private readonly List<GlossaryQuestLinkUI> _links = new List<GlossaryQuestLinkUI>();

        public void Show(GlossaryEntrySO entry, Func<Fact, bool> getFact, Func<QuestSO, bool> isInJournal,
            Action<QuestSO> onOpenQuest)
        {
            if (entry == null) { Hide(); return; }
            if (_titleText == null || _noteText == null)
            {
                GameLog.Warn(TAG, "_titleText or _noteText is not assigned — cannot show the page.");
                return;
            }
            bool changed = entry != _shown;
            _shown = entry;
            if (_page != null) _page.SetActive(true);

            _titleText.text = entry.DisplayName;
            if (_lineText != null) _lineText.text = GlossaryModel.PageLine(entry, GlossaryModel.IsDead(entry, getFact));
            GlossaryModel.NoteParagraphs(entry, getFact, _paragraphs);
            _noteText.text = string.Join("\n", _paragraphs);

            GlossaryModel.VisibleQuests(entry, isInJournal, _quests);
            BuildLinks(onOpenQuest);
            if (_appearsBlock != null) _appearsBlock.SetActive(_links.Count > 0);

            FitHeight();
            if (changed && _contentRoot != null) _contentRoot.anchoredPosition = Vector2.zero; // top-anchored: zero = top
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

        public void Hide()
        {
            _shown = null;
            if (_page != null) _page.SetActive(false);
        }

        // The editor layout capture calls Show outside Play, where Destroy is refused.
        private static void DestroyLink(GlossaryQuestLinkUI link)
        {
            if (Application.isPlaying) Destroy(link.gameObject);
            else DestroyImmediate(link.gameObject);
        }

        private void BuildLinks(Action<QuestSO> onOpenQuest)
        {
            foreach (var link in _links)
            {
                if (link == null) continue;
                link.gameObject.SetActive(false);
                DestroyLink(link);
            }
            _links.Clear();
            if (_quests.Count == 0) return;
            if (_questRoot == null || _questLinkPrefab == null)
            {
                GameLog.Warn(TAG, "_questRoot or _questLinkPrefab is not assigned — no Appears in links.");
                return;
            }
            foreach (var quest in _quests)
            {
                var link = Instantiate(_questLinkPrefab, _questRoot);
                if (!link.Bind(quest, onOpenQuest)) { DestroyLink(link); continue; }
                _links.Add(link);
            }
            if (_textScaleGroup != null) _textScaleGroup.Refresh(); // texts added after OnEnable
        }
    }
}
