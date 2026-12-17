using System;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Builds the Inventory tab in the "Slate &amp; Bone" look (spec-inventory-slate-and-bone-proof; UX decision log
    /// <c>planning-artifacts/ux-designs/ux-…-2026-12-11/</c>): heading font asset, <c>InventoryRow.prefab</c>, the
    /// slate column (title, gold, filter rail, list, footer) and the detail card in <c>InventoryUI.prefab</c>,
    /// the tab strip, and the quick-bar dock. Idempotent: run it again after changing a constant here.
    /// Run <c>Tools/UI/Build Equipment Paper Doll</c> for the paper doll (same tokens, <see cref="UiSlate"/>).
    /// MCP: <c>return Game.Editor.InventorySlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class InventorySlateLayoutBuilder
    {
        private const string InventoryPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryUI.prefab";
        internal const string RowPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryRow.prefab";
        private const string FilterTabPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryFilterTab.prefab";
        private const string DetailActionsPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryDetailActions.prefab";
        private const string TabBarPrefab = "Assets/_Game/Prefabs/UI/TabBar.prefab";
        private const string ActionBarPrefab = "Assets/_Game/Prefabs/UI/ActionBar/ActionBar.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        internal const string FrameSprite = "Assets/_Game/Art/UI/Sprites/UI_OutlineFrame.png";
        public const string WellSprite = "Assets/_Game/Art/UI/Sprites/UI_SlateWell.png";
        internal const string BodyFont = SlateFonts.BodyFont; // Source Sans 3 (built by Tools/UI/Apply Slate Body Font)
        private const string HeadingTtf = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold.ttf";
        public const string HeadingFont = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold SDF.asset";

        // Layout at 1920×1080 (mockup build_directions.py → B_CSS).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float ListX = 56f, ListW = 754f, ListTop = 154f, ListBottom = 904f;
        private const float HeaderTop = 122f, GoldTop = 914f; // gold sits under the list, where the stack count was
        private const float RowH = 46f, RowPad = 8f;
        private const float NameX = 66f, NameW = 370f, TypeX = 450f, TypeW = 200f, ValueX = 694f, ValueW = 52f;
        private const float CardX = 944f, CardW = 430f;
        // Text size (spec-ui-scale-text-size-hud-scale): the card widens up to the gap before the paper doll (1396, hairline
        // 6 px out, 10 px air); type and value columns widen by at most these many pixels at 200 %.
        private const float CardMaxW = 1396f - CardX - 6f - 10f;
        internal const float TypeMaxGrow = 40f, ValueMaxGrow = 48f;
        // The hub strip: seven words at 24 px, gap 26 (spec-journal-tab-and-seven-tab-hub; UX entries 16, 22, 30).
        private const float TabH = 54f, TabGap = 26f, TabTop = 44f, TabFont = 24f;
        /// <summary>
        /// Greyed words of screens that do not exist yet: no Button, no ScreenTab. Placed after the named tab. Empty since
        /// MAP became a tab (spec-map-tab); kept for the next screen announced before it is built.
        /// </summary>
        private static readonly (string name, string label, string after)[] GreyedTabWords = { };
        /// <summary>
        /// Tab buttons made by cloning <c>TabButton_QuestLog</c> (screens added after the strip was first built), placed
        /// after the named word. GLOSSARY (spec-glossary-tab) and MAP (spec-map-tab) replaced their greyed words. MAP is
        /// greyed at runtime while no map is carried (<c>UIScreenManager</c>, <c>ITabGate</c>).
        /// </summary>
        private static readonly (string name, string label, string after, string replaces)[] ClonedTabButtons =
        {
            ("TabButton_Glossary", "Glossary", "TabButton_QuestLog", "TabWord_Glossary"),
            ("TabButton_Map", "Map", "TabButton_Factions", "TabWord_Map"),
        };
        private const float MenuW = 260f, MenuRowH = 38f;
        internal const float Body = 18f;

        /// <summary>
        /// The hub strip only (<c>TabBar.prefab</c> + its place and widths in <c>UICanvas</c>), for the other tab builders.
        /// Null, or an error message.
        /// </summary>
        internal static string BuildTabStrip()
        {
            var heading = EnsureHeadingFont();
            if (heading == null) return "heading font asset could not be created";
            BuildTabBarPrefab(heading);
            return BuildCanvasPrefab();
        }

        [MenuItem("Tools/UI/Build Slate Inventory")]
        public static string Build()
        {
            EnsureWellSprite();
            var heading = EnsureHeadingFont();
            if (heading == null) return "ERROR: heading font asset could not be created";
            BuildRowPrefab();
            BuildFilterTabPrefab();
            BuildDetailActionsPrefab();
            BuildInventoryPrefab(heading);
            BuildTabBarPrefab(heading);
            BuildActionBarPrefab();
            string canvasError = BuildCanvasPrefab();
            if (canvasError != null) return "ERROR: " + canvasError;
            // The paper doll has its own builder; run it too so one command leaves the whole tab consistent.
            string doll = InventoryEquipmentLayoutBuilder.Build();
            AssetDatabase.SaveAssets();
            return "Slate inventory built; " + doll;
        }

        // ── Assets ──────────────────────────────────────────────────────────────

        /// <summary>
        /// 16×16 well: 2 px white edge around the <see cref="UiSlate.Well"/> centre. Sliced; the Image tint colours the edge.
        /// Rewritten on every run, so a change here reaches the asset (the .meta, hence the guid, is kept).
        /// </summary>
        public static void EnsureWellSprite()
        {
            const int size = 16, edge = 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color centre = UiSlate.WithAlpha(UiSlate.Well, 0.92f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool onEdge = x < edge || y < edge || x >= size - edge || y >= size - edge;
                    tex.SetPixel(x, y, onEdge ? Color.white : centre);
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(WellSprite, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(WellSprite);
            var ti = (TextureImporter)AssetImporter.GetAtPath(WellSprite);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.spriteBorder = new Vector4(edge, edge, edge, edge);
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        /// <summary>Dynamic SDF font asset for headings, pre-filled with the characters the UI uses.</summary>
        public static TMP_FontAsset EnsureHeadingFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeadingFont);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(HeadingTtf);
            if (font == null)
            {
                Debug.LogError($"[InventorySlateLayoutBuilder] {HeadingTtf} not found");
                return null;
            }
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (asset == null) return null;
            asset.name = "BarlowCondensed-SemiBold SDF";
            AssetDatabase.CreateAsset(asset, HeadingFont);
            asset.material.name = asset.name + " Material";
            asset.atlasTexture.name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            var chars = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) chars.Append(c);
            chars.Append("×—’");
            asset.TryAddCharacters(chars.ToString(), out _);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        // ── InventoryRow.prefab ─────────────────────────────────────────────────

        private static void BuildRowPrefab()
        {
            EditPrefab(RowPrefab, "InventoryRow", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(ListW, RowH);

                var fill = Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true; // the row is the click / drag / drop target

                var bar = Child(rt, "SelectedBar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                var well = Cell(rt, "IconWell", RowPad + 8f, 42f);
                well.anchorMin = well.anchorMax = new Vector2(0f, 0.5f);
                well.sizeDelta = new Vector2(42f, 42f);
                var wellImg = Get<Image>(well);
                wellImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WellSprite);
                wellImg.type = Image.Type.Sliced;
                wellImg.pixelsPerUnitMultiplier = 1.33f; // 1.5 px edge
                wellImg.color = UiSlate.WithAlpha(UiSlate.Bone, 0.55f);
                wellImg.raycastTarget = false;
                var icon = Child(well, "Icon");
                Stretch(icon, 3f);
                var iconImg = Get<Image>(icon);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var nameCell = Child(rt, "NameCell"); // stretches: 66 px from the left to the type column
                nameCell.anchorMin = new Vector2(0f, 0f);
                nameCell.anchorMax = new Vector2(1f, 1f);
                nameCell.pivot = new Vector2(0f, 0.5f);
                nameCell.offsetMin = new Vector2(NameX, 0f);
                nameCell.offsetMax = new Vector2(-(ListW - NameX - NameW), 0f);
                var hlg = Get<HorizontalLayoutGroup>(nameCell);
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = hlg.childControlHeight = true;
                hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
                var nameText = BodyText(Child(nameCell, "Name"), UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                nameText.text = "Item name";

                // A badge = torch lozenge + word (DESIGN.md); "in use" is the plain words only. A long name gives way, never a badge: the name
                // ellipsises, each badge keeps its width.
                RectTransform BuildBadge(string name, string word, float minWidth, bool withGlyph)
                {
                    var root = Child(nameCell, name);
                    var badgeHlg = Get<HorizontalLayoutGroup>(root);
                    badgeHlg.spacing = 6f;
                    badgeHlg.childAlignment = TextAnchor.MiddleLeft;
                    badgeHlg.childControlWidth = badgeHlg.childControlHeight = true;
                    badgeHlg.childForceExpandWidth = badgeHlg.childForceExpandHeight = false;
                    if (withGlyph)
                    {
                        var glyph = Child(root, "Glyph");
                        var glyphLayout = Get<LayoutElement>(glyph);
                        glyphLayout.preferredWidth = glyphLayout.preferredHeight = 12f;
                        var lozenge = Child(glyph, "Lozenge");
                        lozenge.anchorMin = lozenge.anchorMax = lozenge.pivot = new Vector2(0.5f, 0.5f);
                        lozenge.anchoredPosition = Vector2.zero;
                        lozenge.sizeDelta = new Vector2(8f, 8f);
                        lozenge.localRotation = Quaternion.Euler(0f, 0f, 45f);
                        Flat(lozenge, UiSlate.Torch);
                    }
                    var text = BodyText(Child(root, "Text"), UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
                    text.text = word;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                    Get<LayoutElement>(root).minWidth = minWidth;
                    return root;
                }

                // The quest badge is gone (playtest 2026-12-15): the type column says "Quest Item".
                var oldBadge = nameCell.Find("Badge");
                if (oldBadge != null) UnityEngine.Object.DestroyImmediate(oldBadge.gameObject);
                // Plain words, no lozenge; hidden until CookingUI turns them on.
                var inUse = BuildBadge("InUse", ItemRowRules.IN_USE_WORD, 70f, withGlyph: false);
                inUse.gameObject.SetActive(false);
                // "new" after the name (spec-inventory-new-item-badge); hidden until InventoryUI turns it on.
                var newBadge = BuildBadge("NewBadge", ItemRowRules.NEW_BADGE, 56f, withGlyph: true);
                newBadge.SetSiblingIndex(nameText.transform.GetSiblingIndex() + 1);
                newBadge.gameObject.SetActive(false);

                var typeText = BodyText(RightCell(rt, "Type", ListW - TypeX - TypeW, TypeW), UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
                typeText.text = "Type";
                var oldStat = rt.Find("Stat"); // key stat column, removed on the user's call (2026-12-12)
                if (oldStat != null) UnityEngine.Object.DestroyImmediate(oldStat.gameObject);
                var valueText = BodyText(RightCell(rt, "Value", ListW - ValueX - ValueW, ValueW), UiSlate.Bone, TextAlignmentOptions.MidlineRight);
                valueText.text = "0";

                SetColumns(rt, rt.Find("Value"), ValueW, rt.Find("Type"), TypeW, nameCell);

                var row = Get<ItemRowUI>(rt);
                var so = new SerializedObject(row);
                Ref(so, "_iconImage", iconImg);
                Ref(so, "_nameText", nameText);
                Ref(so, "_backgroundImage", fill);
                Ref(so, "_stackCountText", null);
                Ref(so, "_typeText", typeText);
                Ref(so, "_valueText", valueText);
                Ref(so, "_inUseRoot", inUse.gameObject);
                Ref(so, "_newBadgeRoot", newBadge.gameObject);
                Ref(so, "_selectedBar", bar.gameObject);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Type menu row ───────────────────────────────────────────────────────

        private static void BuildFilterTabPrefab()
        {
            EditPrefab(FilterTabPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(MenuW - 4f, MenuRowH);
                rt.localRotation = Quaternion.identity;
                foreach (string old in new[] { "Icon", "FallbackLabel" }) // the lozenge tab's parts
                {
                    var t = rt.Find(old);
                    if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
                }
                var bg = Get<Image>(rt);
                bg.sprite = null;
                bg.color = Color.clear;
                bg.raycastTarget = true;

                var bar = Child(rt, "SelectedBar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                var label = BodyText(Cell(rt, "Label", 16f, MenuW - 80f), UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                label.text = "Type";
                var count = BodyText(Cell(rt, "Count", MenuW - 4f - 16f - 40f, 40f), UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
                count.text = "0";

                var so = new SerializedObject(root.GetComponent<InventoryFilterTabUI>());
                Ref(so, "_backgroundImage", bg);
                Ref(so, "_label", label);
                Ref(so, "_countText", count);
                Ref(so, "_selectedBar", bar.gameObject);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Detail action buttons (inventory only) ──────────────────────────────

        private static void BuildDetailActionsPrefab()
        {
            EditPrefab(DetailActionsPrefab, null, root => SkinActionButtons(root));
        }

        /// <summary>Slate well buttons (bone edge, bone label, torch when pressed), 120×40, under <paramref name="root"/>.</summary>
        /// <param name="greyDisabled">The outline turns <see cref="UiSlate.Disabled"/> like the word (<see cref="SlateButton"/>:
        /// trade and crafting); else the faded outline of the buttons whose word stays bone (inventory, container, give).</param>
        internal static void SkinActionButtons(GameObject root, bool greyDisabled = false)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFont);
            var group = root.GetComponent<HorizontalLayoutGroup>();
            if (group != null) group.spacing = 8f;
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                var image = button.GetComponent<Image>();
                if (image != null)
                {
                    image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WellSprite);
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 1.33f;
                    image.color = Color.white;
                }
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = UiSlate.Bone;
                colors.highlightedColor = Color.white;
                colors.pressedColor = UiSlate.Torch;
                colors.selectedColor = UiSlate.Bone;
                colors.disabledColor = greyDisabled ? UiSlate.Disabled : UiSlate.WithAlpha(UiSlate.TextSecond, 0.5f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.05f;
                button.colors = colors;
                var layout = button.GetComponent<LayoutElement>();
                if (layout != null)
                {
                    layout.preferredHeight = layout.minHeight = 40f;
                    layout.preferredWidth = layout.minWidth = 120f; // three fit the 386 px card body
                }
                foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = font;
                    text.fontSize = Body;
                    text.color = UiSlate.Bone;
                }
            }
        }

        // ── InventoryUI.prefab ──────────────────────────────────────────────────

        private static void BuildInventoryPrefab(TMP_FontAsset heading)
        {
            EditPrefab(InventoryPrefab, null, root =>
            {
                var rootRt = (RectTransform)root.transform;
                var frame = AssetDatabase.LoadAssetAtPath<Sprite>(FrameSprite);
                var oldPanel = rootRt.Find("InventoryPanel");

                EnsureTabScrim(rootRt);

                // Column.
                var column = Child(rootRt, "Column");
                TopLeft(column, new Vector2(ColumnX, 0f), new Vector2(ColumnW, 1080f));
                var columnImg = Get<Image>(column);
                columnImg.sprite = null;
                columnImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
                columnImg.raycastTarget = true;
                VLine(column, "EdgeL", 0f, 2f, UiSlate.Bone);
                VLine(column, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);
                VLine(column, "HairL", 7f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
                VLine(column, "HairR", ColumnW - 8f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

                // The centred filter title, its rule and lozenge are gone (UX picks 11A / 12C).
                foreach (string old in new[] { "Title", "Rule", "RuleKnotEdge", "RuleKnot" })
                {
                    var t = column.Find(old);
                    if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
                }

                var goldLabel = Child(column, "GoldLabel");
                TopLeft(goldLabel, new Vector2(ListX + 8f, GoldTop), new Vector2(50f, 26f));
                BodyText(goldLabel, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft).text = "Gold";
                var gold = Child(column, "GoldValue");
                TopLeft(gold, new Vector2(ListX + 58f, GoldTop), new Vector2(200f, 26f));
                var goldText = BodyText(gold, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                Style(goldText, FontStyles.Bold);
                goldText.text = "0g";

                // Column header.
                var head = Child(column, "ColumnHeader");
                TopLeft(head, new Vector2(ListX, HeaderTop), new Vector2(ListW, 30f));
                HeadLabel(head, "HeadName", "NAME", NameX, NameW, TextAlignmentOptions.MidlineLeft);
                var oldHeadType = head.Find("HeadType"); // plain label, replaced by the filter heading below
                if (oldHeadType != null) UnityEngine.Object.DestroyImmediate(oldHeadType.gameObject);
                var oldHeadStat = head.Find("HeadStat");
                if (oldHeadStat != null) UnityEngine.Object.DestroyImmediate(oldHeadStat.gameObject);
                HeadLabel(head, "HeadValue", "VALUE", ValueX - 40f, ValueW + 40f, TextAlignmentOptions.MidlineRight);
                // Header columns follow the row's (UiRowColumns below, once the type filter heading exists).
                var headLine = Child(column, "HeaderLine");
                TopLeft(headLine, new Vector2(ListX, ListTop - 1f), new Vector2(ListW, 1f));
                Flat(headLine, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));

                // Scrolling list.
                var list = Child(column, "List");
                TopLeft(list, new Vector2(ListX, ListTop), new Vector2(ListW, ListBottom - ListTop));
                var viewport = Child(list, "Viewport");
                Stretch(viewport, 0f);
                var viewportImg = Get<Image>(viewport);
                viewportImg.color = Color.clear; // catches the wheel between rows
                viewportImg.raycastTarget = true;
                Get<RectMask2D>(viewport);
                var content = Child(viewport, "Content");
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                var vlg = Get<VerticalLayoutGroup>(content);
                vlg.spacing = 0f;
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                var fitter = Get<ContentSizeFitter>(content);
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = Get<ScrollRect>(list);
                scroll.content = content;
                scroll.viewport = viewport;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 30f;

                // Footer.
                var footLine = Child(column, "FooterLine");
                TopLeft(footLine, new Vector2(ListX + 8f, 908f), new Vector2(ListW - 16f, 1f));
                Flat(footLine, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
                var oldCount = column.Find("Count"); // stack count, removed on the user's call (2026-12-12)
                if (oldCount != null) UnityEngine.Object.DestroyImmediate(oldCount.gameObject);

                // Type filter (12C): the TYPE heading opens a menu; the old rail object keeps the component.
                var filterBar = root.GetComponentInChildren<InventoryFilterBarUI>(true);
                if (filterBar != null)
                {
                    var barRt = (RectTransform)filterBar.transform;
                    barRt.SetParent(column, false);
                    TopLeft(barRt, Vector2.zero, Vector2.zero);
                    foreach (var layout in barRt.GetComponents<LayoutGroup>()) UnityEngine.Object.DestroyImmediate(layout);
                    var oldTip = column.Find("FilterTooltip");
                    if (oldTip != null) UnityEngine.Object.DestroyImmediate(oldTip.gameObject);

                    // Heading: text + chevron (no type picked) or cross (clears the picked type).
                    var headType = Cell(head, "HeadTypeFilter", TypeX, TypeW + 30f);
                    SetColumns(head, head.Find("HeadValue"), ValueW, headType, TypeW, head.Find("HeadName"));
                    var headImg = Get<Image>(headType);
                    headImg.sprite = null;
                    headImg.color = Color.clear;
                    headImg.raycastTarget = true;
                    var headButton = Get<Button>(headType);
                    headButton.transition = Selectable.Transition.None;
                    var headHlg = Get<HorizontalLayoutGroup>(headType);
                    headHlg.spacing = 8f;
                    headHlg.childAlignment = TextAnchor.MiddleLeft;
                    headHlg.childControlWidth = headHlg.childControlHeight = true;
                    headHlg.childForceExpandWidth = headHlg.childForceExpandHeight = false;
                    var headText = BodyText(Child(headType, "Text"), UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
                    headText.text = ItemFilterRules.HEADER;
                    headText.characterSpacing = 6f;
                    headText.overflowMode = TextOverflowModes.Overflow;
                    var chevron = Child(headType, "Chevron");
                    var chevronLayout = Get<LayoutElement>(chevron);
                    chevronLayout.preferredWidth = chevronLayout.preferredHeight = 12f;
                    Stroke(chevron, "L", new Vector2(-2.5f, -1f), 8f, -45f, UiSlate.TextSecond);
                    Stroke(chevron, "R", new Vector2(2.5f, -1f), 8f, 45f, UiSlate.TextSecond);
                    var clear = Child(headType, "Clear");
                    var clearLayout = Get<LayoutElement>(clear);
                    clearLayout.preferredWidth = clearLayout.preferredHeight = 22f;
                    var clearImg = Get<Image>(clear);
                    clearImg.sprite = null;
                    clearImg.color = Color.clear;
                    clearImg.raycastTarget = true;
                    var clearButton = Get<Button>(clear);
                    clearButton.transition = Selectable.Transition.None;
                    Stroke(clear, "A", Vector2.zero, 15f, 45f, UiSlate.Torch);
                    Stroke(clear, "B", Vector2.zero, 15f, -45f, UiSlate.Torch);
                    clear.gameObject.SetActive(false);

                    // Menu: click catcher + panel under the heading. Last in the column so it draws over the list.
                    var menu = Child(column, "FilterMenu");
                    TopLeft(menu, Vector2.zero, Vector2.zero);
                    var blocker = Child(menu, "Blocker");
                    blocker.anchorMin = blocker.anchorMax = blocker.pivot = new Vector2(0.5f, 0.5f);
                    blocker.anchoredPosition = Vector2.zero;
                    blocker.sizeDelta = new Vector2(8000f, 8000f);
                    var blockerImg = Get<Image>(blocker);
                    blockerImg.sprite = null;
                    blockerImg.color = Color.clear;
                    blockerImg.raycastTarget = true;
                    var blockerButton = Get<Button>(blocker);
                    blockerButton.transition = Selectable.Transition.None;
                    var panel = Child(menu, "Panel");
                    TopLeft(panel, new Vector2(ListX + TypeX - 10f, HeaderTop + 30f + 4f), new Vector2(MenuW, 100f));
                    var panelImg = Get<Image>(panel);
                    panelImg.sprite = null;
                    panelImg.color = UiSlate.Slate;
                    panelImg.raycastTarget = true;
                    var panelLayout = Get<VerticalLayoutGroup>(panel);
                    panelLayout.padding = new RectOffset(2, 2, 8, 8);
                    panelLayout.spacing = 0f;
                    panelLayout.childControlWidth = true;
                    panelLayout.childControlHeight = false;
                    panelLayout.childForceExpandWidth = true;
                    panelLayout.childForceExpandHeight = false;
                    var panelFitter = Get<ContentSizeFitter>(panel);
                    panelFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    panelFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    Frame(panel, "Edge", frame, 0f, 1.5f, UiSlate.Bone);
                    Frame(panel, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
                    menu.SetAsLastSibling();
                    menu.gameObject.SetActive(false);

                    var barSo = new SerializedObject(filterBar);
                    Ref(barSo, "_rowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(FilterTabPrefab).GetComponent<InventoryFilterTabUI>());
                    Ref(barSo, "_rowsRoot", panel);
                    Ref(barSo, "_menuRoot", menu.gameObject);
                    Ref(barSo, "_headerButton", headButton);
                    Ref(barSo, "_headerText", headText);
                    Ref(barSo, "_chevron", chevron.gameObject);
                    Ref(barSo, "_clearButton", clearButton);
                    Ref(barSo, "_blockerButton", blockerButton);
                    barSo.ApplyModifiedPropertiesWithoutUndo();
                }
                if (oldPanel != null) oldPanel.gameObject.SetActive(false); // shared grid panel: unused by this tab now

                // Detail card: wraps the shared detail panel (only its root is overridden).
                var card = Child(rootRt, "DetailCard");
                TopLeft(card, new Vector2(CardX, 316f), new Vector2(CardW, 400f));
                var cardImg = Get<Image>(card);
                cardImg.sprite = null;
                cardImg.color = UiSlate.Slate;
                cardImg.raycastTarget = true;
                var cardLayout = Get<VerticalLayoutGroup>(card);
                cardLayout.padding = new RectOffset(6, 6, 6, 6);
                cardLayout.childControlWidth = cardLayout.childControlHeight = true;
                cardLayout.childForceExpandWidth = true;
                cardLayout.childForceExpandHeight = false;
                var cardFitter = Get<ContentSizeFitter>(card);
                cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                SetCardMaxWidth(card, CardMaxW);
                Frame(card, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                             // 2 px
                Frame(card, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));    // 1 px, 6 px out
                var detail = root.GetComponentInChildren<ItemDetailPanelUI>(true);
                if (detail != null)
                {
                    detail.transform.SetParent(card, false);
                    detail.transform.SetAsLastSibling();
                    var detailImg = detail.GetComponent<Image>();
                    if (detailImg != null) detailImg.color = Color.clear;
                }
                card.gameObject.SetActive(false);

                // Draw order: scrim, paper doll, column, card.
                var equipment = rootRt.Find("EquipmentPanel");
                if (equipment != null) equipment.SetSiblingIndex(1);
                column.SetSiblingIndex(equipment != null ? 2 : 1);
                card.SetAsLastSibling();

                var inv = root.GetComponent<InventoryUI>();
                var so = new SerializedObject(inv);
                Ref(so, "_panelRoot", column.gameObject);
                Ref(so, "_contentRoot", content);
                Ref(so, "_itemSlotPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefab));
                Ref(so, "_goldText", goldText);
                Ref(so, "_detailCard", card);
                Ref(so, "_listViewport", viewport);
                Ref(so, "_headingFont", heading);
                // Quick bar centred in the column, top edge at y 960 (slots HudSlateLayoutBuilder.SlotSize tall). The bar's
                // pivot is its bottom-centre, so the marker sits that far above the column's bottom edge.
                var dockPoint = Child(column, "QuickBarDock");
                dockPoint.anchorMin = dockPoint.anchorMax = dockPoint.pivot = new Vector2(0.5f, 0f);
                dockPoint.sizeDelta = Vector2.zero;
                dockPoint.anchoredPosition = new Vector2(0f, 1080f - 960f - HudSlateLayoutBuilder.SlotSize);
                Ref(so, "_quickBarDockPoint", dockPoint);
                so.ApplyModifiedPropertiesWithoutUndo();

                var eq = root.GetComponentInChildren<EquipmentUI>(true);
                if (eq != null)
                {
                    var eqSo = new SerializedObject(eq);
                    Ref(eqSo, "_gridDropArea", viewport); // equipment dragged back onto the list = unequip
                    eqSo.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        // ── Tab strip ───────────────────────────────────────────────────────────

        private static void BuildTabBarPrefab(TMP_FontAsset heading)
        {
            EditPrefab(TabBarPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                var layout = root.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = TabGap;
                layout.padding = new RectOffset(0, 0, 0, 0);
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = layout.childControlHeight = false;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;

                // The fitter sizes the strip around its words: Player.prefab overrides the strip's sizeDelta on its
                // nested UICanvas, so nothing here may depend on that size (the hairline has its own width).
                var fitter = Get<ContentSizeFitter>(rt);
                fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                var oldBacking = rt.Find("Backing"); // bone plate of the boxed strip
                if (oldBacking != null) UnityEngine.Object.DestroyImmediate(oldBacking.gameObject);

                // Hairline the words sit on.
                var line = Child(rt, "Hairline");
                Get<LayoutElement>(line).ignoreLayout = true;
                line.anchorMin = line.anchorMax = line.pivot = new Vector2(0f, 0f);
                line.anchoredPosition = Vector2.zero;
                line.sizeDelta = new Vector2(ListW, 1f);
                Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
                line.SetSiblingIndex(0);

                // The quest tab is the Journal (UX pick 17C); its key is J.
                var journalLabel = rt.Find("TabButton_QuestLog")?.GetComponentInChildren<TMP_Text>(true);
                if (journalLabel != null) journalLabel.text = "Journal";
                else Debug.LogWarning("[InventorySlateLayoutBuilder] TabButton_QuestLog not found in TabBar.prefab");

                foreach (var (name, label, after, replaces) in ClonedTabButtons)
                {
                    var template = rt.Find("TabButton_QuestLog");
                    var clone = rt.Find(name);
                    if (clone == null && template != null)
                    {
                        clone = UnityEngine.Object.Instantiate(template.gameObject, rt).transform;
                        clone.name = name;
                    }
                    // The greyed word goes only once its button exists, so a missing template never loses the word.
                    if (clone == null) { Debug.LogWarning($"[InventorySlateLayoutBuilder] TabButton_QuestLog not found: no {name}"); continue; }
                    var old = rt.Find(replaces);
                    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    var cloneLabel = clone.GetComponentInChildren<TMP_Text>(true);
                    if (cloneLabel != null) cloneLabel.text = label;
                    var anchor = rt.Find(after);
                    if (anchor != null) clone.SetSiblingIndex(anchor.GetSiblingIndex() + 1);
                }

                foreach (var button in root.GetComponentsInChildren<Button>(true))
                {
                    var image = button.GetComponent<Image>();
                    image.sprite = null;
                    image.color = Color.clear; // still the click target
                    TMP_Text label = null;
                    foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
                    {
                        text.font = heading;
                        text.fontSize = TabFont;
                        text.fontStyle = FontStyles.UpperCase;
                        text.characterSpacing = 6f;
                        text.color = Color.white; // tinted by the button: grey, bone on hover, bone when open
                        text.alignment = TextAlignmentOptions.Center;
                        text.textWrappingMode = TextWrappingModes.NoWrap;
                        text.overflowMode = TextOverflowModes.Overflow;
                        label = text;
                    }
                    ((RectTransform)button.transform).sizeDelta = new Vector2(TabWidth(label), TabH);
                    button.targetGraphic = label != null ? label : image;
                    button.transition = Selectable.Transition.ColorTint;
                    var colors = button.colors;
                    colors.normalColor = UiSlate.TextSecond;
                    colors.highlightedColor = UiSlate.Bone;
                    colors.pressedColor = UiSlate.Bone;
                    colors.selectedColor = UiSlate.TextSecond;
                    colors.disabledColor = UiSlate.Bone; // the open screen's tab is the non-interactable one
                    colors.colorMultiplier = 1f;
                    colors.fadeDuration = 0.05f;
                    button.colors = colors;

                    // Bone bar under the open screen's word; UIScreenManager shows it.
                    var bar = Child(button.transform, "ActiveBar");
                    bar.anchorMin = new Vector2(0f, 0f);
                    bar.anchorMax = new Vector2(1f, 0f);
                    bar.pivot = new Vector2(0.5f, 0f);
                    bar.anchoredPosition = Vector2.zero;
                    bar.sizeDelta = new Vector2(0f, 4f);
                    Flat(bar, UiSlate.Bone);
                    bar.gameObject.SetActive(false);
                }

                // Greyed words of screens not built yet (none today).
                foreach (var (name, label, after) in GreyedTabWords)
                {
                    var word = Child(rt, name);
                    var text = HeadingText(word, heading, TabFont, UiSlate.Disabled);
                    text.text = label;
                    text.overflowMode = TextOverflowModes.Overflow;
                    word.sizeDelta = new Vector2(TabWidth(text), TabH);
                    var anchor = rt.Find(after);
                    if (anchor != null) word.SetSiblingIndex(anchor.GetSiblingIndex() + 1);
                    else Debug.LogWarning($"[InventorySlateLayoutBuilder] {after} not found: {name} stays where it is");
                }
            });
        }

        /// <summary>Width of a tab = the width of its word.</summary>
        private static float TabWidth(TMP_Text label)
        {
            if (label == null) return 120f;
            float width = label.GetPreferredValues(label.text).x;
            return Mathf.Ceil(width > 20f ? width : label.text.Length * 16f);
        }

        private static void BuildActionBarPrefab()
        {
            EditPrefab(ActionBarPrefab, null, root =>
            {
                Get<CanvasGroup>(root.transform);
                Get<HudDockUI>(root.transform);
            });
        }

        /// <summary>UICanvas: tab strip inside the column and drawn over the tab panels; HUD refs of the inventory tab.</summary>
        /// <returns>Null, or what is missing in <c>UICanvas.prefab</c> (nothing is changed then).</returns>
        private static string BuildCanvasPrefab()
        {
            string error = null;
            EditPrefab(CanvasPrefab, null, root =>
            {
                var menus = root.transform.Find("Menus");
                var game = root.transform.Find("Game");
                var tabBar = menus != null ? menus.Find("TabBar") as RectTransform : null;
                var inv = menus != null ? menus.GetComponentInChildren<InventoryUI>(true) : null;
                var hud = game != null ? game.GetComponent<HudVisibilityUI>() : null;
                var bar = game != null ? game.GetComponentInChildren<ActionBarUI>(true) : null;
                var dock = bar != null ? bar.GetComponent<HudDockUI>() : null; // the vitals have a dock too
                if (tabBar == null || inv == null || hud == null || dock == null)
                {
                    error = "UICanvas: Menus/TabBar, InventoryUI, Game HudVisibilityUI or the ActionBar's HudDockUI not found";
                    return;
                }
                // Menus is a plain Transform at the screen centre: positions are centre-relative.
                tabBar.anchorMin = tabBar.anchorMax = new Vector2(0.5f, 0.5f);
                tabBar.pivot = new Vector2(0f, 0.5f); // grows to the right from the list's left edge
                tabBar.anchoredPosition = new Vector2(ColumnX + ListX - 960f, 540f - (TabTop + TabH * 0.5f));
                foreach (var button in tabBar.GetComponentsInChildren<Button>(true)) // widths are overridden here
                    ((RectTransform)button.transform).sizeDelta = new Vector2(TabWidth(button.GetComponentInChildren<TMP_Text>(true)), TabH);
                foreach (var (name, _, _) in GreyedTabWords)
                    if (tabBar.Find(name) is RectTransform word)
                        word.sizeDelta = new Vector2(TabWidth(word.GetComponent<TMP_Text>()), TabH);
                tabBar.SetAsLastSibling();

                var so = new SerializedObject(inv);
                Ref(so, "_hud", hud);
                Ref(so, "_quickBarDock", dock);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Every tab hides the HUD (spec-menu-tabs-hide-hud-and-scrim).
                var manager = root.GetComponent<UIScreenManager>();
                if (manager != null)
                {
                    var managerSo = new SerializedObject(manager);
                    Ref(managerSo, "_hud", hud);
                    managerSo.ApplyModifiedPropertiesWithoutUndo();
                }
            });
            return error;
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        /// <summary>Loads (or creates, when <paramref name="newName"/> is given) a prefab, edits it and saves it.</summary>
        internal static void EditPrefab(string path, string newName, Action<GameObject> edit)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            if (!exists && newName == null) throw new InvalidOperationException($"{path} not found");
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(newName, typeof(RectTransform));
            try
            {
                if (!exists) root.layer = LayerMask.NameToLayer("UI");
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        internal static void Ref(SerializedObject so, string field, UnityEngine.Object value)
        {
            var prop = so.FindProperty(field);
            if (prop == null) throw new InvalidOperationException($"{so.targetObject.GetType().Name}.{field} not found");
            prop.objectReferenceValue = value;
        }

        /// <summary>Alpha of the scrim behind every hub tab.</summary>
        internal const float TabScrimAlpha = 0.55f;

        /// <summary>
        /// The world stays visible behind a hub tab, darkened: a full-screen flat <c>Scrim</c> (no raycasts), first child
        /// of the tab root so it draws under everything (spec-menu-tabs-hide-hud-and-scrim). Finds an existing one.
        /// Call it after the builder's own sibling moves.
        /// </summary>
        internal static RectTransform EnsureTabScrim(RectTransform tabRoot)
        {
            var scrim = Child(tabRoot, "Scrim");
            Stretch(scrim, 0f);
            Flat(scrim, UiSlate.WithAlpha(UiSlate.Scrim, TabScrimAlpha));
            scrim.SetSiblingIndex(0);
            return scrim;
        }

        internal static RectTransform Child(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) return (RectTransform)t;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        internal static T Get<T>(Component c) where T : Component =>
            c.GetComponent<T>() != null ? c.GetComponent<T>() : c.gameObject.AddComponent<T>();

        internal static Image Flat(RectTransform rt, Color color)
        {
            var image = Get<Image>(rt);
            image.sprite = null;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Row cell: fixed x and width, full row height.</summary>
        internal static RectTransform Cell(RectTransform row, string name, float x, float width)
        {
            var rt = Child(row, name);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            return rt;
        }

        /// <summary>Row cell anchored to the right edge: <paramref name="rightInset"/> from it, fixed width, full height.</summary>
        internal static RectTransform RightCell(RectTransform row, string name, float rightInset, float width)
        {
            var rt = Child(row, name);
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-rightInset, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            return rt;
        }

        /// <summary>Row geometry of <c>InventoryRow.prefab</c>, for the column headers of other lists.</summary>
        internal const float RowNameX = NameX, RowTypeRight = ListW - TypeX - TypeW, RowTypeW = TypeW,
                             RowValueRight = ListW - ValueX - ValueW, RowValueW = ValueW, RowListW = ListW;

        /// <summary>
        /// Text-size columns (<see cref="UiRowColumns"/>) on a row or a column header: value and type widen with the text,
        /// the name gives way. Headers use the row's widths as growth bases so both stay aligned.
        /// </summary>
        internal static void SetColumns(RectTransform owner, Transform value, float valueW, Transform type, float typeW, Transform name)
        {
            if (value == null || type == null || name == null)
                throw new InvalidOperationException($"{owner.name}: Value / Type / Name cell missing for UiRowColumns");
            var columns = Get<UiRowColumns>(owner);
            var so = new SerializedObject(columns);
            var list = so.FindProperty("_columns");
            list.arraySize = 3;
            SetColumn(list.GetArrayElementAtIndex(0), value, valueW, ValueMaxGrow);
            SetColumn(list.GetArrayElementAtIndex(1), type, typeW, TypeMaxGrow);
            SetColumn(list.GetArrayElementAtIndex(2), name, 0f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColumn(SerializedProperty column, Transform cell, float growBase, float maxGrow)
        {
            column.FindPropertyRelative("Cell").objectReferenceValue = cell;
            column.FindPropertyRelative("GrowBase").floatValue = growBase;
            column.FindPropertyRelative("MaxGrow").floatValue = maxGrow;
        }

        /// <summary>Text-size card width cap (<see cref="UiTextScaleGroup"/> <c>_maxWidth</c>) on a detail card.</summary>
        internal static void SetCardMaxWidth(RectTransform card, float maxWidth)
        {
            var group = Get<UiTextScaleGroup>(card);
            var so = new SerializedObject(group);
            so.FindProperty("_maxWidth").floatValue = maxWidth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void VLine(RectTransform parent, string name, float x, float width, Color color)
        {
            var rt = Child(parent, name);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            Flat(rt, color);
        }

        /// <summary>2 px line centred at <paramref name="offset"/> in its parent, rotated (chevron and cross strokes).</summary>
        private static void Stroke(RectTransform parent, string name, Vector2 offset, float length, float angle, Color color)
        {
            var rt = Child(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(length, 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            Flat(rt, color);
        }

        /// <summary>Outline around <paramref name="parent"/>, outside its layout group; multiplier 1.5 = 2 px, 3 = 1 px.</summary>
        internal static void Frame(RectTransform parent, string name, Sprite sprite, float inset, float multiplier, Color color)
        {
            var rt = Child(parent, name);
            Get<LayoutElement>(rt).ignoreLayout = true;
            Stretch(rt, inset);
            var image = Get<Image>(rt);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = color;
            image.raycastTarget = false;
        }

        internal static void HeadLabel(RectTransform head, string name, string label, float x, float width, TextAlignmentOptions align)
        {
            var text = BodyText(Cell(head, name, x, width), UiSlate.TextSecond, align);
            text.text = label;
            text.characterSpacing = 6f;
        }

        internal static TMP_Text BodyText(RectTransform rt, Color color, TextAlignmentOptions align)
        {
            var text = Get<TextMeshProUGUI>(rt);
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFont);
            text.fontSize = Body;
            text.fontStyle = FontStyles.Normal;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Sets a text's style; an italic / bold one cut with "…" is truncated instead (UiSlate.EllipsisCut).</summary>
        internal static void Style(TMP_Text text, FontStyles style)
        {
            text.fontStyle = style;
            if (text.overflowMode == TextOverflowModes.Ellipsis) text.overflowMode = UiSlate.EllipsisCut(text);
        }

        private static TMP_Text HeadingText(RectTransform rt, TMP_FontAsset font, float size, Color color)
        {
            var text = Get<TextMeshProUGUI>(rt);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 6f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        internal static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        /// <summary>Top-left anchored rect at a parent-local top-left position (y down).</summary>
        internal static void TopLeft(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }
    }
}
