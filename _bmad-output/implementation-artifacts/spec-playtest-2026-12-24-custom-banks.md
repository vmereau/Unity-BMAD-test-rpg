---
title: 'Custom banks for the Wretches Corner, the fight pit and the boss garden'
type: 'feature'
created: '2026-12-25'
status: 'done'
baseline_commit: 'c763fd9b'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/WretchesShelves/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/FightPit/CLAUDE.md'
---

## Intent

**Problem:** Notes 10 and 11 of the 2026-12-24 playtest: the bank under the palisade in the Wretches' Corner, and the rock round the fight pit
and the boss's garden, are heaps of kit rocks stuck together. The rest of the camp has banks modelled to their ground.

**Approach:** Two more banks for `Build Area 1 Palisade Foot`, in `palisade-foot.json`.

| Bank | What it is |
|------|------------|
| `wretches-bank` | Under panels 47 to 59 of `outer-fence-3`. Same rock and earth as the other banks. Leaves the Shelves' rooms, alcoves and burrow open and never bulges over the deck |
| `pit-cliff` | Along a drawn line, from the gang corner round the pit's south and the garden to the outer palisade. Rockier than the others, with quarried faces and pick marks on the pit's side and a raised rim on the garden's |

The tool learned a bank on a drawn line (`path`, `side`), `rim`, `cut`, `lean`, `soil`, `overhang` and `openings`. The Shelves' own rock
(`M_Camp_BankRock`) takes the same shader, so rooms and bank read as one rock.

## Boundaries

- The terrain's heights don't change.
- No invisible wall: the garden is closed to walking by rock one can see, and can still be climbed into by holding jump, as before.
- Rocks removed from `Environment/Rocks`: `WretchesBank` (all 11), most of `NorthShore`, `EastBank/Garden_*` and eight older ones, and
  `FightPit/Rock_04` to `Rock_08`. The shore's rocks and the bank by the broken stretch stay.
- The tool that placed the Shelves' kit rocks no longer does.

## Verification

- Unity EditMode tests: all 4,708 pass.
- Captures of both places from the pit, the garden, the yard, the deck and outside the wall.
- Walk harness: 117 walks at the cliff, walking and not jumping, none got into the garden.
- NavMesh paths to every routine spot, patrol point and piece of the Shelves, before and after: none lost, none longer than 3 m more.
- Play: walks from the yard to the burrow, both decks and the alcoves and back, and to the cliff's foot in the pit, all arrive.
