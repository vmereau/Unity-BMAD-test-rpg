---
title: 'NPC fighting tiers — world NPCs get a tier combat style'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: 'b130acec'
context:
  - '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-arena-fights-3-fighter-ai.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** spec-arena-fights-3 added three tier styles (Untrained / Trained / Expert), playtested on the Sandbox Fighter, but
no world NPC uses them: guards and Ketch use `CombatStyle_CompanyGuard`, the bandit `CombatStyle_Bandit`, Voss fights like a
plain guard, and every civilian has no style (plain chase-and-swing). NPCs should fight according to their lore.

**Approach:** Data only. Point each world NPC's `NPCEntity._combatStyle` at its tier asset and set `_comboHitsMax` to the
tier's length (Untrained 2, Trained 3, Expert 4); `_comboHitsMin` stays as it is. Approved assignment (user, 2026-12-18):

| Tier | NPCs (folder) | Combo max |
|---|---|---|
| Untrained | BarnWorker, BeatenWorker, FieldHand, KitchenHand, QuarryWorker (passive workers), TentMate, TimberBoss, BlackSmith, Cook, Storekeeper, FarmReeve, QuarryOverseer | 2 |
| Untrained | WarehouseManager (a weak clerk) | stays 1 |
| Trained | BarnGuard, DockGuard, GateGuard, RacketGuard, WarehouseGuard, CompanyGuard ×2 (arrival), GangDoorman, StashOwner, LeadHunter, Bandit | 3 |
| Expert | Warden (Voss; armed → clamped to 3 by code, 4 in a fists brawl) | 4 |

## Boundaries & Constraints

**Always:** tiers stay data (no tier enum or tier logic in code). Edit the assets through Unity (`SerializedObject`), not raw
YAML. `.meta` files untouched.

**Ask First:** editing `StartingTown.unity`; changing any value inside a `CombatStyle_*` asset; changing an NPC's tier
from the table above.

**Never:** touch monsters (`Data/Enemies/EnemyType_*`, no tactics) or the Sandbox NPCs (`SandboxFighter` keeps its dev
menu tier; Mark / Merchant / Trainer are dev props). Never delete `CombatStyle_CompanyGuard` / `CombatStyle_Bandit` (kept,
now unused; `FighterAiTests` still checks they have no tools).

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/NPCs/*/NPC_*.asset` -- `_combatStyle`, `_comboHitsMin` / `_comboHitsMax` (`Entity.cs` fields)
- `Assets/_Game/Data/Entities/CombatStyles/CombatStyle_{Untrained,Trained,Expert}.asset` -- the tier styles (read only)
- `Assets/_Game/ScriptableObjects/Entities/Entity.cs` -- `CombatStyle`, `ComboHitsMin/Max` accessors
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- carries `EntityCombatTactics`; every world NPC is an instance
- `Assets/Tests/EditMode/FighterAiTests.cs` -- tier style tests; pattern for asset-loading tests
- `Assets/_Game/Scripts/AI/NpcArmament.cs` -- `CarriedBow` / `DesiredWeapon` scan the inventory, which also holds a trader's shop stock
- `Assets/_Game/Scripts/AI/COMBAT.md`, `Assets/_Game/Data/NPCs/CLAUDE.md`, `.claude/commands/NPC/create.md`, per-NPC `CLAUDE.md` -- docs

## Tasks & Acceptance

**Execution:**
- [x] 25 `NPC_*.asset` files -- set `_combatStyle` + `_comboHitsMax` per the table, via `execute_code` / `SerializedObject` -- the change itself
- [x] `Assets/Tests/EditMode/NpcFightingTierTests.cs` -- (a) the table: each NPC has its tier style and combo max; (b) sweep: every `NPCEntity` under `Data/NPCs/` except `Sandbox*` has one of the three tier styles and `ComboHitsMax` ≤ its tier length -- catches a new NPC created without a tier
- [x] `Assets/_Game/Scripts/AI/COMBAT.md` -- Fighter tools and tiers: replace "not assigned yet" with the world rule + where the table lives; tactics section: CompanyGuard / Bandit styles now unused
- [x] `Assets/_Game/Data/NPCs/CLAUDE.md` -- "Fighting tier" section: the rule (workers / civilians Untrained, guards / gang / bandits Trained, veterans and leaders Expert), the per-NPC table, the sweep test
- [x] `.claude/commands/NPC/create.md` Step 2 -- set `_combatStyle` to a tier and `_comboHitsMax` to its length (ask which tier)
- [x] each listed NPC's folder `CLAUDE.md` (Bandit has none) -- one Core Identity row: `Fighting tier`
- [x] `Assets/_Game/Scripts/AI/NpcArmament.cs` -- `IsOwnWeapon`: `CarriedBow` and the melee fallback only take weapons of the NPC's `_startingEquipment` (review finding, user decision 2026-12-18); `NpcArmamentTests` +3; doc in `RANGED_EQUIPMENT.md`

**Acceptance Criteria:**
- Given the EditMode suite, when it runs, then `NpcFightingTierTests`, `FighterAiTests` and `NpcArmamentTests` pass.
- Given the Storekeeper (shop stock: bow, arrows, Flamberge) fighting a hostile, when tactics run, then he never takes up a stock weapon.
- Given StartingTown in play, when the player fights a Company guard, then he circles patiently, blocks, and kicks a guard held ~2 s.
- Given StartingTown in play, when the player brawls a civilian (e.g. Gorm Holl, Old Hobb), then he circles briefly and swings wildly, 1–2 hits, rarely blocks.
- Given StartingTown in play, when the player fights Voss and holds block or drinks, then Voss kicks the guard / presses the drink.

## Spec Change Log

- 2026-12-18, review (edge-case hunter): with a style, the Storekeeper's tactics took the bow, arrows and Flamberge from
  his shop stock (same `InventorySystem`). User chose a code fix over leaving him unstyled or editing his stock: NPCs take up
  only weapons of their own loadout. KEEP: the tier table and every asset change as shipped.

## Design Notes

Trained = `CompanyGuard` with block 0.5 (was 0.4), perfect block 0.1 (was 0.08) and the kick, so guards keep their feel.
The bandit becomes more patient (aggression 0.5 vs 0.8) and keeps the same bow values. Civilians with `DetectionRange` 8 go
from the plain chase to tactics (short circling, aggression 0.9); passive workers (`DetectionRange` 0) never fight, so their
tier only shows once something makes them fight (arena rung 1).

Review side effects, accepted: the bandit also drinks at 35 % (was 25 %, he carries a potion), guards better (multiplier 0.7,
arc 60°) and kicks; civilians now share the attack-token cap (2 swing at once, the rest circle); Voss's fists-only beating
of Tam in the arrival sequence rolls 1–4 hits, so Tam goes down a little sooner (user: keep 4).

## Verification

**Commands:**
- Unity `run_tests` EditMode, filter `NpcFightingTierTests` + `FighterAiTests` + `NpcArmamentTests` -- expected: all pass; console free of `error CS`

**Manual checks:**
- User playtest in StartingTown: a guard, a civilian, Voss (dev brawl: `Tools/Combat/Dev/Selected NPC Brawls Player`).

## Suggested Review Order

**Tier assignment (data)**

- The rule and per-NPC table: what each NPC got and why.
  [`CLAUDE.md:108`](../../Assets/_Game/Data/NPCs/CLAUDE.md#L108)

- One example asset: Voss now points at Expert, combo max 4.
  [`NPC_Warden.asset:59`](../../Assets/_Game/Data/NPCs/Warden/NPC_Warden.asset#L59)

- Combat doc: world NPCs now on tiers; old guard / bandit styles unused.
  [`COMBAT.md:88`](../../Assets/_Game/Scripts/AI/COMBAT.md#L88)

**Shop stock is never a weapon**

- Inventory weapons count only if listed in the NPC's own loadout.
  [`NpcArmament.cs:127`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L127)

- Bow lookup filtered (Storekeeper's stock bow ignored).
  [`NpcArmament.cs:120`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L120)

- Melee fallback filtered (ranged switch, waking with the weapon looted).
  [`NpcArmament.cs:352`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L352)

- Rule documented with the NPC equipment notes.
  [`RANGED_EQUIPMENT.md:60`](../../Assets/_Game/Scripts/AI/RANGED_EQUIPMENT.md#L60)

**Guards for later NPCs**

- Sweep: every non-Sandbox NPC needs a tier style within its combo length.
  [`NpcFightingTierTests.cs:64`](../../Assets/Tests/EditMode/NpcFightingTierTests.cs#L64)

- `/NPC:create` proposes a tier and asks the user.
  [`create.md:40`](../../.claude/commands/NPC/create.md#L40)

**Tests**

- The approved table, asserted per NPC.
  [`NpcFightingTierTests.cs:41`](../../Assets/Tests/EditMode/NpcFightingTierTests.cs#L41)

- Stock bow ignored, loadout bow carried, stock sword never taken.
  [`NpcArmamentTests.cs:280`](../../Assets/Tests/EditMode/NpcArmamentTests.cs#L280)
