using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>What a <see cref="HubCardUI"/> shows; null / empty parts are hidden.</summary>
    public class HubCardContent
    {
        public string title;
        /// <summary>Grey line under the title ("Thievery · 15 LP").</summary>
        public string subLine;
        /// <summary>Italic grey text (a skill's description, what an attribute does).</summary>
        public string italic;
        /// <summary>Plain bone text (a skill's effect).</summary>
        public string body;
        /// <summary>Label / value lines without a heading (Trained / From equipment / Total).</summary>
        public readonly List<ItemStatLine> lines = new();
        /// <summary>Heading of the closing section (NEEDS, ASKED FOR BY); null = no section.</summary>
        public string sectionHeading;
        public readonly List<ItemStatLine> sectionLines = new();
        /// <summary>Grey line shown in the section when it has no line ("Nothing asks for it."); null = hide the section.</summary>
        public string sectionEmpty;
    }

    /// <summary>
    /// The framed card beside the picked row of the Stats and Skills tabs (spec-stats-skills-factions-slate-and-bone, DESIGN
    /// framed-card): title in heading capitals, a grey sub line, italic and plain texts, label / value lines, then one
    /// headed section. Label / value lines reuse <see cref="ItemStatRowUI"/> so they match the item card. Placement is
    /// <see cref="DetailCardFollowerUI"/>'s job (it shows the card while <see cref="IsShown"/>).
    /// </summary>
    public class HubCardUI : MonoBehaviour
    {
        private const string TAG = "[HubCardUI]";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _subLineText;
        [SerializeField] private TMP_Text _italicText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private Transform _linesRoot;
        [Tooltip("Hairline, heading, lines and empty line of the closing section.")]
        [SerializeField] private GameObject _section;
        [SerializeField] private TMP_Text _sectionHeadingText;
        [SerializeField] private Transform _sectionLinesRoot;
        [SerializeField] private TMP_Text _sectionEmptyText;
        [SerializeField] private ItemStatRowUI _rowPrefab;
        [Tooltip("Text-scale group of the card: refreshed when new rows are made.")]
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        private readonly List<ItemStatRowUI> _lineRows = new();
        private readonly List<ItemStatRowUI> _sectionRows = new();
        private bool _warnedRefs;

        /// <summary>True between <see cref="Show"/> and <see cref="Hide"/>.</summary>
        public bool IsShown { get; private set; }

        public void Show(HubCardContent content)
        {
            if (content == null) { Hide(); return; }
            if (_titleText == null)
            {
                if (!_warnedRefs) GameLog.Warn(TAG, "_titleText is not assigned — the card stays hidden.");
                _warnedRefs = true;
                return;
            }
            _titleText.text = content.title ?? string.Empty;
            SetText(_subLineText, content.subLine);
            SetText(_italicText, content.italic);
            SetText(_bodyText, content.body);

            bool madeNew = Fill(_linesRoot, _lineRows, content.lines);
            if (_linesRoot != null) _linesRoot.gameObject.SetActive(content.lines.Count > 0);

            bool hasSection = content.sectionHeading != null && (content.sectionLines.Count > 0 || content.sectionEmpty != null);
            if (_section != null) _section.SetActive(hasSection);
            if (hasSection)
            {
                if (_sectionHeadingText != null) _sectionHeadingText.text = content.sectionHeading;
                madeNew |= Fill(_sectionLinesRoot, _sectionRows, content.sectionLines);
                if (_sectionLinesRoot != null) _sectionLinesRoot.gameObject.SetActive(content.sectionLines.Count > 0);
                SetText(_sectionEmptyText, content.sectionLines.Count == 0 ? content.sectionEmpty : null);
            }

            if (madeNew && _textScaleGroup != null) _textScaleGroup.Refresh();
            gameObject.SetActive(true);
            IsShown = true;
        }

        public void Hide() => IsShown = false;

        private static void SetText(TMP_Text text, string value)
        {
            if (text == null) return;
            bool has = !string.IsNullOrEmpty(value);
            text.gameObject.SetActive(has);
            if (has) text.text = value;
        }

        // Rows are pooled: a refresh while open never churns GameObjects.
        private bool Fill(Transform root, List<ItemStatRowUI> rows, List<ItemStatLine> lines)
        {
            if (root == null || _rowPrefab == null)
            {
                if (lines.Count > 0 && !_warnedRefs) GameLog.Warn(TAG, "_rowPrefab or a rows root is not assigned — lines hidden.");
                if (lines.Count > 0) _warnedRefs = true;
                return false;
            }
            bool madeNew = false;
            while (rows.Count < lines.Count)
            {
                var row = Instantiate(_rowPrefab, root);
                row.SetLabelColor(UiSlate.TextSecond);
                rows.Add(row);
                madeNew = true;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < lines.Count;
                rows[i].gameObject.SetActive(used);
                if (used) rows[i].Set(lines[i].Label, lines[i].Value, ColorFor(lines[i].Polarity));
            }
            return madeNew;
        }

        public static Color ColorFor(StatPolarity polarity) => polarity switch
        {
            StatPolarity.Positive => UiSlate.Moss,
            StatPolarity.Negative => UiSlate.Danger,
            StatPolarity.Muted => UiSlate.TextSecond,
            _ => UiSlate.Bone,
        };
    }
}
