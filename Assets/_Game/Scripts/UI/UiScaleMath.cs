using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure math of the text-size setting (UX 35B): only text grows; rows get taller by the text growth; cards and
    /// list columns widen up to a cap. Used by <see cref="UiTextScaleGroup"/> and <see cref="UiRowColumns"/>.
    /// </summary>
    public static class UiScaleMath
    {
        /// <summary>Line height of the body fonts relative to their size: a row grows by this much per pixel of font growth.</summary>
        public const float ROW_GROWTH_PER_FONT_PIXEL = 1.3f;

        /// <summary>Scales at or under this are treated as 100 % (authored settings put back exactly).</summary>
        public const float IDENTITY_EPSILON = 0.0001f;

        public static bool IsIdentity(float scale)
        {
            return scale <= 1f + IDENTITY_EPSILON;
        }

        /// <summary>Extra height of a row whose largest text is <paramref name="maxBaseFont"/> at 100 %: 0 at 100 %.</summary>
        public static float RowHeightGrowth(float maxBaseFont, float scale)
        {
            if (IsIdentity(scale) || maxBaseFont <= 0f) return 0f;
            return maxBaseFont * (scale - 1f) * ROW_GROWTH_PER_FONT_PIXEL;
        }

        /// <summary>Width × scale, never above <paramref name="cap"/> and never under the base width; cap ≤ 0 keeps the base width.</summary>
        public static float CappedWidth(float baseWidth, float scale, float cap)
        {
            if (cap <= 0f || IsIdentity(scale)) return baseWidth;
            return Mathf.Min(baseWidth * scale, Mathf.Max(baseWidth, cap));
        }

        /// <summary>Extra width of a list column: <paramref name="growBase"/> × (scale − 1), at most <paramref name="maxGrow"/>.</summary>
        public static float ColumnGrowth(float growBase, float scale, float maxGrow)
        {
            if (IsIdentity(scale) || growBase <= 0f || maxGrow <= 0f) return 0f;
            return Mathf.Min(growBase * (scale - 1f), maxGrow);
        }
    }
}
