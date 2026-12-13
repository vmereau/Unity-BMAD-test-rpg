using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Applies the text-size setting (<see cref="UiScaleSettings.GetTextScale"/>, UX 35B) to the TMP texts it owns:
    /// every text under it whose nearest group is this one, unless a <see cref="UiTextScaleIgnore"/> is above it.
    /// On the root of <c>UICanvas</c>, of the MainMenu canvas and of every <c>Prefabs/UI</c> prefab with text
    /// (<c>Tools/UI/Apply UI Scale Setup</c>), so rows spawned later scale themselves.
    /// <para>Rule (see the spec's Design Notes): at 100 % the authored font settings are put back exactly. Above,
    /// <c>fontSize = base × s</c> with auto-size <c>[base, base × s]</c>: a text whose box follows it (layout,
    /// fitter) grows fully, a text in a fixed box grows as far as the box holds, never under its 100 % size. A text
    /// cut on purpose (ellipsis / truncate) gets no auto-size: it grows fully and cuts, up to what one line of its box
    /// holds; button labels are never cut and keep the auto-size rule.</para>
    /// Texts are found again on every apply (a clone of a scaled template carries its <see cref="UiTextBase"/>), so
    /// code that sets a size at runtime must go through <see cref="SetBaseSize"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiTextScaleGroup : MonoBehaviour
    {
        [Tooltip("List rows: the rect (and LayoutElement min / preferred height) grows with the largest text it owns.")]
        [SerializeField] private bool _growHeight;

        [Tooltip("Cards: width × text size, at most this many pixels (0 = width kept). Grows around the pivot.")]
        [SerializeField, Min(0f)] private float _maxWidth;

        private static readonly List<TMP_Text> s_texts = new();

        private bool _captured;
        private float _baseHeight;
        private float _baseMinHeight;
        private float _basePreferredHeight;
        private float _baseWidth;
        private LayoutElement _layout;

        public bool GrowHeight => _growHeight;
        public float MaxWidth => _maxWidth;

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

        /// <summary>Re-applies the current setting (after code added texts under this group).</summary>
        public void Refresh()
        {
            Apply(UiScaleSettings.GetTextScale());
        }

        /// <summary>Applies <paramref name="scale"/> to this group's texts and rect (also callable in edit mode).</summary>
        public void Apply(float scale)
        {
            Capture();
            if (GetComponentInParent<UiTextScaleIgnore>(true) != null) return;

            var rt = transform as RectTransform;
            float maxBase = 0f;
            GetComponentsInChildren(true, s_texts);
            for (int i = s_texts.Count - 1; i >= 0; i--)
            {
                TMP_Text text = s_texts[i];
                if (text == null || OwnerOf(text) != this) { s_texts.RemoveAt(i); continue; }
                float baseSize = GetBaseSize(text);
                if (baseSize > maxBase) maxBase = baseSize;
            }

            // Rect first: a cut text's height cap reads its (row-stretched) box.
            float pendingHeight = 0f;
            if (rt != null && _growHeight)
            {
                float growth = UiScaleMath.RowHeightGrowth(maxBase, scale);
                float layoutHeight = Mathf.Max(_baseMinHeight, _basePreferredHeight);
                // A vertically stretched rect takes its height from the parent: only its LayoutElement grows.
                if (Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y))
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, _baseHeight + growth);
                if (_layout != null)
                {
                    if (_baseMinHeight > 0f) _layout.minHeight = _baseMinHeight + growth;
                    if (_basePreferredHeight > 0f) _layout.preferredHeight = _basePreferredHeight + growth;
                    // A layout sets the row's height only at its next rebuild: cut texts take the coming height now.
                    if (layoutHeight > 0f) pendingHeight = Mathf.Max(0f, layoutHeight + growth - rt.rect.height);
                }
            }
            if (rt != null && _maxWidth > 0f && Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x))
                rt.sizeDelta = new Vector2(UiScaleMath.CappedWidth(_baseWidth, scale, _maxWidth), rt.sizeDelta.y);

            foreach (TMP_Text text in s_texts) ApplyText(text, scale, pendingHeight);
            s_texts.Clear();
        }

        // Base rect values, read once before the first apply (Awake at runtime; lazily for edit-mode applies).
        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            var rt = transform as RectTransform;
            if (rt != null)
            {
                _baseHeight = rt.sizeDelta.y;
                _baseWidth = rt.sizeDelta.x;
            }
            if (TryGetComponent(out _layout))
            {
                _baseMinHeight = _layout.minHeight;
                _basePreferredHeight = _layout.preferredHeight;
            }
        }

        private static UiTextScaleGroup OwnerOf(TMP_Text text)
        {
            if (text.GetComponentInParent<UiTextScaleIgnore>(true) != null) return null;
            return text.GetComponentInParent<UiTextScaleGroup>(true);
        }

        /// <summary>The text's scale under the current setting: 1 when ignored or owned by no group.</summary>
        private static float CurrentScaleFor(TMP_Text text)
        {
            return OwnerOf(text) != null ? UiScaleSettings.GetTextScale() : 1f;
        }

        /// <summary>Applies every group under <paramref name="root"/> (edit-mode previews: <c>UILayoutCapture</c>).</summary>
        public static void ApplyTree(Transform root, float scale)
        {
            if (root == null) return;
            foreach (UiTextScaleGroup group in root.GetComponentsInChildren<UiTextScaleGroup>(true))
                group.Apply(scale);
        }

        /// <summary>Step of <see cref="FitTreeToHeight"/>.</summary>
        public const float FIT_STEP = 0.1f;

        /// <summary>
        /// Applies the current text size to every group under <paramref name="root"/> and lays it out; while it is taller
        /// than <paramref name="maxHeight"/>, steps the size down by <see cref="FIT_STEP"/>, never under 100 % (detail cards,
        /// whose content changes with the item). Returns the size used.
        /// </summary>
        public static float FitTreeToHeight(RectTransform root, float maxHeight)
        {
            return FitTreeToHeight(root, maxHeight, UiScaleSettings.GetTextScale());
        }

        /// <summary><see cref="FitTreeToHeight(RectTransform,float)"/> from <paramref name="startScale"/> (edit-mode previews).</summary>
        public static float FitTreeToHeight(RectTransform root, float maxHeight, float startScale)
        {
            if (root == null) return 1f;
            if (UiScaleMath.IsIdentity(startScale))
            {
                ApplyTree(root, 1f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                return 1f;
            }
            float scale = startScale;
            // Twice: the first layout pass gives the boxes the height caps of cut texts are read from.
            ApplyTree(root, scale);
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            ApplyTree(root, scale);
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            while (root.rect.height > maxHeight && !UiScaleMath.IsIdentity(scale))
            {
                scale = Mathf.Max(1f, scale - FIT_STEP);
                ApplyTree(root, scale);
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            }
            return scale;
        }

        /// <summary>The text's 100 % font size (its current size when it was never scaled).</summary>
        public static float GetBaseSize(TMP_Text text)
        {
            if (text == null) return 0f;
            return text.TryGetComponent(out UiTextBase textBase) ? textBase.Size : text.fontSize;
        }

        /// <summary>Sets the text's 100 % size and shows it at the current text size. Use instead of writing <c>fontSize</c>.</summary>
        public static void SetBaseSize(TMP_Text text, float size)
        {
            if (text == null) return;
            UiTextBase textBase = GetOrCreateBase(text);
            textBase.Size = size;
            ApplyText(text, CurrentScaleFor(text));
        }

        /// <summary>Turns on the text's 100 % auto-size range and shows it at the current text size.</summary>
        public static void SetBaseAutoSize(TMP_Text text, float min, float max)
        {
            if (text == null) return;
            UiTextBase textBase = GetOrCreateBase(text);
            textBase.AutoSize = true;
            textBase.Min = min;
            textBase.Max = max;
            ApplyText(text, CurrentScaleFor(text));
        }

        /// <summary>Line height / font size of the text's font (1.25 when unknown).</summary>
        private static float LineHeightRatio(TMP_Text text)
        {
            TMP_FontAsset font = text.font;
            if (font == null || font.faceInfo.pointSize <= 0f || font.faceInfo.lineHeight <= 0f) return 1.25f;
            return font.faceInfo.lineHeight / font.faceInfo.pointSize;
        }

        /// <summary>True when a layout sets the text's height from its preferred height (a fitter, or a layout group that controls child height).</summary>
        private static bool IsHeightDrivenByLayout(TMP_Text text)
        {
            if (text.TryGetComponent(out ContentSizeFitter fitter) && fitter.enabled && fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained)
                return true;
            return text.transform.parent != null && text.transform.parent.TryGetComponent(out HorizontalOrVerticalLayoutGroup group)
                && group.enabled && group.childControlHeight;
        }

        /// <summary>The label of a button or toggle (its parent is the Selectable): it shrinks to fit rather than being cut.</summary>
        public static bool IsButtonLabel(TMP_Text text)
        {
            return text.transform.parent != null && text.transform.parent.TryGetComponent(out Selectable _);
        }

        public static bool IsCutOnPurpose(TMP_Text text)
        {
            return text.overflowMode == TextOverflowModes.Ellipsis || text.overflowMode == TextOverflowModes.Truncate;
        }

        private static UiTextBase GetOrCreateBase(TMP_Text text)
        {
            if (text.TryGetComponent(out UiTextBase textBase)) return textBase;
            textBase = text.gameObject.AddComponent<UiTextBase>();
            // Runtime only: never written into a scene or prefab by an edit-mode apply (clones still copy it).
            textBase.hideFlags = HideFlags.HideInInspector | HideFlags.DontSaveInEditor;
            textBase.Size = text.fontSize;
            textBase.AutoSize = text.enableAutoSizing;
            textBase.Min = text.fontSizeMin;
            textBase.Max = text.fontSizeMax;
            return textBase;
        }

        /// <param name="pendingHeight">Height the text's row gains at its next layout rebuild (vertically stretched texts only).</param>
        private static void ApplyText(TMP_Text text, float scale, float pendingHeight = 0f)
        {
            if (UiScaleMath.IsIdentity(scale))
            {
                // Never scaled: nothing to restore (a size code set at runtime stays as it is).
                if (!text.TryGetComponent(out UiTextBase b100)) return;
                text.enableAutoSizing = b100.AutoSize;
                text.fontSizeMin = b100.Min;
                text.fontSizeMax = b100.Max;
                text.fontSize = b100.Size;
                return;
            }

            UiTextBase b = GetOrCreateBase(text);
            text.fontSize = b.Size * scale;
            // A text cut on purpose (ellipsis / truncate, list names) grows fully and cuts: shrinking it to fit its width
            // would mix sizes in one row. A button label is never cut ("Sle…"): it takes the auto-size rule below.
            // In a box whose height it does not drive it stops at what one line of the box holds (a taller line is cut
            // away whole and the label goes blank).
            if (!b.AutoSize && IsCutOnPurpose(text) && !IsButtonLabel(text))
            {
                text.enableAutoSizing = false;
                if (!IsHeightDrivenByLayout(text))
                {
                    // Room inside the TMP margins, 2 % kept back so the line is never cut by rounding.
                    RectTransform box = text.rectTransform;
                    float boxHeight = box.rect.height + (Mathf.Approximately(box.anchorMin.y, box.anchorMax.y) ? 0f : pendingHeight);
                    float room = (boxHeight - text.margin.y - text.margin.w) * 0.98f;
                    text.fontSize = Mathf.Max(b.Size, Mathf.Min(text.fontSize, room / LineHeightRatio(text)));
                }
                return;
            }
            text.fontSizeMin = b.AutoSize ? b.Min : b.Size;
            text.fontSizeMax = (b.AutoSize ? b.Max : b.Size) * scale;
            text.enableAutoSizing = true;
        }
    }
}
