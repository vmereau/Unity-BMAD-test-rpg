---
title: 'SmugglersTunnel discovery triggers (P4) and the gang basement restricted area (P6)'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: 'bf28a770ca02bc98460278188f88d68744f4645a'
context:
  - '{project-root}/docs/World/Quests/SmugglersTunnel.md'
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
  - '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The smuggling route is built and locked (spec-smuggling-route-locks-and-keys), but nothing records the player finding it: the four discovery facts of SmugglersTunnel don't exist, and the gang basement is open ground with no owner reacting to the player.

**Approach:** Create the four `WorldFact_Smuggling_*` facts and four `WorldFactTrigger`s under the hand-owned `SmugglersTunnel` root (cellar end, mid-tunnel, basement, and the 02–03 meeting). Let `WorldFactTrigger` require several NPCs so the meeting needs both the Dock Guard and the doorman. Add `RA_GangBasement` (always restricted, owner `NPC_StashOwner` by entity) over the basement and the tunnel's gang half, using the existing trespass flow.

## Boundaries & Constraints

**Always:** Keep `WorldFactTrigger._requiredNpc` and its behaviour, so the existing scene triggers need no migration. Extra NPCs share the trigger's placement rule (Anywhere / InRoutineBlock / NearSpot), and every listed NPC must pass. Own the area by `NPCEntity`, never by `Faction_Neutral`, because that would make every neutral worker an owner. Put scene objects only under `SmugglersTunnel` and `RestrictedAreas`, never under a tool-built root (`GangHouse`, `Warehouse`, `Area1_Blockout`). Leave the pre-existing dirty files (TMP fallback font, `StartingTownTerrain.asset`, `Assets/_Recovery/`) untouched and uncommitted.

**Ask First:** Moving or rebuilding any tool-built geometry, or changing NavMesh, NPC routines or `RestrictedArea` code.

**Never:** Create the GangDoorman or GateGuard NPCs (that's P8), give NPCs access to the basement (P5 / P10), or write dialogue or memories.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Two NPCs both there | Hour 2, Dock Guard and doorman alive, both within the spot radius, player in the box | `MeetingSeen` set | N/A |
| One NPC missing | Second NPC absent, unconscious or away from the spot | Not set | N/A |
| Null entry in the extra list | Unassigned slot (the doorman TODO) | Warning in Awake, and the entry is skipped (not counted as passing) | `GameLog.Warn` |
| Extra NPC without `EntityHealth` | Misconfigured | Error, trigger disabled (same as `_requiredNpc`) | `GameLog.Error` |
| Extras with no `_requiredNpc` | Only the list is filled | Gates apply to the listed NPCs | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/WorldFactTrigger.cs` -- polled box trigger with fact, hour and single-NPC gates
- `Assets/_Game/Scripts/World/WorldFactTriggerRules.cs` -- pure gate decisions
- `Assets/Tests/EditMode/WorldFactTriggerRulesTests.cs` -- rules tests
- `Assets/_Game/Scripts/World/RestrictedArea.cs` / `RestrictedAreaRules.IsOwner` -- ownership by entity or faction (no change)
- `Assets/_Game/Data/Facts/` -- the WorldFact assets (three `WorldFact_Smuggling_*` already exist)
- `StartingTown.unity`: `SmugglersTunnel` root (holders), `RestrictedAreas` root (`RA_WarehouseCellar/SideRoom`), `GangHouse` walk boxes `Basement`, `Tunnel_0…5`, `HiddenDoor`, and the tunnel doors

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/World/WorldFactTrigger.cs` -- add `[SerializeField] List<EntityBrain> _extraRequiredNpcs`. Resolve health and routine per NPC in Awake, using the same checks as the single NPC. The NPC gate passes only when every configured NPC passes. A null entry is warned about and skipped. -- lets the meeting need two men
- [x] `Scripts/World/WorldFactTriggerRules.cs` + tests -- add a pure `AllNpcsPass(IReadOnlyList<bool>)` (empty list = true), or something equivalent, and test it -- keeps the AND logic testable
- [x] `Data/Facts/` -- create `WorldFact_Smuggling_CellarEndFound`, `_TunnelWalked`, `_GangEndFound`, `_MeetingSeen` (event keys in the same style as the existing three) -- quest facts
- [x] Scene `SmugglersTunnel/DiscoveryTriggers` -- `CellarEndTrigger` (box in the side room in front of the tunnel door), `TunnelWalkedTrigger` (box across the tunnel's middle, so it can't be skipped), `GangEndTrigger` (basement box), and `MeetingTrigger` (basement box; hours 2→3; `_requiredNpc` = DockGuard, extras = [ ] with a `// TODO GangDoorman` note in STARTING_TOWN.md; NearSpot at `SmugglersTunnel/Spot_SmugglingMeeting`, radius 3) -- P4
- [x] Scene `RestrictedAreas/RA_GangBasement` -- child boxes `Basement`, `TunnelNorthLeg` and `TunnelEastLeg` (the tunnel's gang half: from the leg under the gateway, its midpoint, to the basement), always restricted, `_ownerEntities` = [`NPC_StashOwner`], warnings before fight = 1 -- P6
- [x] Docs -- `FACT_OBJECTS.md` (extra NPCs), `STARTING_TOWN.md` (triggers, area, the doorman TODO; drop "No restricted area yet"), `INTERACTION.md` (list the area, the neutral-owner rule), quest spec P4/P6 marked done

**Acceptance Criteria:**
- Given a new game, when the player walks the route from the cellar side room to the basement, then `CellarEndFound`, `TunnelWalked` and `GangEndFound` are set in that order, each once.
- Given hour 2 and the Dock Guard teleported to the meeting spot (doorman slot empty), when the player enters the meeting box, then `MeetingSeen` is set. Outside the hours, or with the Dock Guard away, it is not set.
- Given Brann moved into the basement at runtime, when he spots the player, then he warns, chases and scolds. When he spots the player again after that, he fights (`ShouldFightTrespasser`).
- Given the player in the cellar's side room, when the Warehouse Guard sees them, then `RA_WarehouseCellar` still applies and Brann's area does not.

## Verification

**Commands:**
- EditMode tests `WorldFactTriggerRulesTests` and `RestrictedAreaRulesTests` via MCP `run_tests` -- expected: all pass
- `read_console` after compile -- expected: no errors, and no new warnings from the triggers except the documented null-slot one (none, since the list is empty)

**Manual checks:**
- Play mode in StartingTown: teleport through each box and check the facts and the `[WorldFactTrigger]` logs. Run the trespass escalation with Brann teleported.

## Suggested Review Order

**Several required NPCs**

- Entry point: one list beside `_requiredNpc`, same placement rule, so existing triggers need no migration
  [`WorldFactTrigger.cs:49`](../../Assets/_Game/Scripts/World/WorldFactTrigger.cs#L49)

- Awake builds the gate list: an empty slot never passes, a repeated NPC counts once
  [`WorldFactTrigger.cs:79`](../../Assets/_Game/Scripts/World/WorldFactTrigger.cs#L79)

- Each poll fills one result per NPC, then a pure AND decides
  [`WorldFactTrigger.cs:159`](../../Assets/_Game/Scripts/World/WorldFactTrigger.cs#L159)

- The pure AND rule (an empty list means no NPC gate)
  [`WorldFactTriggerRules.cs:39`](../../Assets/_Game/Scripts/World/WorldFactTriggerRules.cs#L39)

**Scene wiring (StartingTown, hand-owned roots)**

- Triggers, the meeting spot, the area boxes and the doorman TODO, as documented
  [`STARTING_TOWN.md:615`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L615)

- Neutral owners go in by entity, never by faction; owners hear through floors
  [`INTERACTION.md:87`](../../Assets/_Game/Scripts/World/INTERACTION.md#L87)

**Peripherals**

- AND rule tests
  [`WorldFactTriggerRulesTests.cs:77`](../../Assets/Tests/EditMode/WorldFactTriggerRulesTests.cs#L77)

- Component doc for the extra NPCs
  [`FACT_OBJECTS.md:25`](../../Assets/_Game/Scripts/World/FACT_OBJECTS.md#L25)
