using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using J = Game.Editor.JournalSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// The death screen, the sleep card, the loading screen (UICanvas), the origin row prefab and the main menu
    /// (MainMenu.unity) in Slate &amp; Bone (spec-death-main-menu-origin-sleep-loading-slate-and-bone; UX picks 28A, 29B,
    /// 30B, the sleep card and 31A, decision log entries 24 / 26, mockup b-compare-9). Run by <see cref="Build"/>.
    /// </summary>
    public static partial class MenusSlateLayoutBuilder
    {
        private const string OriginRowPrefab = "Assets/_Game/Prefabs/UI/SlateMenuRow.prefab";

        // Death (28A, mockup .dt / .last): the column without a title row, content at y 122.
        private const float DeathContentY = 122f, DeathTitleFont = 64f, DeathTitleH = 84f, DeathTitleInset = 14f;
        private const float LastSaveH = 54f, DeathWashAlpha = 0.65f;

        // Main menu (29B, mockup .bare-l / .big / .mw.bare / .last).
        private const float BareX = 110f, BareY = 220f, BareW = 520f, BareBlockW = 1000f, BareTitleFont = 72f, BareTitleH = 118f;
        private const float BareRowH = 64f, BareFont = 34f, BareInset = 28f, ContinueLineH = 34f, KeyArtScrimAlpha = 0.45f;

        // Origin page (30B; DESIGN.md page: x 968, y 60, 880 × 960, padding 44).
        private const float PageX = 968f, PageY = 60f, PageW = 880f, PageH = 960f, PagePad = 44f, PageGap = 34f;
        private const float PaintingW = 320f, PaintingAspect = 896f / 1200f, PageTitleFont = 40f, ProseFont = 20f;

        // Sleep card (mockup .card / .slp / .kc).
        private const float SleepCardW = 520f, StepCap = 52f, PickerH = 90f, SleepTargetFont = 34f;

        // Loading (31A, mockup .load).
        private const float LoadingRight = 80f, LoadingBottom = 70f, LoadingFont = 28f, LoadingTrail = 4f;

        // ── UICanvas: death, sleep, loading ─────────────────────────────────────

        private static string BuildCanvasScreens(RegionCatalogSO catalog)
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var hud = root.GetComponentInChildren<HudVisibilityUI>(true);
                if (hud == null) { error = "UICanvas HudVisibilityUI (Game) not found"; return; }
                error = BuildDeath(root.transform, hud, catalog) ?? BuildSleep(root.transform) ?? BuildLoading(root.transform);
            });
            return error;
        }

        private static string BuildDeath(Transform root, HudVisibilityUI hud, RegionCatalogSO catalog)
        {
            var screen = root.Find("DeathScreen");
            var ui = screen != null ? screen.GetComponent<DeathScreenUI>() : null;
            if (ui == null) return "UICanvas/DeathScreen (DeathScreenUI) not found";
            var panel = (RectTransform)screen.Find("Panel");
            if (panel == null) return "DeathScreen/Panel not found";

            // First run: the old centred button column.
            var old = panel.Find("Column");
            if (old != null && old.GetComponent<VerticalLayoutGroup>() != null) Object.DestroyImmediate(old.gameObject);

            B.Stretch(panel, 0f);
            var wash = B.Get<Image>(panel);
            wash.sprite = null;
            wash.color = UiSlate.WithAlpha(UiSlate.DeathWash, DeathWashAlpha);
            wash.raycastTarget = true;
            var hider = new SerializedObject(B.Get<HideHudWhileOpen>(panel));
            B.Ref(hider, "_hud", hud);
            hider.ApplyModifiedPropertiesWithoutUndo();

            var column = SlateColumn(panel, "Column");
            var content = B.Child(column, "Content");
            B.TopLeft(content, new Vector2(BlockX, DeathContentY), new Vector2(BlockW, BackY - DeathContentY));
            var stack = B.Get<VerticalLayoutGroup>(content);
            stack.spacing = 0f;
            stack.padding = new RectOffset(0, 0, 0, 0);
            stack.childAlignment = TextAnchor.UpperLeft;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            var titleRt = B.Child(content, "Title");
            var titleLayout = B.Get<LayoutElement>(titleRt);
            titleLayout.minHeight = DeathTitleH;
            titleLayout.preferredHeight = -1f; // grows with the text size
            var title = J.HeadingText(titleRt, _heading, DeathTitleFont, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
            title.characterSpacing = 2.3f; // 1.5 px at 64 px
            title.margin = new Vector4(DeathTitleInset, 0f, 0f, 0f);
            title.text = "You are dead";

            var lastRt = B.Child(content, "LastSave");
            var lastLayout = B.Get<LayoutElement>(lastRt);
            lastLayout.minHeight = LastSaveH;
            lastLayout.preferredHeight = -1f;
            var last = J.BodyText(lastRt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            last.margin = new Vector4(WordInset, 4f, 16f, 30f); // the gap above the rows is part of the line's box
            last.textWrappingMode = TextWrappingModes.Normal; // two lines at large text sizes, never cut
            last.text = "Last save: Slot 1 · Alderath Camp · 4 minutes ago";

            var loadLast = MenuRow(content, "LoadLastButton", "Load last save", null);
            var loadQuick = MenuRow(content, "LoadQuickButton", "Load quicksave", null);
            var restart = MenuRow(content, "RestartButton", "Restart", null);
            var quit = MenuRow(content, "QuitButton", "Quit to main menu", null);
            string[] order = { "Title", "LastSave", "LoadLastButton", "LoadQuickButton", "RestartButton", "QuitButton" };
            for (int i = 0; i < order.Length; i++) content.Find(order[i]).SetSiblingIndex(i);

            var so = new SerializedObject(ui);
            B.Ref(so, "_panel", panel.gameObject);
            B.Ref(so, "_loadLastButton", loadLast);
            B.Ref(so, "_loadQuickButton", loadQuick);
            B.Ref(so, "_restartButton", restart);
            B.Ref(so, "_quitButton", quit);
            B.Ref(so, "_lastSaveText", last);
            B.Ref(so, "_regionCatalog", catalog);
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return null;
        }

        private static string BuildSleep(Transform root)
        {
            var screen = root.Find("SleepScreen");
            var ui = screen != null ? screen.GetComponent<SleepUI>() : null;
            if (ui == null) return "UICanvas/SleepScreen (SleepUI) not found";
            var panel = (RectTransform)screen.Find("Panel");
            if (panel == null) return "SleepScreen/Panel not found";

            var window = panel.Find("Window"); // first run: the old grey window
            if (window != null) Object.DestroyImmediate(window.gameObject);

            B.Stretch(panel, 0f);
            var scrim = B.Get<Image>(panel);
            scrim.sprite = null;
            scrim.color = UiSlate.WithAlpha(UiSlate.Scrim, ConfirmScrimAlpha);
            scrim.raycastTarget = true;

            var card = B.Child(panel, "Card");
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(SleepCardW, 260f);
            var cardImage = B.Get<Image>(card);
            cardImage.sprite = null;
            cardImage.color = UiSlate.Slate;
            cardImage.raycastTarget = true;
            var stack = B.Get<VerticalLayoutGroup>(card);
            stack.padding = new RectOffset(28, 28, 24, 26);
            stack.spacing = 14f;
            stack.childAlignment = TextAnchor.UpperCenter;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            var fit = B.Get<ContentSizeFitter>(card);
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            B.Frame(card, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);
            B.Frame(card, "Hairline", _frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

            var headerRt = B.Child(card, "Header");
            var headerLayout = B.Get<LayoutElement>(headerRt);
            headerLayout.minHeight = headerLayout.preferredHeight = 28f;
            var header = J.BodyText(headerRt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            header.text = "Day 3 · 22:40";

            var picker = B.Child(card, "Picker");
            var pickerLayout = B.Get<LayoutElement>(picker);
            pickerLayout.minHeight = pickerLayout.preferredHeight = PickerH;
            var row = B.Get<HorizontalLayoutGroup>(picker);
            row.spacing = 20f;
            row.padding = new RectOffset(0, 0, 0, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var minus = StepButton(picker, "MinusButton", false);
            var target = B.Child(picker, "Target");
            var targetLayout = B.Get<LayoutElement>(target);
            targetLayout.flexibleWidth = 1f;
            targetLayout.minHeight = targetLayout.preferredHeight = PickerH;
            var targetStack = B.Get<VerticalLayoutGroup>(target);
            targetStack.spacing = 2f;
            targetStack.padding = new RectOffset(0, 0, 0, 0);
            targetStack.childAlignment = TextAnchor.MiddleCenter;
            targetStack.childControlWidth = targetStack.childControlHeight = true;
            targetStack.childForceExpandWidth = true;
            targetStack.childForceExpandHeight = false;
            var targetText = J.HeadingText(B.Child(target, "TargetText"), _heading, SleepTargetFont, UiSlate.Bone, TextAlignmentOptions.Center);
            targetText.text = "Sleep until 06:00";
            var hoursText = J.BodyText(B.Child(target, "HoursText"), _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.Center);
            hoursText.text = "7 hours";
            var plus = StepButton(picker, "PlusButton", true);
            minus.transform.SetSiblingIndex(0);
            target.SetSiblingIndex(1);
            plus.transform.SetSiblingIndex(2);

            var buttons = B.Child(card, "Buttons");
            var buttonsRow = B.Get<HorizontalLayoutGroup>(buttons);
            buttonsRow.spacing = 12f;
            buttonsRow.childAlignment = TextAnchor.MiddleCenter;
            buttonsRow.childControlWidth = buttonsRow.childControlHeight = true;
            buttonsRow.childForceExpandWidth = buttonsRow.childForceExpandHeight = false;
            var buttonsLayout = B.Get<LayoutElement>(buttons);
            buttonsLayout.minHeight = buttonsLayout.preferredHeight = ButtonH;
            var (sleep, _) = VerbButton(buttons, "SleepButton", "Sleep", UiSlate.Bone, ButtonH, ButtonMinW, "Enter");
            var (getUp, _) = VerbButton(buttons, "CancelButton", "Get up", UiSlate.Bone, ButtonH, ButtonMinW, "Esc");
            headerRt.SetSiblingIndex(0);
            picker.SetSiblingIndex(1);
            buttons.SetSiblingIndex(2);

            var so = new SerializedObject(ui);
            B.Ref(so, "_panel", panel.gameObject);
            B.Ref(so, "_headerText", header);
            B.Ref(so, "_targetText", targetText);
            B.Ref(so, "_hoursText", hoursText);
            B.Ref(so, "_minusButton", minus);
            B.Ref(so, "_plusButton", plus);
            B.Ref(so, "_sleepButton", sleep);
            B.Ref(so, "_cancelButton", getUp);
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return null;
        }

        /// <summary>− / + key-cap square: a 52 px well with a 2 px bone edge, the sign drawn as strokes (no glyph).</summary>
        private static Button StepButton(RectTransform parent, string name, bool plus)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minWidth = layout.preferredWidth = StepCap;
            layout.minHeight = layout.preferredHeight = StepCap;
            var image = WellImage(rt, UiSlate.Bone, 1f);
            image.raycastTarget = true;
            var bar = B.Child(rt, "Bar");
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(20f, 3f);
            B.Flat(bar, UiSlate.Bone);
            if (plus)
            {
                var stem = B.Child(rt, "Stem");
                stem.anchorMin = stem.anchorMax = stem.pivot = new Vector2(0.5f, 0.5f);
                stem.anchoredPosition = Vector2.zero;
                stem.sizeDelta = new Vector2(3f, 20f);
                B.Flat(stem, UiSlate.Bone);
            }
            var button = B.Get<Button>(rt);
            button.targetGraphic = image;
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
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // Enter / Space stay on Sleep
            return button;
        }

        private static string BuildLoading(Transform root)
        {
            var overlay = root.Find("LoadingOverlay");
            if (overlay == null || overlay.GetComponent<LoadingOverlayUI>() == null) return "UICanvas/LoadingOverlay (LoadingOverlayUI) not found";
            var panel = (RectTransform)overlay.Find("Panel");
            if (panel == null) return "LoadingOverlay/Panel not found";
            B.Stretch(panel, 0f);
            var black = B.Get<Image>(panel);
            black.sprite = null;
            black.color = Color.black;
            black.raycastTarget = true;

            var textRt = B.Child(panel, "Text");
            textRt.anchorMin = textRt.anchorMax = textRt.pivot = new Vector2(1f, 0f);
            textRt.anchoredPosition = new Vector2(-LoadingRight + LoadingTrail, LoadingBottom);
            textRt.sizeDelta = new Vector2(500f, 40f);
            textRt.localRotation = Quaternion.identity;
            textRt.localScale = Vector3.one;
            var text = J.HeadingText(textRt, _heading, LoadingFont, UiSlate.TextSecond, TextAlignmentOptions.BottomRight);
            text.characterSpacing = LoadingTrail / LoadingFont * 100f; // 4 px
            text.margin = new Vector4(0f, 0f, LoadingTrail, 0f);        // room for the spacing after the last letter
            // The old text kept the kern feature: the dynamic heading font's pairs pulled L-O-A-D together. Headings
            // built fresh have none.
            text.fontFeatures.Clear();
            text.text = "Loading…";
            return null;
        }

        // ── SlateMenuRow.prefab: the origin pick's row ──────────────────────────

        private static void BuildOriginRowPrefab()
        {
            B.EditPrefab(OriginRowPrefab, "SlateMenuRow", root =>
                StyleMenuRow((RectTransform)root.transform, "Origin", null, MenuRowH, MenuFont, BlockW, WordInset));
        }

        // ── MainMenu.unity ──────────────────────────────────────────────────────

        private static string BuildMainMenu(MainMenuUI menu, RegionCatalogSO catalog)
        {
            var canvas = (RectTransform)menu.transform;
            var list = menu.GetComponentInChildren<SaveSlotListUI>(true);
            var origin = menu.GetComponentInChildren<OriginPickUI>(true);
            var confirm = menu.GetComponentInChildren<ConfirmDialogUI>(true);
            if (list == null || origin == null) return "WARNING: MainMenuCanvas SaveSlotList / OriginPick not found";

            // First run: lift the list and the origin pick out of the old centred window, drop the rest.
            var window = canvas.Find("Window");
            if (window != null)
            {
                list.transform.SetParent(canvas, false);
                origin.transform.SetParent(canvas, false);
                for (int i = origin.transform.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(origin.transform.GetChild(i).gameObject);
                Object.DestroyImmediate(window.gameObject);
            }

            var keyArtSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuKeyArtCapture.KeyArtPath);
            var keyArtRt = B.Child(canvas, "KeyArt");
            B.Stretch(keyArtRt, 0f);
            var keyArt = B.Get<Image>(keyArtRt);
            keyArt.sprite = keyArtSprite;
            keyArt.color = keyArtSprite != null ? Color.white : UiSlate.Slate;
            keyArt.preserveAspect = false;
            keyArt.raycastTarget = false;
            var envelope = B.Get<AspectRatioFitter>(keyArtRt);
            envelope.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            envelope.aspectRatio = 16f / 9f;
            var scrimRt = B.Child(canvas, "KeyArtScrim");
            B.Stretch(scrimRt, 0f);
            B.Flat(scrimRt, UiSlate.WithAlpha(UiSlate.Scrim, KeyArtScrimAlpha));

            var (main, newGame, cont, continueRow, continueLine, load, options, quit) = BareWords(canvas);

            var column = SlateColumn(canvas, "Column");
            list.transform.SetParent(column, false);
            PlaceBlock((RectTransform)list.transform);
            list.gameObject.SetActive(false);
            var optionsPanel = column.GetComponentInChildren<OptionsUI>(true) ?? CopyOptions(column);
            if (optionsPanel == null) return "WARNING: UICanvas OptionsUI not found to copy";
            StyleOptions((RectTransform)optionsPanel.transform);
            optionsPanel.gameObject.SetActive(false);
            var back = MenuRow(column, "BackButton", "Back", "Esc");
            B.TopLeft((RectTransform)back.transform, new Vector2(BlockX, BackY), new Vector2(BlockW, MenuRowH));
            back.gameObject.SetActive(false);
            column.gameObject.SetActive(false);

            BuildOriginPick(origin);

            keyArtRt.SetSiblingIndex(0);
            scrimRt.SetSiblingIndex(1);
            main.SetSiblingIndex(2);
            column.SetSiblingIndex(3);
            origin.transform.SetSiblingIndex(4);
            if (confirm != null) confirm.transform.SetAsLastSibling();

            var so = new SerializedObject(menu);
            B.Ref(so, "_mainButtons", main.gameObject);
            B.Ref(so, "_newGameButton", newGame);
            B.Ref(so, "_continueButton", cont);
            B.Ref(so, "_continueRow", continueRow);
            B.Ref(so, "_continueDetailsText", continueLine);
            B.Ref(so, "_loadButton", load);
            B.Ref(so, "_optionsButton", options);
            B.Ref(so, "_quitButton", quit);
            B.Ref(so, "_keyArt", keyArt);
            B.Ref(so, "_column", column.gameObject);
            B.Ref(so, "_optionsPanel", optionsPanel);
            B.Ref(so, "_saveSlotList", list);
            B.Ref(so, "_backButton", back);
            B.Ref(so, "_regionCatalog", catalog);
            B.Ref(so, "_originPick", origin);
            so.ApplyModifiedPropertiesWithoutUndo();
            return keyArtSprite != null ? "main menu built" : "main menu built (WARNING: no key art, run Tools/UI/Capture Main Menu Key Art)";
        }

        /// <summary>29B: the game's name and the bare words at x 110, y 220; the newest-save line right under Continue.</summary>
        private static (RectTransform, Button, Button, SlateMenuRowUI, TMP_Text, Button, Button, Button) BareWords(RectTransform canvas)
        {
            var main = B.Child(canvas, "MainButtons");
            B.TopLeft(main, new Vector2(BareX, BareY), new Vector2(BareBlockW, 1080f - BareY));
            var stack = B.Get<VerticalLayoutGroup>(main);
            stack.spacing = 0f;
            stack.padding = new RectOffset(0, 0, 0, 0);
            stack.childAlignment = TextAnchor.UpperLeft;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = false;
            stack.childForceExpandHeight = false;

            var titleRt = B.Child(main, "Title");
            var titleLayout = B.Get<LayoutElement>(titleRt);
            titleLayout.minHeight = titleLayout.preferredHeight = BareTitleH;
            titleLayout.preferredWidth = BareBlockW;
            var title = J.HeadingText(titleRt, _heading, BareTitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            title.characterSpacing = 2f; // 1.5 px at 72 px
            title.text = "Echoes of the Fallen";

            var cont = BareRow(main, "ContinueButton", "Continue");
            var lineRt = B.Child(main, "ContinueDetails");
            var lineLayout = B.Get<LayoutElement>(lineRt);
            lineLayout.minHeight = ContinueLineH;
            lineLayout.preferredHeight = -1f;
            lineLayout.preferredWidth = BareW;
            var line = J.BodyText(lineRt, _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            line.margin = new Vector4(BareInset, 2f, 0f, 10f);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.text = "Slot 1 · Alderath Camp · Level 4 · 12/12/2026 20:51 · played 6:19";
            var newGame = BareRow(main, "NewGameButton", "New game");
            var load = BareRow(main, "LoadButton", "Load game");
            var options = BareRow(main, "OptionsButton", "Options");
            var quit = BareRow(main, "QuitButton", "Quit");
            string[] order = { "Title", "ContinueButton", "ContinueDetails", "NewGameButton", "LoadButton", "OptionsButton", "QuitButton" };
            for (int i = 0; i < order.Length; i++) main.Find(order[i]).SetSiblingIndex(i);
            return (main, newGame, cont, cont.GetComponent<SlateMenuRowUI>(), line, load, options, quit);
        }

        private static Button BareRow(RectTransform parent, string name, string label)
        {
            var button = MenuRow(parent, name, label, null, BareRowH, BareFont, BareW, BareInset);
            B.Get<LayoutElement>(button.transform).preferredWidth = BareW;
            return button;
        }

        /// <summary>The main menu's Options: a copy of the Esc menu's block (music / SFX), made once.</summary>
        private static OptionsUI CopyOptions(RectTransform column)
        {
            var source = PrefabUtility.LoadPrefabContents(CanvasPrefab);
            try
            {
                var options = source.GetComponentInChildren<OptionsUI>(true);
                if (options == null) return null;
                var copy = Object.Instantiate(options.gameObject, column, false);
                copy.name = "OptionsUI";
                return copy.GetComponent<OptionsUI>();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(source);
            }
        }

        /// <summary>30B: NEW GAME rows in the column (x 124, y 52) and the picked origin as a page (x 968, y 60).</summary>
        private static void BuildOriginPick(OriginPickUI origin)
        {
            var root = (RectTransform)origin.transform;
            B.Stretch(root, 0f);

            var rows = B.Child(root, "Rows");
            B.TopLeft(rows, new Vector2(ColumnX + BlockX, BlockY), new Vector2(BlockW, BlockH));
            TitleWord(rows, "Title", "New game");
            var list = B.Child(rows, "List");
            B.TopLeft(list, new Vector2(0f, ContentTop), new Vector2(BlockW, BlockH - ContentTop));
            var listStack = B.Get<VerticalLayoutGroup>(list);
            listStack.spacing = 0f;
            listStack.childAlignment = TextAnchor.UpperLeft;
            listStack.childControlWidth = listStack.childControlHeight = true;
            listStack.childForceExpandWidth = true;
            listStack.childForceExpandHeight = false;
            for (int i = list.childCount - 1; i >= 0; i--) Object.DestroyImmediate(list.GetChild(i).gameObject); // runtime rows

            var page = B.Child(root, "Page");
            B.TopLeft(page, new Vector2(PageX, PageY), new Vector2(PageW, PageH));
            var pageImage = B.Get<Image>(page);
            pageImage.sprite = null;
            pageImage.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            pageImage.raycastTarget = true;
            B.Frame(page, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);
            B.Frame(page, "Hairline", _frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            int pad = Mathf.RoundToInt(PagePad);
            var pageRow = B.Get<HorizontalLayoutGroup>(page);
            pageRow.padding = new RectOffset(pad, pad, pad, pad);
            pageRow.spacing = PageGap;
            pageRow.childAlignment = TextAnchor.UpperLeft;
            pageRow.childControlWidth = true;
            pageRow.childControlHeight = false; // the painting keeps its own height, top-aligned
            pageRow.childForceExpandWidth = pageRow.childForceExpandHeight = false;

            var paintingRt = B.Child(page, "Artwork");
            paintingRt.sizeDelta = new Vector2(PaintingW, PaintingW / PaintingAspect);
            var paintingLayout = B.Get<LayoutElement>(paintingRt);
            paintingLayout.minWidth = paintingLayout.preferredWidth = PaintingW;
            var painting = B.Get<Image>(paintingRt);
            painting.color = Color.white;
            painting.preserveAspect = true;
            painting.raycastTarget = false;

            var text = B.Child(page, "Text");
            text.sizeDelta = new Vector2(PageW - 2f * PagePad - PaintingW - PageGap, PageH - 2f * PagePad);
            var textLayout = B.Get<LayoutElement>(text);
            textLayout.flexibleWidth = 1f;
            var textStack = B.Get<VerticalLayoutGroup>(text);
            textStack.spacing = 12f;
            textStack.padding = new RectOffset(0, 0, 0, 0);
            textStack.childAlignment = TextAnchor.UpperLeft;
            textStack.childControlWidth = textStack.childControlHeight = true;
            textStack.childForceExpandWidth = true;
            textStack.childForceExpandHeight = false;

            var name = J.HeadingText(B.Child(text, "Name"), _heading, PageTitleFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.characterSpacing = 3.75f; // 1.5 px at 40 px
            name.text = "Joiner's Apprentice";
            var description = J.BodyText(B.Child(text, "Description"), _body, ProseFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.lineSpacing = 12f; // ~1.5 line height
            description.text = "You did the fine work in a joiner's shop: cabinets, chests and strongboxes, and the locks set into them. Your hands are quick, and you know where a lock gives.";
            var bonus = StatLine(text, "Bonus", "Bonus", "Dexterity +10");
            var skill = StatLine(text, "Skill", "Skill", "Beginner Lockpicking");
            var headerRt = B.Child(text, "BelongingsHeader");
            var header = J.HeadingText(headerRt, _heading, B.Body, UiSlate.TextSecond, TextAlignmentOptions.BottomLeft);
            header.textWrappingMode = TextWrappingModes.Normal;
            header.margin = new Vector4(0f, 10f, 0f, 0f);
            header.text = OriginPickUI.BELONGINGS_HEADER;
            var ruleRt = B.Child(text, "BelongingsLine");
            var ruleLayout = B.Get<LayoutElement>(ruleRt);
            ruleLayout.minHeight = ruleLayout.preferredHeight = 1f;
            B.Flat(ruleRt, UiSlate.WithAlpha(UiSlate.Bone, 0.25f));
            var belongings = J.BodyText(B.Child(text, "Belongings"), _body, ProseFont, UiSlate.Bone, TextAlignmentOptions.TopLeft);
            belongings.textWrappingMode = TextWrappingModes.Normal;
            belongings.lineSpacing = 8f;
            belongings.text = "• Chisel set and joiner's plane, in a tool roll\n• 20 gold";
            var spacer = B.Child(text, "Spacer");
            B.Get<LayoutElement>(spacer).flexibleHeight = 1f;
            var actions = B.Child(text, "Actions");
            var actionsRow = B.Get<HorizontalLayoutGroup>(actions);
            actionsRow.childAlignment = TextAnchor.MiddleLeft;
            actionsRow.childControlWidth = actionsRow.childControlHeight = true;
            actionsRow.childForceExpandWidth = actionsRow.childForceExpandHeight = false;
            var actionsLayout = B.Get<LayoutElement>(actions);
            actionsLayout.minHeight = actionsLayout.preferredHeight = ButtonH;
            var (begin, _) = VerbButton(actions, "BeginButton", "Begin", UiSlate.Bone, ButtonH, ButtonMinW);
            string[] order = { "Name", "Description", "Bonus", "Skill", "BelongingsHeader", "BelongingsLine", "Belongings", "Spacer", "Actions" };
            for (int i = 0; i < order.Length; i++) text.Find(order[i]).SetSiblingIndex(i);
            paintingRt.SetSiblingIndex(2); // after the two frames
            text.SetSiblingIndex(3);

            var so = new SerializedObject(origin);
            B.Ref(so, "_originRowRoot", list);
            B.Ref(so, "_originRowPrefab", AssetDatabase.LoadAssetAtPath<Button>(OriginRowPrefab));
            B.Ref(so, "_page", page.gameObject);
            B.Ref(so, "_originNameText", name);
            B.Ref(so, "_descriptionText", description);
            B.Ref(so, "_bonusText", bonus);
            B.Ref(so, "_skillText", skill);
            B.Ref(so, "_belongingsHeaderText", header);
            B.Ref(so, "_belongingsText", belongings);
            B.Ref(so, "_artworkImage", painting);
            B.Ref(so, "_beginButton", begin);
            so.ApplyModifiedPropertiesWithoutUndo();
            origin.gameObject.SetActive(false);
        }

        /// <summary>Label (grey) on the left, value (bone) on the right; at least 30 tall, taller with the text size.</summary>
        private static TMP_Text StatLine(RectTransform parent, string name, string label, string value)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = 30f;
            layout.preferredHeight = -1f;
            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.spacing = 16f;
            row.padding = new RectOffset(0, 0, 0, 0);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var labelText = J.BodyText(B.Child(rt, "Label"), _body, B.Body, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            labelText.text = label;
            var valueRt = B.Child(rt, "Value");
            B.Get<LayoutElement>(valueRt).flexibleWidth = 1f;
            var valueText = J.BodyText(valueRt, _body, ProseFont, UiSlate.Bone, TextAlignmentOptions.MidlineRight);
            valueText.textWrappingMode = TextWrappingModes.Normal;
            valueText.text = value;
            return valueText;
        }

        // ── Shared ──────────────────────────────────────────────────────────────

        /// <summary>The hub column: x 70, 850 × 1080, slate 92 %, 2 px bone edges left and right.</summary>
        private static RectTransform SlateColumn(RectTransform parent, string name)
        {
            var column = B.Child(parent, name);
            B.TopLeft(column, new Vector2(ColumnX, 0f), new Vector2(ColumnW, 1080f));
            var image = B.Get<Image>(column);
            image.sprite = null;
            image.color = UiSlate.WithAlpha(UiSlate.Slate, 0.92f);
            image.raycastTarget = true;
            B.VLine(column, "EdgeL", 0f, 2f, UiSlate.Bone);
            B.VLine(column, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);
            return column;
        }
    }
}
