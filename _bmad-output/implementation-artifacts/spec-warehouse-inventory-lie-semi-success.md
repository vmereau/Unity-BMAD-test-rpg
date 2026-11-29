---
title: 'Warehouse inventory: a lie is a semi-success, not a failure'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: '847a4dc4'
context:
  - '{project-root}/docs/World/Quests/WarehouseInventory.md'
  - '{project-root}/docs/World/Quests/WarehouseCellar.md'
  - '{project-root}/Assets/_Game/Data/NPCs/WarehouseManager/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In `WarehouseInventory` (Counted Once More), a player who took goods and then lies to Osgar fails the quest, and Osgar says he "counted after you", although the player is still talking to him. That makes no sense.

**Approach:** Both lies ("Everything on the list is there." and "Some of it is missing." with goods taken) now **complete** the quest at a reduced 75 XP (the honest report keeps 150). Osgar thanks the player and says he'll check later. The real cost moves to `WarehouseCellar`: Osgar lends the cellar key only after the **honest** report.

## Boundaries & Constraints

**Always:** Osgar's voice per his CLAUDE.md (polite, a clerk's numbers, "always counts after", never names his drinking, knows nothing of smuggling). Asset renames keep their `.meta` (same GUID). Per-outcome XP follows the SealedPassage pattern (one `PlayerRewardSO` per dialogue fact, registered on `Player.prefab` `PlayerRewards._rewards`).

**Ask First:** Any change to the crates' scene wiring in `StartingTown.unity` (the tree has unrelated uncommitted scene edits).

**Never:** No code changes. No later "Osgar finds out" consequence (out of scope). Don't delete `QuestFact_WarehouseInventory_Failed` (the crates' `_legalUntil` still reads it, harmless).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Honest | Nothing taken, report "all there" | Quest completed, 150 XP, Clean journal line; Osgar's cellar topic shows once Voss asked | N/A |
| Lie: all there | Goods taken, report "all there" | New thankful "I'll check later" line; quest **completed**, 75 XP; no cellar-key topic ever | N/A |
| Lie: missing | Goods taken, report "some missing" | New "I'll go through it myself later" line; quest completed, 75 XP; no cellar-key topic | N/A |
| Cellar without trust | Lied, then Voss's Cellar topic | `WarehouseCellar` still starts and completes through other ways in | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Quests/WarehouseInventory/Quest_WarehouseInventory.asset` -- `completedParts` (Clean) / `failedParts` (LiedAll, LiedMissing)
- `Assets/_Game/Data/NPCs/WarehouseManager/Dialogues/InventoryReport/Text_WarehouseManager_Inventory_LiedAll.asset`, `_LiedMissing.asset` -- Osgar's report replies
- `Assets/_Game/Data/Rewards/PlayerReward_WarehouseInventory_Completed.asset` -- 150 XP on `QuestFact_WarehouseInventory_Completed` (would pay 150 for a lie once lies complete)
- `Assets/_Game/Data/Rewards/PlayerReward_SealedPassage_ReportLied.asset` -- precedent: `_factType: 2`, `_dialogueFact`
- `Assets/_Game/Prefabs/Player/Player.prefab` -- `PlayerRewards._rewards` list (~line 859)
- `Assets/_Game/Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_Cellar.asset` -- key topic unlock: `DialogueFact_Warden_Cellar_Asked` + `QuestFact_WarehouseInventory_Completed`
- Facts: `DialogueFact_WarehouseManager_Inventory_Clean` (4e096fe4968ad3b4da6e53c64388e778), `_LiedAll` (7f94e8ab9ab4df6428ade0d9c0beadc6), `_LiedMissing` (dc45a2ec910ea2f4dbc4e896f68e3ce1)

## Tasks & Acceptance

**Execution:**
- [x] `Text_WarehouseManager_Inventory_LiedAll.asset` -- text: "All there. Thank you. I always count after, you know, but I'll take your word on this one, for now. I'll go through the crates myself later." -- user's line in Osgar's voice
- [x] `Text_WarehouseManager_Inventory_LiedMissing.asset` -- text: "Missing? Then I'm glad you told me. I'll go through those crates myself later, line by line, and see where it went." -- no instant recount
- [x] `Quest_WarehouseInventory.asset` -- move LiedAll and LiedMissing to `completedParts`, empty `failedParts`; entries: LiedAll "I told Osgar the cargo was all there. He took my word for it, for now. He'll count it himself later." / LiedMissing "I told Osgar some of the cargo was missing, as if someone else had taken it. He'll go through the crates himself later."
- [x] `Data/Rewards/PlayerReward_WarehouseInventory_Completed.asset` -- `git mv` (with `.meta`) to `PlayerReward_WarehouseInventory_Clean`, `m_Name` updated, `_factType: 2`, `_questFact` cleared, `_dialogueFact` = Clean, 150 XP -- honest-only reward, GUID kept so `Player.prefab` stays wired
- [x] `Data/Rewards/PlayerReward_WarehouseInventory_LiedAll.asset` + `_LiedMissing.asset` (+ `.meta` with fresh GUIDs) -- dialogue-fact rewards, 75 XP each
- [x] `Player.prefab` -- append the two new rewards to `PlayerRewards._rewards`
- [x] `Mem_WarehouseManager_Cellar.asset` -- replace the `QuestFact_WarehouseInventory_Completed` unlock with `DialogueFact_WarehouseManager_Inventory_Clean`
- [x] `docs/World/Quests/WarehouseInventory.md`, `WarehouseCellar.md`, `Data/NPCs/WarehouseManager/CLAUDE.md` -- record the new outcomes, rewards, lines and key gate (`read_by` entries for the cellar and the SmugglersTunnel "friend in the warehouse" step now read `_Clean`)

**Acceptance Criteria:**
- Given the four crates checked and goods taken, when the player reports either lie, then the quest shows as completed with that lie's journal entry and 75 XP is granted (not 150, not 225).
- Given the honest report, when it is given, then exactly 150 XP is granted.
- Given a lying report and Voss's Cellar topic asked, when the player talks to Osgar, then the cellar-key topic is not offered; given the honest report, it is.

## Design Notes

The completion reward can't stay on `QuestFact_..._Completed`: with three completion facts it would pay 150 to liars. Moving every payout onto the report's dialogue fact (as SealedPassage does) keeps one toast per outcome.

## Verification

**Commands:**
- MCP `quest_report WarehouseInventory` and `quest_report WarehouseCellar` -- expected: no new Error / Warning (if Unity MCP is reachable)

**Manual checks (if no CLI):**
- Grep the GUIDs: `554416b7…` (renamed reward) still in `Player.prefab`; `8fb20d6b…` (Completed fact) no longer in `Mem_WarehouseManager_Cellar`; new reward GUIDs present in `Player.prefab`.
- In game: take an onion, lie, check 75 XP + journal "completed"; ask Voss, confirm no key topic at Osgar.

## Suggested Review Order

**Outcome: lies complete the quest**

- Entry point: both lie facts are now completion parts; failedParts is empty.
  [`Quest_WarehouseInventory.asset:21`](../../Assets/_Game/Data/Quests/WarehouseInventory/Quest_WarehouseInventory.asset#L21)

- Osgar's new thankful "I'll check later" replies.
  [`Text_WarehouseManager_Inventory_LiedAll.asset:15`](../../Assets/_Game/Data/NPCs/WarehouseManager/Dialogues/InventoryReport/Text_WarehouseManager_Inventory_LiedAll.asset#L15)
  [`Text_WarehouseManager_Inventory_LiedMissing.asset:15`](../../Assets/_Game/Data/NPCs/WarehouseManager/Dialogues/InventoryReport/Text_WarehouseManager_Inventory_LiedMissing.asset#L15)

**XP per report**

- Renamed reward (GUID kept) now pays 150 on the honest report only.
  [`PlayerReward_WarehouseInventory_Clean.asset:18`](../../Assets/_Game/Data/Rewards/PlayerReward_WarehouseInventory_Clean.asset#L18)

- New 75 XP rewards per lie.
  [`PlayerReward_WarehouseInventory_LiedAll.asset:18`](../../Assets/_Game/Data/Rewards/PlayerReward_WarehouseInventory_LiedAll.asset#L18)
  [`PlayerReward_WarehouseInventory_LiedMissing.asset:18`](../../Assets/_Game/Data/Rewards/PlayerReward_WarehouseInventory_LiedMissing.asset#L18)

- Registered on the player's reward list (name order, matches auto-sync).
  [`Player.prefab:888`](../../Assets/_Game/Prefabs/Player/Player.prefab#L888)

**The real cost: no cellar key**

- Key topic unlocks on the honest report fact instead of quest completion.
  [`Mem_WarehouseManager_Cellar.asset:17`](../../Assets/_Game/Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_Cellar.asset#L17)

**Docs**

- Design doc intro and per-report rewards.
  [`WarehouseInventory.md:13`](../../docs/World/Quests/WarehouseInventory.md#L13)
  [`WarehouseInventory.md:173`](../../docs/World/Quests/WarehouseInventory.md#L173)
