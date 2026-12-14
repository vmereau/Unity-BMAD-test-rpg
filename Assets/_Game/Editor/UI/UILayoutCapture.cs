using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Renders one screen of UICanvas.prefab (or of a MainMenu scene canvas copy, <see cref="ScreenDef.SceneCanvas"/>)
    /// offscreen at the 1920×1080 reference resolution, as a preview of
    /// the implemented UI (e.g. after wiring /ui:create sprites). Runtime-filled item grids get ItemSlot
    /// placeholders with real item icons, and every Image without a sprite is outlined so unskinned panels
    /// stay visible. Also measures rects for
    /// the UI Metrics table in Art/UI/CLAUDE.md. Works in edit mode — the prefab is loaded in isolation.
    /// </summary>
    public static class UILayoutCapture
    {
        public const int Width = 1920;
        public const int Height = 1080;

        private const string CanvasPrefabPath = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string ItemIconsFolder = "Assets/_Game/Art/UI/Items";
        private const string OutputFolder = "Assets/_Game/Art/UI/Previews";

        private static readonly Color BackgroundColor = new(0.18f, 0.18f, 0.17f, 1f);
        private static readonly Color OutlineColor = new(0.85f, 0.8f, 0.69f, 1f);

        private const string MenuColumn = "GameMenu/Panel/Column";

        private sealed class ScreenDef
        {
            /// <summary>UICanvas child paths shown with their whole subtree (runtime-toggled panels included).</summary>
            public string[] Roots;
            /// <summary>UICanvas paths hidden again — alternate states that would overlap the default view.</summary>
            public string[] Hidden = Array.Empty<string>();
            /// <summary>Flat-colour screens (Slate &amp; Bone): unskinned rects are the design, so no outlines are drawn.</summary>
            public bool Flat;
            /// <summary>Root object of <see cref="MainMenuScene"/> to copy instead of loading UICanvas (start-menu screens).</summary>
            public string SceneCanvas;
            /// <summary>Options screens (spec-options-screen): the category shown and the picked row.</summary>
            public Game.UI.OptionsCategory OptionsCategory = Game.UI.OptionsCategory.Accessibility;
            public int OptionsPick = 1;
        }

        private const string MainMenuScene = "Assets/_Game/Scenes/MainMenu.unity";
        private const string MainMenuCanvas = "MainMenuCanvas";
        private const string DeathRows = "DeathScreen/Panel/Column/Content";

        // Copies of scene canvases (start-menu screens) live in their own preview scene; prefab roots are unloaded.
        private static readonly HashSet<GameObject> SceneRoots = new();

        private static readonly Dictionary<string, ScreenDef> Screens = new(StringComparer.OrdinalIgnoreCase)
        {
            { "HUD", new ScreenDef { Roots = new[] { "Game" }, Flat = true } },
            { "Inventory", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/InventoryUI" }, Hidden = new[] { "Menus/InventoryUI/Column/FilterMenu" }, Flat = true } },
            { "Journal", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/QuestLogUI" }, Hidden = new[] { "Menus/QuestLogUI/QuestListPanel/EmptyLine" }, Flat = true } },
            { "Glossary", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/GlossaryUI" }, Hidden = new[] { "Menus/GlossaryUI/GlossaryColumn/EmptyLine" }, Flat = true } },
            { "Map", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/MapUI" }, Flat = true } },
            { "Character", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/CharacterStatsUI" }, Flat = true } },
            { "Skills", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/SkillsUI" }, Flat = true } },
            { "Factions", new ScreenDef { Roots = new[] { "Menus/TabBar", "Menus/FactionScreenUI" }, Flat = true,
                Hidden = new[] { FactionBlocks + "/HeadingTemplate", FactionBlocks + "/ParagraphTemplate" } } },
            { "Container", new ScreenDef { Roots = new[] { "ContainerUI" }, Flat = true } },
            { "Trade", new ScreenDef { Roots = new[] { "NPCTradeUI" }, Flat = true } },
            { "Give", new ScreenDef { Roots = new[] { "GiveItemUI" }, Hidden = new[] { "GiveItemUI/DetailCard/EmptyHint" }, Flat = true } },
            { "Crafting", new ScreenDef { Roots = new[] { "CookingUI" }, Flat = true,
                Hidden = new[] { "CookingUI/StationSide/ExperimentView", "CookingUI/StationSide/RecipesView/NoRecipesText", "CookingUI/PlayerSide/NoMaterialsText" } } },
            { "CraftingExperiment", new ScreenDef { Roots = new[] { "CookingUI" }, Flat = true,
                Hidden = new[] { "CookingUI/StationSide/RecipesView", "CookingUI/StationSide/ExperimentView/Message", "CookingUI/PlayerSide/NoMaterialsText" } } },
            { "Dialogue", new ScreenDef { Roots = new[] { "DialoguePanel" }, Hidden = new[] { "DialoguePanel/ContentArea/Choice Text", "DialoguePanel/ContentArea/ResponseWrapper", "DialoguePanel/ContentArea/TopicsScrollView/Scrollbar" }, Flat = true } },
            { "DialogueLine", new ScreenDef { Roots = new[] { "DialoguePanel" }, Hidden = new[] { "DialoguePanel/ContentArea/Choice Text", "DialoguePanel/ContentArea/TopicsScrollView", "DialoguePanel/Header/EscapeHint" }, Flat = true } },
            { "GameMenu", new ScreenDef { Roots = new[] { "GameMenu" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons/Rows/SaveBlockedText", MenuColumn + "/SaveSlotList", MenuColumn + "/OptionsUI", MenuColumn + "/BackButton" } } },
            { "SaveLoad", new ScreenDef { Roots = new[] { "GameMenu" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons", MenuColumn + "/OptionsUI" } } },
            { "Options", new ScreenDef { Roots = new[] { "GameMenu" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons", MenuColumn + "/SaveSlotList" } } },
            { "OptionsControls", new ScreenDef { Roots = new[] { "GameMenu" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons", MenuColumn + "/SaveSlotList" },
                OptionsCategory = Game.UI.OptionsCategory.Controls, OptionsPick = 12 } },
            { "OptionsDisplay", new ScreenDef { Roots = new[] { "GameMenu" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons", MenuColumn + "/SaveSlotList" },
                OptionsCategory = Game.UI.OptionsCategory.Display, OptionsPick = 2 } },
            { "Sleep", new ScreenDef { Roots = new[] { "SleepScreen" }, Hidden = new[] { "SleepScreen/Fade" }, Flat = true } },
            { "DeathScreen", new ScreenDef { Roots = new[] { "DeathScreen" }, Hidden = new[] { DeathRows + "/RestartButton" }, Flat = true } },
            { "DeathNoSave", new ScreenDef { Roots = new[] { "DeathScreen" }, Flat = true,
                Hidden = new[] { DeathRows + "/LoadLastButton", DeathRows + "/LoadQuickButton" } } },
            { "MainMenu", new ScreenDef { SceneCanvas = MainMenuCanvas, Roots = new[] { "KeyArt", "KeyArtScrim", "MainButtons" }, Flat = true } },
            { "OriginPick", new ScreenDef { SceneCanvas = MainMenuCanvas, Roots = new[] { "KeyArt", "KeyArtScrim", "Column", "OriginPick" }, Flat = true,
                Hidden = new[] { "Column/SaveSlotList", "Column/OptionsUI" } } },
            { "ConfirmDialog", new ScreenDef { Roots = new[] { "GameMenu", "ConfirmDialog" }, Flat = true,
                Hidden = new[] { MenuColumn + "/MainButtons/Rows/SaveBlockedText", MenuColumn + "/MainButtons", MenuColumn + "/OptionsUI", MenuColumn + "/BackButton" } } },
            { "Loading", new ScreenDef { Roots = new[] { "LoadingOverlay" }, Flat = true } },
        };

        public static IEnumerable<string> ScreenNames => Screens.Keys;

        [MenuItem("Tools/UI/Capture All Layout Previews")]
        private static void CaptureAllMenu()
        {
            foreach (string screen in Screens.Keys)
                Debug.Log($"[UILayoutCapture] {Capture(screen)}");
        }

        /// <summary>Captures <paramref name="screen"/> to Art/UI/Previews/UI_&lt;Screen&gt;_Preview.png. Returns the asset path or an "ERROR: …" string.</summary>
        public static string Capture(string screen)
        {
            return Capture(screen, Width, Height, 1f, 1f, OutputFolder);
        }

        /// <summary>
        /// Captures <paramref name="screen"/> at a screen resolution (the canvas follows its <c>CanvasScaler</c>) with a
        /// text size and a HUD scale (spec-ui-scale-text-size-hud-scale), into <paramref name="folder"/> (default
        /// <see cref="ScaleCaptureFolder"/>, outside Assets). Returns the file path or an "ERROR: …" string.
        /// </summary>
        public static string Capture(string screen, int width, int height, float textScale, float hudScale, string folder = null)
        {
            if (!Screens.TryGetValue(screen, out ScreenDef def))
                return $"ERROR: unknown screen '{screen}'. Known: {string.Join(", ", Screens.Keys)}";

            bool preview = folder == OutputFolder;
            folder ??= ScaleCaptureFolder;
            GameObject root = LoadRoot(def, out string loadError);
            if (root == null) return loadError;
            RenderTexture renderTexture = null;
            Texture2D texture = null;
            try
            {
                string error = Prepare(root, def, width, height, textScale, hudScale, out Camera camera, out renderTexture);
                if (error != null) return error;

                // Runs the RectMask2D culling (ClipperRegistry) the player loop would run before drawing.
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = renderTexture;
                texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = previous;

                if (!def.Flat) DrawOutlines(texture, root.transform);
                texture.Apply();

                Directory.CreateDirectory(folder);
                string name = preview
                    ? $"UI_{CanonicalName(screen)}_Preview.png"
                    : $"UI_{CanonicalName(screen)}_{width}x{height}_t{Mathf.RoundToInt(textScale * 100f)}_h{Mathf.RoundToInt(hudScale * 100f)}.png";
                string path = $"{folder}/{name}";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                if (path.StartsWith("Assets/", StringComparison.Ordinal))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                return path;
            }
            catch (Exception e)
            {
                return $"ERROR: {e.Message}";
            }
            finally
            {
                UnloadRoot(root);
                if (renderTexture != null) UnityEngine.Object.DestroyImmediate(renderTexture);
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Where the scale captures and the matrix check write (project Temp folder, never committed).</summary>
        public const string ScaleCaptureFolder = "Temp/UiScaleCaptures";

        /// <summary>
        /// Shows <paramref name="def"/> on a screen-space-camera canvas rendering into a <paramref name="width"/> ×
        /// <paramref name="height"/> texture, scaled by the canvas's own <c>CanvasScaler</c>, fills the runtime lists, then
        /// applies the text size and HUD scale as the runtime components do.
        /// </summary>
        private static string Prepare(GameObject root, ScreenDef def, int width, int height, float textScale, float hudScale,
                                      out Camera camera, out RenderTexture renderTexture)
        {
            camera = new GameObject("UILayoutCaptureCamera").AddComponent<Camera>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, root.scene);
            camera.scene = root.scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.orthographic = true;
            renderTexture = new RenderTexture(width, height, 24);
            camera.targetTexture = renderTexture;

            var canvas = root.GetComponent<Canvas>();
            var scaler = root.GetComponent<CanvasScaler>();
            float factor = ScaleFactor(scaler, width, height);
            if (scaler != null) scaler.enabled = false; // its OnDisable resets the factor: set it after
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            canvas.scaleFactor = factor;

            string error = ShowOnly(root.transform, def);
            if (error != null) return error;

            FillInventoryList(root.transform);
            FillTwoListScreens(root.transform);
            FillCrafting(root.transform);
            FillHudFeedback(root.transform);
            FillDialogue(root.transform);
            FillJournal(root.transform);
            FillGlossary(root.transform);
            FillMap(root.transform);
            FillMenus(root.transform);
            FillStartMenu(root.transform);
            FillOptions(root.transform, def, textScale);
            FillStats(root.transform);
            FillSkills(root.transform);
            FillFactions(root.transform);
            BuildFilterTabs(root.transform);

            ApplyScales(root.transform, textScale, hudScale);
            RebuildLayout(root);
            AfterScale(root.transform, textScale);
            RebuildLayout(root);
            FillOptions(root.transform, def, textScale); // again, laid out: the card follows the picked row
            return null;
        }

        /// <summary>Options (spec-options-screen): the screen's category with its picked row and the card beside it.</summary>
        private static void FillOptions(Transform root, ScreenDef def, float textScale)
        {
            foreach (var options in root.GetComponentsInChildren<Game.UI.OptionsUI>(false))
                options.Paint(def.OptionsCategory, def.OptionsPick, textScale);
        }

        /// <summary>The scale factor <paramref name="scaler"/> gives at a screen size (Scale With Screen Size; 1 without a scaler).</summary>
        public static float ScaleFactor(CanvasScaler scaler, int width, int height)
        {
            if (scaler == null || scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
                return scaler != null ? scaler.scaleFactor : 1f;
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return 1f;
            Vector2 reference = scaler.referenceResolution;
            float wr = width / reference.x, hr = height / reference.y;
            switch (scaler.screenMatchMode)
            {
                case CanvasScaler.ScreenMatchMode.Expand: return Mathf.Min(wr, hr);
                case CanvasScaler.ScreenMatchMode.Shrink: return Mathf.Max(wr, hr);
                default:
                    float log = Mathf.Lerp(Mathf.Log(wr, 2f), Mathf.Log(hr, 2f), scaler.matchWidthOrHeight);
                    return Mathf.Pow(2f, log);
            }
        }

        // NotificationToastUI.TrimToHeight for the preview cards (they are not in its active list): oldest first.
        private static void TrimToasts(Transform root)
        {
            foreach (var toasts in root.GetComponentsInChildren<Game.UI.NotificationToastUI>(false))
            {
                var container = new SerializedObject(toasts).FindProperty("_container").objectReferenceValue as RectTransform;
                if (container == null) container = (RectTransform)toasts.transform;
                float scale = container.localScale.y > 0f ? container.localScale.y : 1f;
                float max = container.rect.height / scale;
                LayoutRebuilder.ForceRebuildLayoutImmediate(container);
                for (int i = 0; i < container.childCount - 1 && LayoutUtility.GetPreferredHeight(container) > max; i++)
                {
                    container.GetChild(i).gameObject.SetActive(false);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(container);
                }
            }
        }

        // The card fit the hosts do when they place a dirty card (runtime reads the setting; here the preview's size).
        private static void FitCard(MonoBehaviour host, RectTransform card, string minTopField, string maxBottomField, float textScale)
        {
            if (card == null || !card.gameObject.activeInHierarchy) return;
            var so = new SerializedObject(host);
            float max = so.FindProperty(maxBottomField).floatValue - so.FindProperty(minTopField).floatValue;
            Game.UI.UiTextScaleGroup.FitTreeToHeight(card, max, textScale);
        }

        private static void ApplyScales(Transform root, float textScale, float hudScale)
        {
            Game.UI.UiTextScaleGroup.ApplyTree(root, textScale);
            foreach (var columns in root.GetComponentsInChildren<Game.UI.UiRowColumns>(true)) columns.Apply(textScale);
            foreach (var hud in root.GetComponentsInChildren<Game.UI.HudScaleUI>(true)) hud.Apply(hudScale);
        }

        // Layout that depends on the scaled rows: the card beside the picked row, the dialogue list height.
        private static void AfterScale(Transform root, float textScale)
        {
            foreach (var follower in root.GetComponentsInChildren<Game.UI.DetailCardFollowerUI>(false))
            {
                // A card picked in the fill is still dirty: its first Place fits it at the stored setting (100 % in edit
                // mode), so place first, then fit at the preview's size, then place the fitted card.
                follower.Place();
                FitCard(follower, follower.Card, "_minTop", "_maxBottom", textScale);
                follower.Place();
            }
            foreach (var inventory in root.GetComponentsInChildren<Game.UI.InventoryUI>(false))
            {
                var card = new SerializedObject(inventory).FindProperty("_detailCard").objectReferenceValue as RectTransform;
                FitCard(inventory, card, "_cardMinTop", "_cardMaxBottom", textScale);
                inventory.PlaceCard();
            }
            FitDialogueList(root);
            TrimToasts(root);
            foreach (var page in root.GetComponentsInChildren<Game.UI.GlossaryPageUI>(false)) page.FitHeight();
            foreach (var page in root.GetComponentsInChildren<Game.UI.FactionPageUI>(false)) page.FitHeight();
            // ScrollRect clamps in LateUpdate, which never runs here: a list taller than its viewport starts at the top.
            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(false)) scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>
        /// Lists the visible rects of <paramref name="screen"/> at 1920×1080 (origin top-left), to depth
        /// <paramref name="maxDepth"/>: "name x,y w×h", plus grid cell sizes and font sizes.
        /// </summary>
        public static string Measure(string screen, int maxDepth = 4)
        {
            if (!Screens.TryGetValue(screen, out ScreenDef def))
                return $"ERROR: unknown screen '{screen}'. Known: {string.Join(", ", Screens.Keys)}";

            GameObject root = LoadRoot(def, out string loadError);
            if (root == null) return loadError;
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var canvasRect = (RectTransform)root.transform;
                canvasRect.anchorMin = canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
                canvasRect.sizeDelta = new Vector2(Width, Height);
                canvasRect.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                canvasRect.localScale = Vector3.one;

                string error = ShowOnly(root.transform, def);
                if (error != null) return error;
                FillInventoryList(root.transform);
                FillTwoListScreens(root.transform);
                FillCrafting(root.transform);
                FillHudFeedback(root.transform);
                FillDialogue(root.transform);
                BuildFilterTabs(root.transform);
                RebuildLayout(root);

                var sb = new StringBuilder($"{CanonicalName(screen)} @ {Width}x{Height}, origin top-left\n");
                AppendRects(sb, root.transform, 0, maxDepth);
                return sb.ToString();
            }
            finally
            {
                UnloadRoot(root);
            }
        }

        // ── UI scale checks (spec-ui-scale-text-size-hud-scale) ─────────────────

        public static readonly Vector2Int[] MatrixResolutions = { new(1280, 720), new(2560, 1440), new(3840, 2160) };
        public static readonly float[] MatrixTextScales = { 1f, 1.4f, 2f };
        public static readonly float[] MatrixHudScales = { 0.75f, 1f, 1.5f };

        [MenuItem("Tools/UI/Check UI Scale Matrix")]
        private static void CheckMatrixMenu()
        {
            string report = CheckMatrix();
            Debug.Log($"[UILayoutCapture] {report}");
        }

        /// <summary>
        /// Every screen (or <paramref name="onlyScreen"/>) × text 100 / 140 / 200 % × 1280×720, 2560×1440, 3840×2160 (the HUD
        /// also × HUD 75 / 100 / 150 %): texts overflowing their box and graphics leaving the screen. Issues that repeat at
        /// several resolutions are listed once. With <paramref name="captures"/>, also writes the 200 % captures at 3840×2160
        /// to <see cref="ScaleCaptureFolder"/>. The report is saved there as <c>matrix.txt</c>.
        /// </summary>
        public static string CheckMatrix(string onlyScreen = null, bool captures = true)
        {
            var issues = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            int runs = 0;
            var capturePaths = new List<string>();
            foreach (string screen in Screens.Keys)
            {
                if (onlyScreen != null && !string.Equals(screen, onlyScreen, StringComparison.OrdinalIgnoreCase)) continue;
                float[] hudScales = string.Equals(screen, "HUD", StringComparison.OrdinalIgnoreCase) ? MatrixHudScales : new[] { 1f };
                foreach (float hud in hudScales)
                foreach (float text in MatrixTextScales)
                foreach (Vector2Int res in MatrixResolutions)
                {
                    runs++;
                    foreach (string issue in Check(screen, res.x, res.y, text, hud))
                    {
                        string key = $"{screen} t{Mathf.RoundToInt(text * 100f)} h{Mathf.RoundToInt(hud * 100f)}: {issue}";
                        if (!issues.TryGetValue(key, out SortedSet<string> resolutions)) issues[key] = resolutions = new SortedSet<string>();
                        resolutions.Add($"{res.x}x{res.y}");
                    }
                }
                if (captures)
                    capturePaths.Add(Capture(screen, 3840, 2160, 2f, hudScales[hudScales.Length - 1]));
            }

            var sb = new StringBuilder($"UI scale matrix: {runs} runs, {issues.Count} issue(s)\n");
            foreach (var pair in issues) sb.AppendLine($"  {pair.Key}  [{string.Join(", ", pair.Value)}]");
            foreach (string path in capturePaths) sb.AppendLine($"  capture: {path}");
            Directory.CreateDirectory(ScaleCaptureFolder);
            File.WriteAllText($"{ScaleCaptureFolder}/matrix{(onlyScreen != null ? "_" + onlyScreen : "")}.txt", sb.ToString());
            return sb.ToString();
        }

        /// <summary>
        /// Lays out <paramref name="screen"/> as <see cref="Capture(string,int,int,float,float,string)"/> does and returns its
        /// problems: a text whose glyphs leave its box by more than 15 % of its size (2 px at least) (ellipsis / truncate texts are cut on purpose:
        /// only reported when nothing but the ellipsis is left), and a visible graphic (clipped by its masks) that leaves the screen by more than 1 px.
        /// </summary>
        public static List<string> Check(string screen, int width, int height, float textScale, float hudScale)
        {
            var issues = new List<string>();
            if (!Screens.TryGetValue(screen, out ScreenDef def))
            {
                issues.Add($"ERROR: unknown screen '{screen}'");
                return issues;
            }

            GameObject root = LoadRoot(def, out string loadError);
            if (root == null) { issues.Add(loadError); return issues; }
            RenderTexture renderTexture = null;
            try
            {
                string error = Prepare(root, def, width, height, textScale, hudScale, out _, out renderTexture);
                if (error != null) { issues.Add(error); return issues; }
                var canvasRect = (RectTransform)root.transform;
                Rect screenRect = new(0f, 0f, canvasRect.rect.width, canvasRect.rect.height);

                foreach (var text in root.GetComponentsInChildren<TMPro.TMP_Text>(false))
                {
                    if (!text.enabled || string.IsNullOrEmpty(text.text) || text.color.a <= 0.01f) continue;
                    text.ForceMeshUpdate();
                    if (text.textInfo == null || text.textInfo.characterCount == 0) continue;
                    if (Game.UI.UiTextScaleGroup.IsCutOnPurpose(text))
                    {
                        // Cut on purpose is fine, cut away is not: a label showing nothing, or only the ellipsis.
                        int visible = 0;
                        for (int c = 0; c < text.textInfo.characterCount; c++)
                            if (text.textInfo.characterInfo[c].isVisible) visible++;
                        if (visible <= 1 && text.text.Trim().Length > 1)
                            issues.Add($"text cut away {PathOf(text.transform, root.transform)} (font {text.fontSize:0}, box {text.rectTransform.rect.height:0} high)");
                        else if (Game.UI.UiTextScaleGroup.IsButtonLabel(text) && text.isTextTruncated)
                            issues.Add($"button label cut {PathOf(text.transform, root.transform)} (font {text.fontSize:0})");
                        continue;
                    }
                    Bounds b = text.textBounds;
                    Rect r = text.rectTransform.rect;
                    float dx = Mathf.Max(r.xMin - b.min.x, b.max.x - r.xMax);
                    float dy = Mathf.Max(r.yMin - b.min.y, b.max.y - r.yMax);
                    // Glyph bounds vs the line box differ by a few pixels with the font size: tolerate 15 % of it.
                    float tolerance = Mathf.Max(2f, text.fontSize * 0.15f);
                    if (dx > tolerance || dy > tolerance)
                        issues.Add($"text overflows {PathOf(text.transform, root.transform)} by {Mathf.Max(0f, dx):0}x{Mathf.Max(0f, dy):0} (font {text.fontSize:0})");
                }

                foreach (var graphic in root.GetComponentsInChildren<Graphic>(false))
                {
                    if (!graphic.enabled || graphic.color.a <= 0.01f) continue;
                    Rect r = ToCanvasPixels(graphic.rectTransform, canvasRect);
                    if (r.width <= 0f || r.height <= 0f) continue;
                    if (!ClipByMasks(graphic.transform, canvasRect, ref r)) continue;
                    float outside = Mathf.Max(Mathf.Max(screenRect.xMin - r.xMin, r.xMax - screenRect.xMax),
                                              Mathf.Max(screenRect.yMin - r.yMin, r.yMax - screenRect.yMax));
                    if (outside > 1f)
                        issues.Add($"leaves the screen {PathOf(graphic.transform, root.transform)} by {outside:0} px");
                }
                if (string.Equals(screen, "HUD", StringComparison.OrdinalIgnoreCase)) CheckHudOverlaps(root.transform, canvasRect, issues);
                return issues;
            }
            catch (Exception e)
            {
                issues.Add($"ERROR: {e.Message}");
                return issues;
            }
            finally
            {
                UnloadRoot(root);
                if (renderTexture != null) UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        /// <summary>Dialogue band zone (UX DESIGN.md): its x range, from its bottom edge y 1036 up to y 500 (top-left coordinates).</summary>
        private const float BandTopY = 500f, BandBottomY = 1036f;

        // The four HUD corners (HudScaleUI groups, visible graphics only) must not overlap each other, the bark subtitle line
        // (shown over the HUD) or, for the groups still shown during dialogue (toasts), the dialogue band zone.
        private static void CheckHudOverlaps(Transform root, RectTransform canvasRect, List<string> issues)
        {
            var zones = new List<(string name, Rect rect)>();
            var inDialogue = new List<bool>(); // shown while the dialogue hides the HUD (CanvasGroup ignoreParentGroups: toasts)
            foreach (var hud in root.GetComponentsInChildren<Game.UI.HudScaleUI>(false))
            {
                if (!TryVisibleBounds(hud.transform, canvasRect, out Rect bounds)) continue;
                zones.Add((hud.name, bounds));
                inDialogue.Add(hud.TryGetComponent(out CanvasGroup group) && group.ignoreParentGroups);
            }
            int corners = zones.Count;
            int bandIndex = -1;

            Transform band = root.Find("DialoguePanel");
            if (band != null)
            {
                Rect b = ToCanvasPixels((RectTransform)band, canvasRect);
                float h = canvasRect.rect.height;
                bandIndex = zones.Count;
                zones.Add(("dialogue band zone", Rect.MinMaxRect(b.xMin, h - BandBottomY, b.xMax, h - BandTopY)));
            }
            var barks = root.GetComponentInChildren<Game.UI.SpeechBubbleUI>(false);
            var stack = barks != null ? new SerializedObject(barks).FindProperty("_container").objectReferenceValue as RectTransform : null;
            if (stack != null && TryVisibleBounds(stack, canvasRect, out Rect lines)) zones.Add(("subtitle line", lines));

            for (int i = 0; i < corners; i++)
            for (int j = i + 1; j < zones.Count; j++)
            {
                if (j == bandIndex && !inDialogue[i]) continue; // hidden with the rest of the HUD during dialogue
                Rect a = zones[i].rect, c = zones[j].rect;
                float w = Mathf.Min(a.xMax, c.xMax) - Mathf.Max(a.xMin, c.xMin);
                float h = Mathf.Min(a.yMax, c.yMax) - Mathf.Max(a.yMin, c.yMin);
                if (w > 1f && h > 1f) issues.Add($"HUD overlap: {zones[i].name} and {zones[j].name} ({w:0}x{h:0} px)");
            }
        }

        private static bool TryVisibleBounds(Transform group, RectTransform canvasRect, out Rect bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var graphic in group.GetComponentsInChildren<Graphic>(false))
            {
                if (!graphic.enabled || graphic.color.a <= 0.01f) continue;
                Rect r = ToCanvasPixels(graphic.rectTransform, canvasRect);
                if (r.width <= 0f || r.height <= 0f) continue;
                bounds = any ? Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin),
                                               Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax)) : r;
                any = true;
            }
            return any;
        }

        // Intersects r with every RectMask2D / Mask (with a Graphic: one without clips nothing) above the graphic; false when nothing stays visible.
        private static bool ClipByMasks(Transform t, RectTransform canvasRect, ref Rect r)
        {
            for (Transform p = t.parent; p != null && p != canvasRect; p = p.parent)
            {
                if (!(p.TryGetComponent(out RectMask2D rm) && rm.enabled) && !(p.TryGetComponent(out Mask m) && m.enabled && m.graphic != null)) continue;
                Rect clip = ToCanvasPixels((RectTransform)p, canvasRect);
                float xMin = Mathf.Max(r.xMin, clip.xMin), yMin = Mathf.Max(r.yMin, clip.yMin);
                float xMax = Mathf.Min(r.xMax, clip.xMax), yMax = Mathf.Min(r.yMax, clip.yMax);
                if (xMax <= xMin || yMax <= yMin) return false;
                r = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            }
            return true;
        }

        private static string PathOf(Transform t, Transform root)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null && p != root; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        /// <summary>
        /// UICanvas.prefab contents, or a copy of a MainMenu scene canvas in its own preview scene (MainMenu is opened
        /// additively for the copy and put back as it was). Null with an "ERROR: …" in <paramref name="error"/> on failure.
        /// </summary>
        private static GameObject LoadRoot(ScreenDef def, out string error)
        {
            error = null;
            if (def.SceneCanvas == null) return PrefabUtility.LoadPrefabContents(CanvasPrefabPath);
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MainMenuScene);
            bool inHierarchy = scene.IsValid(), wasLoaded = inHierarchy && scene.isLoaded;
            if (!wasLoaded && EditorApplication.isPlayingOrWillChangePlaymode)
            {
                error = $"ERROR: {def.SceneCanvas} previews need {MainMenuScene} open in Play mode";
                return null;
            }
            UnityEngine.SceneManagement.Scene preview = default;
            try
            {
                if (!wasLoaded) scene = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Additive);
                GameObject source = scene.GetRootGameObjects().FirstOrDefault(g => g.name == def.SceneCanvas);
                if (source == null)
                {
                    error = $"ERROR: {def.SceneCanvas} not found in {MainMenuScene} — run Tools/UI/Build Slate Menus";
                    return null;
                }
                preview = EditorSceneManager.NewPreviewScene();
                GameObject copy = UnityEngine.Object.Instantiate(source);
                copy.name = source.name;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, preview);
                SceneRoots.Add(copy);
                return copy;
            }
            catch (Exception e)
            {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
                error = $"ERROR: {e.Message}";
                return null;
            }
            finally
            {
                // Put MainMenu back as it was: closed, or listed but unloaded.
                if (!wasLoaded && scene.IsValid()) EditorSceneManager.CloseScene(scene, removeScene: !inHierarchy);
            }
        }

        private static void UnloadRoot(GameObject root)
        {
            if (root == null) return;
            if (!SceneRoots.Remove(root))
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }
            var preview = root.scene;
            UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(preview);
        }

        private static string CanonicalName(string screen)
        {
            foreach (string key in Screens.Keys)
                if (string.Equals(key, screen, StringComparison.OrdinalIgnoreCase)) return key;
            return screen;
        }

        private static string ShowOnly(Transform root, ScreenDef def)
        {
            foreach (Transform child in root)
                child.gameObject.SetActive(false);

            foreach (string path in def.Roots)
            {
                Transform current = root;
                foreach (string segment in path.Split('/'))
                {
                    Transform next = current.Find(segment);
                    if (next == null)
                        return $"ERROR: '{path}' not found under UICanvas (missing '{segment}') — update UILayoutCapture.Screens";
                    // Siblings of a nested segment keep their authored state, except the top-level hide above.
                    next.gameObject.SetActive(true);
                    current = next;
                }
                // Panels shown at runtime (equipment, item detail, toggled Panel children) start inactive in the prefab.
                foreach (Transform t in current.GetComponentsInChildren<Transform>(true))
                    t.gameObject.SetActive(true);
            }

            foreach (string path in def.Hidden)
            {
                Transform hidden = root.Find(path);
                if (hidden == null)
                    Debug.LogWarning($"[UILayoutCapture] Hidden path '{path}' not found — update UILayoutCapture.Screens");
                else
                    hidden.gameObject.SetActive(false);
            }
            return null;
        }

        /// <summary>
        /// Journal (spec-journal-tab-and-seven-tab-hub, 14A / 15A): sample rows from the quest assets (the first picked, two
        /// marked NEW ENTRY) and the page of <i>Counted Twice</i> two steps in, written straight into the texts (no world
        /// state in edit mode, and the rows' Awake never runs, so <c>Bind</c> is not used).
        /// </summary>
        private static void FillJournal(Transform root)
        {
            var log = root.GetComponentInChildren<Game.UI.QuestLogUI>(false);
            if (log == null) return;
            var list = log.GetComponentInChildren<Game.UI.QuestListPanelUI>(true);
            var page = log.GetComponentInChildren<Game.UI.QuestInfoPanelUI>(true);
            if (list == null || page == null) return;
            var listSo = new SerializedObject(list);
            var content = listSo.FindProperty("_contentRoot").objectReferenceValue as Transform;
            var rowPrefab = listSo.FindProperty("_questButtonPrefab").objectReferenceValue as GameObject;
            if (content == null || rowPrefab == null) return;

            SetText(listSo, "_tabStartedLabel", "In progress (5)");
            SetText(listSo, "_tabCompletedLabel", "Done (2)");
            SetText(listSo, "_tabFailedLabel", "Failed (1)");
            foreach (string word in new[] { "_tabStarted", "_tabCompleted", "_tabFailed" })
            {
                if (!(listSo.FindProperty(word).objectReferenceValue is UnityEngine.UI.Button button)) continue;
                bool isOpen = word == "_tabStarted";
                button.interactable = !isOpen;
                var bar = button.transform.Find("ActiveBar");
                if (bar != null) bar.gameObject.SetActive(isOpen);
            }

            // The strip as at runtime: only the open tab's bar (the capture shows every runtime-toggled object).
            if (root.Find("Menus/TabBar") is Transform strip)
                foreach (var tab in strip.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    bool isOpen = tab.name == "TabButton_QuestLog";
                    tab.interactable = !isOpen;
                    var bar = tab.transform.Find("ActiveBar");
                    if (bar != null) bar.gameObject.SetActive(isOpen);
                }

            const string countedTwice = "Assets/_Game/Data/Quests/TitheBarnShortfall/Quest_TitheBarnShortfall.asset";
            var quest = AssetDatabase.LoadAssetAtPath<Game.Quest.QuestSO>(countedTwice);
            string[] titles = { quest != null ? quest.title : "Counted Twice", "A Place in the Company", "Something New",
                                "The Sealed Passage", "Five a Boat" };
            for (int i = 0; i < titles.Length; i++)
            {
                var row = UnityEngine.Object.Instantiate(rowPrefab, content).GetComponent<Game.UI.QuestButtonUI>();
                var so = new SerializedObject(row);
                if (so.FindProperty("_titleText").objectReferenceValue is TMP_Text title) title.text = titles[i];
                if (so.FindProperty("_newEntryMark").objectReferenceValue is GameObject mark) mark.SetActive(i == 0 || i == 2);
                if (so.FindProperty("_selectedBar").objectReferenceValue is GameObject selBar) selBar.SetActive(i == 0);
                if (i == 0 && so.FindProperty("_backgroundImage").objectReferenceValue is UnityEngine.UI.Image fill)
                    fill.color = so.FindProperty("_selectedColor").colorValue;
            }

            if (quest == null || quest.steps == null || quest.steps.Count < 3)
            {
                Debug.LogWarning($"[UILayoutCapture] {countedTwice} not found or under 3 steps: Journal preview without a page");
                return;
            }
            var pageSo = new SerializedObject(page);
            if (pageSo.FindProperty("_page").objectReferenceValue is GameObject pageGo) pageGo.SetActive(true);
            SetText(pageSo, "_titleText", quest.title);
            SetText(pageSo, "_stateLineText", Game.UI.JournalPageModel.StateLine(quest.giver, Game.UI.JournalPageModel.InProgressWord));
            // As JournalPageModel.Paragraphs would give with the start fact and steps 0–1 true (blank entries skipped).
            var paragraphs = new List<string>();
            if (!string.IsNullOrWhiteSpace(quest.startPart.entry)) paragraphs.Add(quest.startPart.entry.Trim());
            for (int s = 0; s < 2; s++)
                if (quest.steps[s].parts != null)
                    foreach (var part in quest.steps[s].parts)
                        if (!string.IsNullOrWhiteSpace(part.entry)) paragraphs.Add(part.entry.Trim());
            SetText(pageSo, "_paragraphsText", string.Join("\n", paragraphs));
            if (pageSo.FindProperty("_nextBlock").objectReferenceValue is GameObject next) next.SetActive(true);
            SetText(pageSo, "_nextLeadText", quest.steps[2].description);
        }

        /// <summary>
        /// Map (spec-map-tab, 24A): MAP open in the strip, the Area 1 map listed and picked, shown whole in its frame.
        /// </summary>
        private static void FillMap(Transform root)
        {
            var map = root.GetComponentInChildren<Game.UI.MapScreenUI>(false);
            if (map == null) return;
            var item = AssetDatabase.LoadAssetAtPath<Game.Inventory.MapItemSO>("Assets/_Game/Data/Items/Item_MapOfTheValley.asset");
            if (item == null) { Debug.LogWarning("[UILayoutCapture] Item_MapOfTheValley.asset not found: the Map preview lists nothing"); return; }
            if (root.Find("Menus/TabBar") is Transform strip)
                foreach (var tab in strip.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    bool isOpen = tab.name == "TabButton_Map";
                    tab.interactable = !isOpen;
                    var bar = tab.transform.Find("ActiveBar");
                    if (bar != null) bar.gameObject.SetActive(isOpen);
                }
            map.Paint(new[] { item }, item);
        }

        /// <summary>
        /// Start-menu screens and the death screen (spec-death-main-menu-origin-sleep-loading-slate-and-bone): the first
        /// word row lit as if hovered; the origin pick's rows built from the catalog with the Joiner picked (its Awake
        /// never runs in edit mode).
        /// </summary>
        private static void FillStartMenu(Transform root)
        {
            // Every row painted as at runtime (ShowOnly switched their bars on), the first one lit.
            foreach (var parent in new[] { "MainButtons", "Column", DeathRows })
            {
                var block = root.Find(parent);
                if (block == null || !block.gameObject.activeInHierarchy) continue;
                foreach (var slate in block.GetComponentsInChildren<Game.UI.SlateMenuRowUI>(false))
                    slate.SetPicked(slate.name == "ContinueButton" || slate.name == "LoadLastButton");
            }
            var noSave = root.Find(DeathRows + "/RestartButton");
            if (noSave != null && noSave.gameObject.activeInHierarchy && root.Find(DeathRows + "/LastSave") is Transform line
                && line.GetComponent<TMP_Text>() is TMP_Text lineText)
            {
                lineText.text = Game.UI.SaveSlotListUI.NO_SAVE_LINE;
                noSave.GetComponent<Game.UI.SlateMenuRowUI>()?.SetPicked(true);
            }

            var pick = root.GetComponentInChildren<Game.UI.OriginPickUI>(false);
            if (pick == null) return;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(Game.UI.OriginPickUI).GetMethod("BuildRows", flags)?.Invoke(pick, null);
            var catalog = new SerializedObject(pick).FindProperty("_catalog").objectReferenceValue as Game.Player.OriginCatalogSO;
            Game.Player.OriginSO joiner = catalog != null ? catalog.origins.FirstOrDefault(o => o != null && o.originId != null && o.originId.Contains("Joiner")) : null;
            if (joiner == null && catalog != null) joiner = catalog.DefaultOrFirst;
            typeof(Game.UI.OriginPickUI).GetMethod("Select", flags)?.Invoke(pick, new object[] { joiner });
        }

        /// <summary>
        /// Esc menu, save / load and confirm card (spec-esc-menu-save-load-slate-and-bone; 26A, 27C, confirm card): menu rows
        /// unlit except Resume (hover look), the Load list with five sample rows (Slot 1 picked, a placeholder picture in
        /// each saved row) and the confirm card asking to overwrite Slot 1. Written straight into the parts (Awake never runs).
        /// </summary>
        private static void FillMenus(Transform root)
        {
            var menu = root.Find("GameMenu");
            if (menu == null || !menu.gameObject.activeInHierarchy) return;

            foreach (var row in menu.GetComponentsInChildren<Game.UI.SlateMenuRowUI>(false))
            {
                var so = new SerializedObject(row);
                bool lit = row.name == "ResumeButton";
                if (so.FindProperty("_bar").objectReferenceValue is GameObject bar) bar.SetActive(lit);
                if (so.FindProperty("_fill").objectReferenceValue is UnityEngine.UI.Image fill) fill.color = lit ? Game.UI.UiSlate.RowSelected : Color.clear;
                if (so.FindProperty("_label").objectReferenceValue is TMPro.TMP_Text label)
                    label.color = lit ? Game.UI.UiSlate.Bone : Game.UI.UiSlate.WithAlpha(Game.UI.UiSlate.Bone, 0.85f);
            }

            var list = menu.GetComponentInChildren<Game.UI.SaveSlotListUI>(false);
            if (list != null)
            {
                var so = new SerializedObject(list);
                if (so.FindProperty("_titleText").objectReferenceValue is TMPro.TMP_Text title) title.text = "Load game";
                foreach (var (word, open) in new[] { ("_saveWord", false), ("_loadWord", true) })
                {
                    if (!(so.FindProperty(word).objectReferenceValue is UnityEngine.UI.Button button)) continue;
                    button.interactable = !open;
                    var bar = button.transform.Find("ActiveBar");
                    if (bar != null) bar.gameObject.SetActive(open);
                }
                var content = so.FindProperty("_rowContainer").objectReferenceValue as Transform;
                var prefab = so.FindProperty("_rowPrefab").objectReferenceValue as Game.UI.SaveSlotEntryUI;
                if (content != null && prefab != null)
                {
                    for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
                    var picture = PlaceholderPicture();
                    var rows = new (string label, string details)[]
                    {
                        ("Quicksave", "Alderath Camp · Level 4 · 12/12/2026 21:14 · played 6:42"),
                        ("Autosave", "Alderath Camp · Level 4 · 12/12/2026 21:02 · played 6:30"),
                        ("Slot 1", "Alderath Camp · Level 4 · 12/12/2026 20:51 · played 6:19"),
                        ("Slot 2", "Alderath Camp · Level 2 · 11/12/2026 23:40 · played 2:05"),
                        ("Slot 3", "Empty"),
                    };
                    for (int i = 0; i < rows.Length; i++)
                    {
                        var row = UnityEngine.Object.Instantiate(prefab, content, false);
                        bool empty = rows[i].details == "Empty";
                        row.Bind("slot", rows[i].label, rows[i].details, empty, empty ? null : picture,
                            empty ? null : "Load", !empty, null, null, null);
                        row.SetPicked(i == 2);
                    }
                }
            }

            var confirm = root.Find("ConfirmDialog");
            if (confirm != null && confirm.gameObject.activeInHierarchy && confirm.GetComponent<Game.UI.ConfirmDialogUI>() is Game.UI.ConfirmDialogUI card)
            {
                var so = new SerializedObject(card);
                if (so.FindProperty("_messageText").objectReferenceValue is TMPro.TMP_Text message)
                    message.text = "Overwrite Slot 1? The game saved there will be lost.";
                if (so.FindProperty("_yesLabel").objectReferenceValue is TMPro.TMP_Text verb) verb.text = "Overwrite";
            }
        }

        private static Texture2D _placeholderPicture;

        /// <summary>A dusk-valley gradient standing in for a save picture (the mockup's .thumb).</summary>
        private static Texture2D PlaceholderPicture()
        {
            if (_placeholderPicture != null) return _placeholderPicture;
            const int w = 224, h = 126;
            _placeholderPicture = new Texture2D(w, h, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            Color sky = new Color32(0x4a, 0x55, 0x60, 0xFF), mid = new Color32(0x2a, 0x30, 0x36, 0xFF), ground = new Color32(0x3a, 0x32, 0x26, 0xFF);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = Mathf.Clamp01((x / (float)w) * 0.35f + (1f - y / (float)h) * 0.65f);
                    _placeholderPicture.SetPixel(x, y, t < 0.5f ? Color.Lerp(sky, mid, t * 2f) : Color.Lerp(mid, ground, (t - 0.5f) * 2f));
                }
            _placeholderPicture.Apply();
            return _placeholderPicture;
        }

        /// <summary>
        /// Glossary (spec-glossary-tab, 16B): every person of the catalog as met (no one dead, no later note), grouped under
        /// the three headings, with Aldric Sorn picked and his page shown with every baked quest in Appears in.
        /// </summary>
        private static void FillGlossary(Transform root)
        {
            var glossary = root.GetComponentInChildren<Game.UI.GlossaryUI>(false);
            if (glossary == null) return;
            var so = new SerializedObject(glossary);
            var catalog = so.FindProperty("_catalog").objectReferenceValue as Game.Glossary.GlossaryCatalogSO;
            var content = so.FindProperty("_contentRoot").objectReferenceValue as Transform;
            var rowPrefab = so.FindProperty("_rowPrefab").objectReferenceValue as Game.UI.GlossaryRowUI;
            var headingPrefab = so.FindProperty("_headingPrefab").objectReferenceValue as GameObject;
            var page = so.FindProperty("_page").objectReferenceValue as Game.UI.GlossaryPageUI;
            if (catalog == null || content == null || rowPrefab == null || headingPrefab == null || page == null) return;

            foreach (var (word, isOpen) in new[] { ("_wordPeople", true), ("_wordPlaces", false) })
            {
                if (!(so.FindProperty(word).objectReferenceValue is UnityEngine.UI.Button button)) continue;
                button.interactable = !isOpen;
                var bar = button.transform.Find("ActiveBar");
                if (bar != null) bar.gameObject.SetActive(isOpen);
            }
            if (root.Find("Menus/TabBar") is Transform strip)
                foreach (var tab in strip.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    bool isOpen = tab.name == "TabButton_Glossary";
                    tab.interactable = !isOpen;
                    var bar = tab.transform.Find("ActiveBar");
                    if (bar != null) bar.gameObject.SetActive(isOpen);
                }

            Func<Game.Core.Fact, bool> getFact = f => f != null &&
                (f.name.StartsWith("WorldFact_Met_", StringComparison.Ordinal) || f.name == "WorldFact_Arrival_Done");
            var groups = new List<Game.UI.GlossaryGroup>();
            Game.UI.GlossaryModel.Groups(catalog.People, getFact, groups);
            Game.Glossary.GlossaryEntrySO picked = null;
            foreach (var group in groups)
            {
                var heading = UnityEngine.Object.Instantiate(headingPrefab, content);
                var label = heading.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = group.Heading;
                foreach (var entry in group.Entries)
                {
                    var row = UnityEngine.Object.Instantiate(rowPrefab, content);
                    row.Bind(entry, Game.UI.GlossaryModel.RowWord(false, entry.IsTrainer, entry.IsTrader), null);
                    bool isPicked = entry.DisplayName == "Aldric Sorn";
                    row.SetSelected(isPicked);
                    if (isPicked) picked = entry;
                }
            }
            if (picked == null) { Debug.LogWarning("[UILayoutCapture] Aldric Sorn not in the glossary catalog: no page"); return; }
            page.Show(picked, getFact, _ => true, null);
        }

        /// <summary>The strip as the tab manager leaves it with <paramref name="openTab"/> open (bone word over its bar).</summary>
        private static void ShowOpenTab(Transform root, string openTab)
        {
            if (!(root.Find("Menus/TabBar") is Transform strip)) return;
            foreach (var tab in strip.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                bool isOpen = tab.name == openTab;
                tab.interactable = !isOpen;
                var bar = tab.transform.Find("ActiveBar");
                if (bar != null) bar.gameObject.SetActive(isOpen);
            }
        }

        private static Game.Factions.FactionSO _previewUnknownFaction;
        private const string FactionBlocks = "Menus/FactionScreenUI/FactionPage/Body/Viewport/Content/Blocks";
        private const string PreviewBow = "Assets/_Game/Data/Items/Weapons/Bow/Weapon_HuntingBow.asset";
        private const string PreviewSkillCatalog = "Assets/_Game/Data/Skills/SkillCatalog.asset";
        private const string PreviewFactionCatalog = "Assets/_Game/Data/Factions/FactionCatalog.asset";

        /// <summary>Stats (18B): a sample hero, Dexterity picked (mockup b-compare-6).</summary>
        private static void FillStats(Transform root)
        {
            var stats = root.GetComponentInChildren<Game.UI.CharacterStatsUI>(false);
            if (stats == null) return;
            ShowOpenTab(root, "TabButton_CharacterStats");
            var s = new Game.UI.StatsSnapshot
            {
                level = 4, xp = 1240, xpNext = 1500, learningPoints = 12, health = 96, maxHealth = 120, stamina = 80,
                maxStamina = 100, staminaPerEndurance = 5f, defense = new Game.Combat.DamageDefense(slash: 16, blunt: 18, pierce: 16),
            };
            void Stat(Game.Player.StatType stat, int trained, int gear) { s.trained[stat] = trained; s.fromEquipment[stat] = gear; }
            Stat(Game.Player.StatType.Strength, 20, 4);
            Stat(Game.Player.StatType.Dexterity, 18, 0);
            Stat(Game.Player.StatType.Endurance, 19, 1);
            Stat(Game.Player.StatType.Intelligence, 12, 0);
            var catalog = AssetDatabase.LoadAssetAtPath<Game.Progression.SkillCatalogSO>(PreviewSkillCatalog);
            if (catalog != null) s.skills = catalog.skills;
            s.hasSkill = id => id == "beginner_lockpicking";
            var bow = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemSO>(PreviewBow);
            if (bow != null) s.items.Add(bow);
            var factions = AssetDatabase.LoadAssetAtPath<Game.Factions.FactionCatalogSO>(PreviewFactionCatalog);
            var company = factions != null ? factions.Factions.FirstOrDefault(f => f != null && f.factionName == "Company") : null;
            if (company != null) s.factionLines.Add((company, "Company — Runner"));
            stats.Paint(s);
            stats.Select(Game.Player.StatType.Dexterity);
        }

        /// <summary>Skills (19A): Beginner Lockpicking learned, DEX 18, 12 LP, Expert Lockpicking picked.</summary>
        private static void FillSkills(Transform root)
        {
            var skills = root.GetComponentInChildren<Game.UI.SkillsUI>(false);
            var catalog = AssetDatabase.LoadAssetAtPath<Game.Progression.SkillCatalogSO>(PreviewSkillCatalog);
            if (skills == null || catalog == null) return;
            ShowOpenTab(root, "TabButton_Skills");
            skills.Paint(catalog.skills, id => id == "beginner_lockpicking",
                stat => stat == Game.Player.StatType.Dexterity ? 18 : 12, 12);
            var expert = catalog.skills.FirstOrDefault(k => k != null && k.skillId == "expert_lockpicking");
            if (expert != null) skills.Select(expert);
        }

        /// <summary>Factions (20B): Company member, Brann's Crew shunning the Company runner (picked), the rest as listed.</summary>
        private static void FillFactions(Transform root)
        {
            var screen = root.GetComponentInChildren<Game.UI.FactionScreenUI>(false);
            var catalog = AssetDatabase.LoadAssetAtPath<Game.Factions.FactionCatalogSO>(PreviewFactionCatalog);
            if (screen == null || catalog == null) return;
            ShowOpenTab(root, "TabButton_Factions");
            var cards = new List<Game.UI.FactionCardModel>();
            Game.UI.FactionCardModel picked = null;
            foreach (var faction in catalog.Factions)
            {
                if (faction == null) continue;
                var card = new Game.UI.FactionCardModel { faction = faction };
                switch (faction.factionName)
                {
                    case "Company":
                        Discover(card, Game.Factions.FactionStanding.Member);
                        card.rankLines.Add("Member — Runner");
                        card.rankLines.Add("Ranks held: Runner");
                        break;
                    case "Brann's Crew":
                        Discover(card, Game.Factions.FactionStanding.Shunned);
                        card.shunnedBlocks.Add(new Game.UI.ShunnedBlock("They shun members of Company.", "Leaving Company lifts it."));
                        foreach (var entry in faction.Lore)
                            if (entry != null) card.lore.Add(new Game.UI.LoreLine(entry.title, entry.text));
                        picked = card;
                        break;
                    case "Bandits":
                        Discover(card, Game.Factions.FactionStanding.Hostile);
                        break;
                    default:
                        card.name = Game.UI.FactionScreenModel.UNDISCOVERED_NAME;
                        break;
                }
                cards.Add(card);
            }
            // The catalog holds no undiscovered faction today: a stand-in shows the greyed "? ? ?" row.
            // A domain reload drops the static but not the HideAndDontSave object: find it again before making one.
            if (_previewUnknownFaction == null)
                _previewUnknownFaction = Resources.FindObjectsOfTypeAll<Game.Factions.FactionSO>()
                    .FirstOrDefault(f => f.name == "PreviewUndiscovered");
            if (_previewUnknownFaction == null)
            {
                _previewUnknownFaction = ScriptableObject.CreateInstance<Game.Factions.FactionSO>();
                _previewUnknownFaction.name = "PreviewUndiscovered";
                _previewUnknownFaction.hideFlags = HideFlags.HideAndDontSave;
            }
            cards.Add(new Game.UI.FactionCardModel
                { faction = _previewUnknownFaction, name = Game.UI.FactionScreenModel.UNDISCOVERED_NAME });
            screen.Paint(cards);
            if (picked != null) screen.Select(picked.faction);

            void Discover(Game.UI.FactionCardModel card, Game.Factions.FactionStanding standing)
            {
                card.discovered = true;
                card.name = Game.UI.FactionScreenModel.NameOf(card.faction);
                card.emblem = card.faction.Emblem;
                card.standing = standing;
                card.standingLabel = Game.UI.FactionScreenModel.StandingLabel(standing);
            }
        }

        private static void SetText(SerializedObject so, string field, string value)
        {
            if (so.FindProperty(field)?.objectReferenceValue is TMP_Text text) text.text = value;
        }

        /// <summary>
        /// A worn set for the preview card's comparison line (UX 33A): another item of <paramref name="carded"/>'s slot, as
        /// if it were equipped. Null when no other item fits that slot (the card then shows no comparison).
        /// </summary>
        private static Dictionary<Game.Inventory.EquipmentSlot, Game.Inventory.ItemSO> PreviewWorn(Game.Inventory.ItemSO carded,
            List<Game.Inventory.ItemSO> items)
        {
            var none = new Dictionary<Game.Inventory.EquipmentSlot, Game.Inventory.ItemSO>();
            if (!Game.Inventory.EquipmentRules.TryGetTargetSlot(carded, none, out var slot)) return null;
            foreach (var item in items)
            {
                if (item == carded || !Game.Inventory.EquipmentRules.FitsSlot(item, slot)) continue;
                var worn = new Dictionary<Game.Inventory.EquipmentSlot, Game.Inventory.ItemSO> { [slot] = item };
                // A ring only replaces one when both ring slots are taken: fill the second too.
                if (slot == Game.Inventory.EquipmentSlot.Ring1) worn[Game.Inventory.EquipmentSlot.Ring2] = item;
                return worn;
            }
            return null;
        }

        /// <summary>
        /// The slate inventory list is spawned at runtime — bind real items into its rows, select the first and
        /// paint the detail card with it, as <c>InventoryUI</c> does in play.
        /// </summary>
        private static void FillInventoryList(Transform root)
        {
            var inventory = root.GetComponentInChildren<Game.UI.InventoryUI>(false);
            if (inventory == null) return;
            var so = new SerializedObject(inventory);
            var content = so.FindProperty("_contentRoot").objectReferenceValue as Transform;
            var rowPrefab = so.FindProperty("_itemSlotPrefab").objectReferenceValue as GameObject;
            if (content == null || rowPrefab == null || rowPrefab.GetComponent<Game.UI.ItemRowUI>() == null) return;

            var items = new List<Game.Inventory.ItemSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemSO", new[] { "Assets/_Game" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && item.icon != null) items.Add(item);
            }
            items.Sort((a, b) => string.CompareOrdinal(a.GetType().Name + a.itemName, b.GetType().Name + b.itemName));
            int step = Mathf.Max(1, items.Count / 12); // a spread of item types rather than the first twelve
            Game.UI.ItemRowUI first = null;
            for (int i = 0, shown = 0; i < items.Count && shown < 12; i += step, shown++)
            {
                var row = UnityEngine.Object.Instantiate(rowPrefab, content).GetComponent<Game.UI.ItemRowUI>();
                row.Bind(items[i], shown, items[i].IsStackable ? 3 : 1);
                if (first == null) first = row;
            }
            if (first == null) return;
            first.SetSelected(true);
            inventory.ApplyCardSkin();
            var detail = so.FindProperty("_detailPanelUI").objectReferenceValue as Game.UI.ItemDetailPanelUI;
            if (detail != null) detail.Show(first.Item, Game.UI.ItemPriceContext.Value, 1, PreviewWorn(first.Item, items));
            Canvas.ForceUpdateCanvases();
            inventory.PlaceCard(); // LateUpdate never runs here. No selection exists in InventoryUI, so the card takes its fixed top (y 150)
        }

        /// <summary>
        /// Dialogue band (spec-dialogue-panel-slate-and-bone): the speaker's name and, when the option list is shown, the
        /// 8A sample rows (hovered new topic, Trade, Teach, unaffordable, asked, Farewell); otherwise a line + Continue.
        /// </summary>
        private static void FillDialogue(Transform root)
        {
            var dialogue = root.GetComponentInChildren<Game.UI.DialogueUI>(false);
            if (dialogue == null) return;
            var so = new SerializedObject(dialogue);
            if (so.FindProperty("_npcNameText").objectReferenceValue is TMPro.TMP_Text npcName) npcName.text = "Brann";
            if (so.FindProperty("_responseText").objectReferenceValue is TMPro.TMP_Text line)
                line.text = "You again. Make it quick, the foreman is watching.";
            if (so.FindProperty("_nextNodeLabel").objectReferenceValue is TMPro.TMP_Text next) next.text = "Continue";

            var scroll = so.FindProperty("_topicsScrollView").objectReferenceValue as GameObject;
            var rows = so.FindProperty("_topicsContainer").objectReferenceValue as Transform;
            var prefab = so.FindProperty("_topicButtonPrefab").objectReferenceValue as GameObject;
            if (scroll == null || !scroll.activeInHierarchy || rows == null || prefab == null) return;
            var samples = new (string text, Game.UI.DialogueOptionTag tag, Game.UI.DialogueOptionState state, string suffix)[]
            {
                ("The dock tally", Game.UI.DialogueOptionTag.None, Game.UI.DialogueOptionState.Normal, null),
                ("Show me your goods", Game.UI.DialogueOptionTag.Trade, Game.UI.DialogueOptionState.Normal, null),
                ("Teach me to pick locks", Game.UI.DialogueOptionTag.Teach, Game.UI.DialogueOptionState.Normal, null),
                ("Let me through", Game.UI.DialogueOptionTag.None, Game.UI.DialogueOptionState.Unavailable,
                    Game.UI.DialogueOptionFormat.ChoiceCostLabel(50, false, null, true)),
                ("Who runs this camp?", Game.UI.DialogueOptionTag.None, Game.UI.DialogueOptionState.Asked, null),
                ("Farewell", Game.UI.DialogueOptionTag.None, Game.UI.DialogueOptionState.Normal, null),
            };
            for (int i = 0; i < samples.Length; i++)
            {
                var row = UnityEngine.Object.Instantiate(prefab, rows, false).GetComponent<Game.UI.DialogueOptionRowUI>();
                if (row == null) return;
                var sample = samples[i];
                row.Bind(Game.UI.DialogueOptionFormat.KeyLabel(i + 1), Game.UI.DialogueOptionFormat.Label(sample.text, sample.suffix),
                    sample.tag, sample.state);
                if (i == 0) row.OnPointerEnter(null);
            }
            FitDialogueList(root);
        }

        // Same rule as DialogueUI.SetState: the rows' laid-out height (top padding included), capped.
        private static void FitDialogueList(Transform root)
        {
            var dialogue = root.GetComponentInChildren<Game.UI.DialogueUI>(false);
            if (dialogue == null) return;
            var so = new SerializedObject(dialogue);
            var scroll = so.FindProperty("_topicsScrollView").objectReferenceValue as GameObject;
            var rows = so.FindProperty("_topicsContainer").objectReferenceValue as Transform;
            if (scroll == null || !scroll.activeInHierarchy || rows == null) return;
            if (scroll.TryGetComponent(out LayoutElement listLayout))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialogue.transform);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)rows);
                listLayout.preferredHeight = Mathf.Min(LayoutUtility.GetPreferredHeight((RectTransform)rows),
                    so.FindProperty("_optionsInset").floatValue + so.FindProperty("_maxOptionsHeight").floatValue);
            }
        }

        /// <summary>HUD: a sample toast card pair and a bark subtitle (they only exist at runtime), spec-hud-slate-and-bone.</summary>
        private static void FillHudFeedback(Transform root)
        {
            var toasts = root.GetComponentInChildren<Game.UI.NotificationToastUI>(false);
            var barks = root.GetComponentInChildren<Game.UI.SpeechBubbleUI>(false);
            if (toasts == null || barks == null) return;
            var toastSo = new SerializedObject(toasts);
            if (toastSo.FindProperty("_cardPrefab").objectReferenceValue is Game.UI.QuestProgressToastUI card)
            {
                var received = UnityEngine.Object.Instantiate(card, toasts.transform, false);
                received.SetTexts(Game.UI.ToastRules.Heading(Game.UI.ToastKind.Received), "Iron Ingot\nHealing Draught");
                received.SetXp(string.Empty);
                var quest = UnityEngine.Object.Instantiate(card, toasts.transform, false);
                quest.SetTexts("The Dock Tally", "Crates checked: 2/4");
                quest.SetXp("+40 XP");
                var refused = UnityEngine.Object.Instantiate(card, toasts.transform, false);
                refused.SetTexts(Game.UI.ToastRules.Heading(Game.UI.ToastKind.Refused), "You need the Smithing skill");
                refused.SetXp(string.Empty);
                refused.SetWarning(true);
            }
            var barkSo = new SerializedObject(barks);
            var stack = barkSo.FindProperty("_container").objectReferenceValue as Transform;
            if (stack != null && barkSo.FindProperty("_entryPrefab").objectReferenceValue is Game.UI.SpeechBubbleEntryUI entry)
            {
                var line = UnityEngine.Object.Instantiate(entry, stack, false);
                line.SetText("Dock Guard", "Hands off. That's Company property.");
                line.SetVisible(true);
                line.SetAlpha(1f);
            }
        }

        /// <summary>
        /// The container / trade / give lists are spawned at runtime — bind real items into their rows, pick the third
        /// row of the first list and place the card beside it, as the screens do in play (spec-two-list-screens-slate-and-bone).
        /// </summary>
        private static void FillTwoListScreens(Transform root)
        {
            var items = new List<Game.Inventory.ItemSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemSO", new[] { "Assets/_Game" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<Game.Inventory.ItemSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && item.icon != null) items.Add(item);
            }
            if (items.Count == 0) return;
            items.Sort((a, b) => string.CompareOrdinal(a.GetType().Name + a.itemName, b.GetType().Name + b.itemName));

            foreach (var host in root.GetComponentsInChildren<MonoBehaviour>(false))
            {
                string[] lists, viewports;
                if (host is Game.UI.ContainerUI) { lists = new[] { "_containerContentRoot", "_playerContentRoot" }; viewports = new[] { "_containerViewport", "_playerViewport" }; }
                else if (host is Game.UI.NPCTradeUI) { lists = new[] { "_npcContentRoot", "_playerContentRoot" }; viewports = new[] { "_npcViewport", "_playerViewport" }; }
                else if (host is Game.UI.GiveItemUI) { lists = new[] { "_contentRoot" }; viewports = new[] { "_listViewport" }; }
                else continue;

                var so = new SerializedObject(host);
                var rowPrefab = so.FindProperty("_itemSlotPrefab").objectReferenceValue as GameObject;
                var follower = so.FindProperty("_cardFollower").objectReferenceValue as Game.UI.DetailCardFollowerUI;
                var detail = so.FindProperty("_detailPanelUI").objectReferenceValue as Game.UI.ItemDetailPanelUI;
                var font = so.FindProperty("_headingFont").objectReferenceValue as TMPro.TMP_FontAsset;
                if (rowPrefab == null || rowPrefab.GetComponent<Game.UI.ItemRowUI>() == null || follower == null) continue;

                Game.UI.ItemRowUI picked = null;
                for (int l = 0; l < lists.Length; l++)
                {
                    var content = so.FindProperty(lists[l]).objectReferenceValue as Transform;
                    if (content == null) continue;
                    int count = l == 0 ? 6 : 10, step = Mathf.Max(1, items.Count / count);
                    for (int i = 0; i < count; i++)
                    {
                        var item = items[(i * step + l * 3) % items.Count];
                        var row = UnityEngine.Object.Instantiate(rowPrefab, content).GetComponent<Game.UI.ItemRowUI>();
                        row.Bind(item, i, item.IsStackable ? 3 : 1);
                        if (host is Game.UI.NPCTradeUI && l == 0) row.ShowBuyValue();
                        if (l == 0 && i == 2)
                        {
                            picked = row;
                            follower.Follow((RectTransform)row.transform, so.FindProperty(viewports[0]).objectReferenceValue as RectTransform);
                        }
                    }
                }
                if (picked == null || detail == null) continue;
                picked.SetSelected(true);
                detail.ApplySlateSkin(font);
                detail.Show(picked.Item, host is Game.UI.GiveItemUI ? Game.UI.ItemPriceContext.None : Game.UI.ItemPriceContext.Value);
                Canvas.ForceUpdateCanvases();
                follower.Place(); // LateUpdate never runs here
            }
        }

        /// <summary>
        /// Crafting (spec-crafting-slate-and-bone, 21A / 22A): real cooking recipes and their ingredients as rows. Recipes view
        /// = the first recipe picked, its materials "in use", its card with NEEDS and the stepper (the last ingredient is not
        /// held, so a recipe needing it reads MISSING and it gets no row, as in game); Experiment view = the first two
        /// ingredients in the pot, the second one's row picked with "Add to the pot". Rows are bound directly (their Awake
        /// never runs here).
        /// </summary>
        private static void FillCrafting(Transform root)
        {
            var host = root.GetComponentInChildren<Game.UI.CookingUI>(false);
            if (host == null) return;
            var so = new SerializedObject(host);
            var rowPrefab = so.FindProperty("_itemSlotPrefab").objectReferenceValue as GameObject;
            var recipeRowPrefab = so.FindProperty("_recipeRowPrefab").objectReferenceValue as Game.UI.CookingRecipeRowUI;
            var materials = so.FindProperty("_playerContentRoot").objectReferenceValue as Transform;
            var recipeList = so.FindProperty("_recipeListRoot").objectReferenceValue as Transform;
            var detail = so.FindProperty("_recipeItemPanel").objectReferenceValue as Game.UI.ItemDetailPanelUI;
            var actions = so.FindProperty("_recipeActions").objectReferenceValue as Game.UI.CookingRecipeActions;
            var follower = so.FindProperty("_cardFollower").objectReferenceValue as Game.UI.DetailCardFollowerUI;
            var font = so.FindProperty("_headingFont").objectReferenceValue as TMPro.TMP_FontAsset;
            var experimentPanel = so.FindProperty("_experimentPanel").objectReferenceValue as GameObject;
            if (rowPrefab == null || rowPrefab.GetComponent<Game.UI.ItemRowUI>() == null || recipeRowPrefab == null || materials == null || recipeList == null || detail == null
                || actions == null || follower == null) return;
            bool experiment = experimentPanel != null && experimentPanel.activeInHierarchy;

            var recipes = new List<Game.Crafting.RecipeSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:RecipeSO", new[] { "Assets/_Game/Data" }))
            {
                var recipe = AssetDatabase.LoadAssetAtPath<Game.Crafting.RecipeSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (recipe != null && recipe.IsComplete && Array.TrueForAll(recipe.ingredients, i => i != null && i.isIngredient))
                    recipes.Add(recipe);
            }
            if (recipes.Count == 0) { Debug.LogWarning("[UILayoutCapture] No cooking recipe found: crafting preview stays empty"); return; }
            recipes.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var ingredients = new List<Game.Inventory.ItemSO>();
            foreach (var recipe in recipes)
                foreach (var item in recipe.ingredients)
                    if (!ingredients.Contains(item)) ingredients.Add(item);
            Func<Game.Inventory.ItemSO, int> countOf = item => ingredients.Count > 2 && ingredients.IndexOf(item) == ingredients.Count - 1 ? 0 : 3;

            foreach (var (word, isOpen) in new[] { ("_experimentWord", experiment), ("_recipesWord", !experiment) })
            {
                if (!(so.FindProperty(word).objectReferenceValue is UnityEngine.UI.Button button)) continue;
                button.interactable = !isOpen;
                var bar = button.transform.Find("ActiveBar");
                if (bar != null) bar.gameObject.SetActive(isOpen);
            }
            if (so.FindProperty("_titleText").objectReferenceValue is TMP_Text title) title.text = "Cooking fire";
            if (so.FindProperty("_materialsTitleText").objectReferenceValue is TMP_Text materialsTitle) materialsTitle.text = "Ingredients";

            var pot = experiment ? new[] { ingredients[0], ingredients.Count > 1 ? ingredients[1] : null, null } : null;
            var materialRows = new List<Game.UI.ItemRowUI>();
            for (int i = 0; i < ingredients.Count; i++)
            {
                if (countOf(ingredients[i]) <= 0) continue; // the list only holds what the player carries
                var row = UnityEngine.Object.Instantiate(rowPrefab, materials).GetComponent<Game.UI.ItemRowUI>();
                row.Bind(ingredients[i], i, countOf(ingredients[i]));
                row.SetInUse(experiment ? Array.IndexOf(pot, ingredients[i]) >= 0
                                        : Game.Crafting.CookingRules.CountIn(recipes[0].ingredients, ingredients[i]) > 0);
                materialRows.Add(row);
            }
            detail.ApplySlateSkin(font);

            if (experiment)
            {
                var wells = so.FindProperty("_ingredientSlots");
                for (int i = 0; i < wells.arraySize; i++)
                    (wells.GetArrayElementAtIndex(i).objectReferenceValue as Game.UI.CookingIngredientSlotUI)?.Bind(i < pot.Length ? pot[i] : null);
                if (so.FindProperty("_resultValueText").objectReferenceValue is TMP_Text result)
                {
                    result.text = "Unknown result";
                    result.fontStyle = TMPro.FontStyles.Italic;
                }
                var picked = materialRows[Mathf.Min(1, materialRows.Count - 1)];
                picked.SetSelected(true);
                detail.Show(picked.Item, Game.UI.ItemPriceContext.None);
                actions.ShowButtonOnly(Game.UI.CraftingScreenRules.ADD_TO_POT, true);
                follower.Follow((RectTransform)picked.transform, so.FindProperty("_playerViewport").objectReferenceValue as RectTransform);
            }
            else
            {
                Game.UI.CookingRecipeRowUI first = null;
                foreach (var recipe in recipes)
                {
                    var row = UnityEngine.Object.Instantiate(recipeRowPrefab, recipeList);
                    int missing = Game.Crafting.CookingRules.MissingUnits(recipe.ingredients, countOf);
                    row.Bind(recipe, first == null,
                        Game.UI.CraftingScreenRules.RecipeWord(Game.Crafting.CookingRules.MaxCrafts(recipe.ingredients, countOf), missing), missing > 0);
                    if (first == null) first = row;
                }
                var needs = new List<Game.UI.CraftingNeed>();
                Game.UI.CraftingScreenRules.Needs(recipes[0].ingredients, countOf, needs);
                int max = Game.Crafting.CookingRules.MaxCrafts(recipes[0].ingredients, countOf);
                detail.Show(recipes[0].output, Game.UI.ItemPriceContext.None);
                actions.ShowRecipe(needs, Mathf.Min(2, Mathf.Max(1, max)), max, Game.UI.CookingUI.FormatCraftCount(2), "Cook", max > 0);
                follower.Follow((RectTransform)first.transform, so.FindProperty("_recipeViewport").objectReferenceValue as RectTransform);
            }
            Canvas.ForceUpdateCanvases();
            follower.Place(); // LateUpdate never runs here
        }

        /// <summary>Inventory filter tabs are spawned in Awake, which never runs here — build them the same way.</summary>
        private static void BuildFilterTabs(Transform root)
        {
            var build = typeof(Game.UI.InventoryFilterBarUI).GetMethod("BuildTabs",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (build == null)
            {
                Debug.LogWarning("[UILayoutCapture] InventoryFilterBarUI.BuildTabs not found — filter tabs stay empty.");
                return;
            }
            foreach (var bar in root.GetComponentsInChildren<Game.UI.InventoryFilterBarUI>(false))
                build.Invoke(bar, null);
        }

        private static List<Sprite> LoadItemIcons()
        {
            var icons = new List<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ItemIconsFolder }))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null) icons.Add(sprite);
            }
            return icons;
        }

        private static void RebuildLayout(GameObject root)
        {
            // Two passes: a grid inside a layout group computes its height before its width is settled.
            var rootRect = (RectTransform)root.transform;
            for (int pass = 0; pass < 2; pass++)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
            }
            Canvas.ForceUpdateCanvases();
        }

        private static void DrawOutlines(Texture2D texture, Transform root)
        {
            var canvasRect = (RectTransform)root;
            foreach (var image in root.GetComponentsInChildren<Image>(false))
            {
                if (image.sprite != null || image.color.a <= 0f) continue; // outlines only mark visible, unskinned rects
                Rect r = ToCanvasPixels(image.rectTransform, canvasRect);
                Rect canvas = canvasRect.rect;
                if (r.width >= canvas.width - 1 && r.height >= canvas.height - 1) continue; // full-screen backdrops
                float k = texture.width / canvas.width; // canvas units → texture pixels (CanvasScaler factor)
                DrawRect(texture, new Rect(r.x * k, r.y * k, r.width * k, r.height * k), OutlineColor);
            }
        }

        /// <summary>Rect in canvas pixels, origin bottom-left (texture space).</summary>
        private static Rect ToCanvasPixels(RectTransform rect, RectTransform canvasRect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = canvasRect.InverseTransformPoint(corners[0]);
            Vector3 max = canvasRect.InverseTransformPoint(corners[2]);
            Rect canvas = canvasRect.rect;
            return Rect.MinMaxRect(min.x - canvas.xMin, min.y - canvas.yMin, max.x - canvas.xMin, max.y - canvas.yMin);
        }

        private static void DrawRect(Texture2D texture, Rect r, Color color)
        {
            int w = texture.width, h = texture.height;
            int xMin = Mathf.Clamp(Mathf.RoundToInt(r.xMin), 0, w - 1);
            int xMax = Mathf.Clamp(Mathf.RoundToInt(r.xMax) - 1, 0, w - 1);
            int yMin = Mathf.Clamp(Mathf.RoundToInt(r.yMin), 0, h - 1);
            int yMax = Mathf.Clamp(Mathf.RoundToInt(r.yMax) - 1, 0, h - 1);
            if (xMax <= xMin || yMax <= yMin) return;

            for (int x = xMin; x <= xMax; x++)
            {
                texture.SetPixel(x, yMin, color);
                texture.SetPixel(x, yMax, color);
            }
            for (int y = yMin; y <= yMax; y++)
            {
                texture.SetPixel(xMin, y, color);
                texture.SetPixel(xMax, y, color);
            }
        }

        private static void AppendRects(StringBuilder sb, Transform t, int depth, int maxDepth)
        {
            if (depth > 0 && t is RectTransform rect && t.gameObject.activeInHierarchy)
            {
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                float x = corners[0].x + Width / 2f;
                float yTop = Height / 2f - corners[2].y;
                float w = corners[2].x - corners[0].x;
                float h = corners[2].y - corners[0].y;
                sb.Append(' ', depth * 2).Append($"{t.name} {x:0},{yTop:0} {w:0}x{h:0}");
                var grid = t.GetComponent<GridLayoutGroup>();
                if (grid != null) sb.Append($" grid cell {grid.cellSize.x:0}x{grid.cellSize.y:0} gap {grid.spacing.x:0}");
                var text = t.GetComponent<TMPro.TMP_Text>();
                if (text != null) sb.Append($" font {text.fontSize:0}");
                sb.AppendLine();
            }
            if (depth >= maxDepth || !t.gameObject.activeInHierarchy) return;
            foreach (Transform child in t)
                AppendRects(sb, child, depth + 1, maxDepth);
        }
    }
}
