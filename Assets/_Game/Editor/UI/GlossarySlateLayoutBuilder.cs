using Game.Core;
using Game.Glossary;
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
    /// Builds the Glossary tab in the "Slate &amp; Bone" look (spec-glossary-tab; UX pick 16B, mockup b-compare-5): the slate
    /// column holds the People · Places words on a hairline and the rows under small grey group headings; the framed page
    /// (name, "group · role", the note, APPEARS IN with the quest links) sits on the right over the world, which stays clear.
    /// Creates the row / heading / quest-link prefabs and <c>GlossaryUI.prefab</c>, nests it under <c>UICanvas/Menus</c>,
    /// wires <c>UIScreenManager</c> (<see cref="ScreenTab.Glossary"/>) and rebuilds the hub strip (GLOSSARY becomes a tab).
    /// Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.GlossarySlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class GlossarySlateLayoutBuilder
    {
        private const string Folder = "Assets/_Game/Prefabs/UI/Glossary";
        internal const string GlossaryPrefab = Folder + "/GlossaryUI.prefab";
        private const string RowPrefab = Folder + "/GlossaryRow.prefab";
        private const string HeadingPrefab = Folder + "/GlossaryHeading.prefab";
        private const string LinkPrefab = Folder + "/GlossaryQuestLink.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string JournalPrefab = "Assets/_Game/Prefabs/UI/QuestLog/QuestLogUI.prefab";
        private const string CatalogPath = "Assets/_Game/Data/Glossary/GlossaryCatalog.asset";

        // Layout at 1920×1080 (DESIGN.md → Layout & Spacing; the column matches the Journal's).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float ListX = 56f, ListW = 754f, WordsTop = 122f, WordsH = 32f, ListTop = 160f, ListBottom = 904f;
        private const float WordGap = 26f;
        private const float RowH = 46f, RowTextX = 24f, RowWordW = 220f, HeadingH = 52f, LinkH = 40f;
        private const float PageX = 968f, PageY = 60f, PageW = 880f, PageMaxH = 960f, PageMinH = 240f, PagePad = 44f;
        private const float TitleFont = 40f, Prose = 20f, LabelFont = 18f;
        private const float ProseLineSpacing = 25f, ParagraphSpacing = 22f;

        [MenuItem("Tools/UI/Build Slate Glossary")]
        public static string Build()
        {
            B.EnsureWellSprite();
            var heading = B.EnsureHeadingFont();
            if (heading == null) return "ERROR: heading font asset could not be created";
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (body == null) return $"ERROR: body font {B.BodyFont} not found";
            var catalog = AssetDatabase.LoadAssetAtPath<GlossaryCatalogSO>(CatalogPath);
            if (catalog == null) return $"ERROR: {CatalogPath} not found";
            if (JournalFactChannel() == null)
                return $"ERROR: no _onFactChanged channel on {JournalPrefab} (the tab would never refresh while open)";
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prefabs/UI", "Glossary");

            BuildRowPrefab(heading, body);
            BuildHeadingPrefab(heading);
            BuildLinkPrefab(body);
            BuildGlossaryPrefab(heading, body, catalog);
            string strip = B.BuildTabStrip();
            if (strip != null) return "ERROR: " + strip;
            string canvas = WireCanvas();
            if (canvas != null) return "ERROR: " + canvas;
            AssetDatabase.SaveAssets();
            string scale = UiScaleSetup.Apply(); // text-scale groups and row growth on the new prefabs
            return "Slate glossary built (column, page, strip, UICanvas); scale setup: " + scale.Split('\n')[0];
        }

        // ── Prefabs: row, heading, quest link ───────────────────────────────────

        private static void BuildRowPrefab(TMP_FontAsset heading, TMP_FontAsset body)
        {
            B.EditPrefab(RowPrefab, "GlossaryRow", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(ListW, RowH);
                var layout = B.Get<LayoutElement>(rt);
                layout.preferredHeight = layout.minHeight = RowH;
                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = ClearButton(rt, fill);

                var bar = B.Child(rt, "SelectedBar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                B.Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                // The name sits one level under a cell so text scaling grows and cuts it like a list name.
                var cell = B.Child(rt, "NameCell");
                cell.anchorMin = new Vector2(0f, 0f);
                cell.anchorMax = new Vector2(1f, 1f);
                cell.pivot = new Vector2(0f, 0.5f);
                cell.offsetMin = new Vector2(RowTextX, 0f);
                cell.offsetMax = new Vector2(-(RowWordW + 16f), 0f);
                var nameRt = B.Child(cell, "Name");
                B.Stretch(nameRt, 0f);
                var nameText = J.BodyText(nameRt, body, Prose, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                nameText.text = "Name";
                nameText.overflowMode = TextOverflowModes.Ellipsis;

                var word = B.RightCell(rt, "Word", 16f, RowWordW);
                var wordText = J.HeadingText(word, heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
                wordText.text = "Trader";
                wordText.overflowMode = TextOverflowModes.Ellipsis;

                var ui = B.Get<GlossaryRowUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_nameText", nameText);
                B.Ref(so, "_wordText", wordText);
                B.Ref(so, "_button", button);
                B.Ref(so, "_backgroundImage", fill);
                B.Ref(so, "_selectedBar", bar.gameObject);
                so.FindProperty("_normalColor").colorValue = Color.clear;
                so.FindProperty("_hoverColor").colorValue = UiSlate.Raised;
                so.FindProperty("_selectedColor").colorValue = UiSlate.RowSelected;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>Group heading: small grey capitals over a hairline (DESIGN → Group heading).</summary>
        private static void BuildHeadingPrefab(TMP_FontAsset heading)
        {
            B.EditPrefab(HeadingPrefab, "GlossaryHeading", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(ListW, HeadingH);
                var layout = B.Get<LayoutElement>(rt);
                layout.preferredHeight = layout.minHeight = HeadingH;
                var label = B.Child(rt, "Label");
                label.anchorMin = new Vector2(0f, 0f);
                label.anchorMax = new Vector2(1f, 1f);
                label.offsetMin = new Vector2(14f, 6f);
                label.offsetMax = new Vector2(0f, 0f);
                var text = J.HeadingText(label, heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.BottomLeft);
                text.text = "The Company";
                var line = B.Child(rt, "Hairline");
                line.anchorMin = new Vector2(0f, 0f);
                line.anchorMax = new Vector2(1f, 0f);
                line.pivot = new Vector2(0.5f, 0f);
                line.anchoredPosition = Vector2.zero;
                line.sizeDelta = new Vector2(0f, 1f);
                B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.19f));
            });
        }

        private static void BuildLinkPrefab(TMP_FontAsset body)
        {
            B.EditPrefab(LinkPrefab, "GlossaryQuestLink", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(PageW - 2f * PagePad, LinkH);
                var layout = B.Get<LayoutElement>(rt);
                layout.preferredHeight = layout.minHeight = LinkH;
                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = ClearButton(rt, fill);
                var cell = B.Child(rt, "TitleCell");
                B.Stretch(cell, 0f);
                cell.offsetMin = new Vector2(10f, 0f);
                var title = B.Child(cell, "Title");
                B.Stretch(title, 0f);
                var titleText = J.BodyText(title, body, Prose, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                titleText.text = "Quest title";
                titleText.overflowMode = TextOverflowModes.Ellipsis;

                var ui = B.Get<GlossaryQuestLinkUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_titleText", titleText);
                B.Ref(so, "_button", button);
                B.Ref(so, "_backgroundImage", fill);
                so.FindProperty("_normalColor").colorValue = Color.clear;
                so.FindProperty("_hoverColor").colorValue = UiSlate.Raised;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static Button ClearButton(RectTransform rt, Image fill)
        {
            var button = B.Get<Button>(rt);
            button.transition = Selectable.Transition.None; // the script tints the fill (hover / picked)
            button.targetGraphic = fill;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            return button;
        }

        // ── GlossaryUI.prefab: column + page ────────────────────────────────────

        private static void BuildGlossaryPrefab(TMP_FontAsset heading, TMP_FontAsset body, GlossaryCatalogSO catalog)
        {
            B.EditPrefab(GlossaryPrefab, "GlossaryUI", root =>
            {
                var rootRt = (RectTransform)root.transform;
                rootRt.anchorMin = Vector2.zero;
                rootRt.anchorMax = Vector2.one;
                rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.anchoredPosition = Vector2.zero;
                rootRt.sizeDelta = new Vector2(1920f, 1080f); // Menus is a zero-size rect at the screen centre
                var group = B.Get<UiTextScaleGroup>(rootRt);
                var ui = B.Get<GlossaryUI>(rootRt);

                var column = B.Child(rootRt, "GlossaryColumn");
                var page = B.Child(rootRt, "GlossaryPage");
                column.SetSiblingIndex(0);
                page.SetSiblingIndex(1);
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's
                BuildColumn(column, ui, group, heading, body, catalog);
                BuildPage(page, group, heading, body);

                var so = new SerializedObject(ui);
                B.Ref(so, "_page", page.GetComponent<GlossaryPageUI>());
                B.Ref(so, "_onFactChanged", JournalFactChannel());
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void BuildColumn(RectTransform column, GlossaryUI ui, UiTextScaleGroup group, TMP_FontAsset heading,
            TMP_FontAsset body, GlossaryCatalogSO catalog)
        {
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

            // People · Places: capitals on a hairline, the open one bone over a 3 px bar.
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
            var (people, _) = J.Word(words, "WordPeople", "People", heading);
            var (places, _) = J.Word(words, "WordPlaces", "Places", heading);

            var list = B.Child(column, "List");
            B.TopLeft(list, new Vector2(ListX, ListTop), new Vector2(ListW, ListBottom - ListTop));
            var viewport = B.Child(list, "Viewport");
            B.Stretch(viewport, 0f);
            var viewportImg = B.Get<Image>(viewport);
            viewportImg.sprite = null;
            viewportImg.color = Color.clear; // catches the wheel between rows
            viewportImg.raycastTarget = true;
            B.Get<RectMask2D>(viewport);
            var content = TopContent(viewport);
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
            var emptyText = J.BodyText(empty, body, Prose, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            emptyText.text = GlossaryModel.NoPeopleLine;
            empty.gameObject.SetActive(false);

            var so = new SerializedObject(ui);
            B.Ref(so, "_catalog", catalog);
            B.Ref(so, "_wordPeople", people);
            B.Ref(so, "_wordPlaces", places);
            B.Ref(so, "_contentRoot", content);
            B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<GlossaryRowUI>(RowPrefab));
            B.Ref(so, "_headingPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab));
            B.Ref(so, "_emptyLine", emptyText);
            B.Ref(so, "_textScaleGroup", group);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPage(RectTransform page, UiTextScaleGroup group, TMP_FontAsset heading, TMP_FontAsset body)
        {
            B.TopLeft(page, new Vector2(PageX, PageY), new Vector2(PageW, PageMinH));
            var pageImg = B.Get<Image>(page);
            pageImg.sprite = null;
            pageImg.type = Image.Type.Simple;
            pageImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            pageImg.raycastTarget = true;
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            B.Frame(page, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                          // 2 px
            B.Frame(page, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f)); // 1 px, 6 px out

            // The body scrolls once the page reaches its max height (long notes, large text sizes).
            var bodyRt = B.Child(page, "Body");
            B.Stretch(bodyRt, PagePad);
            var viewport = B.Child(bodyRt, "Viewport");
            B.Stretch(viewport, 0f);
            var viewportImg = B.Get<Image>(viewport);
            viewportImg.sprite = null;
            viewportImg.color = Color.clear;
            viewportImg.raycastTarget = true;
            B.Get<RectMask2D>(viewport);
            var content = TopContent(viewport);
            var scroll = B.Get<ScrollRect>(bodyRt);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var title = J.HeadingText(B.Child(content, "Title"), heading, TitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            title.text = "Name";
            title.textWrappingMode = TextWrappingModes.Normal;
            var pageLine = J.BodyText(B.Child(content, "PageLine"), body, Prose, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            pageLine.text = "Group · role";
            pageLine.textWrappingMode = TextWrappingModes.Normal;
            J.Gap(content, "GapAfterLine", 22f);
            var note = J.BodyText(B.Child(content, "Note"), body, Prose, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.lineSpacing = ProseLineSpacing;
            note.paragraphSpacing = ParagraphSpacing;
            note.text = "The note.";

            // Hairline, APPEARS IN (grey heading capitals), one link per quest.
            var appears = B.Child(content, "AppearsIn");
            var appearsLayout = B.Get<VerticalLayoutGroup>(appears);
            appearsLayout.spacing = 4f;
            appearsLayout.padding = new RectOffset(0, 0, 26, 0);
            appearsLayout.childAlignment = TextAnchor.UpperLeft;
            appearsLayout.childControlWidth = appearsLayout.childControlHeight = true;
            appearsLayout.childForceExpandWidth = true;
            appearsLayout.childForceExpandHeight = false;
            var hair = B.Child(appears, "Hairline");
            B.Flat(hair, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            var hairLayout = B.Get<LayoutElement>(hair);
            hairLayout.minHeight = hairLayout.preferredHeight = 1f;
            J.Gap(appears, "GapAfterHairline", 6f);
            var label = J.HeadingText(B.Child(appears, "Label"), heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            label.text = "Appears in";
            var links = B.Child(appears, "Links");
            var linksLayout = B.Get<VerticalLayoutGroup>(links);
            linksLayout.spacing = 0f;
            linksLayout.childAlignment = TextAnchor.UpperLeft;
            linksLayout.childControlWidth = linksLayout.childControlHeight = true;
            linksLayout.childForceExpandWidth = true;
            linksLayout.childForceExpandHeight = false;
            appears.gameObject.SetActive(false);

            page.gameObject.SetActive(false); // shown when an entry is picked

            var pageUi = B.Get<GlossaryPageUI>(page);
            var so = new SerializedObject(pageUi);
            B.Ref(so, "_page", page.gameObject);
            B.Ref(so, "_titleText", title);
            B.Ref(so, "_lineText", pageLine);
            B.Ref(so, "_noteText", note);
            B.Ref(so, "_appearsBlock", appears.gameObject);
            B.Ref(so, "_questRoot", links);
            B.Ref(so, "_questLinkPrefab", AssetDatabase.LoadAssetAtPath<GlossaryQuestLinkUI>(LinkPrefab));
            B.Ref(so, "_contentRoot", content);
            B.Ref(so, "_textScaleGroup", group);
            B.Ref(so, "_pageRect", page);
            so.FindProperty("_verticalPadding").floatValue = 2f * PagePad;
            so.FindProperty("_minHeight").floatValue = PageMinH;
            so.FindProperty("_maxHeight").floatValue = PageMaxH;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform TopContent(RectTransform viewport)
        {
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
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(content);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        /// <summary>The fact-change channel the Journal listens to (raised by WorldStateManager on every fact write).</summary>
        private static GameEventSO_Fact JournalFactChannel()
        {
            var journal = AssetDatabase.LoadAssetAtPath<GameObject>(JournalPrefab);
            var log = journal != null ? journal.GetComponent<QuestLogUI>() : null;
            return log != null ? new SerializedObject(log).FindProperty("_onFactChanged").objectReferenceValue as GameEventSO_Fact : null;
        }

        // ── UICanvas: the tab root under Menus, UIScreenManager slot 5 ──────────

        private static string WireCanvas()
        {
            string error = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlossaryPrefab);
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var menus = root.transform.Find("Menus");
                var manager = root.GetComponent<UIScreenManager>();
                var tabBar = menus != null ? menus.Find("TabBar") : null;
                var button = tabBar != null ? tabBar.Find("TabButton_Glossary")?.GetComponent<Button>() : null;
                if (menus == null || manager == null || button == null)
                {
                    error = "UICanvas: Menus, UIScreenManager or Menus/TabBar/TabButton_Glossary not found";
                    return;
                }
                var tab = menus.Find("GlossaryUI");
                if (tab == null)
                {
                    tab = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, menus)).transform;
                    tab.name = "GlossaryUI";
                }
                // Before the strip, which draws over the tabs (SetSiblingIndex(i) puts it AT i: moving it to the strip's
                // index when it already stands before the strip would swap them, hence the strip moved last instead).
                tab.SetSiblingIndex(tabBar.GetSiblingIndex());
                tabBar.SetAsLastSibling();
                tab.gameObject.SetActive(false);
                var ui = tab.GetComponent<GlossaryUI>();
                if (ui == null)
                {
                    error = "UICanvas/Menus/GlossaryUI has no GlossaryUI component (delete it and run again)";
                    return;
                }

                var so = new SerializedObject(manager);
                int slot = (int)ScreenTab.Glossary;
                var roots = so.FindProperty("_tabPanelRoots");
                var buttons = so.FindProperty("_tabButtons");
                if (roots.arraySize <= slot) roots.arraySize = slot + 1;
                if (buttons.arraySize <= slot) buttons.arraySize = slot + 1;
                roots.GetArrayElementAtIndex(slot).objectReferenceValue = tab.gameObject;
                buttons.GetArrayElementAtIndex(slot).objectReferenceValue = button;
                so.ApplyModifiedPropertiesWithoutUndo();

                var uiSo = new SerializedObject(ui);
                B.Ref(uiSo, "_screenManager", manager);
                uiSo.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }
    }
}
