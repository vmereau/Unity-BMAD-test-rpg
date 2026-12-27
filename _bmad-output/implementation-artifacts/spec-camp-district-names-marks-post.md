---
title: 'Camp districts, step 1: names, tally marks and the signpost'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '59d022a8'
context:
  - '{project-root}/docs/World/Areas/area-001/camp-districts.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The camp's worker huts all look alike and nothing in the world says where one part ends and the next begins. The player hears "the Wretches' Corner" with no way to learn where it is, and the glossary uses a working name ("the Player's Zone").

**Approach:** Give five districts one name each, a limewash mark at their ways in, a signpost on the square with the same marks, a glossary place each, and one answer from Hobb that explains the marks.

## Boundaries & Constraints

**Always:**
- Names: Kettle Yard, Wretches' Corner, The Warren, East Court, Pitside. "Player's Zone" and "Mafia Zone" never reach the player.
- Marks as in `docs/World/Areas/area-001/camp-district-marks.png`: kettle, crossed-out stroke, ladder, cartwheel, a scraped-off patch for Pitside; cup and fish on the signpost only. A kettle replaces the first plan's ring, which looked like the wheel.
- A large mark (about 0.8 m) at each way in, facing whoever arrives. No mark on every hut (changed by the user, 2026-12-27).
- Looking at a mark at a way in, or at a board of the signpost, shows its name above it, like an entity name but smaller (added by the user, 2026-12-27).
- Pale limewash, lit like the wall, no glow, no written word on the sign itself. Must read in greyscale at 15 m by day.
- The signpost (3.6 m) stands at the stage's north-east corner, inside the strip the NavMesh already leaves out. Each board points the real way. Solid, visible collider.
- Marks and post are placed by one repeatable tool from a data file, under one scene root of their own.
- Text rules: plain, 300 characters at most, Hobb's nodes ticked Voiced (they play as subtitles).

**Ask First:** moving any existing object; a NavMesh rebake; any text not listed below; recording a line.

**Never:** new or moved huts, new wall materials, landmarks or trade signs (steps 2 and 3); the camp map (step 4); quest texts (their own pass); URP decals; the tents outside the gate; AI image or model generation.

**Texts to approve**

| Where | Text |
|---|---|
| Glossary, Kettle Yard | Where I sleep. A ring of huts round one fire, north of the square, right beside the long ramp up to the warehouse. The Company painted a kettle at the ways in. |
| Glossary, Wretches' Corner | Just inside the arrival gate, under the rock. The Company puts the men here who can't work any more. Their mark is a stroke, crossed out. |
| Glossary, The Warren | Huts on stilts behind the canteen, stacked against the west wall and joined by plank bridges. Their mark is a ladder. |
| Glossary, East Court | Huts round a fire, east of the square, through a gap in the log wall. Their mark is a cartwheel. |
| Glossary, Pitside | The gang's end of the camp, between the East Court and the fight pit. The Company painted its mark here too, and somebody scraped it off. |
| Glossary, My hut | A worker hut in Kettle Yard, next to Hobb's. Four walls and a bed, and the Company says I owe it for both. |
| Player to Hobb | How do I find my way around the camp? |
| Hobb 1 | Look for the paint. The Company counts us by where we sleep, so each part of the camp has its own mark, painted at every way in. Ours is the kettle, because this is Kettle Yard. |
| Hobb 2 | The wheel is the East Court. The ladder is the Warren, behind the canteen. A crossed-out stroke is the Wretches' Corner, where they put the men who can't work any more. |
| Hobb 3 | Past the East Court it's Pitside. The gang scraped the paint off there, so stay out unless you have business with them. If you get lost, go to the square. There's a post by the stage with a board for each way. |

</frozen-after-approval>

## Code Map

- `Tools/World/build_tally_marks.py` -- new: draws the marks (Pillow)
- `Assets/_Game/Art/Environment/Camp/Marks/` -- new: `T_Tally_*.png`, `M_Tally_*.mat`
- `Assets/_Game/Editor/World/CampMarksRules.cs`, `CampMarksPlacer.cs` -- new: data parsing and checks (pure), then `Tools/World/Place Area 1 Camp Marks`
- `docs/World/Areas/area-001/camp-marks.json` -- new: marks (eye, aim, size) and the signpost's boards
- `Assets/_Game/Scripts/World/SignNames.cs`, `InteractionConfigSO.cs` -- new: the name of the mark or board under the crosshair; its range and aim
- `Assets/_Game/Editor/World/CampDecalPlacer.cs` -- pattern: scene root rebuilt from data, NavMesh ignored
- `Assets/_Game/Data/Glossary/Places/`, `GlossaryDataBuilder.cs` -- places, found facts, refresh
- `Assets/_Game/Scenes/StartingTown.unity` -- `CampMarks` root, five `GlossaryPlaces/Found_*` triggers
- `Assets/_Game/Data/NPCs/TentMate/` -- topic `FindYourWay`, `Mem_TentMate_FindYourWay`

## Tasks & Acceptance

**Execution:**
- [x] `Tools/World/build_tally_marks.py`, `Art/Environment/Camp/Marks/` -- draw and import the seven marks, one alpha-tested URP Lit material each
- [x] `CampMarksRules.cs`, `camp-marks.json`, `CampMarksPlacer.cs` -- ray from each eye to the wall, thin mesh draped on the boards it hits; signpost of kit wood with one collider for the post
- [x] `SignNames.cs`, `InteractionConfigSO.cs`, `BarlowCondensed-SemiBold SDF Sign.mat` -- name over the mark or board looked at (added 2026-12-27)
- [x] `Assets/Tests/EditMode/CampMarksTests.cs` -- file valid; every district has marks; one mark per district; boards point within 15° of their target; bad files refused
- [x] `StartingTown.unity` -- run the placer, add the five triggers
- [x] Glossary places, `My hut`, Hobb's topic and memory -- texts above; `Refresh Glossary`
- [x] Docs: `camp-districts.md`, `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, sheets that say "Player's Zone"

**Acceptance Criteria:**
- Given a player walking in by any way into a district, when they reach its edge by day, then one large mark faces them and is not hidden by a wall, tarp or prop.
- Given the player on the square, when they look at the post, then every board points to its place and its mark is the one painted there.
- Given a player who first walks into a district, when the trigger fires, then its place appears in the glossary.
- Given the player looks at a mark or a board within 14 m with nothing between, when it is under the crosshair, then its name shows above it and hides again when they look away.
- Given a second run of the placer, when it ends, then the scene holds the same objects and nothing else changed.
- Given the escort and the camp's routines, when they pass the square, then their paths are unchanged.

## Verification

**Commands:**
- MCP `run_tests` EditMode -- expected: all pass
- MCP `quest_report` -- expected: no new issue

**Manual checks:**
- Captures of every way in and of the post, in colour and greyscale, by day and by night
- One Play session: talk to Hobb, walk through the five districts, open the glossary

## Suggested Review Order

**What the player sees**

- Picks the sign under the crosshair; skips hidden ones, nearest wins.
  [`SignNames.cs:81`](../../Assets/_Game/Scripts/World/SignNames.cs#L81)

- What hides a name: Default-layer colliders, never the post itself.
  [`SignNames.cs:118`](../../Assets/_Game/Scripts/World/SignNames.cs#L118)

- Same size on screen, kept inside it, drawn over walls and boards.
  [`SignNames.cs:137`](../../Assets/_Game/Scripts/World/SignNames.cs#L137)

**How marks reach the walls**

- One run: checks first, new root, then the old one goes.
  [`CampMarksPlacer.cs:64`](../../Assets/_Game/Editor/World/CampMarksPlacer.cs#L64)

- Drapes paint on drawn boards; refuses hidden or gappy spots.
  [`CampMarksPlacer.cs:196`](../../Assets/_Game/Editor/World/CampMarksPlacer.cs#L196)

- Pole, boards, their marks and their names.
  [`CampMarksPlacer.cs:280`](../../Assets/_Game/Editor/World/CampMarksPlacer.cs#L280)

- The data: move a mark or a board here.
  [`camp-marks.json:11`](../../docs/World/Areas/area-001/camp-marks.json#L11)

**Peripherals**

- Range and aim of the names.
  [`InteractionConfigSO.cs:17`](../../Assets/_Game/ScriptableObjects/Config/InteractionConfigSO.cs#L17)

- Boards point the real way; hidden signs give way.
  [`CampMarksTests.cs:38`](../../Assets/Tests/EditMode/CampMarksTests.cs#L38)
