---
title: 'Camp population fixes: soak, bed and seat exits on teardown, long commutes, seated load'
type: 'bugfix'
created: '2026-12-20'
status: 'done'
route: 'one-shot'
context:
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Player/PLAYER_STATES.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Today's three specs (spec-npc-activities-seats, spec-camp-worker-roster, spec-camp-trade-goods) put 20 new
NPCs, seats, work activities and trade goods into StartingTown. A final pass had to check them over a whole game day and
close known issues: barracks guards logging NavMesh warp warnings out of their bunks, a guard seen "targeting" the player,
a save / load of taken goods and of a seated player, and the seated player's stand-up on real input.

**Approach:** Soak a full day at accelerated time and sample every new NPC; reproduce each known issue, find the root
cause, fix the small ones in code or in the scene's routine spots, verify in Play, and record the gotchas in the owning
docs.

## Boundaries & Constraints

**Always:** project-context rules; routine spots under the hand-owned `NpcRoutineSpots` root, on the NavMesh; scene edits
made in edit mode and saved (Play-time edits are lost).

**Ask First:** none (autonomous run, user 2026-12-20: decisions recorded under Design Notes).

**Never:** commits / pushes; credits or image generation; tool-owned `Area1_Blockout/*` content; the Barlow font asset.

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `WarpOutOfPose` (bed / seat exit warp, quiet on teardown); partial-path
  walk-on in `HandleRoutineArrival` (`_lastPartialRoutineEnd`, reset in `ApplyRoutineTarget`)
- `Assets/_Game/Scripts/AI/EntityBrain.Activities.cs` -- `ExitSeatPose` uses `WarpOutOfPose`
- `Assets/_Game/Scripts/AI/NPC/NpcRoutineBlock.cs` -- `NpcRoutineSchedule.ShouldWalkOnFromPartialEnd` (pure)
- `Assets/_Game/Scripts/Player/PlayerSeating.cs` -- `StandUp` / `Update` clear the seated state when the seat was destroyed
- `Assets/_Game/Scenes/StartingTown.unity` -- three routine spots moved (talk groups)
- `Assets/Tests/EditMode/NpcRoutineScheduleTests.cs`, `PlayerSeatingTests.cs` (new)

## Tasks & Acceptance

**Execution:**
- [x] Full-day soak (After Arrival, Day 2 04:00 → Day 3 04:00 at `timeScale` 10), samples at 05:30, 06:30, 08:30, 10:00,
  12:30, 14:30, 15:30, 18:30, 20:00, 22:30, 02:00
- [x] Barracks bunk warp warnings: root cause + fix
- [x] FarmWatch "targeting": investigation
- [x] Long-commute partial paths: fix
- [x] Talk groups: spot moves
- [x] Save / reload: goods, boxes, roster, seated player; fix for the stuck seated state
- [x] Arena crowd takeover of the three crowd workers
- [x] Docs (gotchas a–f) + tests

**Acceptance Criteria:**
- Given guards asleep in the barracks, when Play stops or a save is loaded, then no "Failed to create agent" / "could
  not warp out of bed" is logged.
- Given a worker whose commute comes back `PathPartial` far from the spot, when it stops at the partial end, then it
  walks on and arrives; a spot truly cut off still logs the warning once.
- Given the player seated, when a save is loaded, then the player stands at the approach, `IsSeated` is false and he
  can move and sit again.

## Design Notes

Decisions taken without the user (autonomous run):

- **Bunk warnings** (GateGuard / Edwy, NorthPost, NightPatrol): every barracks bed approach is on the NavMesh within
  0.08 m and shift-change exits are clean (Edwy 14:00, NorthPost / NightPatrol 15:00, all 06:00 / 08:00 moves). The
  warnings came only from `OnDisable` → `ExitSleepPose(true)` on Play stop or region reload (load): the region's
  `NavMeshSurface` data is gone first, `Warp` logs "Failed to create agent" and returns false. `agent.isOnNavMesh` still
  reads true that frame (checked live: `RemoveData()` then read), so the test is `NavMesh.SamplePosition` only: NavMesh
  within 1 m → warp; none within 50 m → teardown, no warp, no warning; else → warning (an approach authored off a loaded
  mesh). Seats share the helper.
- **FarmWatch "targeting" the player — no bug.** Daytime patrol with the player 4 m in front: no state change in 20 s
  (Neutral tier). At 23:30 a walking player beside the barracks bunks woke FarmWatch, QuarryRoad and SideEntrance:
  documented `WakeGrumbling` (stand, face the player, wait for quiet), never Warning / Engaging. The health bar above an
  NPC is `EntityUI` on camera hover, not aggro. Likely sightings: woken sleepers facing the player, a witness watching a
  sneaking player, or the trade-goods session's real witnessed theft (Guard_TinMug at the barracks table → Pursuing). No
  restricted area covers the barracks; left as is.
- **Long commutes:** Quarry1–3 (camp → quarry, ~230 m) stopped at a `PathPartial` end near (186, 21, −71) with a warning,
  the old QuarryWorker 9 m short: the path search limit, not a gap (a later repath arrives). Walk on from a partial end
  farther than 2× the arrival threshold, once per new end (more than 1 m from the last one); the warning stays for the
  same end twice. Rerun: no warning, every quarry worker at his spot.
- **Talk groups:** the masons' spots were 4.30 m apart (> `talkGroupRadius` 4) so each stood alone; NightPatrol's drill
  spot lay 3.58 m from QuarryRoad's yard spot, so the two guard pairs disagreed on who speaks. Moved
  `Spot_CampWorker_Quarry4_Evening` 1 m east (→ 3.3 m), `Spot_CompanyGuard_NorthPost_Drill` and `_NightPatrol_Drill`
  1.5 m west (NightPatrol ↔ QuarryRoad 4.94 m). All on the NavMesh, nothing in the way. Rule added to the NPC docs.
- **Seated load:** a load reloads the region before the player restore, so the seat is destroyed (Unity-null but still
  held). `PlayerSeating.StandUp` returned on `_seat == null` before `SetSeated(false)`: `IsSeated` stayed true for good
  (busy: no move, no sit — "Can't sit… busy"). Fix: `ReferenceEquals` for "holding a seat", Unity-null for "seat alive";
  the seated state is always cleared, the approach placement and release only when the seat lives (the save restore
  places the player at the saved approach pose anyway).
- **Not fixed (tool-owned / out of scope):** Timber4's commute from the Warren to the timber yard passes under the low
  eave of `Area1_Blockout/TimberYard/ToolShelter` (~1.1–1.3 m between posts C and D) — head clip likely; tool-owned
  blockout, left for the site build. Crowd Timber grazes `Stump_1` beside its own spot; Timber5 crosses the walkable
  `CharcoalClamp` domes (benign).

## Verification

See the session report (caller hand-back) for the final numbers; summary:

- Soak: all 25 tracked NPCs (20 roster, 3 crowd workers, Edwy, Venn) at the right place and activity at every sample —
  right tool (Harvest none), right seat (noon farm well bench, shelter log, fire ring, Warren court, garrison bench), own
  beds incl. the hot bunk (NightPatrol 08–15 / FarmWatch 22–06 in `GuardBed_FarmWatch`); no tool left in hand, no seat
  or bed conflict. Wrong before the fixes: masons alone at Talk, guard talk groups overlapping, quarry partial-path
  warnings. Console otherwise only pre-existing noise (missing script on `Point Light (9)`, `manager != NULL`).
- Arena: `ArenaCrowd.Gather` at 10:00 suspended the three crowd workers (tools dropped, to the crowd spots);
  `Disperse` → back to Work with their tools.
- Save / load (slot `claudetest`, deleted afterwards): `Field1_WoodenBowl` taken stays gone, `Field4Box` keeps its
  reduced contents, inventory kept; roster re-seated / working / asleep / talking (masons now a pair); player at the
  seat approach — `IsSeated` stuck true before the fix.
- Fixes verified only by compilation: at the end of the run Unity sat behind a modal "The open scene(s) have been modified
  externally" dialog (raised by the script refresh; the access request to answer it went unanswered), so the last
  recompile, the EditMode suite and the Play re-checks did not run. Checked instead by compiling outside Unity with the
  editor's bundled csc: `Tests.EditMode` (incl. `PlayerSeatingTests`, the two partial-end tests) builds clean; the `Game`
  sources show only two pre-existing errors of that older csc (C# 9 target-typed `?:` in `CharacterStatsUI` /
  `SkillsUI`), none in the changed files. **To run once the dialog is answered (Reload keeps the saved spot moves):**
  EditMode suite (`error CS` check, restore `Core.unity` noise); Play: stop with guards asleep (no warp warnings); save
  seated → load → walk and sit again; sit → W stands up (switch `editorInputBehaviorInPlayMode`, then restore it).
