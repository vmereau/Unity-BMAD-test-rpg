---
title: 'Aldric sells beer in an always-open shop, lockpicks stocked once lockpicking is learned'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: 'e39919d8ea548179d1a8f93ca38b8bd9aeee71e1'
context:
  - '{project-root}/docs/World/Quests/ManagersBottle.md'
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Aldric's beer is a repeatable choice topic that hands out unlimited beers, and his only shop (lockpicks)
is hidden until the player knows lockpicking. During `ManagersBottle`, Tob has nothing to say about beer.

**Approach:** Aldric's shop becomes "What do you sell?", always shown, starting stock 10 beers at the item price
(10 g). His lockpicks (×10) join that stock once `SkillFact_BeginnerLockpicking_Learned` is true, through a new
`FactStock` component, and his beginner-lockpicking confirm line tells the player he has more for sale. The 5 g beer
becomes its own "Osgar sent me" topic, shown once the player asked Osgar for coin. Tob gets a beer topic while the
quest runs: Aldric sees to that.

## Boundaries & Constraints

**Always:** NPC lines follow `Cook/CLAUDE.md` and `KitchenHand/CLAUDE.md` (Tob talks about beer as ordinary canteen
business, never about Aldric's other affairs). Stock edits go through `NpcShopEditor` on a clean, non-playing scene.
`FactStock` copies `FactSeizure`'s safety: not while `SaveSystem.IsLoading`, a stored `WorldFact` done fact, save blocked
between a matching fact event and the stock landing, slow poll for computed facts.

**Ask First:** touching the TMP font asset, `StartingTownTerrain.asset` or `Assets/_Recovery/` (pre-existing changes,
never staged); any change to Osgar's dialogue.

**Never:** per-item shop filters or price modifiers in code; restocking; a second shop topic on Aldric.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| New game | Talk to Aldric | "What do you sell?" opens trade with 10 beers, no lockpicks | N/A |
| Learns lockpicking | Beginner lockpicking bought from Aldric | Confirm line points at his shop; 10 lockpicks added once, done fact set | Inventory full → warn, rest dropped |
| Reload | Save after stock landed | Done fact true → nothing added again | N/A |
| Old save, skill already known | Load | Lockpicks added once after the load | N/A |
| Osgar paid 5 g | `DialogueFact_WarehouseManager_Bottle_Money` true | "Osgar sent me for a beer." topic; 5 g → 1 beer, topic gone | Not enough gold → choice red (existing) |
| Tob during quest | `Bottle_Accepted` true, `Bottle_Given` false | "Can I get a beer here?" → Tob sends the player to Aldric (repeatable) | Gone after hand-in |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/FactSeizure.cs` / `FactSeizureRules.cs` -- lifecycle pattern to copy
- `Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- `AddItems(item, count)` returns the count added
- `Assets/_Game/Editor/NPCs/NpcShopEditor.cs` -- `SetStock` / `DescribeStock` on the Cook scene instance
- `Assets/_Game/Data/NPCs/Cook/` -- `Dialogues/Shop/`, `Dialogues/Beer/`, `Memories/Mem_Cook_Shop|Beer|GateOsgarSent`,
  `Teachings/Lockpicking/Text_Cook_Lockpicking_ConfirmBeginner`
- `Assets/_Game/Data/Rewards/PlayerReward_ManagersBottle_BeerBought` + `Facts/DialogueFact_Cook_Beer_Bought` -- obsolete
- `Assets/_Game/Data/NPCs/KitchenHand/` -- new Beer topic

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/World/FactStockRules.cs` + `FactStock.cs` -- new: any of `_facts` true and `_doneFact` false → `AddItems`
  each `{item, count}` entry into `_inventory`, set `_doneFact`, disable -- reusable fact-driven stock grant
- [x] `Assets/Tests/EditMode/FactStockRulesTests.cs` -- should-stock truth table, null / zero-count entries skipped
- [x] `Data/Facts/WorldFact_Cook_LockpickStock_Added.asset` -- done fact
- [x] `StartingTown.unity` -- `FactStock` GameObject beside the Cook instance (facts: `SkillFact_BeginnerLockpicking_Learned`,
  inventory: Cook's, items: `Item_Lockpick` ×10); Cook stock: remove `Item_Lockpick`, add `Item_Beer` ×10
- [x] `Cook/Dialogues/Shop/` -- `Start_Cook_Shop` "What do you sell?"; `Shop_Cook` new line (beer, ten a bottle);
  `Mem_Cook_Shop` unlock cleared (always shown)
- [x] `Cook/Dialogues/Beer/` -- `Start_Cook_Beer` "Osgar sent me for a beer."; `Choice_Cook_Beer` keeps only the Osgar
  option, relabelled "Here's five." (no `requiredMemory`, 5 g, sets `OsgarSent`) and "Not today."; prompt and
  `Text_Cook_Beer_OsgarSent` rewritten (the prompt now opens with "Osgar, is it?"); delete `Text_Cook_Beer_Bought`
- [x] `Cook/Memories/` -- `Mem_Cook_Beer` unlock `[Bottle_Money]`, invalidate `[Cook_Beer_OsgarSent]`; delete `Mem_Cook_GateOsgarSent`
- [x] Delete `DialogueFact_Cook_Beer_Bought`, `PlayerReward_ManagersBottle_BeerBought`; resync `Player.prefab` rewards
- [x] `Text_Cook_Lockpicking_ConfirmBeginner` -- "…I've more under the pots. Ask what I sell."
- [x] `KitchenHand/Dialogues/Beer/` `Start_KitchenHand_Beer` → `Text_KitchenHand_Beer`; `Memories/Mem_KitchenHand_Beer`
  unlock `[Bottle_Accepted]`, invalidate `[Bottle_Given]`
- [x] Docs -- `ManagersBottle.md`, `Cook/CLAUDE.md`, `KitchenHand/CLAUDE.md`, `FACT_OBJECTS.md`, `Scripts/World/CLAUDE.md`,
  `Data/Facts/CLAUDE.md` (WorldFact setters)

**Acceptance Criteria:**
- Given any save, when `quest_report ManagersBottle` runs, then no new Error / Warning
- Given `NPC_Cook.memories`, when synced, then it no longer lists `Mem_Cook_GateOsgarSent`

## Spec Change Log

- Review 1 (patch only, no loopback): the Osgar choice label and its reply were reworded once the topic label carried
  "Osgar sent me"; task text updated to match. Added Quest Explorer indexing for `FactStock` (`[Stocks]`, like
  `FactSeizure`) so its done fact is not reported setter-less. `FactStock` warns on a zero count and when nothing was
  added. KEEP: `FactStock` stays `FactSeizure`'s twin (same load / save guards).

## Design Notes

`FactStock` is `FactSeizure`'s twin with adding instead of moving: same Awake validation (disable without facts, done
fact or event), `OnFactChanged` + poll, save block, `IsLoading` skip. Placed on its own GameObject so killing / removing
the Cook does not leave a stray component on a prefab instance.

## Verification

**Commands:**
- `run_tests EditMode FactStockRulesTests` -- expected: all pass
- `read_console` -- expected: no new errors after compile

**Manual checks:**
- `NpcShopEditor.DescribeStock(NPC_Cook)` lists `Item_Beer` ×10 only

## Suggested Review Order

**Fact-driven stock grant**

- Entry point: once the skill fact is true, add the stock and set the done fact, never mid-load.
  [`FactStock.cs:116`](../../Assets/_Game/Scripts/World/FactStock.cs#L116)

- Adds each valid entry and warns on skips, partial adds or nothing added.
  [`FactStock.cs:147`](../../Assets/_Game/Scripts/World/FactStock.cs#L147)

- Save block on a matching fact event, copied from FactSeizure.
  [`FactStock.cs:92`](../../Assets/_Game/Scripts/World/FactStock.cs#L92)

- Pure decisions: run once, and skip entries with no item or a zero count.
  [`FactStockRules.cs:12`](../../Assets/_Game/Scripts/World/FactStockRules.cs#L12)

- Scene wiring: root object reading the lockpicking skill and pointing at Aldric's inventory.
  [`StartingTown.unity:313`](../../Assets/_Game/Scenes/StartingTown.unity#L313)

**Dialogue data**

- Shop topic now always shown; the beer line replaces the lockpick whisper.
  [`Shop_Cook.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Dialogues/Shop/Shop_Cook.asset#L15)

- Discount topic, unlocked by asking Osgar for coin, used once.
  [`Mem_Cook_Beer.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Beer.asset#L15)

- One 5 g choice plus a free exit; the 10 g repeatable purchase is gone.
  [`Choice_Cook_Beer.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Dialogues/Beer/Choice_Cook_Beer.asset#L15)

- Teaching confirm points the player at the shop for more picks.
  [`Text_Cook_Lockpicking_ConfirmBeginner.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Teachings/Lockpicking/Text_Cook_Lockpicking_ConfirmBeginner.asset#L15)

- Tob's beer topic, from accepting the errand until the hand-in.
  [`Mem_KitchenHand_Beer.asset:15`](../../Assets/_Game/Data/NPCs/KitchenHand/Memories/Mem_KitchenHand_Beer.asset#L15)

**Tooling and peripherals**

- Quest Explorer indexes FactStock readers and setter, in loaded scenes too.
  [`QuestIndexCollector.cs:75`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L75)

- Rule tests: truth table, null / zero / mismatched entries.
  [`FactStockRulesTests.cs:1`](../../Assets/Tests/EditMode/FactStockRulesTests.cs#L1)

- Quest doc rewritten for the shop, the discount topic and Tob.
  [`ManagersBottle.md:118`](../../docs/World/Quests/ManagersBottle.md#L118)
