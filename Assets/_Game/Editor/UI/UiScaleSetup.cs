using System.Collections.Generic;
using System.Text;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// UI scale setup (spec-ui-scale-text-size-hud-scale, UX 35B), idempotent: a <c>CanvasScaler</c> (Scale With Screen
    /// Size, 1920×1080, Expand) and a <see cref="UiTextScaleGroup"/> on <c>UICanvas</c> and on the MainMenu canvas; a group
    /// on the root of every <c>Prefabs/UI</c> prefab with text (list rows grow their height); <see cref="UiTextScaleIgnore"/>
    /// on the bark subtitles; body text under 18 px raised to 18 (the quick-bar key digits excepted). The Slate builders
    /// own the rest (columns, card caps, HUD corners). Also the dev menus for the two settings.
    /// MCP: <c>return Game.Editor.UiScaleSetup.Apply();</c>
    /// </summary>
    public static class UiScaleSetup
    {
        public const string PrefabsFolder = "Assets/_Game/Prefabs/UI";
        private const string CanvasPrefab = PrefabsFolder + "/UICanvas.prefab";
        private const string MainMenuScene = "Assets/_Game/Scenes/MainMenu.unity";
        private const string SubtitleLayerPath = "Game/SpeechBubbleLayer";

        public static readonly Vector2 ReferenceResolution = new(1920f, 1080f);

        /// <summary>List rows: their height grows with their text (paths under <see cref="PrefabsFolder"/>).</summary>
        public static readonly string[] RowPrefabs =
        {
            "Inventory/InventoryRow.prefab", "Inventory/InventoryFilterTab.prefab", "Cooking/CookingRecipeRow.prefab",
            "Dialogue/TopicButtonPrefab.prefab", "Items/ItemStatRow.prefab",
            "QuestLog/QuestLogButton.prefab", "SaveSlotEntry.prefab",
            "Glossary/GlossaryRow.prefab", "Glossary/GlossaryHeading.prefab", "Glossary/GlossaryQuestLink.prefab",
            "Stats/StatsRow.prefab", "Skills/SkillRow.prefab", "Factions/FactionRow.prefab", "OptionRow.prefab",
        };

        /// <summary>
        /// Fixed panels whose content outgrows them at a large text size: they become a clamped vertical scroll (content
        /// smaller than the panel keeps its place; taller content is top-aligned and scrolls). Prefab → panel path.
        /// </summary>
        public static readonly Dictionary<string, string> OverflowPanels = new()
        {
            // None today: the hub tabs scroll their own lists (spec-stats-skills-factions-slate-and-bone).
        };

        private static void MakePanelScroll(Transform root, string panelPath, List<string> changes)
        {
            Transform panel = root.Find(panelPath);
            if (panel == null || panel.childCount == 0)
            {
                changes.Add($"WARNING: {panelPath} (with a content child) not found");
                return;
            }
            var content = (RectTransform)panel.GetChild(0);
            bool changed = false;
            if (panel.GetComponent<RectMask2D>() == null) { panel.gameObject.AddComponent<RectMask2D>(); changed = true; }
            var scroll = panel.GetComponent<ScrollRect>();
            if (scroll == null) { scroll = panel.gameObject.AddComponent<ScrollRect>(); changed = true; }
            scroll.content = content;
            scroll.viewport = (RectTransform)panel;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            if (changed) changes.Add($"{panelPath} scrolls");
        }

        /// <summary>Texts allowed under 18 px at 100 %: the quick-bar key digits (UX Accessibility Floor).</summary>
        public static bool IsSmallTextAllowed(TMP_Text text)
        {
            return text.name == "KeyLabel" && text.GetComponentInParent<ActionBarSlotUI>(true) != null;
        }

        [MenuItem("Tools/UI/Apply UI Scale Setup")]
        private static void ApplyMenu()
        {
            Debug.Log($"[UiScaleSetup] {Apply()}");
        }

        /// <summary>Runs the whole setup; returns a report.</summary>
        public static string Apply()
        {
            var report = new StringBuilder();
            var rows = new HashSet<string>();
            foreach (string row in RowPrefabs) rows.Add($"{PrefabsFolder}/{row}");

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || asset.GetComponentInChildren<TMP_Text>(true) == null) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var changes = new List<string>();
                    var group = root.GetComponent<UiTextScaleGroup>();
                    if (group == null) { group = root.AddComponent<UiTextScaleGroup>(); changes.Add("group"); }
                    if (rows.Contains(path) && SetGrowHeight(group, true)) changes.Add("rows grow");

                    int masked = MaskScrollViews(root);
                    if (masked > 0) changes.Add($"{masked} scroll view(s) masked");

                    int raised = RaiseSmallText(root);
                    if (raised > 0) changes.Add($"{raised} text(s) → 18");

                    if (OverflowPanels.TryGetValue(path.Substring(PrefabsFolder.Length + 1), out string panelPath))
                        MakePanelScroll(root.transform, panelPath, changes);

                    if (path == CanvasPrefab)
                    {
                        if (SetScaler(root)) changes.Add("CanvasScaler");
                        Transform layer = root.transform.Find(SubtitleLayerPath);
                        if (layer == null) changes.Add($"WARNING: {SubtitleLayerPath} not found");
                        else if (layer.GetComponent<UiTextScaleIgnore>() == null)
                        {
                            layer.gameObject.AddComponent<UiTextScaleIgnore>();
                            changes.Add("subtitles ignored");
                        }
                    }

                    if (changes.Count == 0) continue;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"{path.Substring(PrefabsFolder.Length + 1)}: {string.Join(", ", changes)}");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            report.AppendLine(SetupMainMenu());
            return report.Length == 0 ? "nothing to change" : report.ToString().TrimEnd();
        }

        private static bool SetGrowHeight(UiTextScaleGroup group, bool value)
        {
            var so = new SerializedObject(group);
            var prop = so.FindProperty("_growHeight");
            if (prop.boolValue == value) return false;
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // A scroll view without a working mask draws its content past its panel once larger text makes the content taller than the
        // view: give the viewport (the ScrollRect itself without one) a RectMask2D. Content that fits looks the same.
        private static int MaskScrollViews(GameObject root)
        {
            int masked = 0;
            foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(scroll)) continue;
                RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                if (view.GetComponent<RectMask2D>() != null) continue;
                // A Mask with no Graphic clips nothing (the quest log viewports had one): replace it.
                var stencil = view.GetComponent<Mask>();
                if (stencil != null)
                {
                    if (stencil.enabled && stencil.graphic != null) continue;
                    UnityEngine.Object.DestroyImmediate(stencil, true);
                }
                view.gameObject.AddComponent<RectMask2D>();
                masked++;
            }
            return masked;
        }

        // Texts that belong to this prefab (not to a nested prefab, which is set up in its own file).
        private static int RaiseSmallText(GameObject root)
        {
            int raised = 0;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (IsSmallTextAllowed(text) || PrefabUtility.IsPartOfPrefabInstance(text)) continue;
                if (text.enableAutoSizing)
                {
                    // An auto-sized text shows between its min and max: neither may be under the floor.
                    if (text.fontSizeMin >= UiSlate.MIN_TEXT_SIZE && text.fontSizeMax >= UiSlate.MIN_TEXT_SIZE) continue;
                    text.fontSizeMin = Mathf.Max(text.fontSizeMin, UiSlate.MIN_TEXT_SIZE);
                    text.fontSizeMax = Mathf.Max(text.fontSizeMax, UiSlate.MIN_TEXT_SIZE);
                    text.fontSize = Mathf.Max(text.fontSize, UiSlate.MIN_TEXT_SIZE);
                    raised++;
                    continue;
                }
                if (text.fontSize >= UiSlate.MIN_TEXT_SIZE) continue;
                text.fontSize = UiSlate.MIN_TEXT_SIZE;
                raised++;
            }
            return raised;
        }

        /// <summary>Scale With Screen Size, 1920×1080, Expand (16:9 keeps the 1080p layout; extra width or height goes to the world).</summary>
        public static bool SetScaler(GameObject canvasRoot)
        {
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            bool added = scaler == null;
            if (added) scaler = canvasRoot.AddComponent<CanvasScaler>();
            bool changed = added
                || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize
                || scaler.referenceResolution != ReferenceResolution
                || scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.Expand;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;
            return changed;
        }

        private static string SetupMainMenu()
        {
            Scene scene = SceneManager.GetSceneByPath(MainMenuScene);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            bool wasDirty = wasOpen && scene.isDirty;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Additive);
            try
            {
                var changes = new List<string>();
                foreach (GameObject go in scene.GetRootGameObjects())
                {
                    foreach (Canvas canvas in go.GetComponentsInChildren<Canvas>(true))
                    {
                        if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                        if (SetScaler(canvas.gameObject)) changes.Add($"{canvas.name}: CanvasScaler");
                        if (canvas.GetComponent<UiTextScaleGroup>() == null)
                        {
                            canvas.gameObject.AddComponent<UiTextScaleGroup>();
                            changes.Add($"{canvas.name}: group");
                        }
                        int raised = RaiseSmallText(canvas.gameObject);
                        if (raised > 0) changes.Add($"{canvas.name}: {raised} text(s) → 18");
                    }
                }
                if (changes.Count == 0) return "MainMenu: nothing to change";
                // Never save someone's unsaved edits: an open scene that was already dirty is only marked dirty.
                if (wasOpen && wasDirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    return $"MainMenu: {string.Join(", ", changes)} (scene had unsaved edits: not saved, save it yourself)";
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return $"MainMenu: {string.Join(", ", changes)}";
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ── Dev menus (until the Options screen has rows) ───────────────────────

        private const string TextMenu = "Tools/UI/Text Size/";
        private const string HudMenu = "Tools/UI/HUD Scale/";

        [MenuItem(TextMenu + "100 %", false, 100)] private static void Text100() => SetText(1f);
        [MenuItem(TextMenu + "120 %", false, 101)] private static void Text120() => SetText(1.2f);
        [MenuItem(TextMenu + "140 %", false, 102)] private static void Text140() => SetText(1.4f);
        [MenuItem(TextMenu + "170 %", false, 103)] private static void Text170() => SetText(1.7f);
        [MenuItem(TextMenu + "200 %", false, 104)] private static void Text200() => SetText(2f);
        [MenuItem(TextMenu + "100 %", true)] private static bool Text100Check() => CheckText("100 %", 1f);
        [MenuItem(TextMenu + "120 %", true)] private static bool Text120Check() => CheckText("120 %", 1.2f);
        [MenuItem(TextMenu + "140 %", true)] private static bool Text140Check() => CheckText("140 %", 1.4f);
        [MenuItem(TextMenu + "170 %", true)] private static bool Text170Check() => CheckText("170 %", 1.7f);
        [MenuItem(TextMenu + "200 %", true)] private static bool Text200Check() => CheckText("200 %", 2f);

        [MenuItem(HudMenu + "75 %", false, 100)] private static void Hud75() => SetHud(0.75f);
        [MenuItem(HudMenu + "100 %", false, 101)] private static void Hud100() => SetHud(1f);
        [MenuItem(HudMenu + "125 %", false, 102)] private static void Hud125() => SetHud(1.25f);
        [MenuItem(HudMenu + "150 %", false, 103)] private static void Hud150() => SetHud(1.5f);
        [MenuItem(HudMenu + "75 %", true)] private static bool Hud75Check() => CheckHud("75 %", 0.75f);
        [MenuItem(HudMenu + "100 %", true)] private static bool Hud100Check() => CheckHud("100 %", 1f);
        [MenuItem(HudMenu + "125 %", true)] private static bool Hud125Check() => CheckHud("125 %", 1.25f);
        [MenuItem(HudMenu + "150 %", true)] private static bool Hud150Check() => CheckHud("150 %", 1.5f);

        private static void SetText(float scale)
        {
            UiScaleSettings.SetTextScale(scale);
            UiScaleSettings.Save();
        }

        private static void SetHud(float scale)
        {
            UiScaleSettings.SetHudScale(scale);
            UiScaleSettings.Save();
        }

        private static bool CheckText(string label, float scale)
        {
            Menu.SetChecked(TextMenu + label, Mathf.Approximately(UiScaleSettings.GetTextScale(), scale));
            return true;
        }

        private static bool CheckHud(string label, float scale)
        {
            Menu.SetChecked(HudMenu + label, Mathf.Approximately(UiScaleSettings.GetHudScale(), scale));
            return true;
        }
    }
}
