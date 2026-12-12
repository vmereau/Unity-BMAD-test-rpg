using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the dialogue panel in the "Slate &amp; Bone" look, UX pick 8A (spec-dialogue-panel-slate-and-bone): one framed
    /// slate band at the bottom centre that hugs its content (name + Escape hint, line or prompt, option rows with key
    /// caps, the advance key), the option row prefab, and the <c>UICanvas</c> instance (place, HUD hider).
    /// Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.DialogueSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class DialogueSlateLayoutBuilder
    {
        private const string PanelPrefab = "Assets/_Game/Prefabs/UI/Dialogue/DialoguePanel.prefab";
        private const string RowPrefab = "Assets/_Game/Prefabs/UI/Dialogue/TopicButtonPrefab.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";

        // Band at 1920×1080: x 440, 1040 wide, bottom edge at y 1036 (44 above the screen bottom); grows upward.
        private const float BandW = 1040f, BandBottom = 44f;
        private const int PadX = 32, PadTop = 20, PadBottom = 18;
        private const float HeaderH = 34f, NameSize = 26f, LineSize = 24f, OptionSize = 20f, HintW = 220f;
        private const float RowMinH = 40f, RowGap = 2f, KeyH = 30f, RuleInset = 10f;
        private const int MaxRows = 6;
        private const float MaxListH = MaxRows * RowMinH + (MaxRows - 1) * RowGap; // 250
        private const float TextW = BandW - 2 * PadX;                              // 976

        private static TMP_FontAsset _heading, _body;
        private static Sprite _well, _frame;

        [MenuItem("Tools/UI/Build Slate Dialogue")]
        public static string Build()
        {
            _heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            _body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            _well = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            _frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            if (_heading == null || _body == null || _well == null || _frame == null)
                return "ERROR: heading / body font or UI_SlateWell / UI_OutlineFrame sprite missing (run Tools/UI/Build Slate Inventory first)";
            foreach (var path in new[] { PanelPrefab, RowPrefab, CanvasPrefab })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return "ERROR: " + path + " not found";

            // Check every part first, so a failure never leaves one prefab rebuilt and the next one not.
            string error = Preflight();
            if (error != null) return "ERROR: " + error;
            B.EditPrefab(RowPrefab, null, root => error = BuildRow(root));
            if (error != null) return "ERROR: " + error;
            B.EditPrefab(PanelPrefab, null, root => error = BuildPanel(root));
            if (error != null) return "ERROR: " + error;
            B.EditPrefab(CanvasPrefab, null, root => error = BuildCanvas(root));
            if (error != null) return "ERROR: " + error;

            AssetDatabase.SaveAssets();
            return "Slate dialogue built: band, option row, advance key, Escape hint, UICanvas place + HUD hider.";
        }

        private static string Preflight()
        {
            var row = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefab).transform;
            if (row.Find("Label") == null) return "TopicButtonPrefab: Label child not found";
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPrefab).transform;
            if (panel.GetComponent<DialogueUI>() == null) return "DialoguePanel: DialogueUI not found";
            foreach (var paths in new[]
                     {
                         new[] { "NPCNameText", "Header/NPCNameText" }, new[] { "ContentArea" }, new[] { "Background" },
                         new[] { "ContentArea/Choice Text" }, new[] { "ContentArea/TopicsScrollView" },
                         new[] { "ContentArea/ResponseWrapper/ResponseText" },
                         new[] { "ContentArea/ResponseWrapper/NextNodeButtonPrefab/Label",
                                 "ContentArea/ResponseWrapper/AdvanceRow/NextNodeButtonPrefab/Label" },
                     })
                if (System.Array.TrueForAll(paths, path => panel.Find(path) == null))
                    return "DialoguePanel: " + paths[0] + " not found";
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefab).transform;
            if (canvas.Find("DialoguePanel") == null) return "UICanvas: DialoguePanel not found";
            if (canvas.Find("Game")?.GetComponent<HudVisibilityUI>() == null) return "UICanvas: Game/HudVisibilityUI not found";
            return null;
        }

        // ── Option row (TopicButtonPrefab) ──────────────────────────────────────

        private static string BuildRow(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            var label = rt.Find("Label") as RectTransform;
            if (label == null) return "TopicButtonPrefab: Label child not found";

            var background = B.Get<Image>(rt);
            background.sprite = null;
            background.color = Color.clear;
            background.raycastTarget = true;
            var button = B.Get<Button>(rt);
            button.transition = Selectable.Transition.None; // DialogueOptionRowUI paints hover and state
            button.targetGraphic = background;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None; // keys pick through DialogueUI, never through UI navigation
            button.navigation = nav;

            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.padding = new RectOffset(12, 12, 5, 5);
            row.spacing = 14f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var rowLayout = B.Get<LayoutElement>(rt);
            rowLayout.minHeight = RowMinH;

            var bar = B.Child(rt, "HoverBar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(6f, 0f);
            B.Flat(bar, UiSlate.Bone);
            bar.gameObject.SetActive(false);

            var key = KeyCap(rt, "Key", "1");
            var keyGroup = B.Get<CanvasGroup>(key);
            keyGroup.blocksRaycasts = false;

            var tag = B.Child(rt, "Tag");
            var tagLayout = B.Get<HorizontalLayoutGroup>(tag);
            tagLayout.padding = new RectOffset(8, 8, 2, 2);
            tagLayout.childAlignment = TextAnchor.MiddleCenter;
            tagLayout.childControlWidth = tagLayout.childControlHeight = true;
            tagLayout.childForceExpandWidth = tagLayout.childForceExpandHeight = false;
            B.Frame(tag, "Edge", _frame, 0f, 1.5f, UiSlate.Torch); // 2 px torch outline
            var tagText = Heading(B.Child(tag, "Text"), UiSlate.MIN_TEXT_SIZE, UiSlate.Torch, TextAlignmentOptions.Center);
            tagText.characterSpacing = 4f;
            tagText.text = "Trade";

            label.SetSiblingIndex(tag.GetSiblingIndex() + 1);
            var labelText = Body(label, OptionSize, UiSlate.Bone, TextAlignmentOptions.MidlineLeft, true);
            labelText.overflowMode = TextOverflowModes.Overflow;
            var labelLayout = B.Get<LayoutElement>(label);
            labelLayout.preferredWidth = 0f; // takes the row's free width (flexible), wraps inside it
            labelLayout.flexibleWidth = 1f;

            var asked = B.Child(rt, "Asked");
            asked.SetAsLastSibling();
            var askedText = Heading(asked, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
            askedText.characterSpacing = 4f;
            askedText.text = "Asked";
            asked.gameObject.SetActive(false);

            var ui = B.Get<DialogueOptionRowUI>(rt);
            var so = new SerializedObject(ui);
            B.Ref(so, "_button", button);
            B.Ref(so, "_background", background);
            B.Ref(so, "_hoverBar", bar.gameObject);
            B.Ref(so, "_keyGroup", keyGroup);
            B.Ref(so, "_keyText", key.Find("Text").GetComponent<TMP_Text>());
            B.Ref(so, "_tagRoot", tag.gameObject);
            B.Ref(so, "_tagText", tagText);
            B.Ref(so, "_label", labelText);
            B.Ref(so, "_askedWord", asked.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            return null;
        }

        // ── Band (DialoguePanel) ────────────────────────────────────────────────

        private static string BuildPanel(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            var ui = root.GetComponent<DialogueUI>();
            if (ui == null) return "DialoguePanel: DialogueUI not found";
            var name = rt.Find("NPCNameText") ?? rt.Find("Header/NPCNameText");
            var content = rt.Find("ContentArea") as RectTransform;
            var background = rt.Find("Background") as RectTransform;
            if (name == null || content == null || background == null) return "DialoguePanel: NPCNameText / ContentArea / Background not found";
            var prompt = content.Find("Choice Text") as RectTransform;
            var scroll = content.Find("TopicsScrollView") as RectTransform;
            var wrapper = content.Find("ResponseWrapper") as RectTransform;
            if (prompt == null || scroll == null || wrapper == null) return "DialoguePanel: Choice Text / TopicsScrollView / ResponseWrapper not found";
            var line = wrapper.Find("ResponseText") as RectTransform;
            var next = (wrapper.Find("NextNodeButtonPrefab") ?? wrapper.Find("AdvanceRow/NextNodeButtonPrefab")) as RectTransform;
            if (line == null || next == null) return "DialoguePanel: ResponseText / NextNodeButtonPrefab not found";

            PlaceBand(rt);
            var band = B.Get<VerticalLayoutGroup>(rt);
            band.padding = new RectOffset(PadX, PadX, PadTop, PadBottom);
            band.spacing = 4f;
            band.childAlignment = TextAnchor.UpperLeft;
            band.childControlWidth = band.childControlHeight = true;
            band.childForceExpandWidth = true;
            band.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(rt);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Slate 95 % fill (also the click target that advances a line), 2 px bone edge, 1 px hairline 6 px out.
            B.Get<LayoutElement>(background).ignoreLayout = true;
            B.Stretch(background, 0f);
            var fill = B.Get<Image>(background);
            fill.sprite = null;
            fill.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            fill.raycastTarget = true;
            background.SetAsFirstSibling();
            B.Frame(rt, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);
            B.Frame(rt, "Hair", _frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            rt.Find("Edge").SetSiblingIndex(1);
            rt.Find("Hair").SetSiblingIndex(2);

            // Header: speaker's name on the left, "[ESC] LEAVE" on the right.
            var header = B.Child(rt, "Header");
            header.SetSiblingIndex(3);
            var headerLayout = B.Get<LayoutElement>(header);
            headerLayout.minHeight = headerLayout.preferredHeight = HeaderH;
            name.SetParent(header, false);
            var nameRt = (RectTransform)name;
            B.Stretch(nameRt, 0f);
            nameRt.offsetMax = new Vector2(-HintW, 0f);
            Heading(nameRt, NameSize, UiSlate.Torch, TextAlignmentOptions.MidlineLeft).overflowMode = TextOverflowModes.Ellipsis;
            var hint = BuildEscapeHint(header);

            // Content: prompt / options / line; 14 px between them.
            content.SetSiblingIndex(4);
            var contentLayout = B.Get<VerticalLayoutGroup>(content);
            contentLayout.padding = new RectOffset(0, 0, 0, 0);
            contentLayout.spacing = 14f;
            contentLayout.childAlignment = TextAnchor.UpperLeft;
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            LineText(prompt);
            BuildOptions(scroll);
            BuildLine(wrapper, line, next);

            var so = new SerializedObject(ui);
            B.Ref(so, "_escapeHint", hint.gameObject);
            so.FindProperty("_optionsInset").floatValue = RuleInset;
            so.FindProperty("_maxOptionsHeight").floatValue = MaxListH;
            so.FindProperty("_textWidth").floatValue = TextW;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The HUD (vitals, quick bar) hides while the band is open; feedback layers stay. _hud is a UICanvas override.
            B.Get<HideHudWhileOpen>(rt);
            return null;
        }

        /// <summary>Bottom-centre anchor, pivot at the bottom: the band grows upward as its content does.</summary>
        private static void PlaceBand(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, BandBottom);
            rt.sizeDelta = new Vector2(BandW, rt.sizeDelta.y > 0f ? rt.sizeDelta.y : 300f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        private static RectTransform BuildEscapeHint(RectTransform header)
        {
            var hint = B.Child(header, "EscapeHint");
            hint.anchorMin = new Vector2(1f, 0f);
            hint.anchorMax = new Vector2(1f, 1f);
            hint.pivot = new Vector2(1f, 0.5f);
            hint.anchoredPosition = Vector2.zero;
            hint.sizeDelta = new Vector2(HintW, 0f);
            var layout = B.Get<HorizontalLayoutGroup>(hint);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            KeyCap(hint, "Key", "Esc", UiSlate.TextSecond);
            var word = Heading(B.Child(hint, "Word"), UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
            word.characterSpacing = 4f;
            word.text = "Leave";
            hint.Find("Word").SetAsLastSibling();
            return hint;
        }

        /// <summary>Option list: a bone hairline on top, rows under it, thin bone scrollbar. Height set by DialogueUI.</summary>
        private static void BuildOptions(RectTransform scroll)
        {
            var layout = B.Get<LayoutElement>(scroll);
            layout.minHeight = -1f;
            layout.flexibleHeight = 0f;
            layout.preferredHeight = RuleInset + MaxListH;

            var rule = B.Child(scroll, "Rule");
            rule.anchorMin = new Vector2(0f, 1f);
            rule.anchorMax = new Vector2(1f, 1f);
            rule.pivot = new Vector2(0.5f, 1f);
            rule.anchoredPosition = Vector2.zero;
            rule.sizeDelta = new Vector2(0f, 1f);
            B.Flat(rule, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            rule.SetAsFirstSibling();

            var viewport = scroll.Find("Viewport") as RectTransform;
            if (viewport != null)
            {
                // The ScrollRect (AutoHideAndExpandViewport) resets the viewport's rect, so the gap under the rule is
                // the rows' top padding, not a viewport offset.
                viewport.offsetMax = new Vector2(viewport.offsetMax.x, 0f);
                var rows = viewport.Find("TopicsContent");
                if (rows != null)
                {
                    // Placeholder rows saved in the prefab: DialogueUI clears and spawns its own.
                    for (int i = rows.childCount - 1; i >= 0; i--)
                        Object.DestroyImmediate(rows.GetChild(i).gameObject, true);
                    var list = B.Get<VerticalLayoutGroup>(rows);
                    list.padding = new RectOffset(0, 0, (int)RuleInset, 0);
                    list.spacing = RowGap;
                    list.childControlWidth = list.childControlHeight = true;
                    list.childForceExpandWidth = true;
                    list.childForceExpandHeight = false;
                }
            }

            var scrollRect = scroll.GetComponent<ScrollRect>();
            if (scrollRect != null && scrollRect.verticalScrollbar != null)
            {
                var track = scrollRect.verticalScrollbar.GetComponent<Image>();
                if (track != null) track.color = Color.clear;
                if (scrollRect.verticalScrollbar.handleRect != null &&
                    scrollRect.verticalScrollbar.handleRect.TryGetComponent(out Image handle))
                {
                    handle.sprite = null;
                    handle.color = UiSlate.WithAlpha(UiSlate.Bone, 0.6f);
                }
            }
        }

        /// <summary>Line, then "[SPACE] CONTINUE" at the bottom right (the advance button).</summary>
        private static void BuildLine(RectTransform wrapper, RectTransform line, RectTransform next)
        {
            var layout = B.Get<VerticalLayoutGroup>(wrapper);
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            LineText(line);

            var advanceRow = B.Child(wrapper, "AdvanceRow");
            advanceRow.SetAsLastSibling();
            var rowLayout = B.Get<HorizontalLayoutGroup>(advanceRow);
            rowLayout.childAlignment = TextAnchor.MiddleRight;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            // The advance button was saved as an instance of the option row prefab: unpack it and strip the row parts,
            // so the row's tag / ASKED word / row component never reach it.
            if (PrefabUtility.IsAnyPrefabInstanceRoot(next.gameObject))
                PrefabUtility.UnpackPrefabInstance(next.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var rowUi = next.GetComponent<DialogueOptionRowUI>();
            if (rowUi != null) Object.DestroyImmediate(rowUi, true);
            foreach (var part in new[] { "Tag", "Asked", "HoverBar" })
                if (next.Find(part) is Transform t) Object.DestroyImmediate(t.gameObject, true);
            next.SetParent(advanceRow, false);

            var nextLayout = B.Get<LayoutElement>(next);
            nextLayout.minHeight = nextLayout.preferredHeight = KeyH;
            nextLayout.flexibleHeight = 0f;
            var nextRow = B.Get<HorizontalLayoutGroup>(next);
            nextRow.padding = new RectOffset(0, 0, 0, 0);
            nextRow.spacing = 10f;
            nextRow.childAlignment = TextAnchor.MiddleRight;
            nextRow.childControlWidth = nextRow.childControlHeight = true;
            nextRow.childForceExpandWidth = nextRow.childForceExpandHeight = false;
            var hit = B.Get<Image>(next);
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var key = KeyCap(next, "Key", "Space");
            key.SetAsFirstSibling();
            var keyGroup = key.GetComponent<CanvasGroup>();
            if (keyGroup != null) Object.DestroyImmediate(keyGroup, true);
            var label = next.Find("Label") as RectTransform;
            if (label == null) return;
            label.SetAsLastSibling();
            var labelLayout = label.GetComponent<LayoutElement>();
            if (labelLayout != null) Object.DestroyImmediate(labelLayout, true); // the row's flexible label would push the key left
            var word = Heading(label, 20f, Color.white, TextAlignmentOptions.MidlineRight); // tinted by the button
            word.characterSpacing = 6f;

            var button = next.GetComponent<Button>();
            if (button == null) return;
            button.targetGraphic = word;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.Bone;
            colors.highlightedColor = UiSlate.Torch;
            colors.pressedColor = UiSlate.Torch;
            colors.selectedColor = UiSlate.Bone;
            colors.disabledColor = UiSlate.TextSecond;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
        }

        /// <summary>NPC line / choice prompt: 24 bone, wraps, cut with an ellipsis past DialogueUI's line cap.</summary>
        private static void LineText(RectTransform rt)
        {
            var text = Body(rt, LineSize, UiSlate.Bone, TextAlignmentOptions.TopLeft, true);
            text.overflowMode = TextOverflowModes.Ellipsis;
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = -1f;
            layout.preferredHeight = -1f;
            layout.flexibleHeight = 0f;
        }

        // ── UICanvas ────────────────────────────────────────────────────────────

        private static string BuildCanvas(GameObject root)
        {
            var panel = root.transform.Find("DialoguePanel") as RectTransform;
            if (panel == null) return "UICanvas: DialoguePanel not found";
            var hud = root.transform.Find("Game")?.GetComponent<HudVisibilityUI>();
            if (hud == null) return "UICanvas: Game/HudVisibilityUI not found";
            PlaceBand(panel); // the instance carried the old anchor overrides
            var hider = panel.GetComponent<HideHudWhileOpen>();
            if (hider == null) return "UICanvas: DialoguePanel has no HideHudWhileOpen (panel prefab not rebuilt?)";
            var so = new SerializedObject(hider);
            B.Ref(so, "_hud", hud);
            so.ApplyModifiedPropertiesWithoutUndo();
            // Overrides on the deleted placeholder rows are orphans now.
            PrefabUtility.RemoveUnusedOverrides(new[] { panel.gameObject }, InteractionMode.AutomatedAction);
            return null;
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        /// <summary>Key cap: 30 tall, at least 30 wide, 1.5 px edge on a well, Barlow 18 capitals.</summary>
        private static RectTransform KeyCap(RectTransform parent, string name, string key, Color? tint = null)
        {
            Color color = tint ?? UiSlate.Bone;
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
            var image = B.Get<Image>(rt);
            image.sprite = _well;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = 1.33f; // 1.5 px edge
            image.color = color;
            image.raycastTarget = false;
            var text = Heading(B.Child(rt, "Text"), UiSlate.MIN_TEXT_SIZE, color, TextAlignmentOptions.Center);
            text.characterSpacing = 2f;
            text.text = key;
            return rt;
        }

        private static TMP_Text Heading(RectTransform rt, float size, Color color, TextAlignmentOptions align)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = _heading;
            text.fontSharedMaterial = _heading.material;
            text.fontSize = size;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 6f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_Text Body(RectTransform rt, float size, Color color, TextAlignmentOptions align, bool wrap)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = _body;
            text.fontSharedMaterial = _body.material;
            text.fontSize = size;
            text.fontStyle = FontStyles.Normal;
            text.characterSpacing = 0f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
