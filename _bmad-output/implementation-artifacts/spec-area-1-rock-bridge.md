---
title: 'Area 1 rock bridge and ledge: concept pack, then the hidden way to the ruins'
type: 'feature'
created: '2026-12-31'
status: 'done'
baseline_commit: '323e006d'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-mountain-pass.md'
  - '{project-root}/Assets/_Game/Prefabs/World/MountainPass/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Pass/PASS_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/Story/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/tripo-studio.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The ruins of the mountain pass are reached by an ancient broken bridge, a gallery inside it and a ledge path. The user wants a more immersive way: a natural rock bridge with a hidden start, then a storm-cracked ledge where Theo falls.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and the user judges them. Then the build, from kit rocks and script-built Blender models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-31, world x, z; positions read from the user's circles, good to about 4 m):
  - **Hidden way in:** off the road at (−708, 167) to the rim at (−709, 139), a cleft 2–2.5 m wide between tall rocks, about 28 m long, 5 m down. Only the start is hidden: the arch stays visible from the night camp.
  - **Rock arch:** (−709, 139) → (−709, 79), about 60 m, 2.5–4 m wide, uneven, no parapet, y 57 → 60, about 34 m over the fallen rock.
  - **Broken ledge:** (−709, 79) → the ruins' shelf at about (−683, 76), about 25 m, bending out over the drop (z 82–84) so that a fall is deadly.
  - **Loose rock:** about (−696, 84), cracked, slightly tilted. Theo jumps on it and it falls with him; it falls under the player too. It leaves one gap of about 4 m, then two of 2–2.5 m, jumpable **both ways** before and after the fall.
  - **Theo** hits the slope and slides to the gorge bed near (−682, 104, y −5), where his body and letter are reached from the valley.
- **The arch and the ledge are the only way in and out of the ruins** (user, 2026-12-31). This replaces "three approaches" and "two ways in" of the pass spec, and principles 6 and 7 of the spatial doc for this place.
- Removed: the old bridge, its gallery, slabs, fallen block, camp-end path and lantern; the ledge path from the stone bridge, which becomes steep cliff. The stone bridge, its gate and the ruins stay.
- A fall anywhere from the arch or the ledge is over 21 m, onto rock.
- No light on the route. Sightline S27 (camp → ruins) stays clear.
- Theo's and Hartmann's lines, their NPC docs and `docs/World/Story/introduction.md` are updated to match (allowed by the user 2026-12-31).
- Ground as data in `pass.json`, dressing in `pass-dressing.json`; sizes and first poses only in the pass's Blender script; built as pieces the user can move by hand.
- Two pauses: after the concept pack; after the first build is captured by day and at night in Play. Rebake with `StartBakingSurfaces` (check for a `... 1.asset`), save the scene.

**Ask First:** any image or 3D model generation (cost and plan first); any commit, including the one that must save the present pass before the build; the start of phase 2; more than 35,000 new triangles; ground changes other than the way in and the removed path; moving the night camp, the road or the ruins.

**Never:** invisible walls or colliders; the ruins' design (the user's); new loot, NPCs, quests or routines; voice recordings; `generate_image` / OpenRouter; `Camera.Render` in edit mode on the planted terrain.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Theo leads the player | Offer accepted | He walks the arch, jumps on the loose rock, falls and slides to the bed; the rock is gone | N/A |
| Theo goes alone | Offer refused or ignored | By the roll call the rock is gone and his body lies on the bed | N/A |
| Player jumps first | Rock still there | It gives way under them as under Theo | N/A |
| After the fall | Rock gone, running jumps | Ruins reached and left again; a missed jump kills a 40 HP player | N/A |
| Game loaded after the fall | Fact set | Rock gone, body in place | N/A |
| Other ways in | Player's body searched from every place they reach | None: not the old path, the cliffs or the dressing | The check fails and names the way |
| Prefab or place command rerun | Same inputs, or a rock moved by hand | Same poses, no duplicates; the hand pose is kept | One error naming a missing input, nothing changed |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Pass/models/Source~/build_mountain_pass.py` -- `OLD`, `old_bridge()`, `slab()`, `gallery()`, `approach()` (its low wall by the ledge), `ways()`: the only source of sizes
- `.../Source~/check_mountain_pass.py` -- walks, gap, gallery and gate tests to replace; `view_mountain_pass.py` -- views
- `docs/World/Areas/area-001/pass.json` -- ways `pass-ledge`, `pass-old-bridge-end`; marks `pass-old-bridge`, `pass-fallen-worker`; copies in `layout.json`; `spatial.json` L16, S27
- `Tools/World/pass_plan.py` -- line 301 needs the mark `pass-old-bridge`
- `Assets/_Game/Editor/World/MountainPassBuilder.cs`, `PassDresser.cs` -- prefab, dressing
- `Assets/_Game/Editor/World/PassOpeningPlacer.cs` -- Theo's way, slab trigger, his spot, lanterns (hard-coded points)
- `Assets/_Game/Scripts/World/Story/PassOpening.cs`, `BreakingSlab.cs` -- the fall is straight down today
- `Assets/_Game/Editor/NPCs/PassCast.cs` -- lines naming the old bridge; none is recorded
- `Assets/Tests/EditMode/PassOpeningRulesTests.cs`

## Tasks & Acceptance

**Execution, phase 1 (concept pack):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Rock bridge/refs/` -- seven captures R1–R7 (1920 × 1080) with massing shapes made in Play, nothing saved -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Pass/ROCK_BRIDGE_CONCEPTS.md` -- place, questions, how to generate, colour table, template, views, build brief, empty verdict log
- [x] `PASS_CONCEPTS.md`, `Art/Environment/CLAUDE.md` -- pointers to the doc
- [x] **Pause:** artworks and the user's verdicts, build plan and list of pieces

**Execution, phase 2 (build, after the user's go-ahead and the backup commit):**
- [x] `pass.json`, `layout.json`, `spatial.json`, `pass_plan.py` -- the way in, the removed path, the new marks -- ground
- [x] `build_mountain_pass.py`, `check_mountain_pass.py`, `view_mountain_pass.py` -- arch, ledge, loose rock; old bridge out; jumps checked both ways
- [x] `MountainPassBuilder.cs`, `pass-dressing.json` -- prefab, rocks of the cleft, moved edge stones
- [x] `PassOpening.cs`, `PassOpeningRules.cs`, `PassOpeningPlacer.cs` + tests -- fall along the slope, new points and trigger
- [x] `PassCast.cs`, Theo's and Hartmann's `CLAUDE.md`, `introduction.md` -- texts
- [x] Scene run in the documented order, rebake, tests, captures by day and night, **pause**, play test
- [x] Docs: prefab `CLAUDE.md`, `Scripts/World/Story/CLAUDE.md`, concepts doc *As built*, spatial doc, pass spec's log

**Acceptance Criteria:**
- Given the road from the passage to the camp, when the player walks it, then the way in is not seen as a path but can be found on foot, and the arch is seen from the camp.
- Given the real player body, when every way to the ruins is searched, then only the arch and ledge lead there, both ways, before and after the fall.
- Given the EditMode tests and `check_mountain_pass.py`, when run, then all pass and the console has no new errors.

## Spec Change Log

- 2026-12-31: the user approved the plan in conversation before the spec was written, with the captures and prompts to follow in the same go; phase 1 starts without a second approval. The working tree held the uncommitted pass at the start: phase 1 only adds files.
- 2026-12-31, phase 1: captures and prompts made; R4 is seen from over the gorge (from the ruins' end the second stone hides the wide gap). The ledge ends at x −683, not −690.
- 2026-12-31, open: `spec-area-1-pass-night-camp` (another session, same day) works in x −712..−612, z 144..236, which overlaps the way in (x −715..−700, z 139..168): settle that ground before either is built. Its concepts doc already treats the old bridge as removed; its frozen text still says the camp end, the hidden stair and `FallenBlock` stay.
- 2026-12-31, artworks: R1 generated by Claude in Tripo Studio, one retry, 40 credits; the template and R1's paragraph were corrected between the two (no facets, one loose rock, no rows of stones). User's verdict awaited.
- 2026-12-31, ledge redone (user's choice after R1): rebuilt in the captures from kit cliff rocks, R1 and R3–R7 captured again, prompts corrected, new R1 for 20 credits (60 in all). Open for the build: the capture's rocks cost 97,000 triangles against 35,000 agreed, its gaps are wider than planned, and a shoulder 9–12 m under the small gaps would catch a fall (concepts doc, build brief).
- 2026-12-31, R1 kept by the user, who asked for R2 to R7 once each (120 credits, no retries).
- 2026-12-31, overlap settled (the user's decision, relayed by the night camp session): the arch is built first, the camp after it. The old bridge's camp end, hidden stair and `FallenBlock` go with this spec; the night camp changes no ground west of x −700; its lookout stays at (−694.5, 180.5) with a tall rock on its west side hiding the start of the way in. Tell that session when this spec is `done`.
- 2026-12-31, artworks: R2 to R7 generated once each, 120 credits (180 in all); the loose rock's marker colour taken out of R1 and the captures first. R7 invents a path along the cliff to the ruins: never built. Readings and proposed answers in the concepts doc; user's verdict awaited.
- 2026-12-31, the user kept R2 to R7 with Claude's notes. Build plan written in the concepts doc (*Build plan*): way in as raised terrain, ledge 1.5 m further out so that every missed jump is deadly, two hollows beside the way in to close, two new materials, about 33,000 triangles. The pass itself is already saved in `ed61bf38`. Waits for the user's go-ahead.
- 2026-12-31, build: the user said yes to the plan and to a commit of the concept files (`94c8389d`). First build made and captured. Differences from the plan and the artworks in the concepts doc, *As built*. The rock behind the ledge was made three times: a mound, then a spur of the cliff, both looked like buildings from the camp; now a low ragged rib. Checked: every walk, jump and fall with the player's body, in Play Theo's walk and fall, the player's jumps both ways and a missed one. Waits for the user's verdict.
- 2026-12-31, the user's verdict: improve the look, then commit. Rib remade as broken slabs; pass rock materials paler; the way in's black kit rocks (`SM_Rock_06` has a black colour texture) replaced; lighter daytime shade near the arch, ledge and way in: `HazeArea._sky`, read by `DayNightController` (new, a lighting change limited to `Haze_Ledge`; it also reaches the west edge of the night camp). Rebaked, then checked again: the four model checks, Theo's walk and fall, six jumps both ways and a deadly miss in Play. Files not named in a task line: `HazeArea.cs`, `DayNightController.cs`, `Area1PassWater.cs`, `pass_rocks.py`, `BreakingSlab.cs`, `PassOpeningSO.cs`, `PassDresser.cs`, `Pass/Materials/`.
- 2026-12-31, review (one independent reader): the loose rock is no longer solid while it falls (riding it down could be survived; now 45 to 60 damage from six places on it); Theo's landing point and the trigger follow a rock moved by hand; he skips his two lines about the rock when the player broke it first; two stale texts. Kept as it is: a rock broken by the player before Theo's fall is whole again after a load; the lighter shade reaches the road at the way in and the sergeant's side of the night camp.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every sightline clear
- `python Tools/World/pass_plan.py` -- expected: no failed check
- `blender -b --factory-startup -P .../Source~/check_mountain_pass.py` -- expected: PASS
