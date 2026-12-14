using Game.Core;
using Game.Progression;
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
    /// Builds the Stats, Skills and Factions tabs in the "Slate &amp; Bone" look (spec-stats-skills-factions-slate-and-bone;
    /// UX picks 18B, 19A, 20B, mockup b-compare-6): the Inventory's slate column with 46 px rows under 52 px grey group
    /// headings; Stats and Skills get the framed card that follows the picked row (x 944, 430 wide, a
    /// <see cref="DetailCardFollowerUI"/> on the tab root), Factions gets the 880 px page. The existing tab roots are edited
    /// in place (<c>CharacterStatsUI.prefab</c>, <c>SkillsUI.prefab</c>, <c>UICanvas/Menus/FactionScreenUI</c>) so the
    /// Player.prefab overrides on their root components survive. Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.HubTabsSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class HubTabsSlateLayoutBuilder
    {
        private const string StatsPrefab = "Assets/_Game/Prefabs/UI/Stats/CharacterStatsUI.prefab";
        private const string SkillsPrefab = "Assets/_Game/Prefabs/UI/Skills/SkillsUI.prefab";
        private const string StatsRowPrefab = "Assets/_Game/Prefabs/UI/Stats/StatsRow.prefab";
        private const string SkillRowPrefab = "Assets/_Game/Prefabs/UI/Skills/SkillRow.prefab";
        private const string FactionRowPrefab = "Assets/_Game/Prefabs/UI/Factions/FactionRow.prefab";
        private const string HeadingPrefab = "Assets/_Game/Prefabs/UI/Glossary/GlossaryHeading.prefab"; // shared group heading
        private const string StatRowPrefab = "Assets/_Game/Prefabs/UI/Items/ItemStatRow.prefab";       // card label / value line
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string SkillCatalogPath = "Assets/_Game/Data/Skills/SkillCatalog.asset";

        // Layout at 1920×1080 (DESIGN.md → Layout & Spacing; the column matches the Inventory's and the Journal's).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float ListX = 56f, ListW = 754f, ListTop = 122f, ListBottom = 1040f, SkillsListBottom = 904f;
        private const float FooterTop = 914f;
        private const float RowH = 46f, RowTextX = 24f, ValueW = 260f, WordW = 240f, WellSize = 42f;
        private const float CardX = 944f, CardW = 430f, CardMaxW = 600f, CardPad = 20f;
        private const float PageX = 968f, PageY = 60f, PageW = 880f, PageMaxH = 960f, PageMinH = 240f, PagePad = 44f;
        private const float RowFont = 20f, LabelFont = 18f, CardTitleFont = 28f, PageTitleFont = 40f, Prose = 20f;
        private const float ProseLineSpacing = 25f;

        [MenuItem("Tools/UI/Build Slate Stats Skills Factions")]
        public static string Build()
        {
            B.EnsureWellSprite();
            var heading = B.EnsureHeadingFont();
            if (heading == null) return "ERROR: heading font asset could not be created";
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (body == null) return $"ERROR: body font {B.BodyFont} not found";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab) == null)
                return $"ERROR: {HeadingPrefab} not found (run Tools/UI/Build Slate Glossary first)";
            if (AssetDatabase.LoadAssetAtPath<ItemStatRowUI>(StatRowPrefab) == null) return $"ERROR: {StatRowPrefab} not found";
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalogSO>(SkillCatalogPath);
            if (catalog == null) return $"ERROR: {SkillCatalogPath} not found";
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Prefabs/UI/Factions"))
                AssetDatabase.CreateFolder("Assets/_Game/Prefabs/UI", "Factions");

            BuildRowPrefab(StatsRowPrefab, "StatsRow", heading, body, valueIsWord: false, well: false);
            BuildRowPrefab(SkillRowPrefab, "SkillRow", heading, body, valueIsWord: true, well: false);
            BuildRowPrefab(FactionRowPrefab, "FactionRow", heading, body, valueIsWord: true, well: true);

            var lpChannel = StatsChannel("_onLPChanged");
            BuildStatsPrefab(heading, body, catalog);
            BuildSkillsPrefab(heading, body, lpChannel);
            string canvas = BuildFactionsInCanvas(heading, body);
            if (canvas != null) return "ERROR: " + canvas;
            AssetDatabase.SaveAssets();
            string scale = UiScaleSetup.Apply(); // text-scale groups and row growth on the new prefabs
            return "Slate Stats / Skills / Factions built; scale setup: " + (scale ?? "(no report)").Split('\n')[0];
        }

        // ── Rows ────────────────────────────────────────────────────────────────

        /// <summary>
        /// A <see cref="HubListRowUI"/> row: optional 42 px emblem well, the name (cut, never shrunk) and on the right a
        /// value (body 20) or a word (heading 18 capitals).
        /// </summary>
        private static void BuildRowPrefab(string path, string name, TMP_FontAsset heading, TMP_FontAsset body, bool valueIsWord, bool well)
        {
            B.EditPrefab(path, name, root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(ListW, RowH);
                var layout = B.Get<LayoutElement>(rt);
                layout.preferredHeight = layout.minHeight = RowH;
                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = B.Get<Button>(rt);
                button.transition = Selectable.Transition.None; // the script tints the fill (hover / picked)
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

                float nameX = RowTextX;
                Image icon = null;
                if (well)
                {
                    var wellRt = B.Cell(rt, "IconWell", 16f, WellSize);
                    wellRt.anchorMin = wellRt.anchorMax = new Vector2(0f, 0.5f);
                    wellRt.sizeDelta = new Vector2(WellSize, WellSize);
                    var wellImg = B.Get<Image>(wellRt);
                    wellImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
                    wellImg.type = Image.Type.Sliced;
                    wellImg.pixelsPerUnitMultiplier = 1.33f; // 1.5 px edge
                    wellImg.color = UiSlate.WithAlpha(UiSlate.Bone, 0.55f);
                    wellImg.raycastTarget = false;
                    var iconRt = B.Child(wellRt, "Icon");
                    B.Stretch(iconRt, 5f);
                    icon = B.Get<Image>(iconRt);
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    icon.color = Color.white;
                    nameX = 16f + WellSize + 14f;
                }

                float rightW = valueIsWord ? WordW : ValueW;
                // The name sits one level under a cell so text scaling grows and cuts it like a list name.
                var cell = B.Child(rt, "NameCell");
                cell.anchorMin = new Vector2(0f, 0f);
                cell.anchorMax = new Vector2(1f, 1f);
                cell.pivot = new Vector2(0f, 0.5f);
                cell.offsetMin = new Vector2(nameX, 0f);
                cell.offsetMax = new Vector2(-(rightW + 16f), 0f);
                var nameRt = B.Child(cell, "Name");
                B.Stretch(nameRt, 0f);
                var nameText = J.BodyText(nameRt, body, RowFont, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                nameText.text = "Name";
                nameText.overflowMode = TextOverflowModes.Ellipsis;

                var valueCell = B.RightCell(rt, "Value", 16f, rightW);
                var valueText = valueIsWord
                    ? J.HeadingText(valueCell, heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.MidlineRight)
                    : J.BodyText(valueCell, body, RowFont, UiSlate.Bone, TextAlignmentOptions.MidlineRight);
                valueText.text = valueIsWord ? "Learned" : "24";
                valueText.overflowMode = TextOverflowModes.Ellipsis;

                var ui = B.Get<HubListRowUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_nameText", nameText);
                B.Ref(so, "_valueText", valueText);
                B.Ref(so, "_button", button);
                B.Ref(so, "_backgroundImage", fill);
                B.Ref(so, "_selectedBar", bar.gameObject);
                B.Ref(so, "_icon", icon);
                so.FindProperty("_normalColor").colorValue = Color.clear;
                so.FindProperty("_hoverColor").colorValue = UiSlate.Raised;
                so.FindProperty("_selectedColor").colorValue = UiSlate.RowSelected;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Stats (18B) ─────────────────────────────────────────────────────────

        private static void BuildStatsPrefab(TMP_FontAsset heading, TMP_FontAsset body, SkillCatalogSO catalog)
        {
            B.EditPrefab(StatsPrefab, null, root =>
            {
                var rootRt = PrepareRoot(root, "Panel_BG");
                var group = B.Get<UiTextScaleGroup>(rootRt);
                var (column, viewport, content) = BuildColumn(rootRt, "StatsColumn", ListBottom);
                var (card, hubCard) = BuildCard(rootRt, heading, body);
                var follower = Follower(rootRt, card, hubCard);
                column.SetSiblingIndex(0);
                card.SetAsLastSibling();
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's

                var ui = root.GetComponent<CharacterStatsUI>();
                var so = new SerializedObject(ui);
                B.Ref(so, "_contentRoot", content);
                B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<HubListRowUI>(StatsRowPrefab));
                B.Ref(so, "_headingPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab));
                B.Ref(so, "_listViewport", viewport);
                B.Ref(so, "_card", hubCard);
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_textScaleGroup", group);
                B.Ref(so, "_skillCatalog", catalog);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Skills (19A) ────────────────────────────────────────────────────────

        private static void BuildSkillsPrefab(TMP_FontAsset heading, TMP_FontAsset body, GameEventSO_Int lpChannel)
        {
            B.EditPrefab(SkillsPrefab, null, root =>
            {
                var rootRt = PrepareRoot(root, "Panel_BG");
                var group = B.Get<UiTextScaleGroup>(rootRt);
                var (column, viewport, content) = BuildColumn(rootRt, "SkillsColumn", SkillsListBottom);

                // Learning points under the list, where gold sits in the Inventory.
                var label = B.Child(column, "LearningPointsLabel");
                B.TopLeft(label, new Vector2(ListX + 8f, FooterTop), new Vector2(150f, 26f));
                J.BodyText(label, body, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft).text =
                    SkillDetailFormatter.LP_FOOTER;
                var value = B.Child(column, "LearningPointsValue");
                B.TopLeft(value, new Vector2(ListX + 8f + 150f, FooterTop), new Vector2(200f, 26f));
                var valueText = J.BodyText(value, body, LabelFont, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                valueText.fontStyle = FontStyles.Bold;
                valueText.text = "0";

                var (card, hubCard) = BuildCard(rootRt, heading, body);
                var follower = Follower(rootRt, card, hubCard);
                column.SetSiblingIndex(0);
                card.SetAsLastSibling();
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's

                var ui = root.GetComponent<SkillsUI>();
                var so = new SerializedObject(ui);
                B.Ref(so, "_contentRoot", content);
                B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<HubListRowUI>(SkillRowPrefab));
                B.Ref(so, "_headingPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab));
                B.Ref(so, "_listViewport", viewport);
                B.Ref(so, "_learningPointsText", valueText);
                B.Ref(so, "_card", hubCard);
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_textScaleGroup", group);
                if (lpChannel != null) B.Ref(so, "_onLPChanged", lpChannel);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Factions (20B), inline in UICanvas ──────────────────────────────────

        private static string BuildFactionsInCanvas(TMP_FontAsset heading, TMP_FontAsset body)
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var menus = root.transform.Find("Menus");
                var tab = menus != null ? menus.Find("FactionScreenUI") : null;
                var ui = tab != null ? tab.GetComponent<FactionScreenUI>() : null;
                var manager = root.GetComponent<UIScreenManager>();
                if (ui == null || manager == null)
                {
                    error = "UICanvas: UIScreenManager or Menus/FactionScreenUI (FactionScreenUI) not found";
                    return;
                }
                var rootRt = PrepareRoot(tab.gameObject, "FactionListPanel", "FactionInfoPanel");
                var group = B.Get<UiTextScaleGroup>(rootRt); // owns the page texts and their clones
                var (column, _, content) = BuildColumn(rootRt, "FactionsColumn", ListBottom);
                var page = BuildPage(rootRt, group, heading, body);
                column.SetSiblingIndex(0);
                page.transform.SetAsLastSibling();
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's

                var so = new SerializedObject(ui);
                B.Ref(so, "_listRoot", content);
                B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<HubListRowUI>(FactionRowPrefab));
                B.Ref(so, "_page", page);
                B.Ref(so, "_textScaleGroup", group);
                so.ApplyModifiedPropertiesWithoutUndo();

                // The nested Stats / Skills roots: full screen on the instance too (it kept the old centred 100 × 100 rect),
                // and the pre-Slate rank-line section that was added on the instance goes.
                var stats = menus.Find("CharacterStatsUI")?.GetComponent<CharacterStatsUI>();
                var skills = menus.Find("SkillsUI");
                if (stats == null || skills == null) { error = "UICanvas: Menus/CharacterStatsUI or Menus/SkillsUI not found"; return; }
                PrepareRoot(stats.gameObject, "Section_Factions");
                PrepareRoot(skills.gameObject);
                // Overrides on objects the Slate rebuild deleted from the nested prefabs (runtime ignores them; noise).
                PrefabUtility.RemoveUnusedOverrides(new[] { stats.gameObject, skills.gameObject }, InteractionMode.AutomatedAction);

                // The Stats tab's rank rows open this tab.
                var statsSo = new SerializedObject(stats);
                B.Ref(statsSo, "_screenManager", manager);
                statsSo.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }

        private static FactionPageUI BuildPage(RectTransform root, UiTextScaleGroup group, TMP_FontAsset heading, TMP_FontAsset body)
        {
            var page = B.Child(root, "FactionPage");
            B.TopLeft(page, new Vector2(PageX, PageY), new Vector2(PageW, PageMinH));
            var pageImg = B.Get<Image>(page);
            pageImg.sprite = null;
            pageImg.type = Image.Type.Simple;
            pageImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            pageImg.raycastTarget = true;
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            B.Frame(page, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                          // 2 px
            B.Frame(page, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f)); // 1 px, 6 px out

            // The body scrolls once the page reaches its max height (a long lore list, large text sizes).
            var bodyRt = B.Child(page, "Body");
            B.Stretch(bodyRt, PagePad);
            var (viewport, content) = ScrollArea(bodyRt);

            var title = J.HeadingText(B.Child(content, "Title"), heading, PageTitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            title.text = "Faction";
            title.textWrappingMode = TextWrappingModes.Normal;
            var standing = J.HeadingText(B.Child(content, "Standing"), heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            standing.text = "Neutral";
            J.Gap(content, "GapAfterStanding", 14f);

            var blocks = B.Child(content, "Blocks");
            var blocksLayout = B.Get<VerticalLayoutGroup>(blocks);
            blocksLayout.spacing = 8f;
            blocksLayout.childAlignment = TextAnchor.UpperLeft;
            blocksLayout.childControlWidth = blocksLayout.childControlHeight = true;
            blocksLayout.childForceExpandWidth = true;
            blocksLayout.childForceExpandHeight = false;
            var headingTemplate = J.HeadingText(B.Child(blocks, "HeadingTemplate"), heading, LabelFont, UiSlate.TextSecond,
                TextAlignmentOptions.TopLeft);
            headingTemplate.text = "Lore title";
            headingTemplate.margin = new Vector4(0f, 14f, 0f, 0f); // air above each headed paragraph
            headingTemplate.gameObject.SetActive(false);
            var paragraphTemplate = J.BodyText(B.Child(blocks, "ParagraphTemplate"), body, Prose, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            paragraphTemplate.textWrappingMode = TextWrappingModes.Normal;
            paragraphTemplate.lineSpacing = ProseLineSpacing;
            paragraphTemplate.text = "Paragraph.";
            paragraphTemplate.gameObject.SetActive(false);

            page.gameObject.SetActive(false); // shown when a faction is picked

            var pageUi = B.Get<FactionPageUI>(page);
            var so = new SerializedObject(pageUi);
            B.Ref(so, "_page", page.gameObject);
            B.Ref(so, "_titleText", title);
            B.Ref(so, "_standingText", standing);
            B.Ref(so, "_blocksRoot", blocks);
            B.Ref(so, "_headingTemplate", headingTemplate);
            B.Ref(so, "_paragraphTemplate", paragraphTemplate);
            B.Ref(so, "_contentRoot", content);
            B.Ref(so, "_textScaleGroup", group);
            B.Ref(so, "_pageRect", page);
            so.FindProperty("_verticalPadding").floatValue = 2f * PagePad;
            so.FindProperty("_minHeight").floatValue = PageMinH;
            so.FindProperty("_maxHeight").floatValue = PageMaxH;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pageUi;
        }

        // ── Shared pieces ───────────────────────────────────────────────────────

        /// <summary>Full-screen tab root (Menus is a zero-size rect at the centre); removes the pre-Slate children named.</summary>
        private static RectTransform PrepareRoot(GameObject root, params string[] oldChildren)
        {
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.sizeDelta = new Vector2(1920f, 1080f);
            foreach (string name in oldChildren)
            {
                var old = rootRt.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            return rootRt;
        }

        /// <summary>The slate column (x 70, 850 wide, bone edges) with a scrolling list from y 122.</summary>
        private static (RectTransform column, RectTransform viewport, RectTransform content) BuildColumn(RectTransform root,
            string name, float listBottom)
        {
            var column = B.Child(root, name);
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

            var list = B.Child(column, "List");
            B.TopLeft(list, new Vector2(ListX, ListTop), new Vector2(ListW, listBottom - ListTop));
            var (viewport, content) = ScrollArea(list);
            return (column, viewport, content);
        }

        /// <summary>A vertical, clamped scroll view filling <paramref name="host"/>: Viewport (masked) / Content (top-anchored).</summary>
        private static (RectTransform viewport, RectTransform content) ScrollArea(RectTransform host)
        {
            var viewport = B.Child(host, "Viewport");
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
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(content);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = B.Get<ScrollRect>(host);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return (viewport, content);
        }

        /// <summary>
        /// The framed card (DESIGN framed-card): slate, 2 px bone edge + hairline 6 px out, 430 wide (widens with the text
        /// size up to 600), its height from its content. Body: title, sub line, italic, body, lines, then the closing section.
        /// </summary>
        private static (RectTransform card, HubCardUI ui) BuildCard(RectTransform root, TMP_FontAsset heading, TMP_FontAsset body)
        {
            var card = B.Child(root, "DetailCard");
            B.TopLeft(card, new Vector2(CardX, ListTop), new Vector2(CardW, 300f));
            var cardImg = B.Get<Image>(card);
            cardImg.sprite = null;
            cardImg.color = UiSlate.Slate;
            cardImg.raycastTarget = true;
            var cardLayout = B.Get<VerticalLayoutGroup>(card);
            cardLayout.padding = new RectOffset(0, 0, 0, 0);
            cardLayout.childControlWidth = cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;
            var cardFitter = B.Get<ContentSizeFitter>(card);
            cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            B.SetCardMaxWidth(card, CardMaxW);
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            B.Frame(card, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                             // 2 px
            B.Frame(card, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));    // 1 px, 6 px out

            var bodyRt = B.Child(card, "Body");
            var bodyLayout = B.Get<VerticalLayoutGroup>(bodyRt);
            int pad = Mathf.RoundToInt(CardPad);
            bodyLayout.padding = new RectOffset(pad, pad, pad, pad);
            bodyLayout.spacing = 8f;
            bodyLayout.childAlignment = TextAnchor.UpperLeft;
            bodyLayout.childControlWidth = bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = false;

            var title = J.HeadingText(B.Child(bodyRt, "Title"), heading, CardTitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            title.text = "Title";
            title.textWrappingMode = TextWrappingModes.Normal;
            var subLine = Wrapped(J.BodyText(B.Child(bodyRt, "SubLine"), body, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft));
            subLine.text = "Line · 10 LP";
            var italic = Wrapped(J.BodyText(B.Child(bodyRt, "Italic"), body, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft));
            italic.fontStyle = FontStyles.Italic;
            italic.text = "What it is.";
            var text = Wrapped(J.BodyText(B.Child(bodyRt, "Text"), body, LabelFont, UiSlate.Bone, TextAlignmentOptions.TopLeft));
            text.text = "What it does.";
            var lines = Stack(B.Child(bodyRt, "Lines"), 0f);

            var section = Stack(B.Child(bodyRt, "Section"), 4f);
            section.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 6, 0);
            var hair = B.Child(section, "Hairline");
            B.Flat(hair, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            var hairLayout = B.Get<LayoutElement>(hair);
            hairLayout.minHeight = hairLayout.preferredHeight = 1f;
            J.Gap(section, "GapAfterHairline", 4f);
            var sectionHeading = J.HeadingText(B.Child(section, "Heading"), heading, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            sectionHeading.text = "Needs";
            var sectionLines = Stack(B.Child(section, "Lines"), 0f);
            var empty = Wrapped(J.BodyText(B.Child(section, "Empty"), body, LabelFont, UiSlate.TextSecond, TextAlignmentOptions.TopLeft));
            empty.text = StatsScreenModel.NOTHING_ASKS;

            card.gameObject.SetActive(false); // shown by the follower while the card is

            var ui = B.Get<HubCardUI>(bodyRt);
            var so = new SerializedObject(ui);
            B.Ref(so, "_titleText", title);
            B.Ref(so, "_subLineText", subLine);
            B.Ref(so, "_italicText", italic);
            B.Ref(so, "_bodyText", text);
            B.Ref(so, "_linesRoot", lines);
            B.Ref(so, "_section", section.gameObject);
            B.Ref(so, "_sectionHeadingText", sectionHeading);
            B.Ref(so, "_sectionLinesRoot", sectionLines);
            B.Ref(so, "_sectionEmptyText", empty);
            B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<ItemStatRowUI>(StatRowPrefab));
            B.Ref(so, "_textScaleGroup", card.GetComponent<UiTextScaleGroup>());
            so.ApplyModifiedPropertiesWithoutUndo();
            return (card, ui);
        }

        private static DetailCardFollowerUI Follower(RectTransform root, RectTransform card, HubCardUI hubCard)
        {
            var follower = B.Get<DetailCardFollowerUI>(root);
            var so = new SerializedObject(follower);
            B.Ref(so, "_card", card);
            B.Ref(so, "_panel", null);
            B.Ref(so, "_hubCard", hubCard);
            so.FindProperty("_alwaysShown").boolValue = false;
            so.FindProperty("_minTop").floatValue = 20f;
            so.FindProperty("_maxBottom").floatValue = 1060f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return follower;
        }

        private static TMP_Text Wrapped(TMP_Text text)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static RectTransform Stack(RectTransform rt, float spacing)
        {
            var layout = B.Get<VerticalLayoutGroup>(rt);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>A channel already wired on the Stats prefab (the LP event the Skills footer listens to as well).</summary>
        private static GameEventSO_Int StatsChannel(string field)
        {
            var stats = AssetDatabase.LoadAssetAtPath<GameObject>(StatsPrefab);
            var ui = stats != null ? stats.GetComponent<CharacterStatsUI>() : null;
            return ui != null ? new SerializedObject(ui).FindProperty(field).objectReferenceValue as GameEventSO_Int : null;
        }
    }
}
