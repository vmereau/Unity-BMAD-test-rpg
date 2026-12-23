---
title: 'Camp polish and life: palisade feet, usable furniture, interiors, routines, named trades'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'ea1b721d'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
---

# Camp polish and life

Master plan for one unattended run asked for by the user on 2026-12-23. Each part is done in turn, checked, committed
and pushed on its own. The **Progress** table is the state of the run: update it at the end of every part.

## Intent (user, 2026-12-23)

- Start only once the playtest-triage session is finished.
- A pass over every camp site: find the inconsistencies and fix them, improve what is under-worked. Example given: the
  foot of the palisades, bare painted terrain in many places, could be rocks or traces of digging.
- Fill the interiors with things humanoids (player and NPCs) can use: chairs, beds, benches. The canteen's benches first.
- A quality pass on the interiors: too many repeated textures and placeholder objects. More attractive, better made.
- Cooking stations with another skin inside (an oven in the tavern) that open the same cooking screen.
- Then new generic NPCs (workers, guards), each with a routine: some eat at the canteen, some work, some talk.
- Named NPCs with generic conversations for now: the innkeeper, the camp's doctor. The blacksmith and the merchant may
  get a name. They will be designed in detail later. Faces may be made from a Tripo image and fitted in Blender.
- Added the same day: many chests in the interiors are plain placeholders. Replace them with existing assets, or new Blender
  models, and make them real containers with the existing system, holding a few placeholder items. Watched, guarded or personal
  places: locked, with no key in the game, opened with the lockpicking skill only. Public or outdoor chests: unlocked.
- One after the other, without the user. Subagents used to keep each task's context small.

## Boundaries

**Allowed by the request:** concept art with Tripo Studio through Claude in Chrome, models with the Tripo MCP, Blender MCP
models, packs already in the project.

**Not spent:** Meshy and ElevenLabs credits, OpenRouter / `generate_image`. New NPCs have no recorded voice.

**Never:**
- `Build Area 1 Terrain`, a full `Build Area 1 Sites`, `Build Area 1 Worker Settlement`, `Rebuild Mafia Quarters`,
  `Author Mafia Buildings`, `Dress Home Yard`, `NavMeshSurface.BuildNavMesh()`, the URP Decal feature.
- `Camera.Render` in edit mode with the planted forest in view (it crashed the GPU): use Play and the Game view.
- Invisible walls. Rocks or props that let the player jump a palisade (nothing standable within 1.55 m of a panel top).
- Ground lowered or things buried at x 22..39, z 50.8..55 (smuggling tunnel).
- Pieces added inside a root that a tool replaces (`CampEdge`, `Area1_Blockout/<Site>`), unless that site's builder makes them.
- Files that belong to someone else's work in a commit: `Assets/_Recovery*`, `LiberationSans SDF.asset`.

**Budgets:** decals 325, clutter 1,260, triangle caps per site prefab as in its test, ~0.1 ms of main thread per NPC.

**The user's decisions, left for him:** look of the inner gate, the Farm, the bailey, the kennel and barber plots, the flag emblem.

## Progress

| # | Part | Status | Commit |
|---|------|--------|--------|
| 0 | Wait for the triage session, clean baseline | done 2026-12-23 (window and tower done by triage) | ea1b721d |
| 1 | Exterior: inconsistencies | done 2026-12-23 | feat(world): flames, small sites, stale rows |
| 2 | Exterior: palisade feet | done 2026-12-23 | feat(world): dug feet and rock banks |
| 3 | Furniture that works: seats, beds, cooking stations | done 2026-12-23 | feat(world): furnish the interiors |
| 3b | Chests: placeholder chests become real containers (made here, placed with each interior in 6–8) | done 2026-12-23 | feat(world): furnish the interiors; furnish the last ten sites |
| 4 | Eating: seated meal activity | done 2026-12-23 | feat(world): furnish the interiors |
| 5 | Interiors: shared materials and prop set | kit done 2026-12-23; applied site by site | feat(world): furnish the interiors |
| 6 | Interiors: canteen, tavern | done 2026-12-23 | feat(world): furnish the interiors |
| 7 | Interiors: sick house, forge and store, garrison | done 2026-12-23 | feat(world): furnish the interiors |
| 8 | Interiors: warehouse hall, gang rooms, keep, huts and sheds (and east court, Warren, Stoneworks, guard post, Shelves) | done 2026-12-23; fishery left as it was, already furnished | feat(world): furnish the last ten sites |
| 9 | Generic NPCs with routines | done 2026-12-23: ten men settled and played over a full day | feat(npc): settle twelve new men in the camp |
| 10 | Named NPCs: innkeeper, doctor, Edric, merchant; faces, dialogue | done 2026-12-23: heads, data, scene, dialogues played | feat(npc): seven heads and the camp cast data; settle twelve new men |
| 11 | Whole-camp check in Play, docs, wrap-up | done 2026-12-23: one continuous day, 67 routine NPCs, no death nor stuck man; what is left is in `deferred-work.md` | fix(world): finish the camp pass |

## Parts

### 1. Exterior: inconsistencies
- `WretchesCorner/worker-hut-21 (5)` (−45.5, 22.3): graybox hut inside the Warren, missing from `WarrenBuilder.Replaced`.
- Stale `Barricades/NotWalkable_*` rows in `hand-edits.json` cut the NavMesh at the wilderness gate, (30.5, 52.2) and (29.6, 54.7).
  Other stale rows: `CompoundGate/*`, `DockGate/*`, old `GangHouse/*`, `BrokenStretch/{Blocker,Post_A,Post_B,Rail}`. Through the
  Hand Edits window's code, never by hand; keep the `Garrison/*` and `TimberYard/*` rows.
- `Flag_0` (−12, 18) 1 m from the cookhouse hatch; `Flag_Warehouse` (9, 47.5) 0.3 m off the warehouse corner.
- `Camp/CanteenYard/SM_Trough` (−20, 16) blocks the alley; the ground at x −22..−5 there has no zone.
- Warehouse: terrain up to 7 cm through the floor (x 13.5..15.5, z 52.2..54.5).
- `Outskirts/SouthWestCamp`: missing script on a fire's `Point Light (9)`.
- Palisade: doubled post at (−35.5, 39), rails that don't meet at 46–50° corners.
- Hearths with coals and no flames, chimneys without smoke, on every built site.
- Graybox still standing where a kit piece can replace it with no design question: stage (−2, 25.5), flags' poles, latrine (−10, 49),
  fire ring (−59.5, 28.5), boats (−1..4, 77) and (50, 64.5), bridge rails (34..39, 60..78), worker huts −17 / −18 / −02 (9), tarps.
- Tavern room 2's window and the garrison tower's height: done by the triage session (033ce56c, ea1b721d).

### 2. Exterior: palisade feet
Order: the west bank faces (outer-fence W, (−38, −41)→(−56, 1), 7 m drop; outer-fence-2, (−52, 10)→(−44, 31), 4–5 m), outer-fence-5
((55, −10)→(42, −34)), the inner fence (z 9, x −50..53), compound fence (−36, 41)→(−43, 83), outer-fence SW, outer-fence-3 x 23..29.
- Banks: rock cladding from a script-made plan, as `FortWestCliffBuilder` does.
- Flat feet: a small builder with its own data (`docs/World/Areas/area-001/palisade-foot.json`) reading the live panels: spoil bank,
  ditch lip, digging marks, packing stones, log offcuts, a leaning spade, rock groups. Hand-owned root outside `Area1_Blockout`.
- Medieval Docks rocks (not `SM_Rock_06`, black). Low pieces: no collider, out of the bake.
- Held-jump test along every wall that gets rocks.

### 3. Furniture that works
- `Seat` has one component per place, `_approach` 0.65 m in front, `_sitAnchor` at seat top − 0.47 m. Table benches need an approach
  behind or at the end. Variants through `SeatAndToolPrefabBuilder`: table bench, chair, stool.
- `CookingStation` variants: bread oven / tavern hearth, sick-house pot or garrison hearth. Same recipes, new model, refitted trigger.
- `Bed` variants for the tavern's rooms, sick-house cots, garrison bunks, with NPC points.
- Goods lists in the building scripts may name seats, beds and stations (today only GangCorner takes `Seat_*`): shared code.

### 3b. Chests and containers
- `Base_Container` variants, two or three looks: rough worker's box, iron-bound Company chest, strongbox / footlocker. Model from a pack
  first, else Blender. Existing decorative chests (keep and underkeep pieces, stoneworks lodge, tavern rooms, sick house...) are listed
  first, then replaced where they stand (builder goods or hand-owned object), never doubled on top of the furniture mesh.
- **Locked** (`Lockable`, `_keyItem` empty, `_requiredSkill` set): personal, guarded or restricted places. `Skill_Begginer_Lockpicking`
  for workers' and traders' boxes, `Skill_Expert_Lockpicking` for Company strongboxes, armoury, keep. Also `Ownership` + `PersistentID`
  + its own `KilledFact`, so opening one is a theft.
- **Unlocked, unowned** (`SaveableObject._saveId` only): public rooms, outdoor and abandoned places.
- Contents: two to four existing items that fit the place (bread, beer, coins, tools, candles), modest value; nothing that a quest
  asks for or that a merchant's stock depends on. Marked provisional in the site's doc.
- Quest containers keep their contents, ids and facts: `StoreChest`, `OsgarsDesk`, `BrannsStash`, `HobbsBox`, `CompanyStrongbox`,
  `BasementCrate`, `GateGuardChest`, `DockGuardChest`, `GuardFootlocker_QuarryRoad`, `OdoBundle`, `GangRun` crates. A new look at most.
- Then `Tools/Save/Validate Save IDs`, a lock / unlock / save / load check in Play, and the row of each chest in `STARTING_TOWN.md`.

### 4. Eating
No eating clip exists in the project. A seated eating state (Blender-made on the relaxed sit, a bowl or bread in hand), used through the
seat's own `_sitState` or a new appended activity. The player at a bench keeps the plain sit.

### 5–8. Interiors
- **Target look = the accepted artworks** in `Art/Artworks/Starting area/Camp/<Site>/` (M2, M3, M4, U4, L4, K4, K5, J4, J5, T5, Y4–Y6, D6, G3...).
  Against them the built rooms fail on the shell first: the same stripy, high-contrast `T_ModularWood` on walls, floor, roof and furniture,
  near-black hearth stone, then on missing furniture. New concept art only for a room that has none.
- One wood texture (`T_ModularWood`) is behind nine materials, one fabric behind eight. New varied materials for furniture, floors,
  plaster or limewash, cloth, hearth stone.
- `Assets/Multistory Dungeons 2/Prefabs/Props` (in git, URP Lit) is the best unused source. `Assets/Hivemind` is gitignored: check each
  prop for a missing shader.
- Tavern: the middle of the common room stays empty (brawl ring, tested). Canteen aisles stay 2.5 m between rows.
- Huts stay poor: few things, but no empty shell.
- Interior light judged in Play only.

### 9. Generic NPCs
- Entity names "Worker" and "Company Guard". Own `NPCEntity` + `KilledFact` each. New guards in `Data/NPCs/CampGuard`, not `CompanyGuard`.
- `CampWorker_Quarry1–3` and `_Timber1–3` have no noon break: first canteen eaters.
- Free: `Spot_Garrison_Watchman`, `Spot_Garrison_Sergeant`. No repeated face in one site, group, home or shift.
- The camp's people are men only (area doc).

### 10. Named NPCs
- **Doctor:** the old barber-surgeon left to run the gang and the carpenter sets the bones. The doctor is a newcomer or that carpenter,
  never the old surgeon; the lore line is updated.
- **Innkeeper:** not a second shady ex-innkeeper (Aldric Sorn, the cook, is one).
- **Blacksmith:** already Edric in his sheet; `entityName` still says "Blacksmith".
- **Merchant (Storekeeper):** no name yet. Dry ledger clerk, mid-40s.
- Next free sheet: `npc-029`. Dialogue generic, marked as provisional in each NPC's `CLAUDE.md`.

### 11. Final check
EditMode tests, a day watched in Play at several hours, main-thread cost before and after, docs, `deferred-work.md`.
