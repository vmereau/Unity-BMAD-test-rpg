---
title: 'Faction 6 — faction screen and stats line'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: '94e05293346f216aaa96789481972d289e6cf76d'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The player can't see any faction state. Standing, rank and Shunned (stories 1–5) change play, but no screen shows them, and the stats screen has no rank line.

**Approach:**
- A new **Factions** tab (`IScreenPanel`, key **O**, last in the tab bar) with a faction list on the left and a details pane on the right, like the quest log. Every card is built from a pure view-model that reads only `PlayerFactionState` and the catalog.
- One rank-title line per membership on `CharacterStatsUI`. Clicking a line opens the tab on that faction.
- Story 6 of `spec-player-faction-system` (CAP-9, CAP-10).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. No new state and no save field: read `PlayerFactionState` / `FactionSO` / the catalog live.
- **Cards** in catalog order. **Undiscovered** (`!IsDiscovered`): the row shows "? ? ?" with an empty emblem well. Its details say only "You know nothing of this faction yet."
- **Discovered** cards show:
  - the `factionName`, and the `Emblem` in a `SlotWell` frame (empty when null);
  - the effective standing named `Hostile` / `Neutral` / `Friendly` / `Shunned` / `Member` / `Former member`;
  - the unlocked lore entries (`IsLoreUnlocked`), each as title + text.
- **Member:** "Member — {current rank title}" and "Ranks held: {titles}" (`RanksHeld`, oldest first). A membership with no rank (a faction without ranks) shows "Member" only. A **Former member** card shows no rank.
- A **Shunned** card shows a block per cause; when both apply, the earned block comes first:
  - **Earned:** the cause line is "Murder witnessed." when the unpaid count is above 0, else "You have been cast out."; the fix line is "Pay the fine ({GetFine}g) to {AuthorityNpc.entityName}.", or "No one will take your fine." when there's no authority.
  - **Derived:** one block per held membership A that this faction shuns now: "They shun members of {A}." / "Leaving {A} lifts it."
- **Hostile:** the standing only, no cause line.
- **Never shown:** any NPC's membership, pair relations other than the derived cause above, rank titles not held, promotion conditions, any number but the fine.
- **Refresh:** on `OnPlayerFactionChanged`, on `OnFactChanged` (the channel `QuestLogUI` uses: reveal / lore / relation facts), on `OnLoadFinished` and on open. Refreshes are coalesced in `LateUpdate`, and the selection is kept.
- **Stats line:** "{factionName} — {rank title}" per membership in catalog order, hidden when there is none.
- **Tabs:** `ScreenTab.Factions = 4`, appended, so both `UIScreenManager` arrays keep their order. A new `FactionsToggle` (O) goes in both input files. The 5 tab buttons are 200 × 100.
- UI style: plain tinted `Image`s like the quest log, colours from `ART_DIRECTION.md`, no new sprites.
- Play check: only in-memory clones swapped in at runtime. No asset or `Core.unity` is saved.

**Ask First:** Any change to `PlayerFactionState`, `ShunnedRules` or `MurderRules` beyond adding a read-only helper. Any new sprite or any edit to faction data assets.

**Never:**
- Company / gang data: emblem, lore, ranks or `knownFromStart` (stories 7, 8).
- The deferred `[Trade]` tag / teach-node hints and the dimmed second fine choice (they stay deferred).
- The ranks once held by a Former member.
- A menu that changes membership.

## I/O & Edge-Case Matrix

| Scenario | State | Expected card / line |
|---|---|---|
| Undiscovered | Not known, reveal fact false | Row "? ? ?", no name, emblem or standing; details: the "know nothing" line |
| Revealed | Reveal fact turns true while the tab is open | Card becomes the named card on the next frame |
| Lore | 3 entries, one fact false | 2 entries shown |
| Member | Rank chain r1 → r2, holding r2 | "Member — {r2}", "Ranks held: {r1}, {r2}"; any rank r3 after r2 is never shown |
| Former | Left the faction | "Former member", no rank |
| Murder shun | Earned, 2 unpaid, fine 50 + 25, authority Voss | "Shunned" / "Murder witnessed." / "Pay the fine (75g) to Voss." |
| No authority | Earned, `AuthorityNpc` null | "… No one will take your fine." |
| Derived | Member of A; B shuns A's members | B: "They shun members of A." / "Leaving A lifts it." |
| Both | B earned- and derived-Shunned | Earned block, then derived block |
| Hostile | Base Hostile, member of a shunned faction | "Hostile", no cause line |
| Stats line | Member of A (r2) and A's sub-faction S (s1) | "A — {r2}", "S — {s1}"; unaligned → no line |
| Click | Click the "S — …" line | Factions tab opens with S selected |
| Load | F9 into a different faction state, tab open | The tab shows the loaded state |
| No state | No `WorldStateManager` or no catalog | An empty list and no stats line, with one warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs` -- `IsDiscovered`, `IsLoreUnlocked`, `GetEffective`, `IsEarnedShunned`, `GetUnpaidMurders`, `GetFine`, `Memberships`, `GetRankId`; `Catalog`
- `Assets/_Game/ScriptableObjects/Factions/FactionSO.cs`, `FactionCatalogSO.cs` (`Shuns(shunner, memberOf, read)`) -- the derived cause needs the fact reader, which `PlayerFactionState` holds privately
- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `ScreenTab`, toggles, `OpenTab`
- `Assets/_Game/Scripts/UI/Screens/CharacterStatsUI.cs` -- the stats screen
- `Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs`, `QuestListPanelUI.cs` -- list / selection / coalesced refresh pattern
- `Assets/_Game/InputSystem_Actions.inputactions` + `.cs` -- dual-file contract (`Assets/_Game/CLAUDE.md`)
- `Assets/_Game/Prefabs/UI/UICanvas.prefab`, `TabBar.prefab` -- panel roots, tab buttons

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Factions/PlayerFactionState.cs` -- add a read-only `ShunnersOf(FactionSO b)`: the held memberships that b shuns now (the same live read as `IsDerivedShunned`). Needed for the derived cause.
- [x] `Scripts/UI/Factions/FactionScreenModel.cs` (pure, `Game.UI`) -- `FactionCardModel` (undiscovered flag, name, emblem, standing label, rank lines, shunned blocks, lore list); `Build(state)` → cards; `StandingLabel`, `StatsLines(state)`.
- [x] `Scripts/UI/Factions/FactionScreenUI.cs` (`IScreenPanel`) + `FactionRowUI.cs` -- list rows, details pane, selection, `Select(FactionSO)`, coalesced refresh on the three channels; the cursor follows the contract.
- [x] `Prefabs/UI/Factions/FactionRow.prefab`; `UICanvas.prefab` -- a `FactionScreenUI` panel under `Menus` (inactive) at the quest-log rects (list 96,140 480×800; info 672,140 1152×800), with the emblem well 88 and the lore in a scroll view. Both arrays get entry 4. `TabBar.prefab` -- `TabButton_Factions`, 5 buttons of 200×100.
- [x] `UIScreenManager.cs` + input files -- `ScreenTab.Factions`, `FactionsToggle` (O) handler, and a public `OpenFactions(FactionSO select)`.
- [x] `CharacterStatsUI.cs` -- `_factionLinesRoot` + a line template (button + TMP) and `_screenManager`. Lines are rebuilt on enable, `OnPlayerFactionChanged` and `OnLoadFinished`; a click calls `OpenFactions(f)`. The new refs are optional: when missing, warn and hide the lines.
- [x] `Assets/Tests/EditMode/FactionScreenTests.cs` -- every matrix row reachable without a scene, plus the never-show checks: no unheld rank title, no other faction's name except a derived cause, no NPC name except the authority, and no digit except the fine.
- [x] Docs -- `Scripts/UI/Factions/CLAUDE.md` (new); `Scripts/UI/CLAUDE.md` + `Screens/CLAUDE.md` (tab, O key); `Assets/_Game/CLAUDE.md` (action map); `Prefabs/UI/CLAUDE.md`; `Art/UI/UI_METRICS.md` (tab bar, screen catalog); `Scripts/Factions/CLAUDE.md` (`ShunnersOf`, readers); root `CLAUDE.md` index; mark both story-6 deferred items "kept deferred by story 6".

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then `FactionScreenTests` pass, nothing regresses, and the console has no `error CS`.
- Given play mode in Core with a runtime test catalog (known, revealed-by-fact, unknown, member with 2 ranks, murder-Shunned with Voss as authority, derived-Shunned), when O is pressed, then every card matches the matrix, and setting the reveal fact while the tab is open names the card.
- Given a membership, when the stats tab (P) is open, then the rank line shows, and clicking it switches to the Factions tab with that faction selected.
- Given the tab is open, when O or Esc is pressed, then it closes and the cursor locks; I / J / P / K still work.

## Design Notes

The derived cause needs a live relation read, but the fact reader is private to `PlayerFactionState`, hence the one read-only helper `ShunnersOf`. Play-check catalog: clone the assets with `Object.Instantiate`, build a test `FactionCatalogSO.Init(...)`, set `WorldStateManager._factionCatalog` by reflection and clear `_factions`. Then drive the state through its API. Nothing is saved; leave Play mode to discard it.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: `FactionScreenTests`, then the full suite) -- expected: all pass; then reopen Core.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.

**Manual checks:**
- Play-mode screenshots of each card state and the stats line. `git status` shows no faction asset or `Core.unity` hunk from this story.

## Suggested Review Order

**Card model (what the player may see)**

- Entry point: one card per catalog faction; undiscovered cards carry nothing but "? ? ?".
  [`FactionScreenModel.cs:91`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L91)

- Shunned blocks: earned first, then one derived block per shunned held membership.
  [`FactionScreenModel.cs:123`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L123)

- Cause from the murder count, fix from the authority; never an asset name (review fix).
  [`FactionScreenModel.cs:138`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L138)

- Stats lines: current title per membership, name only when the rank is broken or untitled.
  [`FactionScreenModel.cs:153`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L153)

- The only state addition: a read-only list of the derived shunning's causes.
  [`PlayerFactionState.cs:128`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L128)

**Screen and refresh**

- Live read on open; three channels coalesced in LateUpdate; selection kept across refreshes.
  [`FactionScreenUI.cs:95`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenUI.cs#L95)

- Rows reused, extras hidden; one warning when the list isn't wired.
  [`FactionScreenUI.cs:110`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenUI.cs#L110)

- Hover kept when a refresh rebinds the same faction (review fix).
  [`FactionRowUI.cs:53`](../../Assets/_Game/Scripts/UI/Factions/FactionRowUI.cs#L53)

**Tabs, key and stats line**

- Factions appended as tab 4, so both UICanvas arrays keep their order.
  [`UIScreenManager.cs:10`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L10)

- OpenTab now reports refusal; OpenFactions selects only after the tab really opened (review fix).
  [`UIScreenManager.cs:156`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L156)

- Rank lines cloned from a template; a click opens the tab on that faction.
  [`CharacterStatsUI.cs:149`](../../Assets/_Game/Scripts/UI/Screens/CharacterStatsUI.cs#L149)

- O bound in the embedded JSON (what runs), mirrored in the .inputactions asset.
  [`InputSystem_Actions.cs:303`](../../Assets/_Game/InputSystem_Actions.cs#L303)

**Tests**

- Undiscovered card hides name, emblem and standing.
  [`FactionScreenTests.cs:109`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L109)

- Ranks held shown, the next rank never.
  [`FactionScreenTests.cs:155`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L155)

- Derived cause names the membership; leaving lifts it.
  [`FactionScreenTests.cs:230`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L230)

- Never-show sweep: no NPC, relation, future rank or number.
  [`FactionScreenTests.cs:276`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L276)

- Stats lines per membership, sub-faction included.
  [`FactionScreenTests.cs:354`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L354)
