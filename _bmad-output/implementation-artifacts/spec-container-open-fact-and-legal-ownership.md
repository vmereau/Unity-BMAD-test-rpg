---
title: 'ContainerOpenFact and Ownership legal-while facts'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: '8b1cc396'
context: ['{project-root}/docs/World/Quests/WarehouseInventory.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** WarehouseInventory (P2, P3) needs to know when the player has looked inside each cargo crate, and must let the player open and take from Osgar's crates while the quest runs without it counting as theft. No component sets a fact on container open, and `Ownership` has no conditional legality.

**Approach:** (1) A `ContainerOpenFact` component sets its `WorldFact` once when its container really opens for the player (after any lock gate), listed by the Quest Explorer as a scene setter in loaded and closed scenes. (2) `Ownership` gains optional `_legalWhile` / `_legalUntil` fact lists: while ALL of `_legalWhile` are true and NONE of `_legalUntil` are, interacting is legal; the rule lives in the pure `IsIllegalInteraction` with EditMode tests.

## Boundaries & Constraints

**Always:** Facts are read/written only through `WorldStateManager`. `ContainerOpenFact` never fires from a failed (still locked) open request or from a save restore. Legal-while facts accept any `Fact` (stored or computed, e.g. a `QuestFact` Started / Completed / Failed). Existing rules stay: owner killed → legal, open door → legal, usable latch → legal. A legal interaction raises no `OnTheftCommitted`, so no witness reaction and nothing recorded in `StolenGoodsLedger`. Update `Scripts/World/CLAUDE.md`, `INTERACTION.md`, `FACT_OBJECTS.md` and `Editor/QuestExplorer` docs/comments.

**Ask First:** Raising a new `GameEventSO` asset or rewiring `Player.prefab` / Core scene to get the open signal.

**Never:** Deriving "opened" from `OnContainerOpenRequested` (fires on failed lock attempts). Indexing `Ownership` legal-while facts in the Quest Explorer (not asked). Building the P4 crates or quest assets.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First open | Unlocked crate, fact false, player opens | Fact set true | N/A |
| Reopen | Fact already true | Nothing | N/A |
| Locked, pick fails | Locked crate, no skill/pick | Fact stays false | N/A |
| Locked, pick/key succeeds | Lock opens, UI opens | Fact set true | N/A |
| Missing fact | `_fact` null | — | Error log, component disabled |
| Window open | Owner alive, `_legalWhile`=[Started=true], `_legalUntil`=[Completed=false, Failed=false] | Legal (no red, no theft) | N/A |
| Window closed after end | Same, Completed=true | Illegal again | N/A |
| Before start | Started=false | Illegal | N/A |
| Only until list | `_legalWhile` empty, `_legalUntil`=[X=false] | Legal until X | N/A |
| Both empty | No lists | Unchanged behaviour (no window) | N/A |
| Broken slot | A null entry in either list | Window closed (never loosens) | Warning in `Awake` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/ContainerInteractable.cs` -- container interactable; gains the "opened" notification
- `Assets/_Game/Scripts/World/ContainerSystem.cs` -- player-side resolver; calls `data.container.Unlock()` already, will notify open after `_containerUI.Open`
- `Assets/_Game/Scripts/World/ContainerTakeFact.cs` -- model for the new component
- `Assets/_Game/Scripts/World/Lockable.cs` -- precedent for a same-system C# `event` (`LockChanged`)
- `Assets/_Game/Scripts/World/Ownership.cs` -- `IsIllegal` / pure `IsIllegalInteraction`
- `Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs` -- loaded-scene + closed-scene setter scans
- `Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs`, `QuestDetailView.cs` -- `FactLinkSource` + tag
- `Assets/Tests/EditMode/OwnershipTests.cs`, `ContainerTakeFactTests.cs`, `QuestReferenceIndexTests.cs` -- tests

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/World/ContainerInteractable.cs` -- add `public event Action Opened` and `NotifyOpened()` raising it -- same-system signal (Lockable precedent), no new asset
- [x] `Scripts/World/ContainerSystem.cs` -- after `_containerUI.Open(...)`, `data.container?.NotifyOpened()` -- only reached past the lock gate
- [x] `Scripts/World/ContainerOpenFact.cs` (+ `.meta` via Unity) -- `[RequireComponent(typeof(ContainerInteractable))]`, `_fact` WorldFact; subscribe in `OnEnable` / unsubscribe in `OnDisable` (null-guarded); on `Opened`, set fact if not already true; null fact → error + disabled
- [x] `Scripts/World/Ownership.cs` -- `[SerializeField] Fact[] _legalWhile, _legalUntil`; pure `IsLegalWindowOpen(Fact[] legalWhile, Fact[] legalUntil, Func<Fact,bool> get)` (false if both empty or any null slot); extend `IsIllegalInteraction(..., bool legalWindow = false)` → illegal only if not in window; `Awake` warns on null slots; no `WorldStateManager` → window closed
- [x] `Editor/QuestExplorer/QuestIndexTypes.cs`, `QuestDetailView.cs`, `QuestIndexCollector.cs` -- `FactLinkSource.ContainerOpen` (`[Open]`), loaded-scene `AddSceneSetter` and closed-scene `setterScripts` entry for `ContainerOpenFact.cs` (`_fact`); update `SceneFactSetters` comment
- [x] `Assets/Tests/EditMode/OwnershipTests.cs` -- window matrix rows (open, closed after end, before start, only-until, both empty, null slot) + window does not override owner-killed / door rules
- [x] `Assets/Tests/EditMode/ContainerOpenFactTests.cs` -- `NotifyOpened` sets fact once; no notify → no fact (reflection-invoked `OnEnable` as in `ContainerTakeFactTests`)
- [x] `Assets/Tests/EditMode/QuestReferenceIndexTests.cs` -- ContainerOpen scene setter is indexed as a setter
- [x] Docs: `Scripts/World/CLAUDE.md` (table row), `FACT_OBJECTS.md` (ContainerOpenFact section), `INTERACTION.md` (Ownership legal-while), `Editor/QuestExplorer/CLAUDE.md` if setter list is mentioned; mark P2 / P3 done in `docs/World/Quests/WarehouseInventory.md`

**Acceptance Criteria:**
- Given a crate with `ContainerOpenFact`, when the player opens it, then the fact is true and survives save/load (stored WorldFact).
- Given a scene (loaded or closed) with a `ContainerOpenFact`, when the Quest Explorer index builds, then its fact lists an `[Open]` setter.
- Given an owned crate inside its legal window, when the player focuses and opens it, then the prompt/outline is not red, no `OnTheftCommitted` is raised, and taken items are not in the stolen ledger.
- Given all EditMode tests, when run, then they pass.

## Design Notes

Window rule: `open = (while.Length + until.Length > 0) && no null slot && all(while, get) && none(until, get)`. Then `IsIllegalInteraction = hasOwner && !ownerKilled && !legalWindow && !(isDoor && (doorOpen || latchUsable))`. Computed facts (QuestFact) are evaluated at each `IsIllegal` read, so focus legality flips in place when the quest starts or ends.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode (`OwnershipTests`, `ContainerOpenFactTests`, `QuestReferenceIndexTests`, `ContainerTakeFactTests`) -- expected: all pass
- `read_console` after compile -- expected: no errors

## Suggested Review Order

**Legal window on Ownership**

- Pure rule: both lists empty or an empty slot keep the window closed.
  [`Ownership.cs:92`](../../Assets/_Game/Scripts/World/Ownership.cs#L92)

- The window joins the existing exemptions and never makes anything illegal.
  [`Ownership.cs:84`](../../Assets/_Game/Scripts/World/Ownership.cs#L84)

- Read each time `IsIllegal` is checked, with an early return and a cached delegate (nothing allocated during focus scans).
  [`Ownership.cs:62`](../../Assets/_Game/Scripts/World/Ownership.cs#L62)

**Container open signal**

- Notified only after the lock gate passes and the window is open.
  [`ContainerSystem.cs:96`](../../Assets/_Game/Scripts/World/ContainerSystem.cs#L96)

- C# event within the same system (like `Lockable.LockChanged`), so no new event asset.
  [`ContainerInteractable.cs:60`](../../Assets/_Game/Scripts/World/ContainerInteractable.cs#L60)

- Sets the fact once and logs a warning when there is no `WorldStateManager`.
  [`ContainerOpenFact.cs:40`](../../Assets/_Game/Scripts/World/ContainerOpenFact.cs#L40)

**Quest Explorer indexing**

- Loaded-scene setter scan.
  [`QuestIndexCollector.cs:59`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L59)

- Closed-scene script GUID → setter map.
  [`QuestIndexCollector.cs:229`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L229)

- New source added at the end of the enum, plus the `[Open]` tag.
  [`QuestIndexTypes.cs:43`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs#L43)

**Tests**

- Legal-window matrix.
  [`OwnershipTests.cs:90`](../../Assets/Tests/EditMode/OwnershipTests.cs#L90)

- A failed lockpick through `ContainerSystem` leaves the fact false.
  [`ContainerOpenFactTests.cs:80`](../../Assets/Tests/EditMode/ContainerOpenFactTests.cs#L80)

- Index setter test.
  [`QuestReferenceIndexTests.cs:95`](../../Assets/Tests/EditMode/QuestReferenceIndexTests.cs#L95)
