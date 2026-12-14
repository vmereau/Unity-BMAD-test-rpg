---
title: 'Stop the "Cannot block" warning spam from menu clicks and sheathed clicks'
type: 'bugfix'
created: '2026-12-14'
status: 'done'
route: 'one-shot'
---

# Stop the "Cannot block" warning spam from menu clicks and sheathed clicks

## Intent

**Problem:** Every right click refused by `PlayerStateManager.CanBlock()` logged `Cannot block — airborne, dodging,
drawing / sheathing, or weapon sheathed`, including with a menu or dialogue open (cursor unlocked) or the weapon
sheathed: the same noise `spec-quiet-refused-attack-warning` removed for the left click (its deferred-work follow-up).

**Approach:** Same rule as the attack: a pure `PlayerCombat.BlockRefusalReason` returns null when the press is expected
(player busy or sheathed), else the first failing condition of `CanBlock` (swimming, drinking, airborne, dodging,
drawing / sheathing); `OnBlockStarted` warns `Cannot block — {reason}` only when non-null. The gate is unchanged.

## Suggested Review Order

- Refused press: silent unless a reason is named; `CanBlock()` still decides.
  [`PlayerCombat.cs:355`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L355)

- The pure reason picker, the attack rule minus "blocking" (not a block input).
  [`PlayerCombat.cs:458`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L458)

- Lockstep test against `EvaluateCanBlock` over every flag combination (review finding).
  [`BlockRefusalReasonTests.cs:65`](../../Assets/Tests/EditMode/BlockRefusalReasonTests.cs#L65)

- Folder doc: the rule beside the blocking section.
  [`CLAUDE.md:261`](../../Assets/_Game/Scripts/Combat/CLAUDE.md#L261)
