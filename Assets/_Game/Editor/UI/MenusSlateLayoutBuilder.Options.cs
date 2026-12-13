using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using J = Game.Editor.JournalSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Options (spec-options-screen; UX 38A, mockup b-compare-11): <c>OptionRow.prefab</c> (name, slider / ‹ value › /
    /// key cap) and the Options block of a column: title, category words, scrolling rows, footer with Restore defaults,
    /// and the explaining card beside the picked row (x 968) with its text and subtitle previews. One method builds the
    /// Esc menu's block (<c>UICanvas</c>) and the main menu's (<c>MainMenu.unity</c>): there is no copy to keep in step.
    /// </summary>
    public static partial class MenusSlateLayoutBuilder
    {
        internal const string OptionRowPrefab = "Assets/_Game/Prefabs/UI/OptionRow.prefab";
        private const string SubtitleEntryPrefab = "Assets/_Game/Prefabs/UI/SpeechBubble.prefab";

        // Row (DESIGN.md list-row 46, sliders and choices) and card (mockup 38A: 560 wide at x 968).
        private const float OptRowH = 46f, OptRowFont = 20f, OptLabelW = 360f, OptControlW = 330f, OptControlInset = 16f;
        private const float OptTrackW = 220f, OptTrackH = 10f, OptHandleW = 10f, OptHandleH = 22f, OptValueW = 90f;
        private const float OptArrowW = 30f, OptArrowStroke = 9f;
        private const float OptListTop = ContentTop + ModesH + 10f, OptFooterH = 46f;
        private const float OptCardX = 968f - ColumnX - BlockX, OptCardW = 560f, OptCardMaxW = 760f, OptCardPad = 20f;
        private const float OptCardTitleFont = 28f, OptProseFont = 20f;
        private const float OptSampleBackdropPad = 16f;

        private static readonly string[] OldOptionRows = { "MusicVolumeRow", "SfxVolumeRow" };

        // ── OptionRow.prefab ────────────────────────────────────────────────────

        private static void BuildOptionRowPrefab()
        {
            B.EditPrefab(OptionRowPrefab, "OptionRow", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(BlockW, OptRowH);
                var layout = B.Get<LayoutElement>(rt);
                layout.minHeight = layout.preferredHeight = OptRowH;
                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = B.Get<Button>(rt);
                button.transition = Selectable.Transition.None;
                button.targetGraphic = fill;
                button.navigation = new Navigation { mode = Navigation.Mode.Vertical };

                var bar = B.Child(rt, "Bar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                B.Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                var label = J.BodyText(B.Cell(rt, "Label", WordInset, OptLabelW), _body, OptRowFont, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.text = "Subtitle background";

                // Slider: a well track with a bone fill, a bone handle, the value right-aligned.
                var sliderRoot = B.RightCell(rt, "SliderRoot", OptControlInset, OptControlW);
                var sliderRt = B.Child(sliderRoot, "Slider");
                sliderRt.anchorMin = new Vector2(0f, 0.5f);
                sliderRt.anchorMax = new Vector2(0f, 0.5f);
                sliderRt.pivot = new Vector2(0f, 0.5f);
                sliderRt.anchoredPosition = Vector2.zero;
                sliderRt.sizeDelta = new Vector2(OptTrackW, OptHandleH);
                var track = B.Child(sliderRt, "Background");
                track.anchorMin = new Vector2(0f, 0.5f);
                track.anchorMax = new Vector2(1f, 0.5f);
                track.pivot = new Vector2(0.5f, 0.5f);
                track.anchoredPosition = Vector2.zero;
                track.sizeDelta = new Vector2(0f, OptTrackH);
                WellImage(track, UiSlate.WithAlpha(UiSlate.Bone, 0.55f), 1.33f).raycastTarget = true; // a click on the track jumps there
                var fillArea = B.Child(sliderRt, "Fill Area");
                fillArea.anchorMin = new Vector2(0f, 0.5f);
                fillArea.anchorMax = new Vector2(1f, 0.5f);
                fillArea.pivot = new Vector2(0.5f, 0.5f);
                fillArea.anchoredPosition = Vector2.zero;
                fillArea.sizeDelta = new Vector2(-4f, OptTrackH - 4f);
                var fillRt = B.Child(fillArea, "Fill");
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(0.5f, 1f);
                fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
                B.Flat(fillRt, UiSlate.Bone);
                var handleArea = B.Child(sliderRt, "Handle Slide Area");
                B.Stretch(handleArea, 0f);
                handleArea.offsetMin = new Vector2(OptHandleW * 0.5f, 0f);
                handleArea.offsetMax = new Vector2(-OptHandleW * 0.5f, 0f);
                var handleRt = B.Child(handleArea, "Handle");
                handleRt.anchorMin = new Vector2(0.5f, 0f);
                handleRt.anchorMax = new Vector2(0.5f, 1f);
                handleRt.pivot = new Vector2(0.5f, 0.5f);
                handleRt.anchoredPosition = Vector2.zero;
                handleRt.sizeDelta = new Vector2(OptHandleW, 0f);
                var handle = B.Flat(handleRt, UiSlate.Bone);
                handle.raycastTarget = true;
                var slider = B.Get<Slider>(sliderRt);
                slider.fillRect = fillRt;
                slider.handleRect = handleRt;
                slider.targetGraphic = handle;
                slider.direction = Slider.Direction.LeftToRight;
                slider.transition = Selectable.Transition.None;
                slider.navigation = new Navigation { mode = Navigation.Mode.None }; // the row keeps the focus
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.wholeNumbers = false;
                var sliderValue = J.BodyText(B.RightCell(sliderRoot, "Value", 0f, OptValueW), _body, OptRowFont, UiSlate.Bone, TextAlignmentOptions.MidlineRight);
                sliderValue.text = "85 %";

                // Choice: ‹ value › with grey drawn chevrons.
                var choiceRoot = B.RightCell(rt, "ChoiceRoot", OptControlInset, OptControlW);
                var previous = Arrow(choiceRoot, "Previous", left: true);
                var next = Arrow(choiceRoot, "Next", left: false);
                var choiceValueRt = B.Child(choiceRoot, "Value");
                B.Stretch(choiceValueRt, 0f);
                choiceValueRt.offsetMin = new Vector2(OptArrowW, 0f);
                choiceValueRt.offsetMax = new Vector2(-OptArrowW, 0f);
                var choiceValue = J.BodyText(choiceValueRt, _body, OptRowFont, UiSlate.Bone, TextAlignmentOptions.Center);
                choiceValue.overflowMode = TextOverflowModes.Ellipsis;
                choiceValue.text = "Large";
                choiceRoot.gameObject.SetActive(false);

                // Key: a read-only key cap at the right (Controls).
                var keyRoot = B.RightCell(rt, "KeyRoot", OptControlInset, OptControlW);
                var cap = KeyCap(keyRoot, "Key", "E");
                cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(1f, 0.5f);
                cap.anchoredPosition = Vector2.zero;
                var capFit = B.Get<ContentSizeFitter>(cap);
                capFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                capFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
                cap.sizeDelta = new Vector2(cap.sizeDelta.x, KeyH);
                keyRoot.gameObject.SetActive(false);

                var row = B.Get<OptionRowUI>(rt);
                var so = new SerializedObject(row);
                B.Ref(so, "_button", button);
                B.Ref(so, "_fill", fill);
                B.Ref(so, "_bar", bar.gameObject);
                B.Ref(so, "_label", label);
                B.Ref(so, "_sliderRoot", sliderRoot.gameObject);
                B.Ref(so, "_slider", slider);
                B.Ref(so, "_sliderValue", sliderValue);
                B.Ref(so, "_choiceRoot", choiceRoot.gameObject);
                B.Ref(so, "_previous", previous);
                B.Ref(so, "_next", next);
                B.Ref(so, "_choiceValue", choiceValue);
                B.Ref(so, "_keyRoot", keyRoot.gameObject);
                B.Ref(so, "_keyText", cap.Find("Text").GetComponent<TMP_Text>());
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>A 30 px arrow button at one end of the choice box: a chevron of two 2 px strokes in grey.</summary>
        private static Button Arrow(RectTransform parent, string name, bool left)
        {
            var rt = B.Child(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(OptArrowW, OptArrowW);
            var hit = B.Get<Image>(rt);
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            // ‹ on the left, › on the right: the two strokes meet on the outer side.
            Stroke(rt, "StrokeTop", new Vector2(0f, 3f), OptArrowStroke, left ? 45f : -45f);
            Stroke(rt, "StrokeBottom", new Vector2(0f, -3f), OptArrowStroke, left ? -45f : 45f);
            var button = B.Get<Button>(rt);
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static void Stroke(RectTransform parent, string name, Vector2 offset, float length, float angle)
        {
            var rt = B.Child(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(length, 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            B.Flat(rt, UiSlate.TextSecond);
        }

        // ── The Options block (both columns) ────────────────────────────────────

        /// <summary>
        /// Builds the Options block in place (idempotent): title, category words, scrolling rows, footer, card. The old
        /// music / SFX slider rows are removed. <paramref name="confirm"/> is the host's confirm card.
        /// </summary>
        private static void BuildOptions(RectTransform options, ConfirmDialogUI confirm)
        {
            PlaceBlock(options);
            var image = options.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.color = Color.clear;
                image.raycastTarget = false;
            }
            foreach (string old in OldOptionRows) TwoListSlateLayoutBuilder.RemoveChild(options, old);
            TitleWord(options, "Title", "Options");

            // Category words: 20 px capitals on a hairline, the open one bone with a 3 px bar (DESIGN.md sub-words).
            var words = B.Child(options, "Categories");
            B.TopLeft(words, new Vector2(0f, ContentTop), new Vector2(BlockW, ModesH));
            var wordsLayout = B.Get<HorizontalLayoutGroup>(words);
            wordsLayout.spacing = 26f;
            wordsLayout.padding = new RectOffset((int)WordInset, 0, 0, 0);
            wordsLayout.childAlignment = TextAnchor.MiddleLeft;
            wordsLayout.childControlWidth = wordsLayout.childControlHeight = true;
            wordsLayout.childForceExpandWidth = false;
            wordsLayout.childForceExpandHeight = true;
            var wordButtons = new Button[OptionsCatalog.Categories.Length];
            for (int i = 0; i < OptionsCatalog.Categories.Length; i++)
            {
                string label = OptionsCatalog.Label(OptionsCatalog.Categories[i]);
                var (word, _) = J.Word(words, "Word_" + label, label, _heading);
                word.transform.SetSiblingIndex(i);
                wordButtons[i] = word;
            }
            var wordsLine = B.Child(options, "CategoriesLine");
            B.TopLeft(wordsLine, new Vector2(0f, ContentTop + ModesH), new Vector2(BlockW, 1f));
            B.Flat(wordsLine, UiSlate.WithAlpha(UiSlate.Bone, 0.25f));

            // Rows: a clamped vertical scroll (Controls has ~28 rows; text size 200 % makes every list taller).
            var list = B.Child(options, "List");
            float listH = BlockH - OptFooterH - 8f - OptListTop;
            B.TopLeft(list, new Vector2(0f, OptListTop), new Vector2(BlockW, listH));
            var listImage = B.Get<Image>(list);
            listImage.sprite = null;
            listImage.color = Color.clear;
            listImage.raycastTarget = true; // the wheel scrolls between rows too
            B.Get<RectMask2D>(list);
            var rows = B.Child(list, "Rows");
            rows.anchorMin = new Vector2(0f, 1f);
            rows.anchorMax = new Vector2(1f, 1f);
            rows.pivot = new Vector2(0.5f, 1f);
            rows.anchoredPosition = Vector2.zero;
            rows.sizeDelta = Vector2.zero;
            for (int i = rows.childCount - 1; i >= 0; i--) Object.DestroyImmediate(rows.GetChild(i).gameObject); // runtime rows only
            var rowsLayout = B.Get<VerticalLayoutGroup>(rows);
            rowsLayout.spacing = 0f;
            rowsLayout.childAlignment = TextAnchor.UpperLeft;
            rowsLayout.childControlWidth = rowsLayout.childControlHeight = true;
            rowsLayout.childForceExpandWidth = true;
            rowsLayout.childForceExpandHeight = false;
            var rowsFit = B.Get<ContentSizeFitter>(rows);
            rowsFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            rowsFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = B.Get<ScrollRect>(list);
            scroll.viewport = list;
            scroll.content = rows;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.inertia = false;

            // Footer: "Changes apply at once." and Restore defaults (asks through the confirm card).
            var footer = B.Child(options, "Footer");
            B.TopLeft(footer, new Vector2(0f, BlockH - OptFooterH), new Vector2(BlockW, OptFooterH));
            var hintRt = B.Child(footer, "Hint");
            B.Stretch(hintRt, 0f);
            hintRt.offsetMax = new Vector2(-260f, 0f);
            var hint = J.BodyText(hintRt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            hint.margin = new Vector4(WordInset, 0f, 0f, 0f);
            hint.text = "Changes apply at once.";
            var (restore, _) = VerbButton(footer, "RestoreButton", "Restore defaults", UiSlate.Bone, 40f, 150f);
            var restoreRt = (RectTransform)restore.transform;
            restoreRt.anchorMin = restoreRt.anchorMax = restoreRt.pivot = new Vector2(1f, 0.5f);
            restoreRt.anchoredPosition = new Vector2(-OptControlInset, 0f);
            var restoreFit = B.Get<ContentSizeFitter>(restoreRt);
            restoreFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            restoreFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            restoreRt.sizeDelta = new Vector2(restoreRt.sizeDelta.x, 40f);

            var cardParts = BuildOptionsCard(options);

            var ui = options.GetComponent<OptionsUI>();
            var so = new SerializedObject(ui);
            var wordsProp = so.FindProperty("_categoryWords");
            wordsProp.arraySize = wordButtons.Length;
            for (int i = 0; i < wordButtons.Length; i++) wordsProp.GetArrayElementAtIndex(i).objectReferenceValue = wordButtons[i];
            B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<OptionRowUI>(OptionRowPrefab));
            B.Ref(so, "_scroll", scroll);
            B.Ref(so, "_rowsRoot", rows);
            B.Ref(so, "_restoreButton", restore);
            B.Ref(so, "_confirmDialog", confirm);
            B.Ref(so, "_card", cardParts.card);
            B.Ref(so, "_cardTitle", cardParts.title);
            B.Ref(so, "_cardSteps", cardParts.steps);
            B.Ref(so, "_cardDescription", cardParts.description);
            B.Ref(so, "_cardNote", cardParts.note);
            B.Ref(so, "_textPreview", cardParts.textPreview);
            B.Ref(so, "_subtitlePreview", cardParts.subtitlePreview);
            B.Ref(so, "_subtitleSample", cardParts.sample);
            B.Ref(so, "_subtitlePreviewLine", cardParts.previewLine);
            so.FindProperty("_cardMinTop").floatValue = 20f - BlockY;
            so.FindProperty("_cardMaxBottom").floatValue = 1060f - BlockY;
            so.ApplyModifiedPropertiesWithoutUndo();

            string[] order = { "Title", "TitleLine", "Categories", "CategoriesLine", "List", "Footer", "Card" };
            for (int i = 0; i < order.Length; i++)
            {
                var child = options.Find(order[i]);
                if (child != null) child.SetSiblingIndex(i);
            }
        }

        private struct OptionsCardParts
        {
            public RectTransform card;
            public TMP_Text title, steps, description, note, previewLine;
            public GameObject textPreview, subtitlePreview;
            public SpeechBubbleEntryUI sample;
        }

        /// <summary>The framed card beside the picked row: title, steps, description, previews, note.</summary>
        private static OptionsCardParts BuildOptionsCard(RectTransform options)
        {
            var parts = new OptionsCardParts();
            var card = B.Child(options, "Card");
            B.TopLeft(card, new Vector2(OptCardX, OptListTop), new Vector2(OptCardW, 200f));
            var cardImage = B.Get<Image>(card);
            cardImage.sprite = null;
            cardImage.color = UiSlate.Slate;
            cardImage.raycastTarget = true;
            var column = B.Get<VerticalLayoutGroup>(card);
            column.padding = new RectOffset((int)OptCardPad, (int)OptCardPad, (int)OptCardPad, (int)OptCardPad + 2);
            column.spacing = 10f;
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = B.Get<ContentSizeFitter>(card);
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            B.Frame(card, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);
            B.Frame(card, "Hairline", _frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            B.SetCardMaxWidth(card, OptCardMaxW); // its own text-size group: the card widens and fits the screen height

            parts.title = J.HeadingText(B.Child(card, "Title"), _heading, OptCardTitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            parts.title.textWrappingMode = TextWrappingModes.Normal;
            parts.title.text = "Subtitle size";
            parts.steps = J.BodyText(B.Child(card, "Steps"), _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            parts.steps.textWrappingMode = TextWrappingModes.Normal;
            parts.steps.text = "Small 20 · Medium 25 · Large 32 · Huge 40";
            parts.description = J.BodyText(B.Child(card, "Description"), _body, OptProseFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            parts.description.textWrappingMode = TextWrappingModes.Normal;
            parts.description.lineSpacing = 8f;
            parts.description.text = "Size of the subtitles.";

            // Text size preview: a paragraph that grows with the setting (it belongs to the card's group).
            var textPreview = B.Child(card, "TextPreview");
            var textLayout = B.Get<VerticalLayoutGroup>(textPreview);
            textLayout.padding = new RectOffset(0, 0, 8, 0);
            textLayout.spacing = 4f;
            textLayout.childControlWidth = textLayout.childControlHeight = true;
            textLayout.childForceExpandWidth = true;
            textLayout.childForceExpandHeight = false;
            var sampleLabel = J.HeadingText(B.Child(textPreview, "Label"), _heading, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            sampleLabel.text = "Sample";
            var sampleText = J.BodyText(B.Child(textPreview, "Text"), _body, OptProseFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            sampleText.textWrappingMode = TextWrappingModes.Normal;
            sampleText.lineSpacing = 8f;
            sampleText.text = "Brann wants the tally checked. The count comes up short every dawn.";
            parts.textPreview = textPreview.gameObject;

            // Subtitle preview: a real SpeechBubble entry over a light backdrop (a bright sky is the worst case). It
            // ignores the text size, like the bark layer.
            var subtitlePreview = B.Child(card, "SubtitlePreview");
            B.Get<UiTextScaleIgnore>(subtitlePreview);
            var backdrop = B.Get<Image>(subtitlePreview);
            backdrop.sprite = null;
            backdrop.color = UiSlate.TextSecond;
            backdrop.raycastTarget = false;
            var subtitleLayout = B.Get<VerticalLayoutGroup>(subtitlePreview);
            int pad = (int)OptSampleBackdropPad;
            subtitleLayout.padding = new RectOffset(pad, pad, pad, pad);
            subtitleLayout.spacing = 6f;
            subtitleLayout.childAlignment = TextAnchor.MiddleCenter;
            subtitleLayout.childControlWidth = subtitleLayout.childControlHeight = true;
            subtitleLayout.childForceExpandWidth = false;
            subtitleLayout.childForceExpandHeight = false;
            var sampleTransform = subtitlePreview.Find("Sample");
            if (sampleTransform == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SubtitleEntryPrefab);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, subtitlePreview);
                instance.name = "Sample";
                sampleTransform = instance.transform;
            }
            parts.sample = sampleTransform.GetComponent<SpeechBubbleEntryUI>();
            var sampleSo = new SerializedObject(parts.sample);
            sampleSo.FindProperty("_maxTextWidth").floatValue = OptCardW - 2f * OptCardPad - 2f * OptSampleBackdropPad - 36f;
            sampleSo.ApplyModifiedPropertiesWithoutUndo();
            var sampleGroup = sampleTransform.GetComponent<CanvasGroup>();
            if (sampleGroup != null) sampleGroup.alpha = 1f;
            parts.previewLine = J.BodyText(B.Child(subtitlePreview, "Line"), _body, B.Body, UiSlate.Slate, TextAlignmentOptions.Center);
            parts.previewLine.textWrappingMode = TextWrappingModes.Normal;
            parts.previewLine.text = "Subtitles are off.";
            parts.previewLine.gameObject.SetActive(false);
            parts.subtitlePreview = subtitlePreview.gameObject;

            parts.note = J.BodyText(B.Child(card, "Note"), _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            parts.note.fontStyle = FontStyles.Italic;
            parts.note.textWrappingMode = TextWrappingModes.Normal;
            parts.note.text = OptionsCatalog.KeysNote;
            parts.note.gameObject.SetActive(false);

            string[] order = { "Title", "Steps", "Description", "TextPreview", "SubtitlePreview", "Note", "Edge", "Hairline" };
            for (int i = 0; i < order.Length; i++)
            {
                var child = card.Find(order[i]);
                if (child != null) child.SetSiblingIndex(i);
            }
            textPreview.gameObject.SetActive(false);
            parts.card = card;
            return parts;
        }
    }
}
