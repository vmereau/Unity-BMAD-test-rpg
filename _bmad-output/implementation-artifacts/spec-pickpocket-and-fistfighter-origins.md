---
title: 'Two new origins: the Pickpocket and the Pit Fighter'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'cedbf5e7'
context:
  - '{project-root}/docs/World/player-origins.md'
  - '{project-root}/Assets/_Game/Art/UI/Origins/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The origin pick has no start for a thief or a brawler (playtest 2026-12-23, note 15). Decided on 2026-12-23: one origin starts with pickpocketing, one with fistfighting.

**Approach:** Add both to the roster, with small stat bonuses, belongings that fit, and an artwork in the same set as the other three.

## Boundaries & Constraints

**Always:**
- **Pickpocket** — Dexterity +10, `Skill_Beginner_Pickpocket`. Belongings: 3 lockpicks, a silver ring or its nearest existing trade good, 10 gold.
- **Pit Fighter** — Strength +5, Endurance +5, `Skill_Fistfighting_Beginner`. Belongings: food and drink a fighter would carry, 25 gold.
- Bonuses total 10 points, as the Blacksmith's and the Joiner's do. Belongings name real items, no weapon and no equipment (`spec-stolen-belongings-quest`).
- The artwork uses the shared prompt template word for word: only the scene changes. It shows the belongings.
- The Wretch stays last and stays the default.

**Ask First:** Spending more than the credits of two images, two retries included. Resizing the menu window.

**Never:** New stats or skills. Changing the three existing origins' bonuses.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Pick | New Game | Five buttons, none cut off, each with its artwork and details | N/A |
| Begin as Pickpocket | Boot | Stats +10, skill known, no toast, no learning point spent, origin fact set | N/A |
| Begin as Pit Fighter | Boot | Same, with his own | N/A |
| Save, load | Either | Stats, skill and fact kept | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Origins/` -- `Origin_*`, `OriginCatalog`
- `Assets/_Game/Data/Facts/` -- `WorldFact_Origin_*`
- `Assets/_Game/Data/Skills/` -- `Pickpocketing/Skill_Beginner_Pickpocket`, `Combat/Skill_Fistfighting_Beginner`
- `Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs`, `Assets/_Game/Scenes/MainMenu.unity` -- one button per origin
- `Assets/_Game/Art/UI/Origins/` -- artworks 896 × 1200 and their prompt template
- `Assets/Tests/EditMode/PlayerOriginTests.cs`

## Tasks & Acceptance

**Execution:**
- [x] `Data/Facts/WorldFact_Origin_Pickpocket`, `_PitFighter`; `Data/Origins/Origin_Pickpocket`, `Origin_PitFighter`; catalog order Blacksmith, Joiner, Pickpocket, Pit Fighter, Wretch
- [x] `Art/UI/Origins/CLAUDE.md` -- the two scenes, before generating
- [x] `Art/UI/Origins/Origin_Pickpocket.png`, `Origin_PitFighter.png` -- Tripo Studio, base hero as the reference; import as the others
- [x] `MainMenu.unity` -- check the five buttons fit; adjust their row only if they don't
- [x] `PlayerOriginTests.cs` -- catalog: unique ids and facts, bonus totals, an artwork for each
- [x] `docs/World/player-origins.md`, `Data/Facts/CLAUDE.md`, note 15 -- update

**Acceptance Criteria:**
- Given the origin pick, when each origin is selected, then its text fits without clipping and its picture reads as part of the set.

## Spec Change Log

- 2026-12-23, Tripo serves WebP files named `.png`: Unity imports them as nothing. Converted to real PNGs.

## Verification

**Commands:**
- Unity EditMode tests `PlayerOriginTests` -- expected: all pass

**Manual checks (if no CLI):**
- Main menu in Play, a new game with each of the two

## Suggested Review Order

- Pickpocket
  [`Origin_Pickpocket.asset`](../../Assets/_Game/Data/Origins/Origin_Pickpocket.asset)
- Pit Fighter
  [`Origin_PitFighter.asset`](../../Assets/_Game/Data/Origins/Origin_PitFighter.asset)
- Roster checks
  [`PlayerOriginTests.cs`](../../Assets/Tests/EditMode/PlayerOriginTests.cs)
