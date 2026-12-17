using System.IO;
using System.Linq;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using J = Game.Editor.JournalSlateLayoutBuilder;
using T = Game.Editor.TwoListSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the crafting screen (cooking fire, anvil) in the "Slate &amp; Bone" look (spec-crafting-slate-and-bone; UX
    /// 21A Recipes, 22A Experiment): the two-list frame of the container screen — the player's materials column on the
    /// left (where the Inventory tab keeps the player's things, spec-crafting-player-side-left), the station column on
    /// the right with the Experiment · Recipes words, the framed card in the lane — the 46 px recipe
    /// row, the card's NEEDS / stepper / button block and the three 128 px wells of the pot. Edits the prefabs in place
    /// (the ingredient wells and the item panel are kept, so their references survive), then retires
    /// <c>ItemSlot.prefab</c> once nothing uses it. Idempotent.
    /// MCP: <c>return Game.Editor.CraftingSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class CraftingSlateLayoutBuilder
    {
        private const string CookingPrefab = "Assets/_Game/Prefabs/UI/Cooking/CookingUI.prefab";
        private const string RecipeRowPrefab = "Assets/_Game/Prefabs/UI/Cooking/CookingRecipeRow.prefab";
        private const string ActionsPrefab = "Assets/_Game/Prefabs/UI/Cooking/CookingRecipeActions.prefab";
        private const string StatRowPrefab = "Assets/_Game/Prefabs/UI/Items/ItemStatRow.prefab";
        private const string ItemSlotPrefab = "Assets/_Game/Prefabs/UI/Items/ItemSlot.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        internal const string DashedWellSprite = "Assets/_Game/Art/UI/Sprites/UI_SlateWellDashed.png";

        // Station column parts, in column pixels (mockup b-compare-7.html, 21A / 22A).
        private const float Well = 128f, WellGap = 26f, WellsTop = 160f, CaptionGap = 8f, CaptionH = 26f, CaptionW = 150f;
        private const float ResultTop = 340f, ResultH = 44f, HintTop = 392f, HintH = 52f, CookTop = 460f, MessageTop = 520f;
        private const float WordsW = 320f, RowWordW = 190f;

        [MenuItem("Tools/UI/Build Slate Crafting")]
        public static string Build()
        {
            var heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            if (heading == null) return "ERROR: heading font not found at " + B.HeadingFont;
            string missing = Check();
            if (missing != null) return "ERROR: " + missing;

            string inventory = B.Build(); // the shared InventoryRow (its "in use" words), the well sprite
            if (inventory.StartsWith("ERROR")) return inventory;
            EnsureDashedWellSprite();
            BuildRecipeRow();
            BuildActions();
            BuildScreen(heading);
            string canvas = BuildCanvas();
            if (canvas != null) return "ERROR: " + canvas;
            string retired = RetireItemSlot();
            AssetDatabase.SaveAssets();
            return "Crafting screen built; " + retired + " | " + inventory;
        }

        /// <summary>Null when every prefab and part the build starts from is there (checked before anything is saved).</summary>
        private static string Check()
        {
            foreach (string path in new[] { CookingPrefab, RecipeRowPrefab, ActionsPrefab, StatRowPrefab, B.RowPrefab, CanvasPrefab })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return path + " not found";
            var cooking = AssetDatabase.LoadAssetAtPath<GameObject>(CookingPrefab);
            if (cooking.GetComponent<CookingUI>() == null) return CookingPrefab + ": no CookingUI on the root";
            foreach (string child in new[] { "StationSide", "PlayerSide" })
                if (cooking.transform.Find(child) == null) return CookingPrefab + ": child " + child + " not found";
            if (cooking.GetComponentInChildren<ItemDetailPanelUI>(true) == null) return CookingPrefab + ": no ItemDetailPanel";
            if (cooking.GetComponentInChildren<CookingRecipeActions>(true) == null) return CookingPrefab + ": no CookingRecipeActions";
            if (cooking.GetComponentsInChildren<CookingIngredientSlotUI>(true).Length != 3) return CookingPrefab + ": expected 3 ingredient wells";
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefab);
            if (canvas.GetComponentInChildren<CookingUI>(true) == null) return "UICanvas: CookingUI not found";
            return null;
        }

        // ── Recipe row ──────────────────────────────────────────────────────────

        private static void BuildRecipeRow()
        {
            B.EditPrefab(RecipeRowPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                foreach (var group in root.GetComponents<LayoutGroup>()) Object.DestroyImmediate(group);
                var oldLayout = root.GetComponent<LayoutElement>();
                if (oldLayout != null) Object.DestroyImmediate(oldLayout);
                T.RemoveChild(rt, "Icon"); // the pre-Slate row's icon (the new one sits in IconWell)
                rt.sizeDelta = new Vector2(T.ListW, 46f);

                var fill = B.Get<Image>(rt);
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = true;
                var button = B.Get<Button>(rt);
                button.transition = Selectable.Transition.None; // the row paints its own hover / picked fill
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

                var well = B.Cell(rt, "IconWell", 16f, 42f);
                well.anchorMin = well.anchorMax = new Vector2(0f, 0.5f);
                well.sizeDelta = new Vector2(42f, 42f);
                var wellImg = B.Get<Image>(well);
                wellImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
                wellImg.type = Image.Type.Sliced;
                wellImg.pixelsPerUnitMultiplier = 1.33f;
                wellImg.color = UiSlate.WithAlpha(UiSlate.Bone, 0.55f);
                wellImg.raycastTarget = false;
                var icon = B.Child(well, "Icon");
                B.Stretch(icon, 3f);
                var iconImg = B.Get<Image>(icon);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var nameCell = B.Child(rt, "Name"); // from the well to the word column
                var nameLayout = nameCell.GetComponent<LayoutElement>(); // left by the pre-Slate row's layout group
                if (nameLayout != null) Object.DestroyImmediate(nameLayout);
                nameCell.anchorMin = new Vector2(0f, 0f);
                nameCell.anchorMax = new Vector2(1f, 1f);
                nameCell.pivot = new Vector2(0f, 0.5f);
                nameCell.offsetMin = new Vector2(B.RowNameX, 0f);
                nameCell.offsetMax = new Vector2(-(RowWordW + 16f), 0f);
                var nameText = B.BodyText(nameCell, UiSlate.Bone, TextAlignmentOptions.MidlineLeft);
                nameText.text = "Recipe";

                var wordText = B.BodyText(B.RightCell(rt, "Word", 8f, RowWordW), UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
                wordText.characterSpacing = 4f;
                wordText.text = "CAN MAKE 1";

                var so = new SerializedObject(root.GetComponent<CookingRecipeRowUI>());
                B.Ref(so, "_button", button);
                B.Ref(so, "_background", fill);
                B.Ref(so, "_iconImage", iconImg);
                B.Ref(so, "_nameText", nameText);
                B.Ref(so, "_wordText", wordText);
                B.Ref(so, "_selectedBar", bar.gameObject);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ── Card block: NEEDS, stepper, count, button ───────────────────────────

        private static void BuildActions()
        {
            var heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            B.EditPrefab(ActionsPrefab, null, root =>
            {
                var rt = (RectTransform)root.transform;
                // Keep the button object (moved into its row); drop the pre-Slate texts.
                var craftButton = rt.Find("CraftButton") ?? rt.Find("ButtonRow/CraftButton");
                foreach (string old in new[] { "Divider", "RequiresLabel", "IngredientsText" }) T.RemoveChild(rt, old);

                var layout = B.Get<VerticalLayoutGroup>(rt);
                layout.spacing = 4f;
                layout.padding = new RectOffset(0, 0, 4, 4);
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                // NEEDS: group heading over a hairline, then one stat row per ingredient (spawned by CookingRecipeActions).
                var needs = B.Child(rt, "NeedsSection");
                var needsLayout = B.Get<VerticalLayoutGroup>(needs);
                needsLayout.childControlWidth = needsLayout.childControlHeight = true;
                needsLayout.childForceExpandWidth = true;
                needsLayout.childForceExpandHeight = false;
                var needsHead = B.Child(needs, "Heading");
                var needsText = J.HeadingText(needsHead, heading, 18f, UiSlate.TextSecond, TextAlignmentOptions.BottomLeft);
                needsText.text = CraftingScreenRules.NEEDS_HEADING;
                needsText.margin = new Vector4(0f, 0f, 0f, 4f);
                B.Get<LayoutElement>(needsHead).preferredHeight = 34f;
                var hair = B.Child(needsHead, "Hairline");
                B.Get<LayoutElement>(hair).ignoreLayout = true;
                hair.anchorMin = new Vector2(0f, 1f);
                hair.anchorMax = new Vector2(1f, 1f);
                hair.pivot = new Vector2(0.5f, 1f);
                hair.anchoredPosition = Vector2.zero;
                hair.sizeDelta = new Vector2(0f, 1f);
                B.Flat(hair, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
                var rows = B.Child(needs, "NeedRows");
                var rowsLayout = B.Get<VerticalLayoutGroup>(rows);
                rowsLayout.childControlWidth = rowsLayout.childControlHeight = true;
                rowsLayout.childForceExpandWidth = true;
                rowsLayout.childForceExpandHeight = false;
                needs.SetSiblingIndex(0);

                // − n + : how many to make at once.
                var stepper = B.Child(rt, "Stepper");
                var stepRow = B.Get<HorizontalLayoutGroup>(stepper);
                stepRow.spacing = 12f;
                stepRow.childAlignment = TextAnchor.MiddleCenter;
                stepRow.childControlWidth = stepRow.childControlHeight = true;
                stepRow.childForceExpandWidth = stepRow.childForceExpandHeight = false;
                stepRow.padding = new RectOffset(0, 0, 6, 2);
                B.Get<LayoutElement>(stepper).preferredHeight = 46f;
                var minus = StepButton(stepper, "MinusButton", "−");
                var quantity = B.Child(stepper, "Quantity");
                var quantityText = B.BodyText(quantity, UiSlate.Bone, TextAlignmentOptions.Center);
                quantityText.fontSize = 20f;
                B.Style(quantityText, FontStyles.Bold);
                quantityText.text = "1";
                var quantityLayout = B.Get<LayoutElement>(quantity);
                quantityLayout.preferredWidth = quantityLayout.minWidth = 56f;
                quantityLayout.preferredHeight = 36f;
                var plus = StepButton(stepper, "PlusButton", "+");
                stepper.SetSiblingIndex(1);

                var count = B.Child(rt, "CraftCountText");
                var countText = B.BodyText(count, UiSlate.TextSecond, TextAlignmentOptions.Center);
                B.Style(countText, FontStyles.Italic);
                countText.text = "Never cooked";
                var countLayout = B.Get<LayoutElement>(count);
                countLayout.preferredHeight = countLayout.minHeight = 28f;
                count.SetSiblingIndex(2);

                var buttonRow = B.Child(rt, "ButtonRow");
                var row = B.Get<HorizontalLayoutGroup>(buttonRow);
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                row.padding = new RectOffset(0, 0, 6, 8);
                B.Get<LayoutElement>(buttonRow).preferredHeight = 54f;
                if (craftButton == null) craftButton = T.BuildButton(buttonRow, "CraftButton", "Cook").transform;
                craftButton.SetParent(buttonRow, false);
                B.SkinActionButtons(buttonRow.gameObject, greyDisabled: true);
                var craftLayout = B.Get<LayoutElement>((RectTransform)craftButton);
                craftLayout.preferredWidth = craftLayout.minWidth = 200f; // "Add to the pot" fits
                buttonRow.SetSiblingIndex(3);

                var so = new SerializedObject(root.GetComponent<CookingRecipeActions>());
                B.Ref(so, "_needsSection", needs.gameObject);
                B.Ref(so, "_needRowsRoot", rows);
                B.Ref(so, "_needRowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(StatRowPrefab).GetComponent<ItemStatRowUI>());
                B.Ref(so, "_stepper", stepper.gameObject);
                B.Ref(so, "_minusButton", minus);
                B.Ref(so, "_plusButton", plus);
                B.Ref(so, "_quantityText", quantityText);
                B.Ref(so, "_craftCountText", countText);
                B.Ref(so, "_craftButton", craftButton.GetComponent<Button>());
                B.Ref(so, "_craftLabel", craftButton.GetComponentInChildren<TMP_Text>(true));
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>36 px well button with a sign; the sign is the tinted graphic (grey while disabled).</summary>
        internal static Button StepButton(RectTransform parent, string name, string sign)
        {
            var rt = B.Child(parent, name);
            var image = B.Get<Image>(rt);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.33f;
            image.color = UiSlate.WithAlpha(UiSlate.Bone, 0.67f);
            image.raycastTarget = true;
            var layout = B.Get<LayoutElement>(rt);
            layout.preferredWidth = layout.minWidth = layout.preferredHeight = layout.minHeight = 36f;
            var text = B.BodyText(B.Child(rt, "Text"), Color.white, TextAlignmentOptions.Center);
            B.Stretch((RectTransform)text.transform, 0f);
            text.fontSize = 22f;
            B.Style(text, FontStyles.Bold);
            text.text = sign;
            var button = B.Get<Button>(rt);
            button.targetGraphic = text;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UiSlate.Bone;
            colors.highlightedColor = Color.white;
            colors.pressedColor = UiSlate.Torch;
            colors.selectedColor = UiSlate.Bone;
            colors.disabledColor = UiSlate.Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            return button;
        }

        // ── The screen ──────────────────────────────────────────────────────────

        private static void BuildScreen(TMP_FontAsset heading)
        {
            B.EditPrefab(CookingPrefab, null, root =>
            {
                var rootRt = T.PrepareRoot(root, true);
                var station = (RectTransform)rootRt.Find("StationSide");
                var player = (RectTransform)rootRt.Find("PlayerSide");

                // Salvage what keeps its references (wells, item panel), then drop the pre-Slate parts.
                var wells = root.GetComponentsInChildren<CookingIngredientSlotUI>(true)
                    .OrderBy(w => new SerializedObject(w).FindProperty("_slotIndex").intValue).ToArray();
                var detail = root.GetComponentInChildren<ItemDetailPanelUI>(true);
                var experiment = B.Child(station, "ExperimentView");
                var wellRow = B.Child(experiment, "Wells");
                foreach (var w in wells) w.transform.SetParent(wellRow, false);
                var card = T.BuildCard(rootRt, detail); // reparents the panel before StationPanel goes
                foreach (string old in new[] { "Header", "TabBar", "StationPanel" }) T.RemoveChild(station, old);

                // Rerun: the recipe list parts live in RecipesView; give them back to the column builder first.
                var recipes = B.Child(station, "RecipesView");
                foreach (string part in new[] { "ColumnHeader", "HeaderLine", "List" })
                {
                    var t = recipes.Find(part);
                    if (t != null) t.SetParent(station, false);
                }

                // The player's materials on the left, as in the Inventory tab; the station on the right. Every station
                // part below (words, wells, result, Cook) is placed in column pixels, so it moves with its column.
                var stationCol = T.BuildColumn(station, T.RightX, heading, "Cooking fire", "", false, "RECIPE", "");
                var playerCol = T.BuildColumn(player, T.LeftX, heading, "Ingredients", "Value", false);

                B.Stretch(recipes, 0f);
                foreach (string part in new[] { "ColumnHeader", "HeaderLine", "List" })
                {
                    var t = station.Find(part);
                    if (t == null) throw new System.InvalidOperationException($"BuildColumn made no '{part}' — renamed in TwoListSlateLayoutBuilder?");
                    t.SetParent(recipes, false);
                }
                var noRecipes = EmptyLine(recipes, "NoRecipesText", "I know no recipe for this fire.");
                noRecipes.transform.SetAsLastSibling(); // same order on every run (the list parts were moved out and back)
                var noMaterials = EmptyLine(player, "NoMaterialsText", "I carry no ingredients.");

                var (experimentWord, recipesWord) = BuildWords(station, heading);
                var (resultValue, cook, message) = BuildExperiment(experiment, wellRow, wells, heading);
                experiment.SetAsLastSibling();

                var follower = T.BuildFollower(rootRt, card, detail, false, null);
                card.SetAsLastSibling();

                var so = new SerializedObject(root.GetComponent<CookingUI>());
                B.Ref(so, "_playerContentRoot", playerCol.Content);
                B.Ref(so, "_itemSlotPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(B.RowPrefab));
                B.Ref(so, "_titleText", stationCol.Title);
                B.Ref(so, "_materialsTitleText", playerCol.Title);
                B.Ref(so, "_noMaterialsText", noMaterials);
                B.Ref(so, "_experimentWord", experimentWord);
                B.Ref(so, "_recipesWord", recipesWord);
                B.Ref(so, "_experimentPanel", experiment.gameObject);
                B.Ref(so, "_recipesPanel", recipes.gameObject);
                var slots = so.FindProperty("_ingredientSlots");
                slots.arraySize = wells.Length;
                for (int i = 0; i < wells.Length; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = wells[i];
                B.Ref(so, "_resultValueText", resultValue);
                B.Ref(so, "_cookButton", cook);
                B.Ref(so, "_messageText", message);
                B.Ref(so, "_recipeListRoot", stationCol.Content);
                B.Ref(so, "_recipeRowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(RecipeRowPrefab).GetComponent<CookingRecipeRowUI>());
                B.Ref(so, "_noRecipesText", noRecipes);
                B.Ref(so, "_recipeItemPanel", detail);
                B.Ref(so, "_recipeActions", root.GetComponentInChildren<CookingRecipeActions>(true));
                B.Ref(so, "_cardFollower", follower);
                B.Ref(so, "_recipeViewport", stationCol.Viewport);
                B.Ref(so, "_playerViewport", playerCol.Viewport);
                B.Ref(so, "_headingFont", heading);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>One grey line at the top of an empty list ("I know no recipe for this fire.").</summary>
        private static TMP_Text EmptyLine(RectTransform parent, string name, string line)
        {
            var rt = B.Child(parent, name);
            B.TopLeft(rt, new Vector2(T.Pad + 16f, T.ListTop + 8f), new Vector2(T.ListW - 32f, 40f));
            var text = B.BodyText(rt, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
            B.Style(text, FontStyles.Italic);
            text.text = line;
            rt.gameObject.SetActive(false);
            return text;
        }

        /// <summary>Experiment · Recipes at the right end of the station title line (the Glossary's sub-word look).</summary>
        private static (Button, Button) BuildWords(RectTransform station, TMP_FontAsset heading)
        {
            var words = B.Child(station, "Words");
            B.TopLeft(words, new Vector2(T.Pad + T.ListW - WordsW, T.TitleTop), new Vector2(WordsW, T.TitleH));
            var row = B.Get<HorizontalLayoutGroup>(words);
            row.spacing = 26f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            var (experiment, _) = J.Word(words, "WordExperiment", "Experiment", heading);
            var (recipes, _) = J.Word(words, "WordRecipes", "Recipes", heading);
            return (experiment, recipes);
        }

        /// <summary>The pot: three wells with a caption, RESULT line, hint, Cook and the message line.</summary>
        private static (TMP_Text, Button, TMP_Text) BuildExperiment(RectTransform view, RectTransform wellRow,
                                                                    CookingIngredientSlotUI[] wells, TMP_FontAsset heading)
        {
            B.Stretch(view, 0f);
            B.TopLeft(wellRow, new Vector2(T.Pad, WellsTop), new Vector2(T.ListW, Well + CaptionGap + CaptionH));
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            var dashed = AssetDatabase.LoadAssetAtPath<Sprite>(DashedWellSprite);
            float startX = (T.ListW - (3f * Well + 2f * WellGap)) * 0.5f;
            for (int i = 0; i < wells.Length; i++)
            {
                var rt = (RectTransform)wells[i].transform;
                rt.name = "Well" + (i + 1);
                var oldLayout = rt.GetComponent<LayoutElement>();
                if (oldLayout != null) Object.DestroyImmediate(oldLayout);
                T.RemoveChild(rt, "StackCountText");
                B.TopLeft(rt, new Vector2(startX + i * (Well + WellGap), 0f), new Vector2(Well, Well));
                var fill = B.Get<Image>(rt); // the drop / click target
                fill.sprite = null;
                fill.type = Image.Type.Simple;
                fill.color = UiSlate.Well;
                fill.raycastTarget = true;

                var icon = B.Child(rt, "Icon");
                B.Stretch(icon, 12f);
                var iconImg = B.Get<Image>(icon);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                B.Frame(rt, "FilledEdge", frame, 0f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.55f)); // 2 px
                var emptyEdge = B.Child(rt, "EmptyEdge");
                B.Get<LayoutElement>(emptyEdge).ignoreLayout = true;
                B.Stretch(emptyEdge, 0f);
                var dashImg = B.Get<Image>(emptyEdge);
                dashImg.sprite = dashed;
                dashImg.type = Image.Type.Tiled; // the dashes repeat along the edges, never stretch
                dashImg.fillCenter = false;
                dashImg.pixelsPerUnitMultiplier = 1f;
                dashImg.color = UiSlate.WithAlpha(UiSlate.Bone, 0.45f);
                dashImg.raycastTarget = false;

                var caption = B.Child(rt, "Caption");
                B.TopLeft(caption, new Vector2((Well - CaptionW) * 0.5f, Well + CaptionGap), new Vector2(CaptionW, CaptionH));
                var captionText = J.HeadingText(caption, heading, 18f, UiSlate.TextSecond, TextAlignmentOptions.Center);
                captionText.overflowMode = TextOverflowModes.Ellipsis;
                captionText.text = CraftingScreenRules.EMPTY_WELL;

                var so = new SerializedObject(wells[i]);
                B.Ref(so, "_iconImage", iconImg);
                B.Ref(so, "_caption", captionText);
                B.Ref(so, "_filledEdge", rt.Find("FilledEdge").gameObject);
                B.Ref(so, "_emptyEdge", emptyEdge.gameObject);
                so.FindProperty("_slotIndex").intValue = i;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var result = B.Child(view, "ResultLine");
            B.TopLeft(result, new Vector2(T.Pad, ResultTop), new Vector2(T.ListW, ResultH));
            var line = B.Child(result, "Hairline");
            B.TopLeft(line, Vector2.zero, new Vector2(T.ListW, 1f));
            B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            var label = B.Child(result, "Label");
            B.TopLeft(label, new Vector2(8f, 1f), new Vector2(160f, ResultH - 1f));
            J.HeadingText(label, heading, 18f, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft).text = CraftingScreenRules.RESULT_LABEL;
            var value = B.Child(result, "Value");
            B.TopLeft(value, new Vector2(170f, 1f), new Vector2(T.ListW - 178f, ResultH - 1f));
            var valueText = B.BodyText(value, UiSlate.TextSecond, TextAlignmentOptions.MidlineRight);
            valueText.fontSize = 20f;
            B.Style(valueText, FontStyles.Italic);
            valueText.text = "Unknown result";

            var hint = B.Child(view, "Hint");
            B.TopLeft(hint, new Vector2(T.Pad + 8f, HintTop), new Vector2(T.ListW - 16f, HintH));
            var hintText = B.BodyText(hint, UiSlate.TextSecond, TextAlignmentOptions.TopLeft);
            hintText.textWrappingMode = TextWrappingModes.Normal;
            hintText.text = CraftingScreenRules.EXPERIMENT_HINT;

            var cookRow = B.Child(view, "CookRow"); // own parent: SkinActionButtons touches every button under it
            B.TopLeft(cookRow, new Vector2(T.Pad, CookTop), new Vector2(T.ListW, 44f));
            var cookRowLayout = B.Get<HorizontalLayoutGroup>(cookRow);
            cookRowLayout.childAlignment = TextAnchor.MiddleCenter;
            cookRowLayout.childControlWidth = cookRowLayout.childControlHeight = true;
            cookRowLayout.childForceExpandWidth = cookRowLayout.childForceExpandHeight = false;
            var cook = T.BuildButton(cookRow, "CookButton", "Cook");
            B.SkinActionButtons(cookRow.gameObject, greyDisabled: true);
            var cookLayout = B.Get<LayoutElement>((RectTransform)cook.transform);
            cookLayout.preferredWidth = cookLayout.minWidth = 160f;

            var message = B.Child(view, "Message");
            B.TopLeft(message, new Vector2(T.Pad + 8f, MessageTop), new Vector2(T.ListW - 16f, 30f));
            var messageText = B.BodyText(message, UiSlate.Bone, TextAlignmentOptions.Center);
            messageText.text = string.Empty;
            message.gameObject.SetActive(false);
            return (valueText, cook, messageText);
        }

        // ── Sprite, canvas, retired prefab ──────────────────────────────────────

        /// <summary>
        /// 16×16 dashed edge for an empty well (2 px, 4 px dashes, transparent centre), drawn Tiled so the dashes
        /// repeat. Rewritten on every run (the .meta, hence the guid, is kept).
        /// </summary>
        private static void EnsureDashedWellSprite()
        {
            const int size = 16, edge = 2, border = 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool onEdge = x < edge || y < edge || x >= size - edge || y >= size - edge;
                    int along = x < edge || x >= size - edge ? y : x; // position along the edge
                    bool dash = along < border || along >= size - border || (along - border) % 8 < 4;
                    tex.SetPixel(x, y, onEdge && dash ? Color.white : Color.clear);
                }
            tex.Apply();
            File.WriteAllBytes(DashedWellSprite, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(DashedWellSprite);
            var ti = (TextureImporter)AssetImporter.GetAtPath(DashedWellSprite);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.spriteBorder = new Vector4(border, border, border, border);
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        /// <summary>UICanvas: the crafting screen fills the screen (its instance root may carry old rect overrides).</summary>
        private static string BuildCanvas()
        {
            string error = null;
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var cooking = root.GetComponentInChildren<CookingUI>(true);
                if (cooking == null)
                {
                    error = "UICanvas: CookingUI not found";
                    return;
                }
                B.Stretch((RectTransform)cooking.transform, 0f);
            });
            return error;
        }

        /// <summary>Deletes <c>ItemSlot.prefab</c> once no prefab, scene or asset references it.</summary>
        private static string RetireItemSlot()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ItemSlotPrefab) == null) return "ItemSlot already retired";
            // Every asset type (binary ones too) through the dependency graph, then code that loads it by path.
            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (path == ItemSlotPrefab || !path.StartsWith("Assets/")) continue;
                if (System.Array.IndexOf(AssetDatabase.GetDependencies(path, false), ItemSlotPrefab) >= 0)
                    return "ItemSlot.prefab kept: still used by " + path;
            }
            foreach (string path in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
                if (File.ReadAllText(path).Contains("Items/ItemSlot.prefab") && !path.EndsWith("CraftingSlateLayoutBuilder.cs"))
                    return "ItemSlot.prefab kept: loaded by path in " + path.Replace('\\', '/');
            AssetDatabase.DeleteAsset(ItemSlotPrefab);
            return "ItemSlot.prefab retired";
        }
    }
}
