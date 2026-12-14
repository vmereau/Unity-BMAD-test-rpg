---
title: 'Map tab: drop the "Maps I carry" heading'
type: 'chore'
created: '2026-12-14'
status: 'done'
baseline_commit: 'e8516eb6595c2c3dc997dbf9f3fd9f3d038927fe'
context: ['{project-root}/Assets/_Game/Scripts/UI/Map/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In the Map tab, the "MAPS I CARRY" heading above the list of owned maps is redundant (the tab is MAP and
the rows are maps) (playtest `docs/Playtest/2026-12-14/009-remove-maps-i-carry-header.md`).

**Approach:** Stop painting the heading: the column starts straight with the map rows. Remove the
`MapScreenModel.Heading` constant and its mentions.

## Boundaries & Constraints

**Always:** Rows, pick, Home / M hints and the gated-tab behaviour unchanged. The first row takes the heading's place
at the top of the list.

**Ask First:** Any other change to the Map column.

**Never:** Changing `HubListPool` for other screens (Glossary / Stats still use headings).

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Map/MapScreenUI.cs` -- `_pool.Heading(MapScreenModel.Heading)` (~L120), `_headingPrefab` (L29), class summary
- `Assets/_Game/Scripts/UI/Map/MapScreenModel.cs` -- `Heading` constant (L14)
- `Assets/_Game/Editor/UI/MapSlateLayoutBuilder.cs` -- comments mention MAPS I CARRY (L14, L142); wires `_headingPrefab`
- `Assets/_Game/ScriptableObjects/Items/MapItemSO.cs` -- summary mentions the heading (L6)
- `Assets/_Game/Scripts/UI/Map/CLAUDE.md` -- `MapScreenUI` row

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Map/MapScreenUI.cs` -- remove the `Heading` call; drop `_headingPrefab` only if `HubListPool` accepts none (else keep it, unused heading path) -- no heading painted
- [x] `Assets/_Game/Scripts/UI/Map/MapScreenModel.cs` -- remove `Heading`; grep `Assets/Tests/` and `Editor/` for it and fix
- [x] `MapSlateLayoutBuilder.cs`, `MapItemSO.cs`, `Scripts/UI/Map/CLAUDE.md` -- update the wording

**Acceptance Criteria:**
- Given a map carried, when the Map tab opens, then the column shows the map rows with no heading above them.
- Given the project compiles, when EditMode tests run, then all pass.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- `UILayoutCapture` Map preview: first row at the top of the list.

## Suggested Review Order

**No heading in the column**

- Entry point: the pool gets no heading prefab and `Paint` only fills rows.
  [`MapScreenUI.cs:115`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L115)

- `_headingPrefab` dropped: `HubListPool` accepts a null heading prefab.
  [`MapScreenUI.cs:27`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L27)

- The `Heading` constant is gone; nothing else read it.
  [`MapScreenModel.cs:12`](../../Assets/_Game/Scripts/UI/Map/MapScreenModel.cs#L12)

**Builder and prefab**

- The builder no longer requires or wires the Glossary heading prefab.
  [`MapSlateLayoutBuilder.cs:117`](../../Assets/_Game/Editor/UI/MapSlateLayoutBuilder.cs#L117)

- Stale serialized `_headingPrefab` line removed from the prefab.
  [`MapUI.prefab:2386`](../../Assets/_Game/Prefabs/UI/Map/MapUI.prefab#L2386)

**Wording**

- Item summary, folder docs and UI metrics no longer mention the heading.
  [`MapItemSO.cs:6`](../../Assets/_Game/ScriptableObjects/Items/MapItemSO.cs#L6)
  [`CLAUDE.md:14`](../../Assets/_Game/Scripts/UI/Map/CLAUDE.md#L14)
  [`UI_METRICS.md:35`](../../Assets/_Game/Art/UI/UI_METRICS.md#L35)
