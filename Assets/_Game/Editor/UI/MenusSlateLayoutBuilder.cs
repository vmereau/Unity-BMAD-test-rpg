using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using J = Game.Editor.JournalSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the Esc menu, the save / load list and the confirm card in the "Slate &amp; Bone" look
    /// (spec-esc-menu-save-load-slate-and-bone; UX picks 26A, 27C and the confirm card, decision log entry 24, mockup
    /// b-compare-9):
    /// <list type="bullet">
    /// <item><c>UICanvas/GameMenu</c>: scrim over the world, PAUSED top right, slate column at x 70 (850 wide) holding the
    /// GAME MENU word rows, the save list and Options in the same place, a Back row at the bottom.</item>
    /// <item><c>SaveSlotList.prefab</c>: title, Save · Load words, scrolling rows; <c>SaveSlotEntry.prefab</c>: 84 px row
    /// with the 112 × 63 picture well, slot name, details, verbs on the picked row.</item>
    /// <item><c>ConfirmDialog.prefab</c>: framed card, message, verb / Cancel buttons with [ENTER] / [ESC] key caps.</item>
    /// <item><c>Data/World/RegionCatalog.asset</c> and its refs on <c>SaveSystem</c> (Core.unity), the slot list and
    /// <c>MainMenuUI</c>; the main menu's list rect.</item>
    /// </list>
    /// Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.MenusSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class MenusSlateLayoutBuilder
    {
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string ListPrefab = "Assets/_Game/Prefabs/UI/SaveSlotList.prefab";
        private const string EntryPrefab = "Assets/_Game/Prefabs/UI/SaveSlotEntry.prefab";
        private const string ConfirmPrefab = "Assets/_Game/Prefabs/UI/ConfirmDialog.prefab";
        internal const string RegionCatalogPath = "Assets/_Game/Data/World/RegionCatalog.asset";
        private const string CoreScene = "Assets/_Game/Scenes/Core.unity";
        private const string MainMenuScene = "Assets/_Game/Scenes/MainMenu.unity";

        private static readonly (string scene, string name)[] Regions =
        {
            ("StartingTown", "Alderath Camp"),
            ("Sandbox", "Sandbox"),
            ("TestScene", "Test scene"),
        };

        // Layout at 1920×1080 (DESIGN.md → hub column; mockup build_menus_sheet.py → .col / .ct / .mw / .sr / .card).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float BlockX = 54f, BlockY = 52f, BlockW = 754f, BlockH = 908f; // title row to above the Back row
        private const float TitleH = 46f, ContentTop = 70f;                            // content at y 122 on screen
        private const float BackY = 984f, MenuRowH = 56f, MenuFont = 26f, TitleFont = 26f, WordInset = 22f;
        private const float PausedRight = 60f, PausedTop = 44f, PausedFont = 20f, PausedTrail = 6f;
        private const float ModesH = 38f, ModesFont = 20f, RowsTop = ContentTop + ModesH + 10f;
        private const float SaveRowH = 84f, WellX = 22f, WellW = 112f, WellH = 63f, TextX = 154f, LabelFont = 22f;
        private const float CardW = 600f, MessageFont = 22f, ButtonH = 46f, ButtonMinW = 150f, KeyH = 30f;
        private const float ScrimAlpha = 0.63f, ConfirmScrimAlpha = 0.4f;

        private static TMP_FontAsset _heading;
        private static TMP_FontAsset _body;
        private static Sprite _well;
        private static Sprite _frame; // UI_OutlineFrame: B.Frame's multipliers (1.5 = 2 px, 3 = 1 px) are set for it

        [MenuItem("Tools/UI/Build Slate Menus")]
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERROR: leave Play mode first (the build opens and saves scenes)";
            B.EnsureWellSprite();
            _heading = B.EnsureHeadingFont();
            if (_heading == null) return "ERROR: heading font asset could not be created";
            _body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (_body == null) return $"ERROR: body font {B.BodyFont} not found";
            _well = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            if (_well == null) return $"ERROR: {B.WellSprite} not found";
            _frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            if (_frame == null) return $"ERROR: {B.FrameSprite} not found";

            var catalog = EnsureRegionCatalog();
            BuildEntryPrefab();
            BuildListPrefab(catalog);
            BuildConfirmPrefab();
            string canvas = BuildGameMenu();
            if (canvas != null) return "ERROR: " + canvas;
            AssetDatabase.SaveAssets();

            string core = EditScene(CoreScene, scene => WireSaveSystem(scene, catalog));
            string menu = EditScene(MainMenuScene, scene => WireMainMenu(scene, catalog));
            string scale = UiScaleSetup.Apply();
            return $"Slate menus built (game menu, save list, save row, confirm card, region catalog); {core}; {menu}; scale setup: {scale.Split('\n')[0]}";
        }

        // ── Data ────────────────────────────────────────────────────────────────

        private static RegionCatalogSO EnsureRegionCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RegionCatalogSO>(RegionCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RegionCatalogSO>();
                AssetDatabase.CreateAsset(catalog, RegionCatalogPath);
            }
            var entries = new List<RegionCatalogSO.Entry>();
            foreach (var (scene, name) in Regions) entries.Add(new RegionCatalogSO.Entry { sceneName = scene, displayName = name });
            bool same = catalog.Regions.Count == entries.Count;
            for (int i = 0; same && i < entries.Count; i++)
                same = catalog.Regions[i].sceneName == entries[i].sceneName && catalog.Regions[i].displayName == entries[i].displayName;
            if (!same)
            {
                catalog.SetRegions(entries);
                EditorUtility.SetDirty(catalog);
            }
            return catalog;
        }

        // ── SaveSlotEntry.prefab: one 27C row ───────────────────────────────────

        private static void BuildEntryPrefab()
        {
            B.EditPrefab(EntryPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                foreach (var group in root.GetComponents<LayoutGroup>()) Object.DestroyImmediate(group);
                TwoListSlateLayoutBuilder.RemoveChild(rt, "RowButton");
                TwoListSlateLayoutBuilder.RemoveChild(rt, "DeleteButton");
                rt.sizeDelta = new Vector2(BlockW, SaveRowH);
                var layout = B.Get<LayoutElement>(rt);
                layout.minHeight = layout.preferredHeight = SaveRowH;
                layout.flexibleHeight = -1f;
                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true; // the click / hover target of the row

                var bar = B.Child(rt, "Bar");
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(6f, 0f);
                B.Flat(bar, UiSlate.Bone);
                bar.gameObject.SetActive(false);

                var well = B.Child(rt, "Well");
                well.anchorMin = well.anchorMax = new Vector2(0f, 0.5f);
                well.pivot = new Vector2(0f, 0.5f);
                well.anchoredPosition = new Vector2(WellX, 0f);
                well.sizeDelta = new Vector2(WellW, WellH);
                WellImage(well, UiSlate.WithAlpha(UiSlate.Bone, 0.55f), 1.33f);
                var thumbRt = B.Child(well, "Thumbnail");
                B.Stretch(thumbRt, 2f);
                var thumb = B.Get<RawImage>(thumbRt);
                thumb.raycastTarget = false;
                thumb.color = Color.white;
                thumbRt.gameObject.SetActive(false);

                // Name above the middle line, details under it; both grow with the row at large text sizes.
                var labelRt = B.Child(rt, "Label");
                labelRt.anchorMin = new Vector2(0f, 0.5f);
                labelRt.anchorMax = new Vector2(1f, 1f);
                labelRt.pivot = new Vector2(0f, 0f);
                labelRt.offsetMin = new Vector2(TextX, 2f);
                labelRt.offsetMax = new Vector2(-16f, -6f);
                var label = J.HeadingText(labelRt, _heading, LabelFont, UiSlate.Bone, TextAlignmentOptions.BottomLeft);
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.text = "Slot 1";

                var detailsRt = B.Child(rt, "Details");
                detailsRt.anchorMin = new Vector2(0f, 0f);
                detailsRt.anchorMax = new Vector2(1f, 0.5f);
                detailsRt.pivot = new Vector2(0f, 1f);
                detailsRt.offsetMin = new Vector2(TextX, 6f);
                detailsRt.offsetMax = new Vector2(-16f, -2f);
                var details = J.BodyText(detailsRt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
                details.overflowMode = TextOverflowModes.Ellipsis;
                details.text = "Alderath Camp · Level 4 · 12/12/2026 20:51 · played 6:19";

                // Verbs on the name line, right-aligned: the name is short, the details line keeps the full width.
                var verbs = B.Child(rt, "Verbs");
                verbs.anchorMin = verbs.anchorMax = new Vector2(1f, 1f);
                verbs.pivot = new Vector2(1f, 1f);
                verbs.anchoredPosition = new Vector2(-16f, -8f);
                verbs.sizeDelta = new Vector2(220f, 34f);
                var verbRow = B.Get<HorizontalLayoutGroup>(verbs);
                verbRow.childAlignment = TextAnchor.MiddleRight;
                verbRow.spacing = 10f;
                verbRow.childControlWidth = verbRow.childControlHeight = true;
                verbRow.childForceExpandWidth = verbRow.childForceExpandHeight = false;
                var verbFit = B.Get<ContentSizeFitter>(verbs);
                verbFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                verbFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
                var (primary, primaryLabel) = VerbButton(verbs, "Primary", "Load", UiSlate.Bone, 34f, 0f);
                var (delete, _) = VerbButton(verbs, "Delete", "Delete", UiSlate.Danger, 34f, 0f);
                verbs.gameObject.SetActive(false);

                var ui = B.Get<SaveSlotEntryUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_fill", fill);
                B.Ref(so, "_bar", bar.gameObject);
                B.Ref(so, "_thumbnail", thumb);
                B.Ref(so, "_labelText", label);
                B.Ref(so, "_detailsText", details);
                B.Ref(so, "_verbs", verbs.gameObject);
                B.Ref(so, "_primaryButton", primary);
                B.Ref(so, "_primaryLabel", primaryLabel);
                B.Ref(so, "_deleteButton", delete);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── SaveSlotList.prefab: title, Save · Load, rows ───────────────────────

        private static void BuildListPrefab(RegionCatalogSO catalog)
        {
            B.EditPrefab(ListPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                B.Stretch(rt, 0f); // the host places it (Game Menu column, main menu window)

                var title = TitleWord(rt, "Title", "Load game");
                var (saveWord, saveBar, loadWord, loadBar) = ModeWords(rt);

                var scroll = B.Child(rt, "Scroll");
                scroll.anchorMin = Vector2.zero;
                scroll.anchorMax = Vector2.one;
                scroll.pivot = new Vector2(0.5f, 0.5f);
                scroll.offsetMin = Vector2.zero;
                scroll.offsetMax = new Vector2(0f, -RowsTop);
                var scrollRect = B.Get<ScrollRect>(scroll);
                var viewport = B.Child(scroll, "Viewport");
                B.Stretch(viewport, 0f);
                var viewportImage = B.Get<Image>(viewport);
                viewportImage.sprite = null;
                viewportImage.color = Color.clear;
                viewportImage.raycastTarget = true; // wheel scrolling between rows
                B.Get<RectMask2D>(viewport);
                var content = B.Child(viewport, "Content");
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                var column = B.Get<VerticalLayoutGroup>(content);
                column.spacing = 0f;
                column.padding = new RectOffset(0, 0, 0, 0);
                column.childAlignment = TextAnchor.UpperLeft;
                column.childControlWidth = column.childControlHeight = true;
                column.childForceExpandWidth = true;
                column.childForceExpandHeight = false;
                var fit = B.Get<ContentSizeFitter>(content);
                fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scrollRect.content = content;
                scrollRect.viewport = viewport;
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = ScrollRect.MovementType.Clamped;
                scrollRect.scrollSensitivity = 30f;

                var ui = B.Get<SaveSlotListUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_titleText", title);
                B.Ref(so, "_saveWord", saveWord);
                B.Ref(so, "_saveWordBar", saveBar);
                B.Ref(so, "_loadWord", loadWord);
                B.Ref(so, "_loadWordBar", loadBar);
                B.Ref(so, "_rowContainer", content);
                B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<SaveSlotEntryUI>(EntryPrefab));
                B.Ref(so, "_regionCatalog", catalog);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>SAVE · LOAD sub-words on a hairline (20 px capitals, the active one bone over a 3 px bar).</summary>
        private static (Button, GameObject, Button, GameObject) ModeWords(RectTransform parent)
        {
            var modes = B.Child(parent, "Modes");
            B.TopLeft(modes, new Vector2(0f, ContentTop), new Vector2(BlockW, ModesH));
            var row = B.Get<HorizontalLayoutGroup>(modes);
            row.spacing = 30f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            row.padding = new RectOffset(0, 0, 0, 0);

            var line = B.Child(parent, "ModesLine");
            B.TopLeft(line, new Vector2(0f, ContentTop + ModesH - 1f), new Vector2(BlockW, 1f));
            B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.25f));

            var (save, saveBar) = ModeWord(modes, "SaveWord", "Save");
            var (load, loadBar) = ModeWord(modes, "LoadWord", "Load");
            return (save, saveBar, load, loadBar);
        }

        private static (Button, GameObject) ModeWord(RectTransform parent, string name, string label)
        {
            var rt = B.Child(parent, name);
            var image = B.Get<Image>(rt);
            image.sprite = null;
            image.color = Color.clear;
            image.raycastTarget = true;
            var fitter = B.Get<HorizontalLayoutGroup>(rt);
            fitter.childControlWidth = fitter.childControlHeight = true;
            fitter.childForceExpandWidth = false;
            fitter.childForceExpandHeight = true;
            fitter.padding = new RectOffset(0, 0, 0, 0);
            var text = J.HeadingText(B.Child(rt, "Label"), _heading, ModesFont, Color.white, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            var button = B.Get<Button>(rt);
            button.targetGraphic = text;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.TextSecond;
            colors.highlightedColor = UiSlate.Bone;
            colors.pressedColor = UiSlate.Bone;
            colors.selectedColor = UiSlate.TextSecond;
            colors.disabledColor = UiSlate.Bone;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var bar = B.Child(rt, "ActiveBar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 3f);
            B.Flat(bar, UiSlate.Bone);
            return (button, bar.gameObject);
        }

        // ── ConfirmDialog.prefab: the framed card ───────────────────────────────

        private static void BuildConfirmPrefab()
        {
            B.EditPrefab(ConfirmPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                B.Stretch(rt, 0f);
                TwoListSlateLayoutBuilder.RemoveChild(rt, "Window");
                var scrim = B.Get<Image>(rt);
                scrim.sprite = null;
                scrim.color = UiSlate.WithAlpha(UiSlate.Scrim, ConfirmScrimAlpha);
                scrim.raycastTarget = true; // nothing behind the card can be clicked

                var card = B.Child(rt, "Card");
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
                card.anchoredPosition = Vector2.zero;
                card.sizeDelta = new Vector2(CardW, 200f);
                var cardImage = B.Get<Image>(card);
                cardImage.sprite = null;
                cardImage.color = UiSlate.Slate;
                cardImage.raycastTarget = true;
                var column = B.Get<VerticalLayoutGroup>(card);
                column.padding = new RectOffset(28, 28, 26, 26);
                column.spacing = 20f;
                column.childAlignment = TextAnchor.UpperCenter;
                column.childControlWidth = column.childControlHeight = true;
                column.childForceExpandWidth = true;
                column.childForceExpandHeight = false;
                var fit = B.Get<ContentSizeFitter>(card);
                fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                B.Frame(card, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);                  // 2 px
                B.Frame(card, "Hairline", _frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

                var message = J.BodyText(B.Child(card, "Message"), _body, MessageFont, UiSlate.Bone, TextAlignmentOptions.Center);
                message.textWrappingMode = TextWrappingModes.Normal;
                message.lineSpacing = 8f;
                message.text = "Overwrite Slot 1? The game saved there will be lost.";
                message.transform.SetSiblingIndex(0);

                var buttons = B.Child(card, "Buttons");
                buttons.SetSiblingIndex(1);
                var row = B.Get<HorizontalLayoutGroup>(buttons);
                row.spacing = 12f;
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                var rowLayout = B.Get<LayoutElement>(buttons);
                rowLayout.minHeight = rowLayout.preferredHeight = ButtonH;

                var (yes, yesLabel) = VerbButton(buttons, "YesButton", "Overwrite", UiSlate.Bone, ButtonH, ButtonMinW, "Enter");
                var (no, _) = VerbButton(buttons, "NoButton", "Cancel", UiSlate.Bone, ButtonH, ButtonMinW, "Esc");

                var ui = B.Get<ConfirmDialogUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_messageText", message);
                B.Ref(so, "_yesButton", yes);
                B.Ref(so, "_yesLabel", yesLabel);
                B.Ref(so, "_yesKeyCap", yes.transform.Find("Key").gameObject);
                B.Ref(so, "_noButton", no);
                so.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);
            });
        }

        // ── UICanvas/GameMenu: the 26A column ───────────────────────────────────

        private static string BuildGameMenu()
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var menuT = root.transform.Find("GameMenu");
                var menu = menuT != null ? menuT.GetComponent<GameMenuUI>() : null;
                if (menu == null) { error = "UICanvas/GameMenu (GameMenuUI) not found"; return; }
                var panel = (RectTransform)menuT.Find("Panel");
                if (panel == null) { error = "GameMenu/Panel not found"; return; }

                B.Stretch(panel, 0f);
                // The HUD hides while the menu is open (the world is dimmed and paused; the clock would cover PAUSED).
                var hud = root.GetComponentInChildren<HudVisibilityUI>(true);
                if (hud == null) { error = "UICanvas HudVisibilityUI (Game) not found"; return; }
                var hider = new SerializedObject(B.Get<HideHudWhileOpen>(panel));
                B.Ref(hider, "_hud", hud);
                hider.ApplyModifiedPropertiesWithoutUndo();
                var scrim = B.Get<Image>(panel);
                scrim.sprite = null;
                scrim.color = UiSlate.WithAlpha(UiSlate.Scrim, ScrimAlpha);
                scrim.raycastTarget = true;

                var column = B.Child(panel, "Column");
                B.TopLeft(column, new Vector2(ColumnX, 0f), new Vector2(ColumnW, 1080f));
                var columnImage = B.Get<Image>(column);
                columnImage.sprite = null;
                columnImage.color = UiSlate.WithAlpha(UiSlate.Slate, 0.92f);
                columnImage.raycastTarget = true;
                B.VLine(column, "EdgeL", 0f, 2f, UiSlate.Bone);
                B.VLine(column, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);

                // First run: move the shared list and Options out of the old centred window, drop the rest.
                var window = panel.Find("Window");
                SaveSlotListUI list = menuT.GetComponentInChildren<SaveSlotListUI>(true);
                OptionsUI options = menuT.GetComponentInChildren<OptionsUI>(true);
                if (list == null || options == null) { error = "GameMenu SaveSlotList / OptionsUI not found"; return; }
                list.transform.SetParent(column, false);
                options.transform.SetParent(column, false);
                if (window != null) Object.DestroyImmediate(window.gameObject);

                var main = B.Child(column, "MainButtons");
                PlaceBlock(main);
                foreach (var group in main.GetComponents<LayoutGroup>()) Object.DestroyImmediate(group);
                TitleWord(main, "Title", "Game menu");
                var rows = B.Child(main, "Rows");
                B.TopLeft(rows, new Vector2(0f, ContentTop), new Vector2(BlockW, BlockH - ContentTop));
                var rowsLayout = B.Get<VerticalLayoutGroup>(rows);
                rowsLayout.spacing = 0f;
                rowsLayout.childAlignment = TextAnchor.UpperLeft;
                rowsLayout.childControlWidth = rowsLayout.childControlHeight = true;
                rowsLayout.childForceExpandWidth = true;
                rowsLayout.childForceExpandHeight = false;
                var resume = MenuRow(rows, "ResumeButton", "Resume", "Esc");
                var save = MenuRow(rows, "SaveButton", "Save game", null);
                var blocked = SaveBlockedLine(rows);
                var load = MenuRow(rows, "LoadButton", "Load game", null);
                var optionsRow = MenuRow(rows, "OptionsButton", "Options", null);
                var quit = MenuRow(rows, "QuitButton", "Quit", null);
                string[] order = { "ResumeButton", "SaveButton", "SaveBlockedText", "LoadButton", "OptionsButton", "QuitButton" };
                for (int i = 0; i < order.Length; i++) rows.Find(order[i]).SetSiblingIndex(i);

                var listRt = (RectTransform)list.transform;
                PlaceBlock(listRt);
                listRt.gameObject.SetActive(false);
                StyleOptions((RectTransform)options.transform);
                options.gameObject.SetActive(false);

                var back = MenuRow(column, "BackButton", "Back", "Esc");
                B.TopLeft((RectTransform)back.transform, new Vector2(BlockX, BackY), new Vector2(BlockW, MenuRowH));
                back.gameObject.SetActive(false);

                var paused = B.Child(panel, "Paused");
                paused.anchorMin = paused.anchorMax = paused.pivot = new Vector2(1f, 1f);
                paused.anchoredPosition = new Vector2(-PausedRight + PausedTrail, -PausedTop);
                paused.sizeDelta = new Vector2(200f, 30f);
                var pausedText = J.HeadingText(paused, _heading, PausedFont, UiSlate.TextSecond, TextAlignmentOptions.TopRight);
                pausedText.characterSpacing = 15f; // 3 px at 20 px
                pausedText.margin = new Vector4(0f, 0f, PausedTrail, 0f); // room for the spacing after the last letter
                pausedText.text = "Paused";
                column.SetSiblingIndex(0);
                paused.SetSiblingIndex(1);

                var so = new SerializedObject(menu);
                B.Ref(so, "_panel", panel.gameObject);
                B.Ref(so, "_mainButtons", main.gameObject);
                B.Ref(so, "_resumeButton", resume);
                B.Ref(so, "_saveButton", save);
                B.Ref(so, "_saveBlockedText", blocked);
                B.Ref(so, "_loadButton", load);
                B.Ref(so, "_optionsButton", optionsRow);
                B.Ref(so, "_quitButton", quit);
                B.Ref(so, "_saveSlotList", list);
                B.Ref(so, "_optionsPanel", options);
                B.Ref(so, "_backButton", back);
                so.ApplyModifiedPropertiesWithoutUndo();
                panel.gameObject.SetActive(false);
            });
            return error;
        }

        private static void PlaceBlock(RectTransform block) =>
            B.TopLeft(block, new Vector2(BlockX, BlockY), new Vector2(BlockW, BlockH));

        /// <summary>One menu word row: 56 tall, heading 26, hover / focus = picked-row fill + 6 px bone bar, optional key cap.</summary>
        private static Button MenuRow(RectTransform parent, string name, string label, string key)
        {
            var rt = B.Child(parent, name);
            rt.sizeDelta = new Vector2(BlockW, MenuRowH);
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = MenuRowH;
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

            var labelRt = B.Child(rt, "Label");
            B.Stretch(labelRt, 0f);
            labelRt.offsetMin = new Vector2(WordInset, 0f);
            labelRt.offsetMax = new Vector2(key != null ? -110f : -16f, 0f);
            var text = J.HeadingText(labelRt, _heading, MenuFont, UiSlate.WithAlpha(UiSlate.Bone, 0.85f), TextAlignmentOptions.MidlineLeft);
            text.text = label;

            if (key != null)
            {
                var cap = KeyCap(rt, "Key", key);
                cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(1f, 0.5f);
                cap.anchoredPosition = new Vector2(-16f, 0f);
                var capFit = B.Get<ContentSizeFitter>(cap);
                capFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                capFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
                cap.sizeDelta = new Vector2(cap.sizeDelta.x, KeyH);
            }

            var row = B.Get<SlateMenuRowUI>(rt);
            var so = new SerializedObject(row);
            B.Ref(so, "_fill", fill);
            B.Ref(so, "_bar", bar.gameObject);
            B.Ref(so, "_label", text);
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        private static TMP_Text SaveBlockedLine(RectTransform rows)
        {
            var rt = B.Child(rows, "SaveBlockedText");
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = 30f;
            var text = J.BodyText(rt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            text.margin = new Vector4(WordInset, 0f, 16f, 0f);
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.text = "Can't save during a conversation";
            rt.gameObject.SetActive(false);
            return text;
        }

        /// <summary>Options in the column: its title as a column title, the existing rows recoloured (content is its own spec).</summary>
        private static void StyleOptions(RectTransform options)
        {
            PlaceBlock(options);
            var image = options.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.color = Color.clear;
                image.raycastTarget = false;
            }
            TitleWord(options, "Title", "Options");

            int index = 0;
            foreach (Transform child in options)
            {
                var slider = child.GetComponentInChildren<Slider>(true);
                if (slider == null) continue;
                var rowRt = (RectTransform)child;
                B.TopLeft(rowRt, new Vector2(0f, ContentTop + index * MenuRowH), new Vector2(BlockW, MenuRowH));
                index++;
                var label = child.Find("Label");
                if (label != null)
                {
                    var t = J.BodyText((RectTransform)label, _body, 20f, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                    t.margin = new Vector4(WordInset, 0f, 0f, 0f);
                }
                var value = child.Find("Value");
                if (value != null) J.BodyText((RectTransform)value, _body, 20f, UiSlate.Bone, TextAlignmentOptions.MidlineRight);
                StyleSlider(slider);
            }
        }

        private static void StyleSlider(Slider slider)
        {
            var background = slider.transform.Find("Background");
            if (background != null) WellImage((RectTransform)background, UiSlate.WithAlpha(UiSlate.Bone, 0.55f), 1.33f);
            if (slider.fillRect != null) B.Flat(slider.fillRect, UiSlate.Bone);
            if (slider.handleRect != null)
            {
                var handle = B.Flat(slider.handleRect, UiSlate.Bone);
                handle.raycastTarget = true;
                slider.handleRect.sizeDelta = new Vector2(10f, slider.handleRect.sizeDelta.y);
                slider.targetGraphic = handle;
            }
            slider.transition = Selectable.Transition.None;
        }

        // ── Shared parts ────────────────────────────────────────────────────────

        /// <summary>Column title: heading 26 capitals over a 4 px bone bar as wide as the word, on a hairline.</summary>
        private static TMP_Text TitleWord(RectTransform parent, string name, string label)
        {
            var rt = B.Child(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(300f, TitleH);
            var text = J.HeadingText(rt, _heading, TitleFont, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            var fit = B.Get<ContentSizeFitter>(rt);
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var bar = B.Child(rt, "Bar");
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 4f);
            B.Flat(bar, UiSlate.Bone);

            var line = B.Child(parent, name + "Line");
            B.TopLeft(line, new Vector2(0f, TitleH - 1f), new Vector2(BlockW, 1f));
            line.anchorMax = new Vector2(1f, 1f); // full block width wherever the block is placed
            line.sizeDelta = new Vector2(0f, 1f);
            B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            return text;
        }

        /// <summary>
        /// Button on a well with a 1.5 px bone edge: optional key cap, then the verb in the body face. Hover brightens
        /// the verb. Returns the button and its verb label.
        /// </summary>
        private static (Button, TMP_Text) VerbButton(RectTransform parent, string name, string verb, Color color,
                                                     float height, float minWidth, string key = null)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = height;
            layout.minWidth = minWidth;
            WellImage(rt, UiSlate.Bone, 1.33f).raycastTarget = true;
            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.padding = new RectOffset(key != null ? 8 : 14, 16, 0, 0); // a key cap sits inset in the button
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            if (key != null) KeyCap(rt, "Key", key);
            else TwoListSlateLayoutBuilder.RemoveChild(rt, "Key");
            var labelRt = B.Child(rt, "Label");
            var label = J.BodyText(labelRt, _body, height >= ButtonH ? 20f : B.Body, color, TextAlignmentOptions.Center);
            label.text = verb;
            labelRt.SetAsLastSibling();

            var button = B.Get<Button>(rt);
            button.targetGraphic = label;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.85f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.selectedColor = new Color(1f, 1f, 1f, 0.85f);
            colors.disabledColor = UiSlate.WithAlpha(Color.white, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // Enter is the card's, never a selected button's
            return (button, label);
        }

        /// <summary>Key cap: 30 tall, at least 30 wide, 1.5 px edge on a well, heading 18 capitals.</summary>
        private static RectTransform KeyCap(RectTransform parent, string name, string key)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minWidth = KeyH;
            layout.minHeight = layout.preferredHeight = KeyH;
            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.padding = new RectOffset(8, 8, 0, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            WellImage(rt, UiSlate.Bone, 1.33f);
            var text = J.HeadingText(B.Child(rt, "Text"), _heading, UiSlate.MIN_TEXT_SIZE, UiSlate.Bone, TextAlignmentOptions.Center);
            text.characterSpacing = 2f;
            text.text = key;
            rt.SetAsFirstSibling();
            return rt;
        }

        private static Image WellImage(RectTransform rt, Color edge, float multiplier)
        {
            var image = B.Get<Image>(rt);
            image.sprite = _well;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = edge;
            image.raycastTarget = false;
            return image;
        }

        // ── Scenes ──────────────────────────────────────────────────────────────

        /// <summary>Opens a scene (additively when closed), edits it, saves it unless it already had unsaved edits.</summary>
        private static string EditScene(string path, System.Func<Scene, string> edit)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            bool wasDirty = wasOpen && scene.isDirty;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                string result = edit(scene);
                if (result == null) return $"{scene.name}: nothing to change";
                if (wasOpen && wasDirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    return $"{scene.name}: {result} (scene had unsaved edits: not saved, save it yourself)";
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return $"{scene.name}: {result}";
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string WireSaveSystem(Scene scene, RegionCatalogSO catalog)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                var save = go.GetComponentInChildren<SaveSystem>(true);
                if (save == null) continue;
                var so = new SerializedObject(save);
                var prop = so.FindProperty("_regionCatalog");
                if (prop.objectReferenceValue == catalog) return null;
                prop.objectReferenceValue = catalog;
                so.ApplyModifiedPropertiesWithoutUndo();
                return "SaveSystem._regionCatalog wired";
            }
            return "WARNING: no SaveSystem found";
        }

        private static string WireMainMenu(Scene scene, RegionCatalogSO catalog)
        {
            var changes = new List<string>();
            foreach (var go in scene.GetRootGameObjects())
            {
                var menu = go.GetComponentInChildren<MainMenuUI>(true);
                if (menu != null)
                {
                    var so = new SerializedObject(menu);
                    var prop = so.FindProperty("_regionCatalog");
                    if (prop.objectReferenceValue != catalog)
                    {
                        prop.objectReferenceValue = catalog;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        changes.Add("MainMenuUI._regionCatalog wired");
                    }
                }
                var list = go.GetComponentInChildren<SaveSlotListUI>(true);
                if (list != null)
                {
                    // Inside the start menu's 1000 × 920 window, above its Back button (the main menu is its own spec).
                    var rt = (RectTransform)list.transform;
                    var wantPos = new Vector2(60f, -40f);
                    var wantSize = new Vector2(880f, 760f);
                    if (rt.anchorMin != new Vector2(0f, 1f) || rt.anchorMax != new Vector2(0f, 1f) || rt.pivot != new Vector2(0f, 1f)
                        || rt.anchoredPosition != wantPos || rt.sizeDelta != wantSize)
                    {
                        B.TopLeft(rt, new Vector2(wantPos.x, -wantPos.y), wantSize);
                        changes.Add("SaveSlotList placed in the window");
                    }
                }
            }
            return changes.Count == 0 ? null : string.Join(", ", changes);
        }
    }
}
