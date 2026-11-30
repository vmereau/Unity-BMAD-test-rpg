---
title: 'ContainerPutFact and a legal window on RestrictedArea (GangNightRun P1 + P2)'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: 'b990fa93'
context:
  - '{project-root}/docs/World/Quests/GangNightRun.md'
  - '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md'
  - '{project-root}/Assets/_Game/Editor/QuestExplorer/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/Facts/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Quest `GangNightRun` has the player stow three bundles in a crate at night and walk Brann's basement
without being a trespasser. No component sets a fact when the player *puts* goods into a container, and a
`RestrictedArea` can't be made legal for the player by quest progress the way `Ownership` can.

**Approach:** A `ContainerPutFact` component (the reverse of `ContainerTakeFact`), fed by a new "item put into a
container" event raised by `ContainerUI`, and an optional legal window on `RestrictedArea` reusing `Ownership`'s rule.
Both show in the Quest Explorer like their models. Code only: no scene or quest data in this pass.

## Boundaries & Constraints

**Always:**
- `ContainerPutFact` (`Game.World`, needs a sibling `InventorySystem`): `_onItemPut` event, `_fact` (`WorldFact`),
  `_items` (item + count list), optional `_requiredFact` (any `Fact`). On a put **into its own inventory**, it sets
  `_fact` once when: not set yet, the required fact (if any) is true at that moment, and the inventory holds at least
  each listed count. Missing event / fact / items → error log + disabled; a Missing required-fact asset blocks (as
  `ContainerOpenFact`). Pure static rule methods for the decision.
- New `ContainerItemPutData { InventorySystem targetInventory; ItemSO item; int count; }` (`Scripts/Core/`),
  `GameEventSO_ContainerItemPut` in **its own file** (`ScriptableObjects/Events/`), asset
  `Data/Events/OnContainerItemPut.asset`. `ContainerUI.PutItems` raises it once per successful call (count = units put);
  wired on `Prefabs/UI/Container/ContainerUI.prefab`. Nothing else raises it (no seizure, restore or NPC moves).
- `RestrictedArea`: `_legalWhile` / `_legalUntil` (`Fact[]`, same semantics and tooltips as `Ownership`, empty-slot
  warning). While the window is open the area is not restricted for the player (`IsRestrictedNow` false); the rule is
  `Ownership.IsLegalWindowOpen`, plus a pure `RestrictedAreaRules` combinator for hours × window. Both lists empty =
  behaviour unchanged.
- Quest Explorer: `ContainerPutFact._fact` is a scene setter (new `FactLinkSource.ContainerPut`, tag `[Put]`), loaded
  and closed scenes; `RestrictedArea._legalWhile` / `_legalUntil` are scene readers (new `AreaLegalWhile` /
  `AreaLegalUntil`, tags `[Area legal]` / `[Area legal until]`), loaded and closed scenes; `AreaLegalUntil` is a closer
  in the validator's gate list, as `OwnershipUntil`.
- Docs: `Data/Facts/CLAUDE.md` setter row, `Scripts/World/INTERACTION.md` (put fact, area legal window),
  `Editor/QuestExplorer/CLAUDE.md` source list.

**Ask First:** changing `ContainerTakeFact`, `Ownership` or the trespass flow in `EntityBrain`; raising the put event
from anywhere but `ContainerUI`.

**Never:** scene objects, items or quest assets (second pass); a take-side change; letting quest items into containers.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| All in, window open | 3 bundles listed ×3, player puts the 3rd at 23:00, required = night 21–02 | Fact set once | N/A |
| Partial | 2 of 3 put | Not set | N/A |
| Outside window | 3 put at 10:00 | Not set; a later put at night (take one out, put back) sets it | N/A |
| Other container | Put into another inventory | Ignored | N/A |
| Already set | Any later put | No change | N/A |
| Area window open | `RA` legal while fact A true, until B false; player inside at restricted hour | Not trespassing; owners don't react | N/A |
| Area window closes | B turns true | Restricted again (next perception check) | N/A |
| Empty slot | A null entry in either list | Window stays closed + warning | Warn log |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/ContainerTakeFact.cs` -- model for the put fact (event + allowlist)
- `Assets/_Game/Scripts/World/ContainerOpenFact.cs` -- model for `_requiredFact` (pull, Missing blocks)
- `Assets/_Game/Scripts/Core/ContainerItemTakenData.cs`, `ScriptableObjects/Events/GameEventSO_ContainerItemTaken.cs` -- event pattern
- `Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs:245` -- `PutItems`, the only put path; raises the new event
- `Assets/_Game/Scripts/World/Ownership.cs` -- `IsLegalWindowOpen`, the legal-window rule to reuse
- `Assets/_Game/Scripts/World/RestrictedArea.cs`, `RestrictedAreaRules.cs` -- `IsRestrictedNow`, pure rules
- `Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs`, `QuestIndexCollector.cs`, `QuestDetailView.cs` (tags), `QuestValidator.cs` (`Gates`) -- index plumbing

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Core/ContainerItemPutData.cs`, `Assets/_Game/ScriptableObjects/Events/GameEventSO_ContainerItemPut.cs`, `Assets/_Game/Data/Events/OnContainerItemPut.asset` -- event type and channel
- [x] `Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs` + `Prefabs/UI/Container/ContainerUI.prefab` -- raise after a successful put; wire the asset
- [x] `Assets/_Game/Scripts/World/ContainerPutFact.cs` -- component + pure rules
- [x] `Assets/_Game/Scripts/World/RestrictedArea.cs`, `RestrictedAreaRules.cs` -- legal window
- [x] `Assets/_Game/Editor/QuestExplorer/*` -- new sources, collection (loaded + closed scenes), tags, validator closer
- [x] `Assets/Tests/EditMode/ContainerPutFactTests.cs`, `RestrictedAreaRulesTests.cs`, `QuestReferenceIndexTests.cs` -- matrix rows as pure-rule tests; index maps the new sources
- [x] `Data/Facts/CLAUDE.md`, `Scripts/World/INTERACTION.md`, `Editor/QuestExplorer/CLAUDE.md` -- docs

**Acceptance Criteria:**
- Given the project compiles, when EditMode tests run, then all pass including the new ones.
- Given a scene `ContainerPutFact` or `RestrictedArea` with facts, when `quest_report <fact>` runs, then the put setter / area readers are listed with their tags, loaded or closed scene.
- Given an existing `RestrictedArea` with empty lists, then its behaviour is unchanged.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass
- `quest_report audit` -- expected: no new issues

## Suggested Review Order

**Put fact**

- Entry point: a put of a listed good into this crate, gated by the required fact, sets the fact once.
  [`ContainerPutFact.cs:57`](../../Assets/_Game/Scripts/World/ContainerPutFact.cs#L57)

- Only listed goods count (review fix: any put used to trigger the check).
  [`ContainerPutFact.cs:87`](../../Assets/_Game/Scripts/World/ContainerPutFact.cs#L87)

- The single raise site, before the repaint so fact reactions show at once.
  [`ContainerUI.cs:268`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L268)

**Area legal window**

- Hours × legal window, facts read only inside the hours.
  [`RestrictedArea.cs:68`](../../Assets/_Game/Scripts/World/RestrictedArea.cs#L68)

- Containment before restriction, so facts are read only for a point inside.
  [`RestrictedArea.cs:186`](../../Assets/_Game/Scripts/World/RestrictedArea.cs#L186)

**Quest Explorer**

- Closed-scene scan shares the Ownership branch for RestrictedArea blocks.
  [`QuestIndexCollector.cs:322`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L322)

- `AreaLegalUntil` is a closer for V21 / V22.
  [`QuestValidator.cs:335`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L335)

**Tests**

- Put fact end to end (unlisted item, gate, once).
  [`ContainerPutFactTests.cs:173`](../../Assets/Tests/EditMode/ContainerPutFactTests.cs#L173)

- Area window with a real WorldStateManager.
  [`RestrictedAreaLegalWindowTests.cs:61`](../../Assets/Tests/EditMode/RestrictedAreaLegalWindowTests.cs#L61)
