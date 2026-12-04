---
title: 'Per-damage-type defence (slash / blunt / pierce)'
type: 'feature'
created: '2026-12-04'
status: 'done'
baseline_commit: 'af5a4db8'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/balance.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `DamageType` (Blunt / Slash / Pierce) only shapes the hit effect. Defence is still one number: the `defenseBonus` on worn items and the flat `Entity.Armor`. So gear can't protect differently against a sword, a club or an arrow (deferred from spec-combat-hit-effects).

**Approach:** Defence becomes three values, slash / blunt / pierce, on equipable items (armour, shields, rings…) and on `Entity`. Each hit is mitigated by the defender's value for the blow's `DamageType`, using the same `DamageMath.Mitigate` formula as today. Every existing value is copied into all three types, so play balance doesn't change. The item detail panel and the character stats screen show the three values.

## Boundaries & Constraints

**Always:** The mitigation formula stays `DamageMath.Mitigate` (`max(raw − def, raw × minFraction)`, min 1), unchanged. Each current `defenseBonus` / `_armor` value is copied as-is into slash, blunt and pierce, for every asset including zeros. Fall damage stays unmitigated. An NPC shield's bonus still only counts while it isn't in a fists fight.

**Ask First:** Changing any defence value so the types differ. Changing the mitigation formula.

**Never:** Damage-type multipliers or weaknesses. Rewriting item flavour descriptions. Changing `StatType` enum values (serialized). Per-type stance or hit-stop.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Typed hit | Player has slash 10 / blunt 2 / pierce 0, takes a 20 Slash hit | 10 damage (20 − 10) | N/A |
| Same raw, other type | Same player takes a 20 Blunt hit | 18 damage | N/A |
| Arrow | NPC with Entity defence pierce 5 takes a 20-damage arrow | 15 damage | N/A |
| Untyped source | `TakeDamage(amount)` with no attacker or type | Mitigated by the lowest of the three values | N/A |
| Shield on NPC | Kite shield (6/6/6) held, Entity 10/10/10, Blunt hit 30 | 14 damage | Fists fight: shield not counted → 20 |
| Migration | `Armor_CompanyGrunt` had `defenseBonus: 8` | slash 8, blunt 8, pierce 8 | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Combat/DamageType.cs` -- enum; its doc comment says armour doesn't read it yet
- `Assets/_Game/Scripts/Combat/DamageMath.cs` -- `Mitigate` (stays as it is)
- `Assets/_Game/Scripts/Combat/IDamageable.cs` -- `TakeDamage(amount, attacker)` contract
- `Assets/_Game/Scripts/Combat/PlayerCombat.cs:818`, `Scripts/AI/EntityMeleeAttacker.cs:354`, `Scripts/AI/EntityArcher.cs:286` -- the three damage callers; each already has the blow's `DamageType` (contact / `damageType` / Pierce)
- `Assets/_Game/Scripts/Player/PlayerHealth.cs:187`, `Scripts/AI/EntityHealth.cs:199` -- apply mitigation
- `Assets/_Game/Scripts/Player/PlayerStats.cs` -- `Defense`, `ApplyEquipmentBonuses`, `GetStat(StatType.Defense)`
- `Assets/_Game/Scripts/Inventory/EquipmentSystem.cs:229` -- sums item bonuses
- `Assets/_Game/Scripts/AI/NpcArmament.cs:151` -- `ShieldArmorBonus`
- `Assets/_Game/ScriptableObjects/Items/EquipableItemSO.cs`, `ScriptableObjects/Entities/Entity.cs` -- serialized `defenseBonus` / `_armor`
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs:150`, `Scripts/UI/Screens/CharacterStatsUI.cs:147` -- display
- `Assets/_Game/Editor/Characters/CompanyGruntArmorBuilder.cs:110` -- copies `defenseBonus`
- About 48 `.asset` files hold `defenseBonus:` or `_armor:`

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Combat/DamageDefense.cs` -- new `[Serializable]` struct `DamageDefense { int slash, blunt, pierce }` with `Get(DamageType)`, `Lowest`, `Uniform(int)`, `operator +`, `IsZero` -- one type shared by items, entities and the player
- [x] `EquipableItemSO.cs` / `Entity.cs` -- replace `int defenseBonus` with `DamageDefense defense` and `float _armor` with `DamageDefense _defense` (property `Defense`); update tooltips -- the per-type data
- [x] All `.asset` files with `defenseBonus:` / top-level `_armor:` -- YAML-rewrite each into a `defense:` / `_defense:` block with the old value in all three types (script in the scratchpad), then refresh and check the values through Unity -- migration that keeps balance
- [x] `IDamageable.cs` + `PlayerHealth`, `EntityHealth`, test fakes (`HitSweepTrackerTests`, `TargetRegistryTests`) -- the attacker overload becomes `TakeDamage(float amount, GameObject attacker, DamageType type)`; `TakeDamage(float)` uses `Lowest` -- the type reaches mitigation
- [x] `PlayerCombat`, `EntityMeleeAttacker`, `EntityArcher` -- pass the blow's `DamageType` -- wiring
- [x] `PlayerStats`, `EquipmentSystem`, `NpcArmament` (`ShieldArmorBonus` → `ShieldDefense`), `CompanyGruntArmorBuilder` -- carry `DamageDefense`; `GetStat/GetBaseStat(StatType.Defense)` return `Defense.Lowest` -- sums
- [x] `ItemDetailFormatter` -- lines "Slash Defense", "Blunt Defense", "Pierce Defense" (each shown when non-zero, positive polarity) replace "Defense"; `CharacterStatsUI` -- `DEF: S{s} B{b} P{p}` on the existing label -- descriptions
- [x] Tests -- new `DamageDefenseTests`; update `EquipmentStatEffectsTests`, `ItemDetailFormatterTests`; add PlayerHealth / EntityHealth typed-hit cases from the matrix -- coverage
- [x] Docs -- `DamageType` comment, `_bmad-output/balance.md` armour rows, folder CLAUDE.md files (Combat, Items data, AI); mark the deferred-work entry done -- knowledge

**Acceptance Criteria:**
- Given the project compiles, when all EditMode tests run, then all of them pass.
- Given any existing armour, shield, ring or entity asset, when it is inspected after migration, then its slash, blunt and pierce values equal its old single value.
- Given the player wears Company Grunt armour, when the inventory detail panel shows it, then it lists "Slash Defense +8", "Blunt Defense +8" and "Pierce Defense +8", and no plain "Defense" line.
- Given the character stats screen is open with that armour worn, when stats refresh, then the defence label reads `DEF: S8 B8 P8` on one line.

## Design Notes

`DamageDefense` lives in `Game.Combat` next to `DamageType`, and `Game.Inventory` already references combat types in the same assembly. A single field can't be split into three with `FormerlySerializedAs`, so the YAML rewrite is the migration. Entity values are all whole numbers (0–30), so `int` loses nothing. `TakeDamage(float)` uses the lowest of the three because an unknown blow finds the weakest spot. Today all three are equal, so behaviour doesn't change.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass
- `grep -rn "defenseBonus\|^  _armor:" Assets --include=*.asset` -- expected: no matches

**Manual checks:**
- `read_console` shows no deserialization warnings after refresh. The stats screen label fits on one line (screenshot via MCP).

## Suggested Review Order

**Defence data and the rule a hit meets**

- Entry point: one struct holds slash / blunt / pierce defence for items, entities and the player.
  [`DamageDefense.cs:13`](../../Assets/_Game/Scripts/Combat/DamageDefense.cs#L13)

- Shared rule: typed blow meets its type; unknown type meets the lowest value.
  [`DamageMath.cs:22`](../../Assets/_Game/Scripts/Combat/DamageMath.cs#L22)

- Explicit cases; a future enum value falls back to the lowest, not to blunt.
  [`DamageDefense.cs:33`](../../Assets/_Game/Scripts/Combat/DamageDefense.cs#L33)

**Type reaches the victim**

- Contract change: attacker overload now carries the blow's `DamageType`.
  [`IDamageable.cs:30`](../../Assets/_Game/Scripts/Combat/IDamageable.cs#L30)

- NPC side: entity defence plus held shield, picked per type.
  [`EntityHealth.cs:203`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L203)

- Player side: worn-items sum picked per type; formula unchanged.
  [`PlayerHealth.cs:190`](../../Assets/_Game/Scripts/Player/PlayerHealth.cs#L190)

- Player melee and arrows pass the hitbox type / Pierce.
  [`PlayerCombat.cs:818`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L818)

- NPC melee passes the contact's type.
  [`EntityMeleeAttacker.cs:354`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L354)

- NPC arrows are Pierce.
  [`EntityArcher.cs:286`](../../Assets/_Game/Scripts/AI/EntityArcher.cs#L286)

**Sums and serialized data**

- Serialized field replaced; YAML migration copied the old value into all three.
  [`EquipableItemSO.cs:19`](../../Assets/_Game/ScriptableObjects/Items/EquipableItemSO.cs#L19)

- Entity armour field replaced (old values were whole numbers).
  [`Entity.cs:31`](../../Assets/_Game/ScriptableObjects/Entities/Entity.cs#L31)

- Equipment sums per type into PlayerStats.
  [`EquipmentSystem.cs:240`](../../Assets/_Game/Scripts/Inventory/EquipmentSystem.cs#L240)

- `StatType.Defense` reads the lowest type (deferred: decide once types differ).
  [`PlayerStats.cs:131`](../../Assets/_Game/Scripts/Player/PlayerStats.cs#L131)

- Shield defence still dropped in a fists fight.
  [`NpcArmament.cs:148`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L148)

- Sample migrated assets.
  [`Armor_CompanyGrunt.asset:31`](../../Assets/_Game/Data/Items/Armor_CompanyGrunt.asset#L31)
  [`NPC_Cook.asset:19`](../../Assets/_Game/Data/NPCs/Cook/NPC_Cook.asset#L19)

**Display**

- Item panel: one line per type, zeros omitted.
  [`ItemDetailFormatter.cs:153`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L153)

- Stats screen: `DEF: S8 B8 P8` on the existing label.
  [`CharacterStatsUI.cs:151`](../../Assets/_Game/Scripts/UI/Screens/CharacterStatsUI.cs#L151)

**Tests**

- Struct, rule, matrix rows, display format, migrated asset values.
  [`DamageDefenseTests.cs:67`](../../Assets/Tests/EditMode/DamageDefenseTests.cs#L67)

- Player typed-hit cases from the matrix.
  [`EquipmentStatEffectsTests.cs:205`](../../Assets/Tests/EditMode/EquipmentStatEffectsTests.cs#L205)

- NPC shield defence and the fists-fight rule.
  [`NpcArmamentTests.cs:173`](../../Assets/Tests/EditMode/NpcArmamentTests.cs#L173)
