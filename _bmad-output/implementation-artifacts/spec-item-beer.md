---
title: 'Item_Beer, a drink, and three beers in the cookhouse store'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: '00a5c10f521992e65d2c14477af55a6ccee99005'
context:
  - '{project-root}/docs/World/Quests/ManagersBottle.md'
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Cookhouse/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `ManagersBottle` (prerequisite P2) needs a beer the player can buy from Aldric or steal from the canteen
store, and the game has no drink item; a non-ingredient `PotionItemSO` would read "Potion".

**Approach:** Add `ConsumableKind.Drink` (category "Drink", drunk with the potion clip, ready food), create
`Item_Beer` on it (8 HP over 20 min, 10 g / 3 g) with a world prefab from the kit bottle `SM_Bottle_01`, and put a
chest owned by the Cook holding 3 beers inside `RA_CookhouseStore`. The icon is a prompt handed to the user.

## Boundaries & Constraints

**Always:** `ConsumableKind` stays append-only (`Drink = 2`). Detail category and filter tab agree. The chest follows
the owned-container setup of `PlayersZone/HobbsBox` (Base_Container + BoxCollider, `Ownership`, `SaveableObject`,
`PersistentID` with its own `KilledFact`). Run `Tools/Save/Validate Save IDs` after placing it.

**Ask First:** any Meshy generation; moving or removing existing store dressing; touching the TMP font asset,
`StartingTownTerrain.asset` or `Assets/_Recovery/` (pre-existing changes, never staged).

**Never:** call `generate_image` / OpenRouter; put the chest under `Canteen/Dressing` or `Canteen/Cookhouse` (both
rebuilt by `Tools/World/Place Area 1 Canteen`); build the quest itself (dialogue, facts, rewards: `/quests:implement`).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Player drinks | Beer used from inventory | Drink clip plays, item consumed, `SE_WellFed` heals 8 over 20 game min | No host → instant heal (existing path) |
| Detail / tab | Beer selected | Category "Drink", row "+8 over 20 min", tab Meals | N/A |
| Give food | Dialogue Give choice asking `ReadyFood` | Beer accepted | N/A |
| NPC combat drink | NPC holds a beer | Not drunk as a combat potion (only kind Potion) | N/A |
| Theft | Player takes a beer from the store chest | Theft by container, owner the Cook (existing theft rules) | N/A |
| Drink + ingredient | Asset sets Drink and `isIngredient` | `OnValidate` warns | Warning only |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs` -- `ConsumableKind`, `IsDrunk`, `OnValidate`
- `Assets/_Game/ScriptableObjects/Items/GiveItemCategory.cs` -- `ReadyFood` rule (`Kind != Meal`: Drink already passes)
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs` / `ItemFilter.cs` -- category and tab switches
- `Assets/_Game/Scripts/AI/EntityPotionDrinker.cs` -- `FindPotion` (NPC combat heal)
- `Assets/_Game/Data/Items/Item_Apple.asset` -- template values (heal over time, `_readyToEat`)
- `Assets/_Game/Prefabs/Items/` -- world prefabs (Rigidbody, layer 8 collider, `ItemPickup`, `InteractionHighlight`)
- `Assets/Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/SM_Bottle_01.prefab` -- 0.30 m bottle, URP shader graph
- `Assets/_Game/Prefabs/World/Containers/Base_Container.prefab` -- chest container base
- `StartingTown` → `TentCamp/Canteen`, `RestrictedAreas/RA_CookhouseStore` (x −18.25..−13.23, z 21.04..24.26)

## Tasks & Acceptance

**Execution:**
- [x] `PotionItemSO.cs` -- add `Drink = 2`; `IsDrunk` true for Potion (non-ingredient) or Drink; warn on Drink + `isIngredient` -- drink clip for beer
- [x] `ItemDetailFormatter.cs`, `ItemFilter.cs` -- Drink → "Drink" category, Meals tab -- label and tab agree
- [x] `EntityPotionDrinker.cs` -- `FindPotion` picks kind Potion only -- NPCs don't fight on beer
- [x] `Tests/EditMode/ItemDetailFormatterTests.cs`, `ItemFilterRulesTests.cs`, `DrinkTimelineTests.cs`, `GiveItemRulesTests.cs`, `CombatTacticsDrinkTests.cs` (or nearest) -- cover the matrix rows above
- [x] `Assets/_Game/Prefabs/Items/Item_Beer.prefab` -- `SM_Bottle_01` mesh under `Model`, Rigidbody, BoxCollider, layer 8, `ItemPickup._item`, `InteractionHighlight`
- [x] `Assets/_Game/Data/Items/Item_Beer.asset` -- "Beer", flavour description, Drink, `_readyToEat`, heal 8, `SE_WellFed` 20 min, maxStacks 20, buy 10 / sell 3, prefab; icon left empty; `ItemCatalog` synced
- [x] `Assets/_Game/Data/NPCs/Cook/Facts/KilledFact_CookhouseStoreChest.asset` + scene `TentCamp/Canteen/StoreChest` -- Base_Container on the store's free east-wall floor (≈ x −13.75, z 22.9, facing west, clear of the inner doorway x −14.6..−13.6), owner `NPC_Cook`, 3 × `Item_Beer` starting items, name tag "Store chest"; save scene
- [x] Icon prompt -- run `/items:icon-prompt Item_Beer`, return the prompt and save path to the user (no generation)
- [x] Docs -- Items `CLAUDE.md` (Drink kind), Cookhouse `CLAUDE.md` + `STARTING_TOWN.md` (store chest, survives a rerun), `ManagersBottle.md` P2 done

**Acceptance Criteria:**
- Given `StartingTown`, when the player opens the store chest, then it holds 3 Beer and taking one is a theft from the Cook.
- Given a dropped beer, when it lands, then it can be picked up again.
- Given `Tools/World/Place Area 1 Canteen` is rerun, then `StoreChest` is untouched.
- Given EditMode tests, when run, then all pass, `CookhousePrefabTests` included.

## Design Notes

Drink goes to the Meals tab (the food tab) rather than Potions: beer is something eaten and drunk at the canteen, not
medicine. `GiveItemRules.ReadyFood` already accepts any non-Meal kind with `_readyToEat`, so it needs no change, only
a test.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all green
- `Tools/Save/Validate Save IDs` -- expected: no missing / duplicate ids

**Manual checks (if no CLI):**
- Console clean after compile; the chest sits on the store floor, inside the RA box, not blocking the inner door.

## Suggested Review Order

**Drink kind**

- Entry point: one rule decides the drink clip; ingredients never drink.
  [`PotionItemSO.cs:81`](../../Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs#L81)

- Append-only enum value, saved as int 2.
  [`PotionItemSO.cs:16`](../../Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs#L16)

- NPCs heal in combat on real potions only, never beer.
  [`PotionItemSO.cs:84`](../../Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs#L84)
  [`EntityPotionDrinker.cs:160`](../../Assets/_Game/Scripts/AI/EntityPotionDrinker.cs#L160)

- Category and tab agree: "Drink", Meals tab.
  [`ItemDetailFormatter.cs:80`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L80)
  [`ItemFilter.cs:39`](../../Assets/_Game/Scripts/UI/Inventory/ItemFilter.cs#L39)

- Designer warning for a contradictory Drink + ingredient asset.
  [`PotionItemSO.cs:223`](../../Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs#L223)

**Beer assets and the store chest**

- The item: Drink, ready to eat, 8 HP over 20 min, 10 / 3 g.
  [`Item_Beer.asset`](../../Assets/_Game/Data/Items/Item_Beer.asset)

- World prefab nesting the kit bottle `SM_Bottle_01`.
  [`Item_Beer.prefab`](../../Assets/_Game/Prefabs/Items/Item_Beer.prefab)

- Save key of the hand-placed `Canteen/StoreChest` (Cook's, 3 beers).
  [`KilledFact_CookhouseStoreChest.asset`](../../Assets/_Game/Data/NPCs/Cook/Facts/KilledFact_CookhouseStoreChest.asset)

**Tests**

- Drink drunk, not a combat heal, not drunk as an ingredient.
  [`DrinkTimelineTests.cs:107`](../../Assets/Tests/EditMode/DrinkTimelineTests.cs#L107)

- Category, tab and Give-food rules.
  [`ItemDetailFormatterTests.cs:223`](../../Assets/Tests/EditMode/ItemDetailFormatterTests.cs#L223)
  [`ItemFilterRulesTests.cs:68`](../../Assets/Tests/EditMode/ItemFilterRulesTests.cs#L68)
  [`GiveItemRulesTests.cs:50`](../../Assets/Tests/EditMode/GiveItemRulesTests.cs#L50)
