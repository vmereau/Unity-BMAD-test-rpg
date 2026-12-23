---
title: 'The stolen belongings: real items, a quest from the start, a crate in the warehouse cellar'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'cedbf5e7'
context:
  - '{project-root}/docs/World/Quests/StolenBelongings.md'
  - '{project-root}/docs/World/player-origins.md'
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The belongings an origin promises are words on the pick screen: not real items, never found, no quest (playtest 2026-12-23, notes 14 and 16).

**Approach:** Each origin's belongings become real items. A quest starts with the game; Voss answers with a shaky excuse; an unlocked crate in the warehouse cellar holds the items, and opening it completes the quest.

## Boundaries & Constraints

**Always:**
- Belongings are items that fit the origin, with a little gold: no weapon, no equipment. The pick screen, the crate and the tests read the same list on `OriginSO`.
- The crate is unlocked, unowned (taking one's own things is no theft) and stands in the cellar's main room, where note 14 was recorded.
- Opening it completes the quest and pays XP, with or without having asked Voss.
- Wretch: no quest, no crate, no line with Voss.
- A save made before this feature gets the quest and a filled crate.

**Ask First:** Recording Voss's lines (credits).

**Never:** Changing how the cellar is reached. New artworks for the Blacksmith and the Joiner. A failed state.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| New game, any origin with belongings | Boot | Quest in the journal, crate holds that origin's items | N/A |
| New game, Wretch | Boot | No quest, no crate, no topic | N/A |
| Ask Voss | After the arrival | Excuse, then a journal note; the topic closes | N/A |
| Open the crate | E | Window with the items, quest completed, XP | N/A |
| Found before asking | Voss | Topic gone | N/A |
| Save, load | Items left or taken | As left; never filled twice | Done fact |
| Items put back, reopened | E | An ordinary container, nothing paid again | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Origins/OriginSO.cs`, `OriginCatalogSO.cs` -- `belongings`, `Picked`
- `Assets/_Game/Scripts/World/FactStock.cs` -- fills the crate; `ContainerOpenFact.cs`, `FactRemovedObject.cs` -- reused
- `Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs` -- shows the list
- `Assets/_Game/Data/NPCs/Warden/Dialogues/Belongings/`, `Memories/Mem_Warden_Belongings`
- `Assets/_Game/Scenes/StartingTown.unity` -- `Quests/StolenBelongings`

## Tasks & Acceptance

**Execution:**
- [x] `OriginSO.cs`, `OriginCatalogSO.cs`, `OriginPickUI.cs` -- real items in place of strings
- [x] `FactStock.cs` -- optionally adds the picked origin's belongings
- [x] `Data/Origins/*` -- each origin's items
- [x] `docs/World/Quests/StolenBelongings.md`, then quest, facts, reward, Voss's excuse and the topic's closing
- [x] `StartingTown.unity` -- crate, its filling, its absence for the Wretch
- [x] Tests, `docs/World/player-origins.md`, `STARTING_TOWN.md`, `Warden/CLAUDE.md`, notes 14 and 16

**Acceptance Criteria:**
- Given a new Pickpocket game, when the player reaches the cellar and opens the crate, then it holds 3 lockpicks, a pewter goblet and 10 gold, and the quest completes with its XP.
- Given a new Wretch game, when the player looks in the cellar, asks Voss or opens the journal, then nothing speaks of belongings.

## Spec Change Log

- 2026-12-23, found in Play: the reward asset was not on the Player prefab (the import hook missed it), so no XP was paid. Synced,
  and `PlayerRewardItemTests` now checks that the prefab holds every reward.
- 2026-12-23, review: the crate's `ContainerOpenFact` counts an open only for an origin that had belongings: in a save older than the
  origins the crate is empty, and opening it completed the quest.

## Verification

**Commands:**
- Unity EditMode tests `PlayerOriginTests`, `FactStockRulesTests`, `StolenBelongingsDataTests` -- expected: all pass
- `quest_report StolenBelongings`, `quest_report audit` -- expected: no new Error or Warning

**Manual checks (if no CLI):**
- Play as the Pickpocket and as the Wretch: crate, journal, Voss, save and load

## Suggested Review Order

- Real items on an origin
  [`OriginSO.cs`](../../Assets/_Game/ScriptableObjects/Origins/OriginSO.cs)
- The crate is filled once
  [`FactStock.cs`](../../Assets/_Game/Scripts/World/FactStock.cs)
- The quest as designed
  [`StolenBelongings.md`](../../docs/World/Quests/StolenBelongings.md)
- Data checks
  [`StolenBelongingsDataTests.cs`](../../Assets/Tests/EditMode/StolenBelongingsDataTests.cs)
