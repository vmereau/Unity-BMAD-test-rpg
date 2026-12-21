---
title: 'Wolf loot: pelt and raw meat on a dead wolf, roasted wolf meat at the cooking fire'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'e957d565'
context:
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Crafting/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/UI/Items/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The two meadow wolves (spec-wolf-pair-meadow) drop nothing: their inventory is empty, so killing them
gives no reward and the hunting fantasy has no payoff.

**Approach:** Three new items — Wolf Pelt, Raw Wolf Meat, Roasted Wolf Meat — each with an icon generated in Tripo Studio
and a world model generated with the Tripo MCP, built through `ItemAssetBuilder`. Each wolf carries 1 pelt + 2 raw meat
(looted from the body like the spider's parts); a cooking recipe turns 1 raw meat into 1 roasted meat.

## Boundaries & Constraints

**Always:**
- State every generation (tool, what it makes, credit cost) and wait for the user's OK before running it; agree a
  regeneration cap first. Icons: Tripo Studio image generation in Chrome; models: Tripo MCP from the icon image.
- Icon prompts follow the Gothic item-icon template (`Art/UI/Items/CLAUDE.md`, `items:icon-prompt`).
- Raw meat = consumable food like `Item_SaltPork` (small heal, `isIngredient`, not ready to eat); roasted meat = ready-to-eat
  food with a bigger heal; pelt = plain trade item (not an ingredient). Wolf loot is fixed: 1 pelt, 2 raw meat.
- The roast recipe is learned the usual way (Experiment tab first cook), with its own `RecipeFact`.

**Ask First:** a generated icon or model the user may not like (show it before building the item); any regeneration
beyond the agreed cap; item values if the proposed ones (pelt buy 40 / sell 10, raw meat 8 / 2, roasted 14 / 4) are questioned.

**Never:** no skinning skill or loot gate; no change to the spider or its loot; no OpenRouter / `generate_image`; no Meshy;
no random loot counts; no new item type or code path for these items.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Loot a dead wolf | Player kills a wolf, interacts | Loot window: Wolf Pelt ×1, Raw Wolf Meat ×2 | N/A |
| Loot emptied | All taken | Body inert, as any emptied corpse | N/A |
| Eat raw | Use Raw Wolf Meat | Small heal (food rules), item consumed | N/A |
| Roast | Cooking station, 1 Raw Wolf Meat | Roasted Wolf Meat; recipe known after the first cook | N/A |
| Saved corpse | Save after the kill, load | Body keeps what was left in it | Existing corpse save rules |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/Items/ItemAssetBuilder.cs` -- builds ItemSO + world prefab + material from a model folder (Meshy file names: `*.fbx`, `*_texture.png`, optional normal / metallic / roughness, one icon png)
- `Assets/_Game/Data/Items/Item_SaltPork.asset` -- template values for raw food (`PotionItemSO`, `_readyToEat` 0)
- `Assets/_Game/Data/Items/monsters/darkness_spider/` -- precedent folder for monster parts
- `Assets/_Game/Prefabs/Entities/Monsters/Monster_FantasyWolf Variant.prefab` -- `InventorySystem._startingItems` (empty today)
- `Assets/_Game/Prefabs/World/CookingStations/CookingStation_Base.prefab` -- `_recipes` list (the fireplace variant inherits it)
- `Assets/_Game/Data/Recipes/`, `Assets/_Game/Data/Facts/` -- `Recipe_<Output>`, `RecipeFact_<Output>`

## Tasks & Acceptance

**Execution:**
- [x] Tripo Studio (Chrome) -- generate the three icons from Gothic icon prompts, one at a time, after cost OK; save to the scratchpad -- user picks each before it's used
- [x] Tripo MCP -- image-to-model from each icon (low poly, textured), export FBX + textures after cost OK; rename into the builder's layout in a scratch folder under `Assets/` -- the builder expects Meshy names
- [x] `ItemAssetBuilder.Build` ×3 -- `Item_WolfPelt`, `Item_RawWolfMeat`, `Item_RoastedWolfMeat` (data under `Data/Items/monsters/fantasy_wolf/`), then set the food fields to match the I/O rows -- one pipeline, no new code
- [x] `Assets/_Game/Data/Recipes/Recipe_RoastedWolfMeat.asset` + `Data/Facts/RecipeFact_RoastedWolfMeat.asset` -- 1 raw → 1 roasted; add to `CookingStation_Base._recipes` -- learnable by experiment
- [x] `Monster_FantasyWolf Variant.prefab` -- `_startingItems`: pelt ×1, raw meat ×2 -- the loot
- [x] `ItemCatalog.asset` -- register the three items if the builder doesn't -- save / load by item id
- [x] Docs -- `Prefabs/Entities/Monsters/CLAUDE.md` (wolf loot), `Art/UI/Items/CLAUDE.md` (Tripo icon notes), `.claude/rules/meshy-mcp.md` or a Tripo note if generation surprises; mark the deferred item done

**Acceptance Criteria:**
- Given a dead wolf in Play, when the player loots it, then the window lists Wolf Pelt ×1 and Raw Wolf Meat ×2 with their icons.
- Given a dropped Wolf Pelt / meat, when it lies in the world, then its Tripo model shows at a believable size and can be picked up.
- Given the cooking fire, when the player experiments with one Raw Wolf Meat, then Roasted Wolf Meat is made and the recipe is listed as known.
- Given the EditMode suite, when run, then it passes (item catalog / recipe validators included).

## Design Notes

Model from the icon: Meshy needed an upright, flat-lit front view for props (`.claude/rules/meshy-mcp.md`); if Tripo
mangles a diagonal icon the same way, generate a front-view image for the model and keep the icon as the icon (ask first,
it costs a generation).

## Verification

**Commands:**
- EditMode tests via MCP `run_tests` -- expected: all pass, no `error CS` in the console

**Manual checks (if no CLI):**
- Play: kill a meadow wolf, loot it, drop an item, eat raw meat, roast one at a cooking station.

## Spec Change Log

- **Roasted meat is a `Meal`, not "ready to eat".** The frozen intent says "ready-to-eat food"; the item docs reserve
  `_readyToEat` for food eaten as is (apple, bread) and `OnValidate` warns on Meal + readyToEat. Roasted Wolf Meat is
  `_kind` Meal, heal 20 over 45 game minutes, no first-meal bonus, like the other cooked dishes.
- **Model credits over the agreed cap.** Cap was 75 credits; the Tripo MCP charged 110 for the pelt (Nexus v2) before
  its price was known. With the user's OK the two meats used Nexus v1 at 45 each: 200 credits in total, no regenerations.
- **Pelt flagged `isTradeGood`** (like the spider parts): it has no use but its sale value.
- Icons: Tripo Studio saved WebP files named `.png`; converted to real 256 px PNGs before import. The roasted icon was
  redone from the raw icon as input (user request) so both show the same haunch.

## Suggested Review Order

1. `Data/Items/monsters/fantasy_wolf/` — the three items (food fields on the two meats).
2. `Data/Recipes/Recipe_RoastedWolfMeat.asset`, `Data/Facts/RecipeFact_RoastedWolfMeat.asset`, `CookingStation_Base.prefab` (`_recipes` +1).
3. `Monster_FantasyWolf Variant.prefab` — `_startingItems` pelt ×1, raw meat ×2.
4. `Prefabs/Items/Item_*Wolf*.prefab`, `Art/Items/*Wolf*/`, icons, `ItemCatalog.asset`.
