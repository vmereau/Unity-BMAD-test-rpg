using System.IO;
using Game.Core;
using Game.Economy;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the container / loot, trade and give windows in the "Slate &amp; Bone" look, layout 13A "Centre lane"
    /// (spec-two-list-screens-slate-and-bone; UX decision log entries 12–13): each list a slate column of
    /// <c>InventoryRow</c> rows at the screen edges, the framed detail card centred in the lane between them and kept
    /// level with the picked row by <see cref="DetailCardFollowerUI"/>. Runs the inventory builder first (shared row
    /// prefab), then retires <c>InventoryPanel.prefab</c> once nothing uses it. Idempotent.
    /// MCP: <c>return Game.Editor.TwoListSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class TwoListSlateLayoutBuilder
    {
        private const string ContainerPrefab = "Assets/_Game/Prefabs/UI/Container/ContainerUI.prefab";
        private const string TradePrefab = "Assets/_Game/Prefabs/UI/Trade/NPCTradeUI.prefab";
        private const string TradeActionsPrefab = "Assets/_Game/Prefabs/UI/Trade/TradeDetailActions.prefab";
        private const string GivePrefab = "Assets/_Game/Prefabs/UI/Give/GiveItemUI.prefab";
        private const string InventoryPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryUI.prefab";
        private const string InventoryPanelPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryPanel.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string PlayerPrefab = "Assets/_Game/Prefabs/Player/Player.prefab";
        private const string GoldChangedEventGuid = "8e355bdf2d2bd8d48b8e53c8b37ce0e3"; // OnGoldChanged channel

        // Layout at 1920×1080 (mockup .working/build_two_list_cards.py, option 13A).
        // Shared with CraftingSlateLayoutBuilder (the crafting screen uses the same two-list frame).
        internal const float LeftX = 30f, RightX = 1200f, ColumnW = 690f, Pad = 28f;
        internal const float ListW = ColumnW - 2f * Pad; // 634
        internal const float TitleTop = 44f, TitleH = 54f, TitleFont = 26f;
        internal const float HeaderTop = 122f, ListTop = 154f, ListBottom = 904f, FootTop = 908f, GoldTop = 914f;
        internal const float CardX = 745f, CardW = 430f;
        private const float CardMaxW = 1200f - CardX - 6f - 4f; // text size: up to the right column (hairline 6 px out)
        private const float TakeAllW = 170f;
        private const float SellAllW = 360f; // right of "Gold 1234g"

        internal struct Column
        {
            public RectTransform Root, Content, Viewport;
            public TMP_Text Title, Gold;
        }

        [MenuItem("Tools/UI/Build Slate Two-List Screens")]
        public static string Build()
        {
            // Check everything before the first prefab is saved, so a failure never leaves the screens half-built.
            var heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            if (heading == null) return "ERROR: heading font not found at " + B.HeadingFont;
            var goldChanged = AssetDatabase.LoadAssetAtPath<GameEventSO_Int>(AssetDatabase.GUIDToAssetPath(GoldChangedEventGuid));
            if (goldChanged == null) return "ERROR: OnGoldChanged channel not found (GUID " + GoldChangedEventGuid + ")";
            string missing = CheckHosts();
            if (missing != null) return "ERROR: " + missing;

            string inventory = B.Build(); // the row prefab's right-anchored cells, the well sprite, the heading font
            if (inventory.StartsWith("ERROR")) return inventory;

            BuildContainer(heading, goldChanged);
            B.EditPrefab(TradeActionsPrefab, null, root => B.SkinActionButtons(root, greyDisabled: true));
            BuildTrade(heading);
            BuildGive(heading);
            string canvas = BuildCanvas();
            if (canvas != null) return "ERROR: " + canvas;
            string player = BuildPlayer();
            if (player != null) return "ERROR: " + player;
            string retired = RetireInventoryPanel();
            AssetDatabase.SaveAssets();
            return "Two-list screens built; " + retired + " | " + inventory;
        }

        // ── Screens ─────────────────────────────────────────────────────────────

        /// <summary>Null when the canvas holds the three hosts, the player a GoldSystem and each prefab the parts it is built from.</summary>
        private static string CheckHosts()
        {
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefab);
            if (canvas == null || canvas.GetComponentInChildren<ContainerUI>(true) == null
                || canvas.GetComponentInChildren<NPCTradeUI>(true) == null || canvas.GetComponentInChildren<GiveItemUI>(true) == null)
                return "UICanvas: ContainerUI, NPCTradeUI or GiveItemUI not found";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (player == null || player.GetComponentInChildren<GoldSystem>(true) == null)
                return "Player.prefab: GoldSystem not found";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TradeActionsPrefab) == null) return TradeActionsPrefab + " not found";
            var parts = new (string prefab, string[] children)[]
            {
                (ContainerPrefab, new[] { "ContainerSide", "PlayerSide" }),
                (TradePrefab, new[] { "NpcSide", "PlayerSide" }),
                (GivePrefab, new[] { "PlayerSide" }),
            };
            foreach (var (prefab, children) in parts)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                if (go == null) return prefab + " not found";
                if (go.GetComponentInChildren<ItemDetailPanelUI>(true) == null) return prefab + ": no ItemDetailPanel";
                foreach (string child in children)
                    if (go.transform.Find(child) == null) return prefab + ": child " + child + " not found";
            }
            var give = AssetDatabase.LoadAssetAtPath<GameObject>(GivePrefab).transform;
            if (give.Find("GiveSide/ItemDetailContainer/EmptyHint") == null && give.Find("DetailCard/EmptyHint") == null)
                return GivePrefab + ": EmptyHint not found";
            return null;
        }

        private static void BuildContainer(TMP_FontAsset heading, GameEventSO_Int goldChanged)
        {
            B.EditPrefab(ContainerPrefab, null, root =>
            {
                var rootRt = PrepareRoot(root, true);
                var left = BuildColumn((RectTransform)rootRt.Find("ContainerSide"), LeftX, heading, "Container", "Value", false);
                var right = BuildColumn((RectTransform)rootRt.Find("PlayerSide"), RightX, heading, "Inventory", "Value", true);
                var takeAll = BuildTakeAll(left.Root, heading);
                var detail = root.GetComponentInChildren<ItemDetailPanelUI>(true);
                var card = BuildCard(rootRt, detail);
                var actions = root.GetComponentInChildren<ContainerDetailActions>(true);
                if (actions != null) B.SkinActionButtons(actions.gameObject);
                RemoveChild(rootRt, "ItemDetailContainer");
                var follower = BuildFollower(rootRt, card, detail, false, null);

                var so = new SerializedObject(root.GetComponent<ContainerUI>());
                B.Ref(so, "_containerContentRoot", left.Content);
                B.Ref(so, "_playerContentRoot", right.Content);
                B.Ref(so, "_itemSlotPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(B.RowPrefab));
                B.Ref(so, "_takeAllButton", takeAll);
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_containerViewport", left.Viewport);
                B.Ref(so, "_playerViewport", right.Viewport);
                B.Ref(so, "_headingFont", heading);
                B.Ref(so, "_onGoldChanged", goldChanged);
                B.Ref(so, "_goldText", right.Gold);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void BuildTrade(TMP_FontAsset heading)
        {
            B.EditPrefab(TradePrefab, null, root =>
            {
                var rootRt = PrepareRoot(root, true);
                var left = BuildColumn((RectTransform)rootRt.Find("NpcSide"), LeftX, heading, "Trader", "Price", true);
                var right = BuildColumn((RectTransform)rootRt.Find("PlayerSide"), RightX, heading, "Inventory", "Value", true);
                var detail = root.GetComponentInChildren<ItemDetailPanelUI>(true);
                var card = BuildCard(rootRt, detail);
                RemoveChild(rootRt, "ItemDetailContainer");
                var follower = BuildFollower(rootRt, card, detail, false, null);

                var so = new SerializedObject(root.GetComponent<NPCTradeUI>());
                B.Ref(so, "_npcContentRoot", left.Content);
                B.Ref(so, "_playerContentRoot", right.Content);
                B.Ref(so, "_itemSlotPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(B.RowPrefab));
                B.Ref(so, "_goldText", right.Gold);
                B.Ref(so, "_npcGoldText", left.Gold);
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_npcViewport", left.Viewport);
                B.Ref(so, "_playerViewport", right.Viewport);
                B.Ref(so, "_headingFont", heading);
                B.Ref(so, "_npcTitleText", left.Title);
                var (sellAll, sellAllLabel) = BuildSellAll(right.Root, heading);
                B.Ref(so, "_sellAllButton", sellAll);
                B.Ref(so, "_sellAllLabel", sellAllLabel);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void BuildGive(TMP_FontAsset heading)
        {
            B.EditPrefab(GivePrefab, null, root =>
            {
                var rootRt = PrepareRoot(root, false);
                // The root's Image is the scrim: it also keeps clicks off the dialogue behind the window.
                var scrim = B.Get<Image>(rootRt);
                scrim.sprite = null;
                scrim.color = UiSlate.WithAlpha(UiSlate.Scrim, 0.55f);
                scrim.raycastTarget = true;

                var list = BuildColumn((RectTransform)rootRt.Find("PlayerSide"), LeftX, heading, "Give to", "Value", false);
                var detail = root.GetComponentInChildren<ItemDetailPanelUI>(true);
                var card = BuildCard(rootRt, detail);

                // Hint (nothing picked) above the panel, then the Give / Cancel row, all inside the card.
                var oldHint = rootRt.Find("GiveSide/ItemDetailContainer/EmptyHint");
                if (oldHint != null) oldHint.SetParent(card, false);
                var hintRt = (RectTransform)card.Find("EmptyHint");
                var hint = B.BodyText(hintRt, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
                hint.textWrappingMode = TextWrappingModes.Normal;
                hint.margin = new Vector4(14f, 0f, 14f, 0f);
                var hintLayout = B.Get<LayoutElement>(hintRt);
                hintLayout.preferredHeight = hintLayout.minHeight = 64f;
                hintRt.SetAsLastSibling(); // hint, then panel, then the buttons (same order on every rebuild)
                if (detail != null) detail.transform.SetAsLastSibling();

                var buttons = B.Child(card, "Buttons");
                var row = B.Get<HorizontalLayoutGroup>(buttons);
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                row.padding = new RectOffset(0, 0, 4, 12);
                var buttonsLayout = B.Get<LayoutElement>(buttons);
                buttonsLayout.preferredHeight = buttonsLayout.minHeight = 56f;
                var give = BuildButton(buttons, "GiveButton", "Give");
                var cancel = BuildButton(buttons, "CancelButton", "Cancel");
                B.SkinActionButtons(buttons.gameObject);
                buttons.SetAsLastSibling();
                RemoveChild(rootRt, "GiveSide"); // old title, hint box and ActionButton pair

                var follower = BuildFollower(rootRt, card, detail, true, list.Viewport);
                card.gameObject.SetActive(true);

                var so = new SerializedObject(root.GetComponent<GiveItemUI>());
                B.Ref(so, "_contentRoot", list.Content);
                B.Ref(so, "_itemSlotPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(B.RowPrefab));
                B.Ref(so, "_emptyHintText", hint);
                B.Ref(so, "_titleText", list.Title);
                B.Ref(so, "_giveButton", give);
                B.Ref(so, "_cancelButton", cancel);
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_listViewport", list.Viewport);
                B.Ref(so, "_headingFont", heading);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Parts ───────────────────────────────────────────────────────────────

        /// <summary>Full-screen root without its old row layout; a flat scrim behind everything when asked.</summary>
        internal static RectTransform PrepareRoot(GameObject root, bool scrim)
        {
            var rt = (RectTransform)root.transform;
            foreach (var group in root.GetComponents<LayoutGroup>()) Object.DestroyImmediate(group);
            B.Stretch(rt, 0f);
            if (scrim)
            {
                var s = B.Child(rt, "Scrim");
                B.Stretch(s, 0f);
                B.Flat(s, UiSlate.WithAlpha(UiSlate.Scrim, 0.55f));
                s.SetSiblingIndex(0);
            }
            return rt;
        }

        /// <summary>
        /// Turns a side object (it keeps its side component, which the rows report to) into a slate column: title word
        /// on a hairline, NAME / TYPE / value heading, scrolling list, footer line and, when asked, the gold.
        /// </summary>
        internal static Column BuildColumn(RectTransform col, float x, TMP_FontAsset heading, string title,
                                           string valueHeading, bool withGold, string nameHeading = "NAME",
                                           string typeHeading = "TYPE")
        {
            foreach (var group in col.GetComponents<LayoutGroup>()) Object.DestroyImmediate(group);
            var oldLayout = col.GetComponent<LayoutElement>();
            if (oldLayout != null) Object.DestroyImmediate(oldLayout);
            foreach (string old in new[] { "Header", "NPC Name", "Player name", "InventoryPanel", "TakeAllButton" })
                RemoveChild(col, old);

            B.TopLeft(col, new Vector2(x, 0f), new Vector2(ColumnW, 1080f));
            var image = B.Get<Image>(col);
            image.sprite = null;
            image.color = UiSlate.WithAlpha(UiSlate.Slate, 0.95f);
            image.raycastTarget = true;
            B.VLine(col, "EdgeL", 0f, 2f, UiSlate.Bone);
            B.VLine(col, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);
            B.VLine(col, "HairL", 7f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            B.VLine(col, "HairR", ColumnW - 8f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

            // Title: one word group on a hairline, a bone bar under the word (the open-tab look of the inventory).
            var word = B.Child(col, "ColumnTitle");
            B.TopLeft(word, new Vector2(Pad, TitleTop), new Vector2(200f, TitleH));
            var wordRow = B.Get<HorizontalLayoutGroup>(word);
            wordRow.childAlignment = TextAnchor.MiddleLeft;
            wordRow.childControlWidth = wordRow.childControlHeight = true;
            wordRow.childForceExpandWidth = false;
            wordRow.childForceExpandHeight = true;
            var fitter = B.Get<ContentSizeFitter>(word);
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var titleText = B.Get<TextMeshProUGUI>(B.Child(word, "Text"));
            titleText.font = heading;
            titleText.fontSize = TitleFont;
            titleText.fontStyle = FontStyles.UpperCase;
            titleText.characterSpacing = 6f;
            titleText.color = UiSlate.Bone;
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.overflowMode = TextOverflowModes.Overflow;
            titleText.raycastTarget = false;
            titleText.text = title;
            var bar = B.Child(word, "Bar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 4f);
            B.Flat(bar, UiSlate.Bone);
            var titleLine = B.Child(col, "TitleLine");
            B.TopLeft(titleLine, new Vector2(Pad, TitleTop + TitleH - 1f), new Vector2(ListW, 1f));
            B.Flat(titleLine, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));

            // Column header, aligned with the row cells (name from the left, type and value from the right).
            var head = B.Child(col, "ColumnHeader");
            B.TopLeft(head, new Vector2(Pad, HeaderTop), new Vector2(ListW, 30f));
            B.HeadLabel(head, "HeadName", nameHeading, B.RowNameX, 240f, TextAlignmentOptions.MidlineLeft);
            HeadRight(head, "HeadType", typeHeading, B.RowTypeRight, B.RowTypeW, TextAlignmentOptions.MidlineLeft);
            HeadRight(head, "HeadValue", valueHeading.ToUpperInvariant(), B.RowValueRight, B.RowValueW + 60f,
                      TextAlignmentOptions.MidlineRight);
            B.SetColumns(head, head.Find("HeadValue"), B.RowValueW, head.Find("HeadType"), B.RowTypeW, head.Find("HeadName"));
            var headLine = B.Child(col, "HeaderLine");
            B.TopLeft(headLine, new Vector2(Pad, ListTop - 1f), new Vector2(ListW, 1f));
            B.Flat(headLine, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));

            // Scrolling list.
            var list = B.Child(col, "List");
            B.TopLeft(list, new Vector2(Pad, ListTop), new Vector2(ListW, ListBottom - ListTop));
            var viewport = B.Child(list, "Viewport");
            B.Stretch(viewport, 0f);
            var viewportImage = B.Get<Image>(viewport);
            viewportImage.sprite = null;
            viewportImage.color = Color.clear; // catches the wheel between rows
            viewportImage.raycastTarget = true;
            B.Get<RectMask2D>(viewport);
            var content = B.Child(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var rows = B.Get<VerticalLayoutGroup>(content);
            rows.spacing = 0f;
            rows.childAlignment = TextAnchor.UpperLeft;
            rows.childControlWidth = true;
            rows.childControlHeight = false;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var contentFitter = B.Get<ContentSizeFitter>(content);
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = B.Get<ScrollRect>(list);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            // Footer and gold.
            var footLine = B.Child(col, "FooterLine");
            B.TopLeft(footLine, new Vector2(Pad + 8f, FootTop), new Vector2(ListW - 16f, 1f));
            B.Flat(footLine, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));
            TMP_Text goldText = null;
            if (withGold)
            {
                var goldLabel = B.Child(col, "GoldLabel");
                B.TopLeft(goldLabel, new Vector2(Pad + 8f, GoldTop), new Vector2(50f, 26f));
                B.BodyText(goldLabel, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft).text = "Gold";
                var gold = B.Child(col, "GoldValue");
                B.TopLeft(gold, new Vector2(Pad + 58f, GoldTop), new Vector2(200f, 26f));
                goldText = B.BodyText(gold, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                B.Style(goldText, FontStyles.Bold);
                goldText.text = "0g";
            }
            else
            {
                RemoveChild(col, "GoldLabel");
                RemoveChild(col, "GoldValue");
            }

            return new Column { Root = col, Content = content, Viewport = viewport, Title = titleText, Gold = goldText };
        }

        private static void HeadRight(RectTransform head, string name, string label, float rightInset, float width,
                                      TextAlignmentOptions align)
        {
            var text = B.BodyText(B.RightCell(head, name, rightInset, width), UiSlate.TextSecond, align);
            text.text = label;
            text.characterSpacing = 6f;
        }

        /// <summary>"R  TAKE ALL" at the right end of the container's title line: a key well and a word, one button.</summary>
        private static Button BuildTakeAll(RectTransform column, TMP_FontAsset heading)
        {
            var rt = B.Child(column, "TakeAll");
            B.TopLeft(rt, new Vector2(Pad + ListW - TakeAllW, TitleTop + 10f), new Vector2(TakeAllW, TitleH - 20f));
            var hit = B.Get<Image>(rt);
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var row = B.Get<HorizontalLayoutGroup>(rt);
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var key = B.Child(rt, "Key");
            var keyLayout = B.Get<LayoutElement>(key);
            keyLayout.preferredWidth = keyLayout.minWidth = keyLayout.preferredHeight = keyLayout.minHeight = 30f;
            var keyImage = B.Get<Image>(key);
            keyImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            keyImage.type = Image.Type.Sliced;
            keyImage.pixelsPerUnitMultiplier = 1.33f;
            keyImage.color = UiSlate.WithAlpha(UiSlate.Bone, 0.67f);
            keyImage.raycastTarget = false;
            var keyText = B.BodyText(B.Child(key, "Text"), UiSlate.Bone, TextAlignmentOptions.Center);
            B.Stretch((RectTransform)keyText.transform, 0f);
            B.Style(keyText, FontStyles.Bold);
            keyText.text = "R";

            var label = B.Get<TextMeshProUGUI>(B.Child(rt, "Label"));
            label.font = heading;
            label.fontSize = 20f;
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 6f;
            label.color = Color.white; // tinted by the button
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = "Take all";

            // The button tints the word; ContainerUI fades the whole group (key well included) while it is disabled.
            B.Get<CanvasGroup>(rt);
            var button = B.Get<Button>(rt);
            button.targetGraphic = label;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.TextSecond;
            colors.highlightedColor = UiSlate.Bone;
            colors.pressedColor = UiSlate.Torch;
            colors.selectedColor = UiSlate.TextSecond;
            colors.disabledColor = UiSlate.TextSecond; // dimmed by the CanvasGroup
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            return button;
        }

        /// <summary>
        /// "Sell all trade goods (Ng)" in the player's trade column footer, right of the gold (spec-inventory-context-menu):
        /// heading capitals tinted by the button, like Take All without a key. <c>NPCTradeUI</c> hides it with no trade goods.
        /// </summary>
        internal static (Button, TMP_Text) BuildSellAll(RectTransform column, TMP_FontAsset heading)
        {
            var rt = B.Child(column, "SellAllTradeGoods");
            B.TopLeft(rt, new Vector2(Pad + ListW - SellAllW, GoldTop - 6f), new Vector2(SellAllW, 38f));
            var hit = B.Get<Image>(rt);
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var labelRt = B.Child(rt, "Label");
            B.Stretch(labelRt, 0f);
            var label = B.Get<TextMeshProUGUI>(labelRt);
            label.font = heading;
            label.fontSize = 20f;
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 4f;
            label.color = Color.white; // tinted by the button
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.text = "Sell all trade goods (0g)";

            var button = B.Get<Button>(rt);
            button.targetGraphic = label;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.TextSecond;
            colors.highlightedColor = UiSlate.Bone;
            colors.pressedColor = UiSlate.Torch;
            colors.selectedColor = UiSlate.TextSecond;
            colors.disabledColor = UiSlate.Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            rt.gameObject.SetActive(false); // shown by NPCTradeUI while trade goods are carried
            return (button, label);
        }

        /// <summary>Framed card centred in the lane, wrapping the shared detail panel (only its root is overridden).</summary>
        internal static RectTransform BuildCard(RectTransform root, ItemDetailPanelUI detail)
        {
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            var card = B.Child(root, "DetailCard");
            B.TopLeft(card, new Vector2(CardX, ListTop), new Vector2(CardW, 400f));
            B.SetCardMaxWidth(card, CardMaxW);
            var image = B.Get<Image>(card);
            image.sprite = null;
            image.color = UiSlate.Slate;
            image.raycastTarget = true;
            var layout = B.Get<VerticalLayoutGroup>(card);
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(card);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            B.Frame(card, "Edge", frame, 0f, 1.5f, UiSlate.Bone);                          // 2 px
            B.Frame(card, "Hair", frame, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f)); // 1 px, 6 px out
            if (detail != null)
            {
                detail.transform.SetParent(card, false);
                detail.transform.SetAsLastSibling();
                var detailImage = detail.GetComponent<Image>();
                if (detailImage != null) detailImage.color = Color.clear;
            }
            card.gameObject.SetActive(false);
            card.SetAsLastSibling();
            return card;
        }

        internal static DetailCardFollowerUI BuildFollower(RectTransform root, RectTransform card, ItemDetailPanelUI detail,
                                                          bool alwaysShown, RectTransform restViewport)
        {
            var follower = B.Get<DetailCardFollowerUI>(root);
            var so = new SerializedObject(follower);
            B.Ref(so, "_card", card);
            B.Ref(so, "_panel", detail);
            B.Ref(so, "_restViewport", restViewport);
            so.FindProperty("_alwaysShown").boolValue = alwaysShown;
            so.ApplyModifiedPropertiesWithoutUndo();
            return follower;
        }

        internal static Button BuildButton(RectTransform parent, string name, string label)
        {
            var rt = B.Child(parent, name);
            B.Get<Image>(rt);
            B.Get<LayoutElement>(rt);
            var button = B.Get<Button>(rt);
            button.targetGraphic = rt.GetComponent<Image>();
            var text = B.BodyText(B.Child(rt, "Text"), UiSlate.Bone, TextAlignmentOptions.Center);
            B.Stretch((RectTransform)text.transform, 0f);
            text.text = label;
            return button;
        }

        internal static void RemoveChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // ── Canvas, player, retired prefab ──────────────────────────────────────

        /// <summary>UICanvas: the three windows fill the screen (their instance roots may carry old rect overrides).</summary>
        private static string BuildCanvas()
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var container = root.GetComponentInChildren<ContainerUI>(true);
                var trade = root.GetComponentInChildren<NPCTradeUI>(true);
                var give = root.GetComponentInChildren<GiveItemUI>(true);
                if (container == null || trade == null || give == null)
                {
                    error = "UICanvas: ContainerUI, NPCTradeUI or GiveItemUI not found";
                    return;
                }
                foreach (Component c in new Component[] { container, trade, give })
                    B.Stretch((RectTransform)c.transform, 0f);
            });
            return error;
        }

        /// <summary>Player.prefab: the container screen shows the player's gold (scene refs live on the player's UICanvas).</summary>
        private static string BuildPlayer()
        {
            string error = null;
            B.EditPrefab(PlayerPrefab, null, root =>
            {
                var gold = root.GetComponentInChildren<GoldSystem>(true);
                var container = root.GetComponentInChildren<ContainerUI>(true);
                if (gold == null || container == null)
                {
                    error = "Player.prefab: GoldSystem or ContainerUI not found";
                    return;
                }
                var so = new SerializedObject(container);
                B.Ref(so, "_goldSystem", gold);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }

        /// <summary>
        /// Removes the inactive <c>InventoryPanel</c> left in <c>InventoryUI.prefab</c> (refused while anything there
        /// still points into it), then deletes <c>InventoryPanel.prefab</c> once no prefab or scene uses it.
        /// </summary>
        private static string RetireInventoryPanel()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPanelPrefab) == null) return "InventoryPanel already retired";
            string refused = null;
            B.EditPrefab(InventoryPrefab, null, root =>
            {
                var panel = root.transform.Find("InventoryPanel");
                if (panel == null) return;
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    // Transforms list their children: the panel's parent always "points" at it.
                    if (component == null || component is Transform || component.transform.IsChildOf(panel)) continue;
                    var it = new SerializedObject(component).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var target = it.objectReferenceValue;
                        Transform t = target is GameObject go ? go.transform : target is Component c ? c.transform : null;
                        if (t != null && t.IsChildOf(panel))
                        {
                            refused = $"{component.GetType().Name}.{it.propertyPath} still points into InventoryPanel";
                            return;
                        }
                    }
                }
                Object.DestroyImmediate(panel.gameObject);
            });
            if (refused != null) return "InventoryPanel kept: " + refused;

            string guid = AssetDatabase.AssetPathToGUID(InventoryPanelPrefab);
            foreach (string path in Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories))
            {
                if (!(path.EndsWith(".prefab") || path.EndsWith(".unity") || path.EndsWith(".asset"))) continue;
                string unityPath = path.Replace('\\', '/');
                if (unityPath == InventoryPanelPrefab) continue;
                if (File.ReadAllText(path).Contains(guid)) return "InventoryPanel.prefab kept: still used by " + unityPath;
            }
            AssetDatabase.DeleteAsset(InventoryPanelPrefab);
            return "InventoryPanel.prefab retired";
        }
    }
}
