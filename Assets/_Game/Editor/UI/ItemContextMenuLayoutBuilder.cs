using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using T = Game.Editor.TwoListSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the item context menu (UX 34C, spec-inventory-context-menu) and its split-stack count card in the
    /// "Slate &amp; Bone" look, then wires them:
    /// <list type="bullet">
    /// <item><c>Inventory/ItemContextMenu.prefab</c>: slate 97 % card, 2 px bone edge + hairline outside, title in grey
    /// heading capitals, a 42 px row template (picked-row hover), a hairline separator template and the quick-bar
    /// submenu (same frame) with its own row template.</item>
    /// <item><c>Inventory/SplitStackCard.prefab</c>: transparent full-screen root (a click outside cancels), the card
    /// with the item name, − count + (the crafting stepper) and Split [ENTER] / Cancel [ESC].</item>
    /// <item>The hosts (<c>InventoryUI</c>, <c>ContainerUI</c>, <c>NPCTradeUI</c> prefabs), the trade screen's Sell all
    /// trade goods button and toasts, the quick bar on the two-list screens and the <c>OnTradeRefused</c> toast
    /// (<c>UICanvas</c> overrides).</item>
    /// </list>
    /// Idempotent. MCP: <c>return Game.Editor.ItemContextMenuLayoutBuilder.Build();</c>
    /// </summary>
    public static class ItemContextMenuLayoutBuilder
    {
        internal const string MenuPrefab = "Assets/_Game/Prefabs/UI/Inventory/ItemContextMenu.prefab";
        internal const string SplitPrefab = "Assets/_Game/Prefabs/UI/Inventory/SplitStackCard.prefab";
        private const string InventoryPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryUI.prefab";
        private const string ContainerPrefab = "Assets/_Game/Prefabs/UI/Container/ContainerUI.prefab";
        private const string TradePrefab = "Assets/_Game/Prefabs/UI/Trade/NPCTradeUI.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string TitledToastEvent = "Assets/_Game/Data/Events/OnTitledToast.asset";
        private const string TradeRefusedEvent = "Assets/_Game/Data/Events/OnTradeRefused.asset";

        // DESIGN.md → context-menu (mockup b-compare-10.html, 34C).
        private const float MenuW = 300f, SubmenuW = 330f, RowH = 42f, TitleH = 38f, SeparatorH = 9f;
        private const float RowPadLeft = 22f, RowPadRight = 16f, BarW = 6f, Chevron = 12f;
        private const float FillAlpha = 0.97f, SeparatorAlpha = 0.25f, HairlineAlpha = 0.31f;
        private const float CardW = 380f, KeyH = 30f, ButtonH = 44f; // two key-cap buttons side by side

        private static Sprite _frame;
        private static TMP_FontAsset _heading;
        private static TMP_FontAsset _body;

        [MenuItem("Tools/UI/Build Item Context Menu")]
        public static string Build()
        {
            _frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            if (_frame == null) return "ERROR: " + B.FrameSprite + " not found";
            _heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            if (_heading == null) return "ERROR: heading font not found at " + B.HeadingFont;
            _body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (_body == null) return "ERROR: body font not found at " + B.BodyFont;
            foreach (string path in new[] { InventoryPrefab, ContainerPrefab, TradePrefab, CanvasPrefab })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return "ERROR: " + path + " not found";
            var titled = AssetDatabase.LoadAssetAtPath<GameEventSO_TitledToast>(TitledToastEvent);
            if (titled == null) return "ERROR: " + TitledToastEvent + " not found";

            var refused = EnsureTradeRefusedEvent();
            BuildMenu();
            BuildSplitCard();
            var menu = AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefab).GetComponent<ItemContextMenuUI>();
            var split = AssetDatabase.LoadAssetAtPath<GameObject>(SplitPrefab).GetComponent<SplitStackCardUI>();

            B.EditPrefab(InventoryPrefab, null, root => WireHost(root.GetComponent<InventoryUI>(), menu, split));
            B.EditPrefab(ContainerPrefab, null, root => WireHost(root.GetComponent<ContainerUI>(), menu, split));
            B.EditPrefab(TradePrefab, null, root =>
            {
                var trade = root.GetComponent<NPCTradeUI>();
                WireHost(trade, menu, split);
                var column = (RectTransform)root.transform.Find("PlayerSide");
                if (column == null)
                {
                    Debug.LogError("[ItemContextMenuLayoutBuilder] NPCTradeUI.prefab has no PlayerSide: Sell all not built");
                    return;
                }
                var (sellAll, label) = T.BuildSellAll(column, _heading);
                var so = new SerializedObject(trade);
                B.Ref(so, "_sellAllButton", sellAll);
                B.Ref(so, "_sellAllLabel", label);
                B.Ref(so, "_onTitledToast", titled);
                B.Ref(so, "_onTradeRefused", refused);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            string canvas = WireCanvas(refused);
            AssetDatabase.SaveAssets();
            return canvas ?? "Item context menu built: ItemContextMenu, SplitStackCard, hosts and UICanvas wired";
        }

        private static GameEventSO_String EnsureTradeRefusedEvent()
        {
            var channel = AssetDatabase.LoadAssetAtPath<GameEventSO_String>(TradeRefusedEvent);
            if (channel != null) return channel;
            channel = ScriptableObject.CreateInstance<GameEventSO_String>();
            AssetDatabase.CreateAsset(channel, TradeRefusedEvent);
            return channel;
        }

        private static void WireHost(Component host, ItemContextMenuUI menu, SplitStackCardUI split)
        {
            var so = new SerializedObject(host);
            B.Ref(so, "_contextMenuPrefab", menu);
            B.Ref(so, "_splitCardPrefab", split);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>UICanvas: the two-list screens reach the quick bar; the toasts listen to OnTradeRefused.</summary>
        private static string WireCanvas(GameEventSO_String refused)
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var bar = root.GetComponentInChildren<ActionBarUI>(true);
                var container = root.GetComponentInChildren<ContainerUI>(true);
                var trade = root.GetComponentInChildren<NPCTradeUI>(true);
                var toasts = root.GetComponentInChildren<NotificationToastUI>(true);
                if (bar == null || container == null || trade == null || toasts == null)
                {
                    error = "ERROR: UICanvas: ActionBarUI, ContainerUI, NPCTradeUI or NotificationToastUI not found";
                    return;
                }
                foreach (Component host in new Component[] { container, trade })
                {
                    var so = new SerializedObject(host);
                    B.Ref(so, "_actionBarUI", bar);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var toastSo = new SerializedObject(toasts);
                B.Ref(toastSo, "_onTradeRefused", refused);
                toastSo.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }

        // ── ItemContextMenu.prefab ───────────────────────────────────────────

        private static void BuildMenu()
        {
            B.EditPrefab(MenuPrefab, "ItemContextMenu", root =>
            {
                var rt = (RectTransform)root.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(MenuW, 200f);
                Card(rt, 6, 8);

                var title = B.Child(rt, "Title");
                var titleText = Heading(title, UiSlate.TextSecond);
                titleText.text = "SHORT IRON SWORD";
                titleText.margin = new Vector4(RowPadLeft, 0f, RowPadRight, 0f);
                Height(title, TitleH);
                title.SetSiblingIndex(0);

                var row = Row(rt, "Row");
                row.transform.SetSiblingIndex(1);

                var separator = B.Child(rt, "Separator");
                Height(separator, SeparatorH);
                var line = B.Child(separator, "Line");
                line.anchorMin = new Vector2(0f, 0.5f);
                line.anchorMax = new Vector2(1f, 0.5f);
                line.pivot = new Vector2(0.5f, 0.5f);
                line.offsetMin = new Vector2(14f, -0.5f);
                line.offsetMax = new Vector2(-14f, 0.5f);
                B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, SeparatorAlpha));
                separator.SetSiblingIndex(2);
                separator.gameObject.SetActive(false);

                var submenu = B.Child(rt, "Submenu");
                B.Get<LayoutElement>(submenu).ignoreLayout = true;
                submenu.anchorMin = submenu.anchorMax = new Vector2(1f, 1f);
                submenu.pivot = new Vector2(0f, 1f);
                submenu.sizeDelta = new Vector2(SubmenuW, 200f);
                Card(submenu, 6, 6);
                var subRow = Row(submenu, "Row");
                submenu.SetAsLastSibling();
                submenu.gameObject.SetActive(false);

                B.Get<UiTextScaleGroup>(rt);
                var ui = B.Get<ItemContextMenuUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_title", titleText);
                B.Ref(so, "_rowTemplate", row);
                B.Ref(so, "_separatorTemplate", separator.gameObject);
                B.Ref(so, "_submenu", submenu);
                B.Ref(so, "_submenuRowTemplate", subRow);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>Slate card: 97 % fill, column layout sized to its rows, 2 px bone edge, hairline 4 px outside.</summary>
        private static void Card(RectTransform rt, int padTop, int padBottom)
        {
            var image = B.Get<Image>(rt);
            image.sprite = null;
            image.color = UiSlate.WithAlpha(UiSlate.Slate, FillAlpha);
            image.raycastTarget = true;
            var column = B.Get<VerticalLayoutGroup>(rt);
            column.padding = new RectOffset(2, 2, padTop, padBottom); // rows inside the 2 px edge
            column.spacing = 0f;
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = B.Get<ContentSizeFitter>(rt);
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            B.Frame(rt, "Edge", _frame, 0f, 1.5f, UiSlate.Bone);                                  // 2 px
            B.Frame(rt, "Hairline", _frame, -5f, 3f, UiSlate.WithAlpha(UiSlate.Bone, HairlineAlpha)); // 1 px, 4 px out
        }

        /// <summary>42 px row template (inactive): fill (hover), 6 px bone bar, verb, grey mark, chevron.</summary>
        private static ContextMenuRowUI Row(RectTransform parent, string name)
        {
            var rt = B.Child(parent, name);
            Height(rt, RowH);
            var fill = B.Get<Image>(rt);
            fill.sprite = null;
            fill.color = Color.clear;
            fill.raycastTarget = true; // the row takes the pointer
            var layout = B.Get<HorizontalLayoutGroup>(rt);
            layout.padding = new RectOffset((int)RowPadLeft, (int)RowPadRight, 0, 0);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var bar = B.Child(rt, "Bar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(BarW, 0f);
            B.Flat(bar, UiSlate.Bone);
            bar.gameObject.SetActive(false);

            var label = B.BodyText(B.Child(rt, "Label"), UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
            label.font = _body;
            label.fontSize = 20f;
            label.text = "Equip";
            B.Get<LayoutElement>(label.rectTransform).flexibleWidth = 1f;

            var mark = B.BodyText(B.Child(rt, "Mark"), UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
            mark.font = _body;
            mark.text = "1–6";
            var markLayout = B.Get<LayoutElement>(mark.rectTransform);
            markLayout.flexibleWidth = 0f;

            var chevron = B.Child(rt, "Chevron");
            var chevronLayout = B.Get<LayoutElement>(chevron);
            chevronLayout.preferredWidth = chevronLayout.minWidth = Chevron;
            Stroke(chevron, "Upper", new Vector2(0f, 3f), 9f, -45f);
            Stroke(chevron, "Lower", new Vector2(0f, -3f), 9f, 45f);
            chevron.gameObject.SetActive(false);

            var ui = B.Get<ContextMenuRowUI>(rt);
            var so = new SerializedObject(ui);
            B.Ref(so, "_fill", fill);
            B.Ref(so, "_bar", bar.gameObject);
            B.Ref(so, "_label", label);
            B.Ref(so, "_mark", mark);
            B.Ref(so, "_chevron", chevron.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            rt.gameObject.SetActive(false);
            return ui;
        }

        /// <summary>2 px stroke rotated around its centre (the body font has no chevron glyph).</summary>
        private static void Stroke(RectTransform parent, string name, Vector2 offset, float length, float angle)
        {
            var rt = B.Child(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(length, 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            B.Flat(rt, UiSlate.TextSecond);
        }

        // ── SplitStackCard.prefab ────────────────────────────────────────────

        private static void BuildSplitCard()
        {
            B.EditPrefab(SplitPrefab, "SplitStackCard", root =>
            {
                var rt = (RectTransform)root.transform;
                B.Stretch(rt, 0f);
                var catcher = B.Get<Image>(rt);
                catcher.sprite = null;
                catcher.color = Color.clear;
                catcher.raycastTarget = true; // a click outside the card cancels

                var card = B.Child(rt, "Card");
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
                card.sizeDelta = new Vector2(CardW, 180f);
                Card(card, 18, 20);
                var column = card.GetComponent<VerticalLayoutGroup>();
                column.padding = new RectOffset(22, 22, 18, 20);
                column.spacing = 14f;
                column.childAlignment = TextAnchor.UpperCenter;

                var title = B.Child(card, "Title");
                var titleText = Heading(title, UiSlate.TextSecond);
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.text = "ONION";
                Height(title, 28f);
                title.SetSiblingIndex(2); // after the two frames

                var stepper = B.Child(card, "Stepper");
                var stepRow = B.Get<HorizontalLayoutGroup>(stepper);
                stepRow.spacing = 12f;
                stepRow.childAlignment = TextAnchor.MiddleCenter;
                stepRow.childControlWidth = stepRow.childControlHeight = true;
                stepRow.childForceExpandWidth = stepRow.childForceExpandHeight = false;
                Height(stepper, 46f);
                var minus = CraftingSlateLayoutBuilder.StepButton(stepper, "MinusButton", "−");
                var quantity = B.Child(stepper, "Quantity");
                var quantityText = B.BodyText(quantity, UiSlate.Bone, TextAlignmentOptions.Center);
                quantityText.fontSize = 20f;
                quantityText.fontStyle = FontStyles.Bold;
                quantityText.text = "2";
                var quantityLayout = B.Get<LayoutElement>(quantity);
                quantityLayout.preferredWidth = quantityLayout.minWidth = 56f;
                quantityLayout.preferredHeight = 36f;
                var plus = CraftingSlateLayoutBuilder.StepButton(stepper, "PlusButton", "+");
                minus.transform.SetSiblingIndex(0);
                quantity.SetSiblingIndex(1);
                plus.transform.SetSiblingIndex(2);
                stepper.SetSiblingIndex(3);

                var buttons = B.Child(card, "Buttons");
                var row = B.Get<HorizontalLayoutGroup>(buttons);
                row.spacing = 10f;
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                Height(buttons, ButtonH);
                var confirm = VerbButton(buttons, "SplitButton", "Split", "Enter");
                var cancel = VerbButton(buttons, "CancelButton", "Cancel", "Esc");
                buttons.SetSiblingIndex(4);

                B.Get<UiTextScaleGroup>(rt);
                var ui = B.Get<SplitStackCardUI>(rt);
                var so = new SerializedObject(ui);
                B.Ref(so, "_card", card);
                B.Ref(so, "_title", titleText);
                B.Ref(so, "_minusButton", minus);
                B.Ref(so, "_plusButton", plus);
                B.Ref(so, "_countText", quantityText);
                B.Ref(so, "_confirmButton", confirm);
                B.Ref(so, "_cancelButton", cancel);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>Well button with a 1.5 px bone edge: [KEY] cap, then the verb (the confirm card's buttons).</summary>
        private static Button VerbButton(RectTransform parent, string name, string verb, string key)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = ButtonH;
            layout.minWidth = 116f;
            Well(rt).raycastTarget = true;
            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.padding = new RectOffset(7, 14, 0, 0);
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var cap = B.Child(rt, "Key");
            var capLayout = B.Get<LayoutElement>(cap);
            capLayout.minWidth = KeyH;
            capLayout.minHeight = capLayout.preferredHeight = KeyH;
            var capRow = B.Get<HorizontalLayoutGroup>(cap);
            capRow.padding = new RectOffset(7, 7, 0, 0);
            capRow.childAlignment = TextAnchor.MiddleCenter;
            capRow.childControlWidth = capRow.childControlHeight = true;
            capRow.childForceExpandWidth = false;
            capRow.childForceExpandHeight = true;
            Well(cap);
            var capText = Heading(B.Child(cap, "Text"), UiSlate.Bone);
            capText.characterSpacing = 2f;
            capText.alignment = TextAlignmentOptions.Center;
            capText.overflowMode = TextOverflowModes.Overflow;
            capText.text = key;
            cap.SetSiblingIndex(0);

            var labelRt = B.Child(rt, "Label");
            var label = B.BodyText(labelRt, Color.white, TextAlignmentOptions.Center);
            label.font = _body;
            label.fontSize = 20f;
            label.overflowMode = TextOverflowModes.Overflow; // a button label never cuts (sized by the row)
            label.text = verb;
            labelRt.SetSiblingIndex(1);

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
            return button;
        }

        // ── Small parts ──────────────────────────────────────────────────────

        private static Image Well(RectTransform rt)
        {
            var image = B.Get<Image>(rt);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = 1.33f;
            image.color = UiSlate.Bone;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Heading(RectTransform rt, Color color)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = _heading;
            text.fontSize = UiSlate.MIN_TEXT_SIZE;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 4f;
            text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static void Height(RectTransform rt, float height)
        {
            var layout = B.Get<LayoutElement>(rt);
            layout.minHeight = layout.preferredHeight = height;
        }
    }
}
