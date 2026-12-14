---
title: 'Stop the "Cannot attack" warning spam from menu clicks and sheathed clicks'
type: 'bugfix'
created: '2026-12-14'
status: 'ready-for-dev'
context: ['{project-root}/Assets/_Game/Scripts/Player/CLAUDE.md', '{project-root}/Assets/_Game/Scripts/Combat/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Every left click logs `[Combat] Cannot attack — airborne, blocking or drawing / sheathing` while a menu,
crafting screen or dialogue is open (cursor unlocked) and while the weapon is sheathed (playtest
`docs/Playtest/2026-12-14/010-menu-clicks-trigger-attack-attempts.md`: 70+ warnings in 7 minutes). The gate itself
works (`PlayerStateManager.CanAttack` refuses), but the warning floods the console and the F8 recorder's
`recentLogs` (10 slots), hiding real warnings, and its text names the wrong reasons.

**Approach:** `PlayerCombat.TryAttack` refuses silently when a click is an expected non-attack (player busy: cursor
unlocked, dialogue, scripted hold, down, executing; or not in combat stance), and keeps one warning, naming the actual
reason, for a refusal while the player is trying to fight (airborne, blocking, dodging, switching weapon, swimming,
drinking).

## Boundaries & Constraints

**Always:** Gating is unchanged: `CanAttack()` stays the single source of truth for whether an attack starts. The
reason is picked by a pure static function (testable). The warning message names the first failing condition.

**Ask First:** Making a click with a sheathed weapon draw it.

**Never:** Changing `CanAttack`, `IsBusy` or input map bindings; disabling the Attack action while menus are open.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Menu click | cursor unlocked | no attack, no log | N/A |
| Sheathed click | cursor locked, not in combat stance | no attack, no log | N/A |
| Mid-air | drawn, airborne | no attack, warning "Cannot attack — airborne" | N/A |
| Blocking | drawn, blocking | no attack, warning "Cannot attack — blocking" | N/A |
| Normal | drawn, grounded, free | attack starts | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- `TryAttack` (~L430) logs the warning; called on `Attack.started` and from the combo press buffer (~L1094)
- `Assets/_Game/Scripts/Player/PlayerStateManager.cs` -- `IsBusy` (~L69), `CanAttack` (~L518): `!IsSwimming && !IsDrinking && !IsBusy && !IsAirborne && !IsBlocking && !IsDodging && !IsSwitchingWeapon && IsInCombat`

## Tasks & Acceptance

**Execution:**
- [ ] `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- add `public static string AttackRefusalReason(bool busy, bool inCombat, bool swimming, bool drinking, bool airborne, bool blocking, bool dodging, bool switchingWeapon)`: null when busy or not in combat (silent), else the first failing condition's word ("swimming", "drinking", "airborne", "blocking", "dodging", "drawing / sheathing"), or null when none fails; `TryAttack` calls it when `CanAttack()` is false and warns `Cannot attack — {reason}` only when non-null -- quiet expected refusals, accurate real ones
- [ ] `Assets/Tests/EditMode/` -- tests for the matrix rows through `AttackRefusalReason`

**Acceptance Criteria:**
- Given the Inventory open, when the player clicks 10 times, then no `[Combat]` warning is logged.
- Given the project compiles, when EditMode tests run, then all pass.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS` in the console
