---
title: 'NPCs open, pass and close doors (key-gated locked doors)'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: '19a2f757'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md', '{project-root}/Assets/_Game/Prefabs/World/GangHouse/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPCs can't use doors. The bake doesn't cut doorways, so agents walk straight through closed and even locked leaves (`CellarDoor`, both tunnel doors, `CompanyDoor` measured: complete 1.6 m paths). Only `NavMesh/TunnelStrip` keeps them out of the tunnel, and the hidden door's basement is an island. SmugglersTunnel P5/P10 need the Dock Guard to reach the basement at 02–03.

**Approach:** Every door cuts its doorway out of the bake and bridges it with a runtime `NavMeshLink` that NPCs cross themselves: open (unlocking with the key), pass, restore the door as found. Locked doors are gated per agent through NavMesh areas, so a door the NPC has no key for is a wall in its pathfinding. Remove `TunnelStrip`; the Dock Guard gets `Key_GangBasement` and a 02–03 basement Stand block.

## Boundaries & Constraints

**Always:**
- Applies to every `DoorInteractable` (via `Door Base`). Unlocked doors are walkable by every humanoid NPC (chases follow the player through). Monsters never use doors.
- A locked door is crossable only by an NPC holding its `Lockable.KeyItem`; lockpick-only locks are walls for all NPCs. If the player leaves a door unlocked, it opens to everyone.
- After passing, the door returns to the state the NPC found it in (closed → closed, locked → relocked, open → left open). Several NPCs sharing a door: restore when the last one is through.
- Door crossings cost extra so NPCs don't cut through houses (link cost ≈ 10 m of walking).
- Door save data stays meaningful: a save during a passage stores the pre-passage state.
- The brain stays the only planner; the door user only drives the link crossing.

**Ask First:**
- If a door's link can't find NavMesh on both sides after the cut (e.g. the hidden door behind the nets), before reshaping the net frame or other builder-owned bake modifiers.
- Any change to the quest's key-holder table beyond the Dock Guard's `Key_GangBasement`.

**Never:** Lockpicking by NPCs; NPC door use outside NavMesh pathing (scripted openings); NavMeshObstacle carving; changing the doorman / gate guard (P8); rebaking via `NavMeshSurface.BuildNavMesh()` (use the asset-manager path).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Closed unlocked | NPC path crosses door | Opens, waits for the leaf, walks through, closes once the doorway is clear | Doorway still busy after 5 s → closes anyway |
| Locked, key held | Dock Guard at `HiddenDoor` | Unlocks, opens, passes, closes, relocks | — |
| Locked, no key | Guard chases player into the cellar without `Key_WarehouseCellar` | Path ends partial at the door; existing lost-target flow | — |
| Already open | Player left door open | NPC passes, leaves it open | — |
| Player acts mid-passage | Player toggles/locks the door while an NPC passes | Player's result stands; no restore | — |
| Interrupted | NPC knocked out / killed / disabled on the link | Crossing stops; door restore still runs when the doorway clears or times out | Agent still enabled → warped to the nearer link end |
| Save mid-passage | Save while door is held open | Saved as pre-passage state (closed / locked) | — |
| Key gained/lost | Player loots the key off an NPC | NPC's area mask refreshes on its inventory change | — |
| Too many keys | > 8 distinct key items on locked doors | Extra keys' doors fall back to "no NPC" | One warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/DoorInteractable.cs` -- leaf toggle, `IsOpen`, `SetOpenImmediate`; add NPC passage hold/restore
- `Assets/_Game/Scripts/World/Lockable.cs` -- add `Lock()` and a lock-changed C# event
- `Assets/_Game/Scripts/World/SaveableObject.cs` -- saves door open + lock state; switch to the "for save" values
- `Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- `CountOf` read by `NpcDoorUser` (no change)
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- all `SetDestination` calls; untouched unless a crossing regression shows
- `Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs` -- reads `agent.velocity` (zero on a manual link)
- `Assets/_Game/Prefabs/World/Doors/Door Base.prefab` -- root at hinge, `Visual` BoxCollider leaf along local +X, crossing axis local Z
- `Assets/_Game/Prefabs/Entities/` -- `Entity_base` (agent area mask), `NPC_base Variant` (door user)
- `Assets/_Game/Art/Environment/Camp/models/gang house/` -- `GangHouse.json` + `Source~/build_gang_house.py` define `TunnelStrip`
- `Assets/Tests/EditMode/GangHousePrefabTests.cs:278` -- asserts the strip exists
- `ProjectSettings/NavMeshAreas.asset` -- areas 0–2 used; 3+ free

## Tasks & Acceptance

**Execution:**
- [x] `ProjectSettings/NavMeshAreas.asset` -- add areas `Door`, `LockedDoor`, `DoorKey1`..`DoorKey8` (via SerializedObject in the editor) -- per-agent gating
- [x] `Assets/_Game/Scripts/World/DoorNavRules.cs` -- static pure rules: link area for (locked, key slot), agent mask from held key slots, restore decision -- testable core
- [x] `Assets/_Game/Scripts/World/DoorNavAreas.cs` -- static runtime registry: key item → `DoorKeyN` slot (first come), area indices by name, warn on overflow -- no authoring per key
- [x] `Assets/_Game/Scripts/World/Lockable.cs` -- `Lock()`, `event Action<bool> LockChanged` raised by Unlock / Lock / RestoreLocked -- link area follows the lock
- [x] `Assets/_Game/Scripts/World/DoorInteractable.cs` -- `BeginNpcPassage()` / `EndNpcPassage()` (ref-counted snapshot of open + locked), restore on last end, player `Interact` drops the snapshot, `SavedOpen` / `SavedLocked` -- shared doors, save safety
- [x] `Assets/_Game/Scripts/World/DoorNavLink.cs` -- on the door root: in `Start` builds a `NavMeshLink` across the leaf's middle (ends sampled on NavMesh along ±local Z, width = leaf − agent diameter, cost modifier, bidirectional, humanoid agent type); area follows `LockChanged`; exposes the door; warns when an end has no NavMesh -- one link per door
- [x] `Assets/_Game/Prefabs/World/Doors/Door Base.prefab` -- add `DoorNavLink` and a child Not Walkable `NavMeshModifierVolume` over the closed leaf (leaf size, ~0.2 m deep) -- doorway cut on every door
- [x] ~~`Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- C# `Changed` event~~ -- dropped: `project-context.md` bans C# events across systems; `NpcDoorUser` polls its held keys every 1 s instead (≤ 8 `CountOf` calls)
- [x] `Assets/_Game/Scripts/World/NpcDoorUser.cs` (in World, beside the doors it drives) -- on NPCs: `autoTraverseOffMeshLink = false`; area mask = base + `Door` + held key slots (refreshed every 1 s); on a door link runs the crossing (Begin → unlock/open → walk at agent speed facing travel → `CompleteOffMeshLink` → End when clear); non-door links crossed straight; abort per the matrix -- the crossing
- [x] `Assets/_Game/Prefabs/Entities/` -- `Entity_base` agent mask excludes all door areas; `NpcDoorUser` on `NPC_base Variant` -- monsters stay out
- [x] `Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs` -- on an off-mesh link use the position delta as velocity -- no sliding
- [x] `Assets/_Game/Scripts/World/SaveableObject.cs` -- save `SavedOpen` / `SavedLocked` -- reload-safe
- [x] gang house: remove `TunnelStrip` from `GangHouse.json` and `build_gang_house.py`, rebuild the prefab (`Build Gang House Prefab`), update `GangHousePrefabTests` (assert no strip) -- tunnel walkable, gated by its doors
- [x] `StartingTown.unity` -- rebake (asset-manager path, check for `... 1.asset`); DockGuard instance: `Key_GangBasement` starting item, 02–03 Stand block at a new `NpcRoutineSpots/Spot_DockGuard_Meeting` near the meeting trigger's spot, before his 21–06 patrol; save
- [x] `Assets/_Game/Game.asmdef` -- reference `Unity.AI.Navigation` -- `NavMeshLink` in runtime code
- [x] `Assets/_Game/Editor/World/GangHouseBuilder.cs` -- `BuildHiddenDoorNavPath`: authored deck end past the nets' east end + via point outside the door, wired into the hidden door's `DoorNavLink` (`_authoredEnds`, `_via`) -- no NavMesh behind the nets (user chose "walk behind the nets")
- [x] `Assets/Tests/EditMode/DoorNavRulesTests.cs` -- matrix cases on the pure rules
- [x] docs -- `INTERACTION.md` (doors section), `Scripts/AI/NPC/CLAUDE.md` (door user, routine cast), `GangHouse/CLAUDE.md` (bake / tunnel), `Editor/World/CLAUDE.md` (doorway cut), `docs/World/Quests/SmugglersTunnel.md` (P2 holder, P5, P10 done), `Scenes/STARTING_TOWN.md`, `Prefabs/Entities/CLAUDE.md`; `deferred-work.md` (quarry Seal leak, user chose "log for later")

**Acceptance Criteria:**
- Given the rebake, when a path is computed with an all-areas-minus-doors mask through any door, then it is partial (doorways are cut).
- Given 02:00, when the Dock Guard's block starts, then he walks to the deck, unlocks and opens `HiddenDoor`, enters, and the door is closed and locked behind him; at 03:00 he leaves the same way.
- Given the player is chased by an NPC through an unlocked door, then the NPC opens it and follows.
- Given a spider chases the player, when the player goes through any door, then the spider doesn't follow.
- Given the doorman doesn't exist yet, then the meeting trigger is untouched and P8 still owns its routine.

## Design Notes

The hidden door is the one doorway the probe can't solve: no NavMesh between the lake wall and the net frame (0.95 m, eroded 0.3 m per side). Its link runs from the basement to an authored deck end past the nets' east end, through a via point outside the door.

Links, not carving: a link's `area` changes at runtime, so a lock state change re-gates pathing without a rebake, and the area mask is per agent. Key slots are assigned at runtime from the scene's locks, so a new key needs no setup.

## Verification

**Commands:**
- Unity Test Runner EditMode (`run_tests`) -- `DoorNavRulesTests`, `GangHousePrefabTests`, the whole EditMode suite green

**Manual checks:**
- Play mode, clock at 01:58: watch the Dock Guard cross `HiddenDoor` in and back out; the door ends closed + locked; save/load mid-passage restores closed + locked.
- Paths through `CellarDoor` complete for WarehouseGuard (holds its key), partial for Warden.

## Suggested Review Order

**The crossing (entry point)**

- NPC-side crossing: unlock, open, wait for the swing, walk via points, complete the link.
  [`NpcDoorUser.cs:101`](../../Assets/_Game/Scripts/World/NpcDoorUser.cs#L101)

- Per-agent gating: Door area plus the areas of carried keys, polled every second.
  [`NpcDoorUser.cs:87`](../../Assets/_Game/Scripts/World/NpcDoorUser.cs#L87)

- Abort conditions: disabled, warped, knocked out or dead.
  [`NpcDoorUser.cs:172`](../../Assets/_Game/Scripts/World/NpcDoorUser.cs#L172)

- Warps re-issue the destination so the brain doesn't read them as arrival.
  [`NpcDoorUser.cs:177`](../../Assets/_Game/Scripts/World/NpcDoorUser.cs#L177)

**Door links and areas**

- Runtime link across the closed leaf, ends probed or authored.
  [`DoorNavLink.cs:72`](../../Assets/_Game/Scripts/World/DoorNavLink.cs#L72)

- Area follows the lock, deferred while an NPC holds the door (link rebuild).
  [`DoorNavLink.cs:167`](../../Assets/_Game/Scripts/World/DoorNavLink.cs#L167)

- Leaf measured in its authored closed pose, whatever the door's state.
  [`DoorNavLink.cs:108`](../../Assets/_Game/Scripts/World/DoorNavLink.cs#L108)

- Key → DoorKeyN area slots, first come, reset on play.
  [`DoorNavAreas.cs:52`](../../Assets/_Game/Scripts/World/DoorNavAreas.cs#L52)

**Restoring the door**

- Ref-counted passage; the first NPC (or first after a take-over) snapshots.
  [`DoorInteractable.cs:170`](../../Assets/_Game/Scripts/World/DoorInteractable.cs#L170)

- Last one through: refresh the link area, then restore once the doorway clears.
  [`DoorInteractable.cs:193`](../../Assets/_Game/Scripts/World/DoorInteractable.cs#L193)

- Close and relock as found; no relock with the player within 6 m.
  [`DoorInteractable.cs:219`](../../Assets/_Game/Scripts/World/DoorInteractable.cs#L219)

- Player or latch take-over cancels the NPC restore.
  [`DoorInteractable.cs:242`](../../Assets/_Game/Scripts/World/DoorInteractable.cs#L242)
  [`DoorLatch.cs:59`](../../Assets/_Game/Scripts/World/DoorLatch.cs#L59)

- Saves store the found state during a passage.
  [`SaveableObject.cs:70`](../../Assets/_Game/Scripts/World/SaveableObject.cs#L70)

- Lock() and LockChanged, same-system only.
  [`Lockable.cs:33`](../../Assets/_Game/Scripts/World/Lockable.cs#L33)

**Gang house and animation**

- Hidden door: authored deck end + via point behind the nets.
  [`GangHouseBuilder.cs:470`](../../Assets/_Game/Editor/World/GangHouseBuilder.cs#L470)

- Link crossings animate from the root's displacement, teleports ignored.
  [`HumanoidAIAnimationDriver.cs:102`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs#L102)

**Pure rules and tests**

- Link area and restore decisions, pure.
  [`DoorNavRules.cs:16`](../../Assets/_Game/Scripts/World/DoorNavRules.cs#L16)
  [`DoorNavRules.cs:44`](../../Assets/_Game/Scripts/World/DoorNavRules.cs#L44)

- Rule tests; the gang house test now asserts no TunnelStrip.
  [`DoorNavRulesTests.cs:1`](../../Assets/Tests/EditMode/DoorNavRulesTests.cs#L1)
  [`GangHousePrefabTests.cs:279`](../../Assets/Tests/EditMode/GangHousePrefabTests.cs#L279)
