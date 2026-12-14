using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the Journal tab in the "Slate &amp; Bone" look (spec-journal-tab-and-seven-tab-hub; UX picks 14A, 15A, 17C):
    /// the slate column holds the In progress · Done · Failed words on a hairline and the quest rows; the framed diary page
    /// (title, "giver · state", paragraphs, hairline, NEXT and the lead) sits on the right over the world, which stays clear
    /// (no scrim). The <c>QuestListPanel</c> / <c>QuestInfoPanel</c> objects keep their components and become the column and
    /// the page. Also rebuilds the hub strip (seven words). Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.JournalSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class JournalSlateLayoutBuilder
    {
        private const string JournalPrefab = "Assets/_Game/Prefabs/UI/QuestLog/QuestLogUI.prefab";
        private const string RowPrefab = "Assets/_Game/Prefabs/UI/QuestLog/QuestLogButton.prefab";

        // Layout at 1920×1080 (DESIGN.md → Layout & Spacing; the column matches the Inventory tab's).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float ListX = 56f, ListW = 754f, WordsTop = 122f, WordsH = 32f, ListTop = 160f, ListBottom = 904f;
        private const float WordGap = 26f, WordFont = 20f;
        private const float RowH = 46f, RowTextX = 24f, NewMarkW = 130f;
        private const float PageX = 968f, PageY = 60f, PageW = 880f, PageH = 960f, PagePad = 44f;
        private const float TitleFont = 40f, Prose = 20f, LabelFont = 18f;
        private const float ProseLineSpacing = 25f;   // TMP em/100 over the face's own line: about 1.5 line height
        private const float ParagraphSpacing = 22f;

        [MenuItem("Tools/UI/Build Slate Journal")]
        public static string Build()
        {
            B.EnsureWellSprite();
            var heading = B.EnsureHeadingFont();
            if (heading == null) return "ERROR: heading font asset could not be created";
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (body == null) return $"ERROR: body font {B.BodyFont} not found";

            string error = BuildRowPrefab(heading, body) ?? BuildJournalPrefab(heading, body);
            if (error != null) return "ERROR: " + error;
            string strip = B.BuildTabStrip();
            if (strip != null) return "ERROR: " + strip;
            AssetDatabase.SaveAssets();
            return "Slate journal built (column, page, seven-word strip)";
        }

        // ── QuestLogButton.prefab: one quest row ──────────────────────────────────

        /// <returns>Null, or what is missing in the row prefab (nothing is changed then).</returns>
        private static string BuildRowPrefab(TMP_FontAsset heading, TMP_FontAsset body)
        {
            string error = null;
            B.EditPrefab(RowPrefab, null, root =>
            {
                var rowUi = root.GetComponent<QuestButtonUI>();
                if (rowUi == null) { error = "QuestLogButton.prefab: QuestButtonUI not found"; return; }
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(ListW, RowH);
                var layout = B.Get<LayoutElement>(rt);
                layout.preferredHeight = layout.minHeight = RowH;

                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = B.Get<Button>(rt);
                button.transition = Selectable.Transition.None; // QuestButtonUI tints the fill (hover / picked)
                button.targetGraphic = fill;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;

                var bar = B.Child(rt, "SelectedBar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                B.Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                // Title cell from the bar to the NEW ENTRY mark. The title sits one level down so text scaling treats it as
                // a list name (grow and cut), not as a button label (shrink to fit): its parent must not be the Button.
                var cell = B.Child(rt, "TitleCell");
                cell.anchorMin = new Vector2(0f, 0f);
                cell.anchorMax = new Vector2(1f, 1f);
                cell.pivot = new Vector2(0f, 0.5f);
                cell.offsetMin = new Vector2(RowTextX, 0f);
                cell.offsetMax = new Vector2(-(NewMarkW + 16f), 0f);
                var title = (RectTransform)(cell.Find("Title") ?? rt.Find("ButtonText") ?? rt.Find("Title") ?? B.Child(cell, "Title"));
                title.name = "Title";
                title.SetParent(cell, false);
                B.Stretch(title, 0f);
                var titleText = BodyText(title, body, Prose, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                titleText.text = "Quest title";
                titleText.overflowMode = TextOverflowModes.Ellipsis;

                var mark = B.RightCell(rt, "NewEntry", 16f, NewMarkW);
                var markText = HeadingText(mark, heading, LabelFont, UiSlate.Torch, TextAlignmentOptions.MidlineRight);
                markText.text = "New entry";
                mark.gameObject.SetActive(false);

                var so = new SerializedObject(rowUi);
                B.Ref(so, "_titleText", titleText);
                B.Ref(so, "_button", button);
                B.Ref(so, "_backgroundImage", fill);
                B.Ref(so, "_selectedBar", bar.gameObject);
                B.Ref(so, "_newEntryMark", mark.gameObject);
                so.FindProperty("_normalColor").colorValue = Color.clear;
                so.FindProperty("_hoverColor").colorValue = UiSlate.Raised;
                so.FindProperty("_selectedColor").colorValue = UiSlate.RowSelected;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }

        // ── QuestLogUI.prefab: column + page ──────────────────────────────────────

        private static string BuildJournalPrefab(TMP_FontAsset heading, TMP_FontAsset body)
        {
            string error = null;
            B.EditPrefab(JournalPrefab, null, root =>
            {
                var rootRt = (RectTransform)root.transform;
                var listUi = root.GetComponentInChildren<QuestListPanelUI>(true);
                var pageUi = root.GetComponentInChildren<QuestInfoPanelUI>(true);
                var logUi = root.GetComponent<QuestLogUI>();
                if (listUi == null || pageUi == null || logUi == null)
                {
                    error = "QuestLogUI.prefab: QuestLogUI, QuestListPanelUI or QuestInfoPanelUI not found";
                    return;
                }
                BuildColumn((RectTransform)listUi.transform, listUi, heading, body);
                BuildPage((RectTransform)pageUi.transform, pageUi, heading, body);
                listUi.transform.SetSiblingIndex(0);
                pageUi.transform.SetSiblingIndex(1);
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's

                var so = new SerializedObject(logUi);
                B.Ref(so, "_listPanel", listUi);
                B.Ref(so, "_infoPanel", pageUi);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }

        private static void BuildColumn(RectTransform column, QuestListPanelUI listUi, TMP_FontAsset heading, TMP_FontAsset body)
        {
            column.name = "QuestListPanel";
            foreach (string old in new[] { "TabBar", "QuestListScrollView" }) // the pre-Slate tabs and list
                Destroy(column, old);

            B.TopLeft(column, new Vector2(ColumnX, 0f), new Vector2(ColumnW, 1080f));
            var columnImg = B.Get<Image>(column);
            columnImg.sprite = null;
            columnImg.type = Image.Type.Simple;
            columnImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.92f);
            columnImg.raycastTarget = true;
            B.VLine(column, "EdgeL", 0f, 2f, UiSlate.Bone);
            B.VLine(column, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);
            B.VLine(column, "HairL", 7f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            B.VLine(column, "HairR", ColumnW - 8f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

            // In progress (n) · Done (n) · Failed (n): capitals on a hairline, the open one bone over a 3 px bar (15A).
            var words = B.Child(column, "Words");
            B.TopLeft(words, new Vector2(ListX, WordsTop), new Vector2(ListW, WordsH));
            var hlg = B.Get<HorizontalLayoutGroup>(words);
            hlg.spacing = WordGap;
            hlg.padding = new RectOffset(8, 0, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            var line = B.Child(column, "WordsLine");
            B.TopLeft(line, new Vector2(ListX, WordsTop + WordsH), new Vector2(ListW, 1f));
            B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));

            var (started, startedLabel) = Word(words, "WordStarted", "In progress (0)", heading);
            var (completed, completedLabel) = Word(words, "WordCompleted", "Done (0)", heading);
            var (failed, failedLabel) = Word(words, "WordFailed", "Failed (0)", heading);

            // Scrolling list of quest rows.
            var list = B.Child(column, "List");
            B.TopLeft(list, new Vector2(ListX, ListTop), new Vector2(ListW, ListBottom - ListTop));
            var viewport = B.Child(list, "Viewport");
            B.Stretch(viewport, 0f);
            var viewportImg = B.Get<Image>(viewport);
            viewportImg.sprite = null;
            viewportImg.color = Color.clear; // catches the wheel between rows
            viewportImg.raycastTarget = true;
            B.Get<RectMask2D>(viewport);
            var content = B.Child(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var vlg = B.Get<VerticalLayoutGroup>(content);
            vlg.spacing = 0f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(content);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = B.Get<ScrollRect>(list);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            // Outside the content: the list destroys every content child on refresh.
            var empty = B.Child(column, "EmptyLine");
            B.TopLeft(empty, new Vector2(ListX + RowTextX, ListTop + 10f), new Vector2(ListW - RowTextX, 30f));
            var emptyText = BodyText(empty, body, Prose, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            emptyText.text = "I have not written anything yet.";
            empty.gameObject.SetActive(false);

            var so = new SerializedObject(listUi);
            B.Ref(so, "_contentRoot", content);
            B.Ref(so, "_questButtonPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefab));
            B.Ref(so, "_emptyLine", empty.gameObject);
            B.Ref(so, "_tabStarted", started);
            B.Ref(so, "_tabCompleted", completed);
            B.Ref(so, "_tabFailed", failed);
            B.Ref(so, "_tabStartedLabel", startedLabel);
            B.Ref(so, "_tabCompletedLabel", completedLabel);
            B.Ref(so, "_tabFailedLabel", failedLabel);
            so.FindProperty("_startedLabel").stringValue = "In progress";
            so.FindProperty("_completedLabel").stringValue = "Done";
            so.FindProperty("_failedLabel").stringValue = "Failed";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>One sub-word: a clear button sized by its label (tinted grey / bone on hover / bone when open) + ActiveBar.</summary>
        internal static (Button, TMP_Text) Word(RectTransform parent, string name, string label, TMP_FontAsset heading)
        {
            var rt = B.Child(parent, name);
            var image = B.Get<Image>(rt);
            image.sprite = null;
            image.color = Color.clear; // the click target
            image.raycastTarget = true;
            var fitter = B.Get<HorizontalLayoutGroup>(rt); // width follows the label
            fitter.childControlWidth = fitter.childControlHeight = true;
            fitter.childForceExpandWidth = false; // true would report a flexible width and stretch the word
            fitter.childForceExpandHeight = true;
            fitter.padding = new RectOffset(0, 0, 0, 0);

            var labelRt = B.Child(rt, "Label");
            var text = HeadingText(labelRt, heading, WordFont, Color.white, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.overflowMode = TextOverflowModes.Overflow;

            var button = B.Get<Button>(rt);
            button.targetGraphic = text;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.TextSecond;
            colors.highlightedColor = UiSlate.Bone;
            colors.pressedColor = UiSlate.Bone;
            colors.selectedColor = UiSlate.TextSecond;
            colors.disabledColor = UiSlate.Bone; // the open word is the non-interactable one
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            var bar = B.Child(rt, "ActiveBar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 3f);
            B.Flat(bar, UiSlate.Bone);
            bar.gameObject.SetActive(false);
            return (button, text);
        }

        private static void BuildPage(RectTransform page, QuestInfoPanelUI pageUi, TMP_FontAsset heading, TMP_FontAsset body)
        {
            page.name = "QuestInfoPanel";
            foreach (string old in new[] { "EmptyState", "Header", "ContentScrollView" }) // the pre-Slate panel
                Destroy(page, old);
            var oldLayout = page.GetComponent<VerticalLayoutGroup>();
            if (oldLayout != null) Object.DestroyImmediate(oldLayout);

            B.TopLeft(page, new Vector2(PageX, PageY), new Vector2(PageW, PageH));
            var pageImg = B.Get<Image>(page);
            pageImg.sprite = null;
            pageImg.type = Image.Type.Simple;
            pageImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            pageImg.raycastTarget = true;
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            B.Frame(page, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                          // 2 px
            B.Frame(page, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f)); // 1 px, 6 px out

            // The whole page body scrolls (long quests, large text sizes).
            var bodyRt = B.Child(page, "Body");
            B.Stretch(bodyRt, PagePad);
            var viewport = B.Child(bodyRt, "Viewport");
            B.Stretch(viewport, 0f);
            var viewportImg = B.Get<Image>(viewport);
            viewportImg.sprite = null;
            viewportImg.color = Color.clear;
            viewportImg.raycastTarget = true;
            B.Get<RectMask2D>(viewport);
            var content = B.Child(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var vlg = B.Get<VerticalLayoutGroup>(content);
            vlg.spacing = 0f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(content);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = B.Get<ScrollRect>(bodyRt);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var title = HeadingText(B.Child(content, "Title"), heading, TitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            title.text = "Quest title";
            title.textWrappingMode = TextWrappingModes.Normal;
            var stateLine = BodyText(B.Child(content, "StateLine"), body, Prose, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            stateLine.text = "Giver · in progress";
            Gap(content, "GapAfterState", 22f);
            var paragraphs = BodyText(B.Child(content, "Paragraphs"), body, Prose, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            paragraphs.textWrappingMode = TextWrappingModes.Normal;
            paragraphs.lineSpacing = ProseLineSpacing;
            paragraphs.paragraphSpacing = ParagraphSpacing;
            paragraphs.text = "The first entry.\nThe next entry.";

            // Hairline, NEXT (torch), the open step's lead in italics.
            var next = B.Child(content, "Next");
            var nextLayout = B.Get<VerticalLayoutGroup>(next);
            nextLayout.spacing = 8f;
            nextLayout.padding = new RectOffset(0, 0, 26, 0);
            nextLayout.childAlignment = TextAnchor.UpperLeft;
            nextLayout.childControlWidth = nextLayout.childControlHeight = true;
            nextLayout.childForceExpandWidth = true;
            nextLayout.childForceExpandHeight = false;
            var hair = B.Child(next, "Hairline");
            B.Flat(hair, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            var hairLayout = B.Get<LayoutElement>(hair);
            hairLayout.minHeight = hairLayout.preferredHeight = 1f;
            Gap(next, "GapAfterHairline", 6f);
            var label = HeadingText(B.Child(next, "Label"), heading, LabelFont, UiSlate.Torch, TextAlignmentOptions.TopLeft);
            label.text = "Next";
            var lead = BodyText(B.Child(next, "Lead"), body, Prose, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            lead.fontStyle = FontStyles.Italic;
            lead.textWrappingMode = TextWrappingModes.Normal;
            lead.lineSpacing = ProseLineSpacing;
            lead.text = "The open step's lead.";

            page.gameObject.SetActive(false); // shown when a quest is picked

            var so = new SerializedObject(pageUi);
            B.Ref(so, "_page", page.gameObject);
            B.Ref(so, "_titleText", title);
            B.Ref(so, "_stateLineText", stateLine);
            B.Ref(so, "_paragraphsText", paragraphs);
            B.Ref(so, "_nextBlock", next.gameObject);
            B.Ref(so, "_nextLeadText", lead);
            B.Ref(so, "_contentRoot", content);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        private static void Destroy(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        internal static void Gap(RectTransform parent, string name, float height)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = height;
        }

        internal static TMP_Text BodyText(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.fontStyle = FontStyles.Normal;
            text.characterSpacing = 0f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        internal static TMP_Text HeadingText(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 6f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
