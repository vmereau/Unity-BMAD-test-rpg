---
title: "Untrained fists hit softer than any weapon, and the club swings forward"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Untrained fists hit softer than any weapon, and the club swings forward

## Intent

**Problem:** Fists did more damage than a starter weapon, and the club used old attack clips that don't move the body (playtest notes 2026-12-27 / 17 and 19).

**Approach:** Untrained punches do 75 % of their damage; the trained tiers keep theirs. The club plays the sword's fitted cuts, two blows, moved by the clips. Nando, the first arena fighter, has 5 Blunt armor instead of 10, so a newcomer needs 9 punches instead of 14 (8 before).

## Suggested Review Order

- The multiplier
  [`CombatConfigSO.cs:329`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L329)

- The rule
  [`FistfightingRules.cs:64`](../../Assets/_Game/Scripts/Combat/FistfightingRules.cs#L64)

- The club
  [`Archetype_OneHandedClub.asset:37`](../../Assets/_Game/Data/Items/Weapons/Archetypes/Archetype_OneHandedClub.asset#L37)

- The balance sheet
  [`balance.md:129`](../../_bmad-output/balance.md#L129)

- Test
  [`StarterWeaponTests.cs:90`](../../Assets/Tests/EditMode/StarterWeaponTests.cs#L90)

## Checked

`StarterWeaponTests`, `FistfightingTests`, the arena tests. In Play: the club's first cut steps 0.45 m forward and hits. The hatchet keeps the old clips.
