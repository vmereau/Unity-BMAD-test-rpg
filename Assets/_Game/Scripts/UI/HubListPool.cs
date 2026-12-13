using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Fills a list content root with group headings and <see cref="HubListRowUI"/> rows, reusing what earlier fills made
    /// (a refresh while open never churns GameObjects, and the editor preview can fill it outside Play, where Destroy is
    /// refused). Call <see cref="Begin"/>, then <see cref="Heading"/> / <see cref="Row"/> in display order, then
    /// <see cref="End"/>, which hides what was not used.
    /// </summary>
    public class HubListPool
    {
        private readonly Transform _root;
        private readonly GameObject _headingPrefab;
        private readonly HubListRowUI _rowPrefab;
        private readonly List<GameObject> _headings = new();
        private readonly List<HubListRowUI> _rows = new();
        private int _usedHeadings, _usedRows, _sibling;

        /// <summary>Rows used by the current fill, in display order.</summary>
        public readonly List<HubListRowUI> Rows = new();

        public HubListPool(Transform root, GameObject headingPrefab, HubListRowUI rowPrefab)
        {
            _root = root;
            _headingPrefab = headingPrefab;
            _rowPrefab = rowPrefab;
        }

        public bool IsUsable => _root != null && _rowPrefab != null;

        /// <summary>True when a new heading or row was made since the last call (the host refreshes its text-scale group).</summary>
        public bool MadeNew { get; private set; }

        public void Begin()
        {
            _usedHeadings = _usedRows = _sibling = 0;
            MadeNew = false;
            Rows.Clear();
        }

        /// <summary>A group heading (small grey capitals over a hairline) with <paramref name="text"/>.</summary>
        public void Heading(string text)
        {
            if (_root == null || _headingPrefab == null) return;
            if (_usedHeadings == _headings.Count)
            {
                _headings.Add(Object.Instantiate(_headingPrefab, _root));
                MadeNew = true;
            }
            var heading = _headings[_usedHeadings++];
            heading.SetActive(true);
            heading.transform.SetSiblingIndex(_sibling++);
            var label = heading.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = text;
        }

        /// <summary>The next row, active and in place; the caller binds it.</summary>
        public HubListRowUI Row()
        {
            if (!IsUsable) return null;
            if (_usedRows == _rows.Count)
            {
                _rows.Add(Object.Instantiate(_rowPrefab, _root));
                MadeNew = true;
            }
            var row = _rows[_usedRows++];
            row.gameObject.SetActive(true);
            row.transform.SetSiblingIndex(_sibling++);
            Rows.Add(row);
            return row;
        }

        public void End()
        {
            for (int i = _usedHeadings; i < _headings.Count; i++) _headings[i].SetActive(false);
            for (int i = _usedRows; i < _rows.Count; i++) _rows[i].gameObject.SetActive(false);
        }
    }
}
