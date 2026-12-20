---
title: 'NPC routine activities (Work / Sit / Talk), seats and player sitting'
type: 'feature'
created: '2026-12-20'
status: 'done'
baseline_commit: 'de4205c46e9bd1180b1caa833ea7fc75d7ebb2bd'
context:
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPC routines only Stand, Patrol or Sleep: camp workers can't chop wood, mine or harvest, nobody sits in the
evening, and NPCs never talk among themselves. Phase 1 of the "living camp" goal (workers + guards with homes and
routines) needs those activities before the roster is placed.

**Approach:** Three new routine activities driven by the existing routine → brain path: **Work** (looping full-body
`Activity_` state + a placeholder tool in the right hand), **Sit** (a new `Seat` interactable, NPC snapped onto its anchor
like a bed) and **Talk** (NPCs at nearby Talk spots form a silent group: speaker gestures, listeners nod). The player can sit
on any free seat and stands on any input. Clips are data (`NpcActivityCatalogSO` + seat state names); an editor builder
writes the `Activity_` states from `Animations/Activities/`.

## Boundaries & Constraints

**Always:** append enum values only (`NpcActivity` Work=3, Sit=4, Talk=5; `NpcWorkKind` Chop=0, Mine=1, Harvest=2);
Animator writes only through `HumanoidAnimationBridge`; generated states only from the builder; activity state and grip
re-sent every tick (controller swaps reset parameters); every leave (combat, alert, theft, knockout, death, suspend, new
block, disable) drops the tool and leaves the seat; props have no collider and are not items; nothing is saved.

**Ask First:** none — autonomous run (user, 2026-12-20). Decisions taken are listed in Design Notes.

**Never:** barks, subtitles or voices in NPC-to-NPC talk (`RaiseBark` / `Say` never called); hand-edited controller
states; new brain states; Meshy / ElevenLabs credits; StartingTown roster changes (Phase 4).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Work | Work block, arrived + facing spot | `Activity_<kind>` loops, tool in right hand, grip pose | Kind missing from catalog → stands, one warning |
| Work interrupted | hit / hostile / witness / talk to player | tool gone, activity stops; talk: turns to player, resumes after | — |
| Sit | Sit block with free seat | walks to approach, snapped to anchor, sit state loops | Seat null / taken → stands at approach, one warning |
| Seated alert | state leaves Idle | stands at approach, agent path kept | — |
| Talk 2+ | Talk spots within group radius | face group, rotating speaker plays `Gesture_*`, listeners nod sometimes | Alone → just stands |
| Player sit | E on free seat | seated, any move/jump/attack/dodge/interact/block/crouch/draw/kick stands him at approach | Seat taken → no prompt |
| Load while seated | save / load | saved at approach, loaded standing | — |

</frozen-after-approval>

## Code Map

- `Scripts/AI/NPC/NpcRoutineBlock.cs` -- enums + block fields (`workKind`, `seat`)
- `Scripts/AI/NPC/NpcRoutine.cs` -- sends activity with the block
- `Scripts/AI/EntityBrain.cs` (+ new partial `EntityBrain.Activities.cs`) -- activity request, settled check, seat pose
- `Scripts/AI/NPC/NpcActivityPerformer.cs` (new) -- anim, tool, talk groups
- `Scripts/AI/NPC/NpcActivityRules.cs` (new, pure) -- work settle, speaker / gesture picks, group facing
- `ScriptableObjects/Entities/NPC/NpcActivityCatalogSO.cs` + `Data/Config/NpcActivityCatalog.asset` (new)
- `Scripts/Core/Animations/HumanoidAnimationBridge.cs`, `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `HandPoseDriver.cs`
- `Editor/Characters/ActivityClipBuilder.cs` (new; own import: multi-take FBX, takes + speeds tables)
- `Scripts/World/Seat.cs`, `ScriptableObjects/Events/GameEventSO_SeatRequest.cs`, `Data/Events/OnSeatRequested.asset` (new)
- `Scripts/Player/PlayerSeating.cs` (new), `PlayerStateManager`, `PlayerAnimationDriver`, `PlayerController`, `PlayerSaveAdapter`, `DodgeController`, `InteractionSystem`, `ActionBarSystem`
- `Editor/World/SeatAndToolPrefabBuilder.cs` (new) -- seat prefabs, tool prefabs, pickaxe mesh, event + catalog assets
- `Art/Characters/Humanoids/Animations/Activities/` (Mixamo FBX, new), `Tests/EditMode/NpcActivityTests.cs` (new)

## Tasks & Acceptance

**Execution:**
- [x] enums/block fields, catalog SO + asset, performer, talk rules, brain partial, routine send
- [x] bridge/driver activity + grip API, builder + Mixamo clips (stand-ins dropped), controller rebuilt
- [x] Seat + event + PlayerSeating + gates + save; seat/tool prefabs; prefab wiring (NPC_base Variant, Player)
- [x] EditMode tests: enum ints, builder output, seat occupancy, catalog mapping, talk rules; existing suites green
- [x] Play-mode check in StartingTown (runtime-only edits: nothing to revert)
- [x] Docs: NPC/CLAUDE.md, INTERACTION.md, Controllers/CLAUDE.md, PLAYER_STATES.md, Prefabs/CLAUDE.md (+ World, Player, Core/Animations, Humanoids, Editor/World, root index)

**Acceptance Criteria:**
- Given a rebuilt controller, when inspecting Base, then each `Activity_` state is tagged `FullBody`, loops and exits on `InActivity` false, and other states are untouched.
- Given an NPC working, when it is knocked out / killed / suspended by a crowd, then the tool is gone and it never stays seated or posed.

## Design Notes

- No new brain state: activities ride on **Idle at the routine spot** (`IsInNonCombatRoutine` stays true, so toll gates,
  walk-up talks, crowds and recovery keep working). The seat pose is a flag on Idle; a guard at the top and end of
  `Update` stands the NPC up (warp to approach, path re-issued) whenever it is no longer Idle on that seat.
- Seated NPC talking to the player stays seated (no turn). Working NPC stops working and turns, then resumes.
- Player seated: part of `IsBusy`; inventory / UI tabs stay allowed; forced NPC dialogue keeps him seated. The
  `CharacterController` stays enabled but unmoved (`PlayerController` returns early); teleports go through disable/enable.
- Clip names: `Activities/<name>.fbx` → `Activity_<name>` (a take → `Activity_<take>`). Catalog: Chop →
  `Activity_work chop wood` (speed 0.65) + `Tool_Axe`, Mine → `Activity_work pickaxe mining` (frames 0–98) + `Tool_Pickaxe`,
  Harvest → `Activity_work harvest pick ground` (110–155), no tool. Seats → `Activity_sit idle relaxed`; hook
  `sitTalkState` = `Activity_sit talking 1` (unused). Also built, unused: `sit idle upright`, `sit talking 2/3`,
  `work dig shovel`, `work harvest pull plant`. `Transitions/` clips imported, not wired (no sit-down / get-up clip).
- Sit anchor = seat top − 0.47 m (sit clip hips 0.57 m over the root); seats 0.47–0.50 m high; checked in play.
- The catalog is filled by the prefab builder only while it has no work entry (hand edits survive a rerun).
- Spec over 1600 tokens kept (autonomous run, one cohesive feature).

## Verification

**Commands:**
- Unity EditMode tests (MCP `run_tests`) -- all pass, no `error CS` in console

**Manual checks:**
- Play mode in StartingTown with a temporary Work block and a bench Sit block; scene reverted afterwards.

## Spec Change Log

- 2026-12-20 (autonomous decisions): Mixamo clips staged by the orchestrator replaced the `.anim` stand-ins; the
  `DialogueGestureBuilder` loop overload was reverted (the activity builder imports its own FBX, several takes per file);
  `NpcTalkRules` became `NpcActivityRules` (also holds the work settle rule); a hit on a passive worker (DetectionRange 0)
  leaves it seated — it doesn't react standing either; a knockout, a stagger or death stands it up.

## Verification Results

- EditMode: `NpcActivityTests` 16 + existing suites — full run 4101 / 4101 passed, no `error CS`; `Core.unity` test noise
  restored.
- Play (StartingTown, After Arrival scenario, runtime-only objects): three camp workers chop (axe in hand), mine (pickaxe)
  and harvest; bench, stool, log seats taken by NPCs and the player (sit height right on bench and stool); Space stood the
  player up at the approach; two workers talked silently (speaker gestures, listener nods, the word passing every 7 s);
  a work block moved a sitter off the bench; a knockout released the seat. No warning from the new code.

