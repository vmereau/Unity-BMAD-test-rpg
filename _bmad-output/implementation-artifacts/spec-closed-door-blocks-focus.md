---
title: 'Closed doors block interaction focus behind them'
type: 'bugfix'
created: '2026-12-09'
status: 'done'
baseline_commit: '723751e1'
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Looking at a closed door, the focus can jump to an interactable just behind it (item, NPC, container), so the door's "Open" prompt is hard to get (notably the warehouse manager's room door). Cause: the door leaf's collider is on the Interactable layer, and `InteractionSystem.IsOccluded` probes `_occlusionMask` (Default) only, so a closed leaf never hides what is behind it. The sphere cast then hits both, and the smallest angle to the screen centre wins.

**Approach:** Have the occlusion check also treat a **closed** `DoorInteractable` leaf between the probe origin and the candidate as a blocker, unless the candidate is that door or its own `DoorLatch`. An open door, including one still swinging open, never blocks. The check is shared, so both the interaction scan and the name-tag scan get it.

## Boundaries & Constraints

**Always:** "Closed" means `DoorInteractable.IsOpen == false`, read at scan time. Keep the existing Default-layer probe unchanged. Probe the interactable layers with a non-allocating raycast that ignores triggers, over the same length and backoff as today. A candidate the scan starts inside (distance-0 hit, no hit point) still gets the door probe, aimed at its collider's bounds centre (the Default probe stays as is for it). No per-scan allocations. Put the decision rule in pure static code in `InteractionFocus` so it can be tested.

**Ask First:** Moving door leaves to another layer, or editing door prefabs or scenes. Extending the blocking to containers or other interactables.

**Never:** Containers don't block. Items sit on and in them (crates, shelves), and a container hull would hide those items, as convex props already do. No change to `_raycastMask`, to the reach, or to how the best angle is chosen.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Item behind closed door | Leaf closed, item 0.5 m behind it, item nearer screen centre | Door focused, "Open Door" prompt | N/A |
| Behind open door | Same item, door open | Item can be focused as before | N/A |
| Door itself | Candidate is the closed door | Not occluded by itself | N/A |
| Own latch, inside | Locked door with `DoorLatch`, player on latch side | Latch / leaf focus unchanged | N/A |
| NPC behind door | NPC (Interactable) behind closed leaf | No focus, no name tag | N/A |
| Another door's leaf | Closed door A in front of closed door B | Only A can be focused | N/A |
| Item in front of door | Item between player and closed leaf | Item still focusable (probe stops before the leaf) | N/A |
| Point-blank NPC behind door | Player against the closed leaf, NPC's 0.5 m talk capsule reaching through it (scan starts inside it) | Door focused, no Talk | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/InteractionSystem.cs` -- `IsOccluded` (line ~250) is used by both scans; `_raycastMask` = Interactable + Harvestable (Player.prefab bits 768)
- `Assets/_Game/Scripts/World/InteractionFocus.cs` -- pure helpers (`OcclusionProbeLength`), home for the new rule
- `Assets/_Game/Scripts/World/DoorInteractable.cs` -- `IsOpen`; leaf collider on the `Visual` child, layer 8
- `Assets/_Game/Scripts/World/DoorLatch.cs` -- `_door` (private, no getter yet); latch collider on Interactable
- `Assets/Tests/EditMode/InteractionSystemTests.cs` -- existing pure focus tests; physics raycasts work in EditMode (`DockGateTests` pattern, `Physics.SyncTransforms`)
- `Assets/_Game/Scripts/World/INTERACTION.md` -- Occlusion bullet says Interactable-layer objects never occlude

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/World/InteractionFocus.cs` -- add pure `DoorBlocksCandidate(bool doorIsOpen, bool candidateIsDoor, bool candidateIsDoorsLatch)` -- testable rule
- [x] `Assets/_Game/Scripts/World/DoorLatch.cs` -- expose `public DoorInteractable Door => _door;` -- needed for the latch exemption
- [x] `Assets/_Game/Scripts/World/InteractionSystem.cs` -- add a static, testable `IsBehindClosedDoor(origin, direction, length, mask, candidate, buffer)`: `RaycastNonAlloc` on `_raycastMask`, ignore triggers, and for each hit resolve `GetComponentInParent<DoorInteractable>()` and apply the rule. `IsOccluded` returns true when it does. Preallocate a small hit buffer. Fix the Occlusion summary comment -- the actual fix
- [x] `Assets/Tests/EditMode/InteractionSystemTests.cs` -- rule truth table, plus physics cases with a door leaf box and a candidate box: closed blocks, open doesn't, door self, own latch, item in front -- matrix rows
- [x] `Assets/_Game/Scripts/World/INTERACTION.md` -- rewrite the Occlusion bullet: closed doors occlude, other Interactable-layer objects (containers) still don't -- docs
- [x] `_bmad-output/implementation-artifacts/deferred-work.md` -- strike the "door focus stolen" item, pointing at this spec -- backlog

**Acceptance Criteria:**
- Given the warehouse manager's room door closed with something behind it, when the player aims at the leaf from any angle within reach, then the prompt is the door's and never the object's behind it.
- Given the EditMode suite, when it runs, then all existing `InteractionSystemTests` and the new ones pass, with no `error CS` in the console.

## Spec Change Log

- **2026-12-09, review (edge-case hunter), approved by Valentin.** Finding: a sphere-cast hit at distance 0 (the scan starts
  inside the candidate, e.g. an NPC's 0.5 m talk capsule reaching through the leaf while the player stands against the
  door) gets probe length 0, so neither probe ran and the NPC's Talk could still take focus through a closed door at
  point-blank. Amended (frozen block, with the user's OK): *Always* adds the bounds-centre door probe for such hits, and
  the matrix gains the point-blank row. Code kept and patched rather than reverted (user's call). Known-bad state
  avoided: the original bug returning at the distance where the player opens the door. KEEP: the Default probe and its
  own-collider exemption unchanged; the latch exemption; the pure `DoorBlocksCandidate` rule.
- Same review, patches: door probe buffer 8 → 16 (unsorted `RaycastNonAlloc` could drop the leaf in clutter); a physics
  test with door B as the candidate behind door A.

## Design Notes

The extra probe runs only for candidates that the sphere cast already found, at `scanInterval` rate. That is at most one extra raycast per candidate, the same cost as the existing probe. A thin latch collider on the inner face can graze the leaf, which is why the latch is exempt explicitly instead of relying on the 0.05 m backoff.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode, filter `InteractionSystemTests` -- expected: all pass; `read_console` shows no `error CS`

**Manual checks (if no CLI):**
- Play from StartingTown at the warehouse tally room door. Closed: the door prompt holds with an item or NPC just behind it, and no NPC name tag shows through it. Open: what is inside can be focused.

## Suggested Review Order

**Occlusion entry point**

- Both scans call this; the Default probe is unchanged, the door probe runs after it.
  [`InteractionSystem.cs:251`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L251)

- Point-blank overlap: only the door probe runs, toward the candidate's bounds centre.
  [`InteractionSystem.cs:255`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L255)

**Door probe**

- Non-alloc ray on `_raycastMask`; any closed leaf that isn't the candidate (or its latch's door) hides it.
  [`InteractionSystem.cs:286`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L286)

- Bounds centre, not closest point: a capsule reaching through the leaf has its closest point in front.
  [`InteractionSystem.cs:273`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L273)

- The pure rule: closed, not the door itself, not its own latch.
  [`InteractionFocus.cs:56`](../../Assets/_Game/Scripts/World/InteractionFocus.cs#L56)

- New getter for the latch exemption.
  [`DoorLatch.cs:27`](../../Assets/_Game/Scripts/World/DoorLatch.cs#L27)

**Peripherals**

- Buffer of 16, matching the scan buffers; unsorted hits could otherwise drop the leaf.
  [`InteractionSystem.cs:47`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L47)

- Truth table and physics cases (door A/B, latch, open, point-blank capsule).
  [`InteractionSystemTests.cs:339`](../../Assets/Tests/EditMode/InteractionSystemTests.cs#L339)

- Occlusion rules rewritten for the doc readers.
  [`INTERACTION.md:25`](../../Assets/_Game/Scripts/World/INTERACTION.md#L25)
