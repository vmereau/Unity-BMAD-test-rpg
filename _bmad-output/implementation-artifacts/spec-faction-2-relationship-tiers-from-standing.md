---
title: 'Faction 2 — relationship tiers derived from standing'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'dd39c78de4ac8c803ddd161fe2cba11f3b8bc9a1'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An NPC's tier toward the player, and whether it fights the player, come only from the faction lists (`_hostileFactions` / `_alliedFactions`). Joining a faction or changing standing (story 1) therefore changes nothing in play.

**Approach:** For factions in the `FactionCatalog`, the player's effective standing becomes the only source of hostility with the player and of the tier: Hostile → Hostile; Shunned, Neutral, Former member → Neutral; Friendly, Member → Friendly. Factions outside the catalog keep today's list rule. One shared check, in `PlayerRelationship`, replaces every faction-list hostility read that can involve the player. Story 2 of `spec-player-faction-system` (CAP-4).

## Boundaries & Constraints

**Always:**
- The player keeps `Faction_Player`.
- Roster-agnostic: no faction identity in code.
- A catalog faction ignores every list entry between it and the player's faction, in both directions and in both lists.
- Per-NPC overrides (`NPCEntity._playerRelationship`) still beat a derived Neutral or Friendly. A Hostile tier is never overridden: hostility is faction-wide (the existing rule).
- Read live; never cache the tier or the hostility. A join, a load or a relation-fact flip shows on the next read; no listener is added.
- No player registered, no `WorldStateManager` or no catalog → today's list rule.

**Ask First:** Changing a faction asset's lists or the catalog's contents. Making an NPC disengage a fight when the standing changes mid-fight.

**Never:**
- Bandits or Monsters added to the catalog.
- Computed facts, dialogue actions or the validator (story 3); Shunned behaviour (4); murder (5); UI (6).
- NPC-vs-NPC combat reading `FactionCatalogSO.AreHostile`.
- Changing `FactionSO.IsHostileTo` / `FactionSO.AreHostile`: they stay the list-only primitives.

## I/O & Edge-Case Matrix

| Scenario | State | Expected |
|---|---|---|
| Member | Member of catalog faction A | A's NPCs are Friendly: friendly assist and grace apply, no attack on sight |
| Friendly | A's standing Friendly | Friendly |
| Neutral-like | A Shunned (earned or derived), Neutral or Former member | Neutral, not hostile |
| Hostile standing | A's standing Hostile | Hostile tier; A's NPCs target the player, lethal blows kill instead of knocking out, no dialogue prompt, lock-on allowed, the player's sleep is blocked nearby |
| Stale list | A lists `Faction_Player` as hostile, standing Neutral | Not hostile; Neutral |
| Override | Member of A; the NPC's active Neutral override | Neutral |
| Override vs Hostile | A Hostile; the NPC's active Friendly override | Hostile |
| Outside the catalog | Bandits / Monsters (lists hostile to the player) | Hostile, as today |
| Not the player | Two NPC factions | List rule, unchanged |
| No state | EditMode, no `WorldStateManager` | List rule |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/PlayerRelationship.cs` -- tier query `Of` + pure `Resolve`; becomes the owner of hostility with the player
- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs` -- `GetEffective`; `IsListed` is private today
- `Assets/_Game/Scripts/AI/TargetRegistry.cs:99` -- `FindClosest` (perception, brain acquisition, witnesses, `SleepSystem`)
- `Assets/_Game/Scripts/AI/FactionMember.cs:71` -- `IsKnockoutPair`
- `Assets/_Game/Scripts/AI/EntityBrain.cs:1226,2281,2309,2527` -- theft witness, member defense, assist opponent, damage reaction
- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs:411`, `EntityArcher.cs:93` -- hit / shot filters
- `Assets/_Game/Scripts/AI/NPC/NPCPresence.cs:62`, `Assets/_Game/Scripts/Player/LockOnSystem.cs:137` -- dialogue gating, lock-on

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Factions/PlayerFactionState.cs` -- make `IsListed(FactionSO)` public: a bool overload with no log. Factions outside the catalog have no standing to read.
- [x] `Scripts/AI/PlayerRelationship.cs` -- add:
  - pure `TierOf(FactionStanding)`;
  - pure `IsHostileTo(self, other, playerFaction, state)`: when exactly one side is `playerFaction` and the other is listed in `state`, the answer is that faction's effective standing == Hostile; otherwise `self.IsHostileTo(other)`;
  - pure `AreHostile` (either direction);
  - live overloads that read `TargetRegistry.Player?.Faction` and `WorldStateManager.Instance?.Factions`.

  `Of` uses the shared check. For a listed faction, `allied` = `TierOf(effective) == Friendly`. `Resolve` is unchanged.
- [x] `TargetRegistry.cs`, `FactionMember.cs`, `EntityBrain.cs`, `EntityMeleeAttacker.cs`, `EntityArcher.cs`, `NPCPresence.cs`, `LockOnSystem.cs` -- replace each code-map list read with the matching `PlayerRelationship` check. Each site must keep its direction: one-way `IsHostileTo` stays one-way, `AreHostile` stays symmetric.
- [x] `Assets/Tests/EditMode/PlayerRelationshipTests.cs` -- cover every matrix row through the pure overloads, with a real `PlayerFactionState` and catalog (pattern: `PlayerFactionStateTests`), plus `TierOf` for all six standings.
- [x] `Scripts/AI/RELATIONS.md`, `Scripts/AI/CLAUDE.md` (`PlayerRelationship` row, Factions & registries, review checklist: a raw `IsHostileTo` / `FactionSO.AreHostile` read where one side can be the player → MEDIUM), `Scripts/AI/KNOCKOUT.md`, `Scripts/AI/NPC/CLAUDE.md`, `Scripts/Factions/CLAUDE.md` -- state the rules above.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then `PlayerRelationshipTests` pass, no existing test regresses, and no `error CS` appears.
- Given a new game in play, when the player is attacked by a monster or bandit near Company NPCs, then nothing changes from today: Company NPCs aren't Friendly (standing Neutral) and Bandits still attack on sight.

## Design Notes

```
hostile(self→other) = listed(npcSide) && one side is playerFaction
                        ? effective(npcSide) == Hostile
                        : self.IsHostileTo(other)
```

The player is identified by `TargetRegistry.Player.Faction`, read at call time. Known limit (agreed): when the standing leaves Hostile mid-fight, the fight isn't cut, but the melee filter stops counting the player, so the NPC may whiff until it disengages. Nothing in slice 1 can cause this: Hostile can't be set until story 3, and only out of combat.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode, `PlayerRelationshipTests`, then the full suite) -- expected: all pass; then reopen the scene.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.

**Manual checks:**
- In play, `TrySetBaseStanding(Company, Hostile)` through `execute_code`: a Company NPC in range engages the player and loses its dialogue prompt. Set it back to Neutral: the prompt returns.

## Suggested Review Order

**Standing-aware hostility with the player (the core)**

- Entry point: the player's side + a catalog faction → standing decides, else the lists.
  [`PlayerRelationship.cs:123`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L123)

- One-way check that replaces `self.IsHostileTo(other)` at every player-facing site.
  [`PlayerRelationship.cs:83`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L83)

- Symmetric check; the standing is resolved once (review fix).
  [`PlayerRelationship.cs:92`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L92)

- Live inputs: the registered player's faction and `WorldStateManager.Factions`, read per call.
  [`PlayerRelationship.cs:50`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L50)

- Catalog membership test the rule hinges on (no log).
  [`PlayerFactionState.cs:47`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L47)

**Tier**

- Standing → tier mapping (Hostile / Neutral / Friendly).
  [`PlayerRelationship.cs:72`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L72)

- Allied = Friendly / Member for catalog factions; `Resolve` keeps Hostile above overrides.
  [`PlayerRelationship.cs:102`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L102)

- `Of` now feeds the NPC override into `TierFor`.
  [`PlayerRelationship.cs:23`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L23)

**Call sites (direction kept)**

- Target scans: inputs hoisted once per scan; drives perception, witnesses, acquisition, sleep.
  [`TargetRegistry.cs:90`](../../Assets/_Game/Scripts/AI/TargetRegistry.cs#L90)

- Knockout vs kill follows the standing.
  [`FactionMember.cs:71`](../../Assets/_Game/Scripts/AI/FactionMember.cs#L71)

- Damage reaction: fight back as hostile or as brawl.
  [`EntityBrain.cs:2527`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2527)

- Theft witness, defend and assist scans.
  [`EntityBrain.cs:1226`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1226)

- Melee and arrow filters.
  [`EntityMeleeAttacker.cs:411`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L411)

- Dialogue gating and lock-on.
  [`NPCPresence.cs:62`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L62)

**Tests**

- Membership beats stale hostile lists.
  [`PlayerRelationshipTests.cs:102`](../../Assets/Tests/EditMode/PlayerRelationshipTests.cs#L102)

- Overrides never calm Hostile.
  [`PlayerRelationshipTests.cs:176`](../../Assets/Tests/EditMode/PlayerRelationshipTests.cs#L176)

- Non-player pairs keep one-way lists.
  [`PlayerRelationshipTests.cs:192`](../../Assets/Tests/EditMode/PlayerRelationshipTests.cs#L192)
