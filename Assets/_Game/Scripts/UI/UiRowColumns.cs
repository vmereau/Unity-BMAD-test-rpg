using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// List columns that widen with the text size (UX 35B), on <c>InventoryRow</c> and on the column headers of the
    /// lists that use it, so header and rows stay aligned. Columns are listed from the right edge leftwards: each
    /// fixed column grows by <c>min(growBase × (s − 1), maxGrow)</c> toward the left and pushes the columns on its left;
    /// the flexible column (<c>growBase</c> 0, the name) keeps its left edge and gives up the width. Rows are placed by
    /// the builders (<c>Editor/UI/InventorySlateLayoutBuilder</c>, <c>TwoListSlateLayoutBuilder</c>).
    /// </summary>
    [DisallowMultipleComponent]
    public class UiRowColumns : MonoBehaviour
    {
        [Serializable]
        public struct Column
        {
            public RectTransform Cell;
            [Tooltip("Width the growth is computed from (the row's column width, the same in the header). 0 = flexible column.")]
            public float GrowBase;
            [Tooltip("Most extra pixels at 200 %.")]
            public float MaxGrow;
        }

        [SerializeField] private Column[] _columns = Array.Empty<Column>();

        private bool _captured;
        private bool _moved;
        private float[] _baseRightInsets;
        private float[] _baseWidths;
        private Vector2[] _baseAnchorMin, _baseAnchorMax, _basePivot, _baseOffsetMin, _baseOffsetMax;

        private void Awake()
        {
            Capture();
        }

        private void OnEnable()
        {
            UiScaleSettings.TextScaleChanged += HandleTextScaleChanged;
            Apply(UiScaleSettings.GetTextScale());
        }

        private void OnDisable()
        {
            UiScaleSettings.TextScaleChanged -= HandleTextScaleChanged;
        }

        private void HandleTextScaleChanged(float scale)
        {
            Apply(scale);
        }

        /// <summary>Places the columns for <paramref name="scale"/> (also callable in edit mode).</summary>
        public void Apply(float scale)
        {
            Capture();
            if (UiScaleMath.IsIdentity(scale))
            {
                // 100 %: the authored rects, anchors included (a left-anchored header cell stays left-anchored).
                if (!_moved) return;
                _moved = false;
                for (int i = 0; i < _columns.Length; i++)
                {
                    RectTransform cell = _columns[i].Cell;
                    if (cell == null) continue;
                    cell.anchorMin = _baseAnchorMin[i];
                    cell.anchorMax = _baseAnchorMax[i];
                    cell.pivot = _basePivot[i];
                    cell.offsetMin = _baseOffsetMin[i];
                    cell.offsetMax = _baseOffsetMax[i];
                }
                return;
            }

            _moved = true;
            float shift = 0f;
            for (int i = 0; i < _columns.Length; i++)
            {
                RectTransform cell = _columns[i].Cell;
                if (cell == null) continue;
                float rightInset = _baseRightInsets[i] + shift;
                bool stretched = !Mathf.Approximately(cell.anchorMin.x, cell.anchorMax.x);
                if (_columns[i].GrowBase <= 0f)
                {
                    // Flexible: the left edge stays, the right edge moves in by what the columns on its right took.
                    if (stretched) cell.offsetMax = new Vector2(_baseOffsetMax[i].x - shift, cell.offsetMax.y);
                    else cell.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, rightInset, Mathf.Max(0f, _baseWidths[i] - shift));
                    continue;
                }

                float growth = UiScaleMath.ColumnGrowth(_columns[i].GrowBase, scale, _columns[i].MaxGrow);
                cell.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, rightInset, _baseWidths[i] + growth);
                shift += growth;
            }
        }

        // Right insets and widths at 100 %, read before the first apply; a left-anchored cell is converted with the
        // parent's width at that time (headers: fixed width).
        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            _baseRightInsets = new float[_columns.Length];
            _baseWidths = new float[_columns.Length];
            _baseAnchorMin = new Vector2[_columns.Length];
            _baseAnchorMax = new Vector2[_columns.Length];
            _basePivot = new Vector2[_columns.Length];
            _baseOffsetMin = new Vector2[_columns.Length];
            _baseOffsetMax = new Vector2[_columns.Length];
            for (int i = 0; i < _columns.Length; i++)
            {
                RectTransform cell = _columns[i].Cell;
                if (cell == null) continue;
                _baseAnchorMin[i] = cell.anchorMin;
                _baseAnchorMax[i] = cell.anchorMax;
                _basePivot[i] = cell.pivot;
                _baseOffsetMin[i] = cell.offsetMin;
                _baseOffsetMax[i] = cell.offsetMax;
                _baseWidths[i] = cell.rect.width;
                if (Mathf.Approximately(cell.anchorMax.x, 1f))
                {
                    _baseRightInsets[i] = -cell.offsetMax.x;
                }
                else
                {
                    var parent = cell.parent as RectTransform;
                    float parentWidth = parent != null ? parent.rect.width : 0f;
                    _baseRightInsets[i] = parentWidth - (cell.anchorMax.x * parentWidth + cell.offsetMax.x);
                }
            }
        }
    }
}
