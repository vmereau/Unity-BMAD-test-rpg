# CLAUDE.md — Assets/_Game/Scripts/World/Ladders

> Loaded when Claude accesses files in this folder. Climbable ladders for the player and humanoid NPCs. Namespace `Game.World`.
> Player side: `PlayerClimbing` (`Scripts/Player/PLAYER_STATES.md` → Climbing). Clips and states:
> `Art/Characters/Humanoids/Controllers/CLAUDE.md` → Climb states. Spec: `spec-climbable-ladders-arrival-towers`.

---

## What's here

| File | Role |
|------|------|
| `Ladder` | The scene object (`IInteractable`). Its transform is the middle of the rungs at floor level; its forward is the way a climber faces. Builds its `NavMeshLink` in `Start`. Holds the list of climbers. Not saved. |
| `LadderRules` | Pure rules: clip phase, who may get on, the gap between climbers, when an NPC goes back (`LadderRulesTests`). |
| `LadderClimb` | One climb, player or NPC: getting on → climbing → step onto the deck. The owner calls `Tick`, copies `Position` / `Rotation` to the body, and **must call `End()`**, or the ladder stays taken. |
| `WalkUp` (`Scripts/World/`) | The player's walk to an end before the climb: corners, then the turn to the rungs. Plain logic shared with doors and seats, `PlayerWalkUp` moves the body. |
| `NpcLadderUser` | On `NPC_base Variant`: crosses ladder links, steps aside for others, falls when hit. |
| `LadderSkinSO` (`Data/World/Ladders/LadderSkin_*`) | What a ladder looks like: stringers, rungs, materials. Look only. Three: `PalisadeLog`, `HutWood`, `Iron` |
| `LadderVisualBuilder` (`Editor/World/`) | Dresses a ladder for its height and skin: mesh (`Art/Environment/Camp/Generated/Ladder_<skin>_<mm>`, shared), colliders, outline |
| `LadderConfigSO` (`Data/Config/LadderConfig`) | Speeds, gap, NPC timings; on every `Ladder` and on `NpcLadderUser`. The *Clip* block is written by `Tools/Characters/Build Climb Clips`: never tune it by hand. |

---

## Adding a ladder

1. Drop `Prefabs/World/Ladders/Ladder.prefab`: origin on the floor in the middle of the rungs, forward toward the wall it leans on.
2. In the Inspector set `_height` (the deck above the origin) and `_skin`: mesh, colliders (rungs, plus a trigger above the
   deck so it is found from up there) and outline follow at once. After editing a **skin asset**:
   `Tools/World/Ladders/Refit Ladders In Open Scenes`.
3. NavMesh within 0.6 m of both ends (`FootStand`, `TopStand`: yellow spheres when selected), else one warning and NPCs
   can't use it. Rebake first. The hatch must clear a standing body all the way up.
   The player walks to where the climb starts (`PointAt(0, 0)`, 0.42 m from the rungs, and `TopStand`) when the NavMesh reaches
   within 0.5 m of it; else he slides on.
4. Any height works: the rungs (0.245 m apart, two per 0.49 m loop) are **counted down from the deck** (`LadderRules.RungHeight`),
   none lower than 0.1 m. Every skin puts a rung's top 0.02 m above its height, where soles and palms go.

**Generated sites** name their ladders in the parts file (`ladders`) and dress them through `CampGatesBuilder.BuildLadder(…, skin)`:
with a skin the model's own ladder mesh is hidden, without one it stays. A model's own rungs must follow the same rule.
**New look** = a new `LadderSkin_*` asset (Create → Game/World/Ladder Skin), no code. `T_Iron` is an atlas: metresPerTile 0 and its
plain patch. Leaning ladders (warehouse cellar, quay, fort towers, scaffolds) are scenery: the climb is vertical only.

---

## NPCs

- **The brain stays the only planner.** A ladder is an ordinary off-mesh link in NavMesh area `Ladder` (13). `NpcDoorUser` puts
  that area in the agent's mask while `NpcLadderUser.WantsLadders`; monsters have no `NpcLadderUser`, so they never path over one.
  While `IsOnLadder` the brain does nothing but drive locomotion.
- **Mid-ladder there is no NavMesh.** Anything that sends an NPC after a target goes through `Ladder.ChasePoint` (the end the
  target is making for), never straight to its position. It also keeps a chaser that can't take the ladder (a monster, no link,
  giving way) at its own end: asked for the deck without the ladder, the agent runs to the reachable point nearest the
  deck, which at the arrival towers is outside the fence.
- **Giving way.** An NPC queues `npcQueueTime` at a taken end; blocked mid-ladder by someone coming the other way, or by
  the player hanging still, it climbs back after `npcBlockedTime`. Then `IsGivingWay` for `npcRetryTime`: `EntityBrain.TickGiveWay` stands it at `AsidePoint` and afterwards
  asks for its old destination again; the chasing states get `AsidePoint` from `Ladder.ChasePoint`.
- **`agent.isStopped` means "stay"** to a queuing NPC (talking, swinging): it waits instead of climbing away when
  the ladder comes free, and may turn there (`IsQueueing`, `EntityBrain.TurnTo`). A state that must hold an NPC only has to stop its agent, as everywhere else.
- **A stagger, knockout or death knocks it off** (a hit without a stagger doesn't, as for the player): it falls to the foot, then its reaction runs. A
  body is not sent on to its old destination: an agent can't be stopped on a link, so a corpse would slide along its route.
- An NPC or the player placed elsewhere mid-climb (time skip, load, a story teleport) is off the ladder: the new place wins.
- A save records the floor a climber would stand on: `NpcLadderUser.TryGetStandPoint` (fight record), `PlayerClimbing.TryGetStandPose`.

---

## Code Review Checklist — Ladders

| Severity | Pattern |
|----------|---------|
| HIGH | A `LadderClimb` dropped without `End()`: the ladder stays taken |
| HIGH | New chase / pursuit code calling `SetDestination(target.position)` instead of `Ladder.ChasePoint(target, transform, ladders)` |
| MEDIUM | Moving or turning a body in `Climb_*` other than through `LadderClimb` (the clips have their travel taken out) |
| MEDIUM | A new full-body player state that doesn't refuse `IsClimbing` |
