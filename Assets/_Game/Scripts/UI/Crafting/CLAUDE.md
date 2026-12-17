# CLAUDE.md — Assets/_Game/Scripts/UI/Crafting

> Loaded when Claude accesses files in this folder. The cooking / smithing screen: `CookingUI`,
> `CookingIngredientSlotUI`, `CookingInventorySideUI`, `CookingRecipeRowUI`, `CookingRecipeActions`, `CraftingScreenRules`
> (`Game.UI`). Recipes, stations, `CookingRules`, known-recipe facts and the craft count store: `Scripts/Crafting/CLAUDE.md`.

---

## Layout (Slate & Bone, spec-crafting-slate-and-bone; UX 21A Recipes / 22A Experiment)

- The **two-list frame of the container screen** (`Inventory/CONTAINER_TRADE.md`): `CookingUI` is a full-screen `UICanvas`
  child with a scrim. **Left `PlayerSide`** column = the player's materials for this station ("Ingredients" /
  "Materials"), shared `InventoryRow` rows — the player's things are on the left as in the Inventory tab
  (spec-crafting-player-side-left; container / trade still put the player on the right). **Right `StationSide`** column
  titled by kind ("Cooking fire" / "Anvil", `CraftingScreenRules.StationTitle`; the station's own name is only logged),
  with **Experiment · Recipes** as words beside the title (open word = bar, not interactable; smithing hides both words:
  Recipes only). Everything in a column is placed in column pixels, so swapping the two `BuildColumn` x values moves it
  all. The framed item card sits in the centre lane, kept level with the picked row (either side) by
  `DetailCardFollowerUI` (`_cardFollower`).
- Built by **`Editor/UI/CraftingSlateLayoutBuilder`** (`Tools/UI/Build Slate Crafting`; MCP
  `return Game.Editor.CraftingSlateLayoutBuilder.Build();`). Idempotent; it runs `InventorySlateLayoutBuilder.Build` first
  (the shared row), reuses `TwoListSlateLayoutBuilder`'s internal column / card / follower / button helpers, keeps the
  three wells and the `ItemDetailPanel` (references survive), and writes `Art/UI/Sprites/UI_SlateWellDashed.png` (the
  empty-well edge). Never hand-edit the three `Prefabs/UI/Cooking/` prefabs: change the builder and rerun it.
- Previews: `UILayoutCapture.Capture("Crafting")` (Recipes) and `Capture("CraftingExperiment")`, filled with the real
  cooking recipes (`FillCrafting`).

---

## Behaviour

- `IScreenPanel`, same lifecycle as `ContainerUI` (Esc / `OnPlayerDied` / knockout close, input disposed in
  `OnDestroy`); `SaveSystem` refuses save / load while `IsOpen`. Cooking opens on Experiment.
- **Materials list = the station's materials only** (`CookingRules.IsMaterialFor`). Each row keeps its real inventory
  index as `SlotIndex` (list position ≠ inventory index): resolve with `FindMaterialRow(SlotIndex)`.
- **Rows are rebuilt only when the inventory changes (`Refresh`); a pick repaints the existing rows (`Repaint`)** — a
  rebuild between two clicks would reset uGUI's `clickCount` and break the double-click. Keep that split.
- **Card modes** (`CardMode`): `Recipe` (recipe output's card + NEEDS / stepper / Cook or Forge), `Material` (Recipes
  view: a clicked material's card, no button), `Ingredient` (Experiment view: the ingredient's card + "Add to the pot",
  disabled when the pot is full), `None`.
- **Recipes:** station recipes ∩ known, `CookingRecipeRowUI` rows (46 px: icon, name, right word **CAN MAKE n** /
  **MISSING n** in danger — `CookingRules.MaxCrafts` / `MissingUnits`, `CraftingScreenRules.RecipeWord`). The first
  known recipe is picked on open. The picked recipe's materials get the **"in use"** word and the raised fill
  (`ItemRowUI.SetInUse`). The card's `CookingRecipeActions`: NEEDS lines `have / need` (short ones in danger), the
  **− n + stepper** (1 … CAN MAKE, `CraftingScreenRules.ClampQuantity`; reset to 1 on a new recipe), the craft count, the
  Cook / Forge button (like "Add to the pot" and the Experiment view's Cook: grey outline and word through `SlateButton.SetAvailable`). Cook makes **n in one click**: n × `TryCraft`, stopping at the first failure; one notify after.
  No double-click crafting.
- **Experiment:** three 128 px `CookingIngredientSlotUI` wells (references, like action bar slots; reset on every open).
  Filled = item icon + name caption + bone edge; empty = dashed edge + "EMPTY". Filled by double-clicking a material row,
  the card's "Add to the pot", or dropping a row / action bar slot; **any click on a filled well empties it**; drag out
  works too. Only `isIngredient` items are accepted ("<name> isn't an ingredient"); meals never are. RESULT line =
  the known recipe's name, else italic grey "Unknown result" (never reveals an unknown recipe), then the hint line and
  Cook. Cook consumes one unit per filled well → the matching recipe's output (learning it the first time: "New recipe:
  …") or `_failedDish` (`Item_ReplenishingStew`). A cook that learns a `Meal` recipe (`CookingRules.IsMealDiscovery`) sets
  `_mealDiscoveredFact` once (`WorldFact_Cooking_MealDiscovered`; null = warned in `Awake`). After a cook, wells whose
  item ran short clear. Messages show on the `Message` line under Cook.
- Every cook goes through `TryCraft`: consume all, add the result, refund everything if a step fails; then
  `OnActionBarUsed(REFRESH_ONLY_SLOT)` so the HUD bar and this screen refresh.
- Texts (titles, empty lines "I know no recipe for this fire." / "I carry no ingredients.", hint, "Add to the pot") live
  in the pure `CraftingScreenRules` (`CraftingScreenRulesTests`).

---

## Smithing mode

- Smithing = Recipes only (words hidden, experiment input rejected), materials = `isCraftingMaterial` items, button
  "Forge", count "Never forged / Forged once / Forged N times".

---

## Craft count

- `CookingUI` counts every successful cook of a recipe's output (Recipes **or** a matching Experiment cook — not the
  failed dish, not a refunded craft; a batch of n counts n) and shows `FormatCraftCount` ("Never cooked" / "Cooked once"
  / "Cooked N times") under the stepper.
