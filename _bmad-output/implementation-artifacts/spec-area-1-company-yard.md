---
title: 'Area 1 Company yard: concept pack, then the muster ground, tailor and convoy shed'
type: 'feature'
created: '2026-12-29'
status: 'done'
baseline_commit: 'add37046cec542149ccc02fd1e56d5a040527732'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Camp/SQUARE_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/CampSquare/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The ground between the inner gate, the Company store, the Stoneworks and the fort is an empty field that every road crosses. The camp has no tailor, no place where the work gangs are mustered, no well for the workers, and nothing shows that the pass is shut.

**Approach:** Two phases. First one concept pack for the whole yard: captures with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, once the cost is given and agreed) and the user judges them. Then the build in two rounds, from script-built Blender models in movable pieces and light kit props: the muster ground and the tailor, then the convoy shed and the rocks.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-29; world x east, z north):
  - **Muster ground**, x −4.5..11, z −20.5..1: worn earth, the middle empty so a cart can turn. A plain muster board, no marks on it, against the store's north wall at (−7.4, 1.8), west of its porch (user, 2026-12-29). A workers' well at (7.2, −3.2).
  - **Tailor** (plot T), house x 11.5..17.8, z −10.5..−5: workshop with a wide shuttered window on the square, sleeping loft above; behind it cloth frames, x 12.2..17.8, z −15..−10.7. A freed worker's house: small, patched, cared for. Trade sign: shears.
  - **Convoy shed** (plot "?"), x 11..19.6, z 4..8.6, its back against the palisade (user, 2026-12-29): low, open to the quarry road, a loaded wagon that cannot leave, crates, a carter's bunk. Roof at most 3.6 m.
  - **Plot A**: **no building**, and left open as part of the muster ground (user, 2026-12-29). The rocks and plants rest against the keep's north wall and the cliff's foot: x −3.5..11, z −27..−20.5. Behind them the bare slope is clad with slab rocks like the fort's other cliff faces (user, 2026-12-29).
- Lanes clear: gate way 4 m (x −2..2), quarry road 4 m (z −2.7..1.3), 3 m south of the tailor, fort road 5 m, tavern lane 3 m, store front 3 m.
- Kept: sightline S6 (camp square to fort tower), the three healing plants by plot A free to pick, Zoller's place (5.5, 6.5), the Stoneworks' stacks and work spot (20.6, −4.3).
- Nothing here gives a jump over the palisade or onto the fort's cliff, the rocks at its foot included.
- Pieces the user can move by hand; one script is the only source of sizes and first poses. `M_Camp_*` materials, kit materials never edited. Night lights with `ClockNightLight`. Doorways 2.1 × 1 m, steps under 0.3 m. No Company red, no written signs.
- Hand-owned root `Area1_Blockout/CompanyYard`. Ground as data in `camp-ground.json`, laid by the existing tools, hand edits captured first.
- Three pauses: after the concept pack, and after each build round is captured by day and at 23:00 in Play. Rebake the NavMesh, save the scene.

**Ask First:** Any image or 3D generation (views and cost first). Moving `CompanyGuard_CompanyYard`'s waypoints `WP_3_Stoneworks` (in the shed) and `WP_4_YardEast` (in the cloth frames), or any other spot. Terrain changes. More than 60,000 triangles in all. Raising the decal cap (325 of 325 used) or a clutter cap. Any story told by the place beyond this plan (such as hoods sewn for the fort).

**Never:** The tailor and the carter themselves, their routines, dialogue, shop and beds in use, quests, loot, locks, restricted areas (later specs). Drawing water. Other areas. `generate_image` / OpenRouter. An unseen collider closing a gap. Hand-placed art in a tool-owned root; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. The URP Decal feature. Colliders on clutter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run | Prefab present | The yard stands at its poses, neighbours untouched | N/A |
| Rerun | Already placed | Same poses, no duplicates, no new assets | N/A |
| Round 2 run | Round 1 placed, a piece moved by hand | New pieces added, the moved piece stays | N/A |
| Model or parts file missing / malformed | Any | Nothing changes in the scene | Error names the file |
| Sites run after the build | `Area1_Blockout` rebuilt | `CompanyYard` untouched | N/A |
| Ground rerun | Paint / scatter / decals twice | Identical; litter follows a moved piece | Uncaptured hand edits: run refuses |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/camp square/Source~/build_camp_square.py`, `Editor/World/CampSquareBuilder.cs`, `Assets/Tests/EditMode/CampSquarePrefabTests.cs` -- the pattern to copy: movable pieces, builder, place command, tests
- `Editor/NPCs/CampCast.cs` -- patrol waypoints of the two guards who cross the yard
- `docs/World/Areas/area-001/camp-ground.json` -- the yard lies outside every zone; neighbours `forge-court`, `inner-gate`, `inner-gate-guard`, `stoneworks`, `fort-foot`; line `forge-porch` crosses its north-west corner
- `docs/World/Areas/area-001/camp-marks.json` -- district marks for the board, trade signs

## Tasks & Acceptance

**Phase 1:**
- [x] `StartingTown.unity` (nothing saved) -- massing shapes, seven captures 1920 × 1080, scene reloaded
- [x] `Art/Artworks/Starting area/Camp/Company yard/refs/` -- E1 square from the gate (sets the look), E2 tailor, E3 convoy shed, E4 rocks at the fort's foot, E5 yard from the keep's roof, E6 tailor's workshop inside, E7 yard at night
- [x] `Art/Environment/Camp/COMPANY_YARD_CONCEPTS.md` -- story, questions, prompts, build and ground brief, verdict log; pointer in `Camp/CLAUDE.md`
- [x] **Pause:** artworks generated and judged by the user, build plan agreed

**Phase 2, round 1 (muster ground, tailor):**
- [x] `models/company yard/Source~/build_company_yard.py` -- Blender script, parts file, materials
- [x] `Editor/World/CompanyYardBuilder.cs` -- prefab and place command; scene run, rebake
- [x] `Assets/Tests/EditMode/CompanyYardPrefabTests.cs` -- openings, lanes, pieces and lights as in the parts file, triangle budget, malformed parts refused
- [x] `camp-ground.json` -- zone, worn lines, spots, anchors; three ground runs; captures; **pause**

**Phase 2, round 2 (convoy shed, rocks at the fort's foot):**
- [x] Same script, builder and tests extended; ground; captures; **pause**
- [x] Play test; docs (prefab `CLAUDE.md`, *As built*, `STARTING_TOWN.md`, `spatial-design.md`, root index)

**Acceptance Criteria:**
- Given the built yard, when an agent paths between the inner gate, the quarry road, the fort foot path, the tavern lane, the garrison gate and the store front, then each path is complete and stays in its lane.
- Given the camp square at (1.5, 25), when looking at the fort, then the tower's top stands clear above the gate.
- Given a player jumping from any roof, wagon or rock of the yard, when they try the palisade or the fort's cliff, then they cannot get over.
- Given night in Play, when standing in the yard, then the lights of the tailor and the shed burn and the middle stays dark.

## Spec Change Log

- **Review (2026-12-29): blind hunter, edge-case hunter, acceptance auditor.** No loopback taken. **Patched:** a prefab whose kit rocks or plants differ from the
  parts file is refused (`FarmBuilder.SameKit`; before, it passed every check); `Place Company Yard` goes through `CanSeat` (stale prefab, lost material, the
  file named in the error) and warns about a root switched off, moved or turned; a rock of no size or no rotation is refused; `TryReadPieces` takes a piece of
  rocks alone only from builders that ask (`rocksAlone`); the tailor's day light reaches the loft (box 4.9 m high, was 4). Tests: rocks and plants compared one
  by one, eight more malformed files, lanes checked from 0.15 m over the ground (were blind under 0.65 m) with the fort road, the tavern lane and the store
  front added, the roof limit at y 5.7 (was 6), a lantern check that can fail. Docs: loft, ridge, eaves, tub and slab numbers, clutter, how goods follow the house.
- **Differences from the frozen block, found by the review and accepted by the user as they are (2026-12-29); nothing changed:**
  1. *Cliff:* the criterion "no rock of the yard gives a way up the fort's cliff" is not met, and moving the yard's rocks alone would not change what the player
     can do: with the yard switched off he still climbs by `FortWestCliff/Rocks_North`, with every rock off by the bare slope at x 12..14. Closing it needs older
     rocks and the terrain (Ask First).
  2. *Quarry road:* the well at its agreed place stands 0.4 m into the agreed 4 m: 3.6 m are free there.
  3. *Triangles:* 59,406 for the yard, 8,700 more for the tailor's goods: about 68,100 against "60,000 in all".
- **Rejected or left:** the way east of the tailor (the shortest, 27 m against 33 m); the broken trunk length past the brief's z −23.7 (the lanes are clear, now in
  *As built*); `HandEdits` missing a root that is switched off (every site, `deferred-work.md`).
- **Play test and docs (2026-12-29).** Real player: 25 points linked, 204 m, no stall; 40 pushes and jumps, no wall crossed, no way over the palisade; both
  doors and the ladder pass. **One criterion not met, open for the review:** the yard's rocks let the player climb the fort's cliff, from (7.4, -21) over
  `Rocks_CliffFoot/SM_Rock_08_02` to the side entrance's foot path (15.2, -29.3), which the road also reaches. Older rocks outside the yard already gave such a
  way (`deferred-work.md`). Not seen: NPCs walking through the yard. S6 checked with rays: nothing of the yard on the line.
- **User change after round 2 (2026-12-29), frozen block edited on their word:** "there is a noticeable gap behind the ConvoyShed, move it back against the wall.
  Also, the MusterBoard kind of stand in the way, maybe move it agains the company store ? Also, can you remove the marks on it ? they are useless", with an
  arrow to the store's north wall. The shed, wagon, bunk, crates, casks and its ferns moved 2.1 m north (its roof ends at the palisade's logs, eave 0.2 m
  shorter); the board stands under the store's eave facing north, without its cap and marks, its pegs kept. `Company_Stub` left `palisade-foot.json` (the shed
  stands there). The ground capture starts at x −10. KEEP: every other piece, unchanged by the rebuild.
  31,710 triangles of its own (59,400 with the kit rocks), decals 349, clutter unchanged. A jump from the shed's roof ends 0.55 m under the lowest panel's top.
  NPC paths from the quarry to the tavern and garrison now pass east of the tailor in the pathfinder's answer, 3 to 7 m longer; all complete.
- **Build round 2 (2026-12-29), waits for the user's verdict:** convoy shed, wagon, bunk, crates, casks, the rock face at the keep's foot, the band of rocks,
  trunk, stump, ferns, and their ground. The roof moss is now ragged cut-out patches over plain shingles (`M_Camp_RoofMoss`). 19 pieces, 59,902 triangles of
  60,000; decals 349 of 365; clutter unchanged (1,195, none moved or lost). To stay in budget one keep-foot slab was dropped and two boulders became small
  stones; one slab was then added over a bare strip of slope at (9.4, -22.3). `FarmBuilder` sites can now carry kit rocks and plants (`rocks`, `plants` of a
  piece). Known: the keep shades its own foot at 9, 12 and 16 h, so the rocks read much darker than in E4.
- **User decision after round 1 (2026-12-29):** "Keep, build round 2 / I fix the roof moss, then build the shed, wagon and rocks, with a 365 mark limit."
  `CampDecalRules.MAX_DECALS` goes from 345 to 365.
- **Round 1 built (2026-12-29), waiting for the user's verdict:** board, well with trough, tailor's house, tub and two cloth frames: 7 pieces, 20,482
  triangles. Captures in `Artworks/Starting area/Camp/Company yard/built/`. Differs from the plan: the tailor's hearth is cold (nobody lives there yet);
  walls 2.53 m, so that the roof stays out of the back doorway; the tub stands west of the back door; the stool stands against the cutting table (it
  blocked the way to the ladder). The cloth wears `M_Int_WoolRust`, `M_Int_WoolGrey` and a new `M_Camp_WoolPale`: the camp's own rust, worn and grey cloth
  came out near black in Play, and `M_Int_Linen` showed as patchwork on the model's UVs. New `M_Camp_RoofMoss`. Decals 345 of 345: round 2 needs
  shorter routes or a higher cap. Clutter 1,190 (was 1,192): two scraps at `gang-firewood` now lie under the awning of `worker-hut-27`, not this site's doing.
- **User decision at the first pause (2026-12-29):** "Proceed": E2 to E7 kept, the answers and the list of pieces as proposed, round 1 first. Two Ask First items
  granted: the night guard's `WP_3_Stoneworks` and `WP_4_YardEast` move to (15, −0.7) and (10.2, −12.4), and `CampDecalRules.MAX_DECALS` goes from 325 to 345.
- **Artworks (2026-12-29):** E1 to E7 generated in Tripo Studio (Nano Banana Pro) with the user's agreement (cap 220 credits, 4 retries): 8 images, one retry
  (E5), 160 credits. Verdict log, proposed answers and list of pieces in `COMPANY_YARD_CONCEPTS.md`; E2 to E7 wait for the user.
- **User verdict on E1 (2026-12-29), frozen block edited on their word:** "Keep E1, background rocky surface against the fort cliff should be like its already
  done on other surfaces of the fort cliff." The slope at the keep's foot gets a face of kit slabs, laid as in `FortWestCliff` but owned by the yard (that
  prefab's triangle budget is full). E4 was retaken with it. KEEP: the low band of rocks and plants in front.
- **User change at the first pause (2026-12-29), frozen block edited on their word:** "have rocks and vegetation feature rest against the fort walls / cliff,
  leaving more space for the place." The rocks left the middle of plot A for the foot of the keep and the cliff, and the muster ground runs up to them. E1,
  E4, E5 and E6 were retaken; E2, E3 and E7 don't show the rocks. KEEP: board, well, tailor and shed where they were.
- **Phase 1 (2026-12-29):** seven captures and the concepts doc. The cobbled Company road crosses the muster ground and stays. The cloth frames were turned
  to face the yard. Each capture call built, rendered and destroyed its shapes with unsaved objects, because two other sessions shared the editor: the
  scene was never dirty.

## Design Notes

- The muster board stood west of the gate way (−1.5, 3) in the first sketch, then east of it (4.6, 2.6), where it was still in the way: it now stands against the store's north wall.
- The night guard's new waypoints: `WP_3_Stoneworks` to (15, −0.7) on the quarry road, `WP_4_YardEast` to (10.2, −12.4) south-west of the tailor.
- The buildings carry anchors for a future tailor and carter (bed, work spot, counter), so a later NPC spec needs no rebuild.

## Verification

**Commands:**
- EditMode `CompanyYardPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass
- `python Tools/World/area_views.py check` -- expected: no line newly blocked

**Manual checks:**
- After phase 1, `git status` shows no scene change
- The console is free of errors after each tool run

## Suggested Review Order

**The yard as a site**

- Entry point: the yard is one more farm-style site, with kit rocks
  [`CompanyYardBuilder.cs:35`](../../Assets/_Game/Editor/World/CompanyYardBuilder.cs#L35)

- Stands the prefab once; refuses a stale one, warns about a moved root
  [`CompanyYardBuilder.cs:98`](../../Assets/_Game/Editor/World/CompanyYardBuilder.cs#L98)

- Where each rock lies; the list only grows at its end
  [`build_company_yard.py:64`](../../Assets/_Game/Art/Environment/Camp/models/company%20yard/Source~/build_company_yard.py#L64)

**Shared code, used by the other sites**

- A prefab must hold the rocks and plants its parts file lists
  [`FarmBuilder.cs:483`](../../Assets/_Game/Editor/World/FarmBuilder.cs#L483)

- A piece of rocks alone passes only for builders that make them
  [`GuardPostBuilder.cs:171`](../../Assets/_Game/Editor/World/GuardPostBuilder.cs#L171)

**Scene, light and ground**

- The tailor's goods, a sixteenth furnished site
  [`SiteInteriors.cs:200`](../../Assets/_Game/Editor/World/SiteInteriors.cs#L200)

- His day light, now up to the loft
  [`InteriorDaylightBuilder.cs:250`](../../Assets/_Game/Editor/World/InteriorDaylightBuilder.cs#L250)

- Ground zones that take no clutter from the rest of the camp
  [`camp-ground.json:46`](../../docs/World/Areas/area-001/camp-ground.json#L46)

- The night guard's two moved waypoints
  [`CampCast.cs:153`](../../Assets/_Game/Editor/NPCs/CampCast.cs#L153)

**Tests**

- Lanes measured from just over the ground
  [`CompanyYardPrefabTests.cs:168`](../../Assets/Tests/EditMode/CompanyYardPrefabTests.cs#L168)

- A moved or missing rock is caught
  [`CompanyYardPrefabTests.cs:251`](../../Assets/Tests/EditMode/CompanyYardPrefabTests.cs#L251)
