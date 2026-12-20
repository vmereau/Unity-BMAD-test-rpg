---
title: 'Camp worker roster: 15 workers and 5 guards with homes, beds and routines'
type: 'feature'
created: '2026-12-20'
status: 'done'
context:
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/CampWorker/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Area 1 camp has three nameless workers and a handful of guards: the fields, quarry and wood sites stand
empty, the huts, tents and shelves are unlived-in, and the garrison has nobody off duty.

**Approach:** Add 15 nameless workers (5 field, 5 stone, 5 wood) and 5 nameless Company guards as `NPC_base Variant`
instances, each with an own bed in an existing hut / tent / shelf / bunk, a daily routine built from the existing
Work / Sit / Talk / Sleep / Patrol activities, a small rank-fitting purse and pockets, and a borrowed talking head
recorded per NPC so the coming WorkerA..D / GuardA..B heads are a data swap.

## Boundaries & Constraints

**Always:** generic workers are named "Worker" (playtest 2026-12-18 note 7: every generic Company worker shares it),
guards "Company Guard"; one NPCEntity + own KilledFact per man (CampWorker precedent), no dialogue / memories / glossary /
met fact; temporary pool voices; workers Untrained 2, guards Trained 3; props, beds and seats only in hand-owned roots
or as hand children recorded in the site doc (Ebb's bed precedent); existing items only; NavMesh rebake after solid
props; `Validate Save IDs`.

**Ask First:** none (autonomous run, user 2026-12-20: decisions recorded under Design Notes).

**Never:** new items, new code paths, edits to tool-owned `Area1_Blockout/*` content beyond hand children on generated
beds, the player's `Camp/WorkerBeds/Bed`, credits (Meshy / ElevenLabs), barks on Talk.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Morning | 06:00–07:00 | workers walk from beds to work spots, start the work clip with tool in hand | no "no bed" / "seat taken" warnings |
| Midday break | 12:00 | field hands sit / talk by the farm well, timber-yard pair sits | seat taken → one warning = bug |
| Evening | 20:00 | Sit on new seats at the tent fire ring / Warren fire / garrison; Talk groups gesture silently | alone on a Talk spot = stands |
| Night | 23:30 | everyone in his own bed; night guards at post / on patrol with a torch | |
| Hot bunk | night patrol sleeps 08–15 in a day guard's bunk (22–06) | both sleep in it, hours never overlap | |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/NPCs/CampWorker/` -- shared identity of the nameless workers; new `NPC_CampWorker_<Trade><N>`
- `Assets/_Game/Data/NPCs/CampGuard/` -- new folder: the five nameless camp guards `NPC_CompanyGuard_<Post>` (not in `CompanyGuard/`, see D4)
- `Assets/_Game/Data/Enemies/StartingTown/Generic/` -- `KilledFact_*` per man
- `Assets/_Game/Scenes/StartingTown.unity` -- NPC instances, spots, routes, beds, seats
- `Assets/Tests/EditMode/NpcHeadAppearanceTests.cs`, `NpcFightingTierTests.cs` -- assigned tables

## Tasks & Acceptance

**Execution:**
- [x] Data: 20 NPCEntity + 20 KilledFact assets; `VoicesListFile.Write()`
- [x] Scene: 20 instances, PersistentID / KilledFact, gold + items, routines, torch for night guards
- [x] Beds: tent pallets, hut pallets (owned huts, RA on), bunks, hand children on generated beds (incl. the two east-court shed beds)
- [x] Seats + spots + routes; rebake NavMesh; Validate Save IDs
- [x] Tests tables; EditMode run; Play verification at 06:30, 10:00, 12:30, 20:00, 23:30
- [x] Docs: routine cast, CampWorker / CompanyGuard identity, STARTING_TOWN, site docs

**Acceptance Criteria:**
- Given Core + StartingTown in Play, when the clock is set to each verification hour, then every new NPC reaches its spot,
  seat or bed with no routine / seat / bed warning in the console.
- Given the EditMode suite, when run, then it passes with the new NPCs in the head and tier tables.

## Design Notes

**Roster** (heads: WorkerA..D / GuardA..B since the head bake, borrowed only where a face would repeat; full table with purses in `Data/NPCs/CampWorker/CLAUDE.md` and
`Data/NPCs/CampGuard/CLAUDE.md`):

| NPC | Work | Home / bed | Evening | Head, tone |
|-----|------|------------|---------|-----------------|
| Field1–5 | Harvest: wheat ×2, barley, oats, hay (05–12, 13–19) | `Camp/WorkGangTents/Bed_Field1..5` in tents 0–4 | Sit at the tent fire ring | WorkerA/Fair, WorkerB/Weathered, WorkerC/Olive, WorkerD/Weathered, Storekeeper/Weathered (borrowed) |
| Quarry1–3 | Mine on the quarry floor | Shelves `Hovel_2`, `Hovel_3`; board hut `02 (4)` | Talk at the Shelves fire | WorkerB/Weathered, WorkerC/Olive, WorkerA/Fair |
| Quarry4–5 (masons) | Mine at the Stoneworks blocks | Stoneworks `Hut_0`, `Hut_1` | Talk at the Stoneworks fire corner | WorkerD/Weathered, Tob/Weathered (borrowed) |
| Timber1–3 | Chop at the wood camp (05–18) | board huts `02 (11)`, `02 (12)`; Warren bank row | Sit in the Warren court | WorkerC/Olive, WorkerD/Weathered, WorkerB/Weathered |
| Timber4–5 | Chop at the timber yard | Warren bank row, stilt hut | Talk in the Warren court | WorkerA/Fair, Blacksmith/Olive (borrowed) |
| Guard FarmWatch | Patrol the fields 06–18 | garrison `Bunk_2` | Talk at the garrison well | GuardA/Olive |
| Guard QuarryRoad | Stand at the quarry yard 06–18 | `Bunk_3` | Talk at the garrison well | GuardB/Fair |
| Guard SideEntrance | Stand at the side entrance 06–18 | `Bunk_4` | Sit on the garrison bench | WarehouseGuard/Deep (borrowed) |
| Guard NorthPost | Stand at the north post 20–06 (torch) | `Bunk_5` (08–15) | Sit 06–08, Talk in the drill yard 15–20 | GuardA/Olive |
| Guard NightPatrol | Patrol the worker camp 20–06 (torch) | hot bunk in FarmWatch's (08–15) | Sit 06–08, Talk 15–20 | GuardB/Fair |

Workers carry 2–15 coins and 0–2 cheap items (food, dice, pipe, carving); guards 22–41 coins, a health potion and one or
two comforts. Items are mirrored in `PickpocketPockets` (potion Heavy, rest Light).

**Decisions (autonomous run):**
- D1 Name "Worker" for all workers (playtest note 7 overrides trade names); guards "Company Guard".
- D2 Beds in generated site goods (Shelves, Stoneworks, Warren, east court, home yard) stay **free, no owner**: their
  site docs call them places to sleep for anyone. Hand-placed beds (tents, own board huts, bunks) are owned.
- D3 No seat at the Stoneworks fire: the kit's fire seats hold three sides and the road lane the fourth; the masons Talk.
- D4 Camp guards' data live in `Data/NPCs/CampGuard/`: a bark set belongs to every NPC in its folder, so in
  `CompanyGuard/` they owned the arrival escort's recorded lines (`VoiceReportTests` failed on Wyatt / Sawyer).
- D5 Field hands work in the furrows between crop rows (graybox rows have no collider).
- D6 The crowd worker `CampWorker_Field`'s home-yard bed had no approach / anchor (he stood all night): fixed like the
  east court beds.
- D7 NightPatrol hot-bunks in FarmWatch's bed (08–15 vs 22–06) instead of a sixth bunk next to the barracks' eave.

**Verified (Play, Core + StartingTown):** 06:00 commute (all paths complete; a 250 m quarry path comes back partial at
first and re-paths, arrives), 08:00 / 10:00 all 18 workers working with tools (Harvest is bare-handed), 12:30 noon
sit / talk, 20:00 evening sit / talk, 23:30 everyone asleep, NorthPost and NightPatrol with torches. Console: no
routine / seat / bed warning from the new NPCs. Editor main-thread frame time ~12.4 ms without the 20, ~14.5 ms with
them (editor, rough). EditMode: 4100 / 4101 pass; the failure is `NpcSkinToneTests` on `M_Head_EbbTalking` (the
parallel head work, not this spec).

**Head swap (done after the roster):** WorkerA..D / GuardA..B talking heads baked and cast per the roster table (each
worker head on three men of three different work sites, evening groups and homes; GuardA / GuardB each on one day and one
night guard), Ebb and Silas on their own portrait heads; borrowed heads remain on Field5, Quarry5, Timber5 and SideEntrance.

**Left:** hand children on generated beds die with a site place-command rerun.

## Verification

**Commands:**
- EditMode tests `NpcFightingTierTests`, `NpcVoiceDataTests`, `VoiceReportTests`, `TalkingHeadTests`,
  `NpcHeadAppearanceTests`, `NpcSkinToneTests`, then the full suite -- expected: pass

**Manual checks:**
- Play at the verification hours, read the console, screenshots `roster_*.png`.
