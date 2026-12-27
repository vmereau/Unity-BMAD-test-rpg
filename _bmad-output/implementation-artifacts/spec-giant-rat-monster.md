---
title: 'Giant rat: a weak monster in small groups, with raw and roasted meat'
type: 'feature'
created: '2026-12-26'
status: 'done'
baseline_commit: '1ce25d4a'
context:
  - '{project-root}/Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md'
  - '{project-root}/_bmad-output/balance.md'
---

## Intent

**Problem:** The valley has bandits, spiders and wolves, but nothing a new player can beat with bare hands.

**Approach:** `Monster_GiantRat` from the HEROIC FANTASY pack, built like the wolf: level 1, 20 HP, 6 damage (`balance.md`). Five of them on the
lake's north shore (user's choice, 2026-12-26), used by the quest ShoreRats. Each drops one raw rat meat, which roasts at a cooking fire.

## Acceptance

- Rats notice, close in, circle and bite; a bite hurts on flat ground **and on a slope**.
- Bare fists reach and kill them. The corpse can be looted and walked over.
- Pack files untouched: the bite is a project copy with its own hit events.

## Notes from the build

- **A low body collider lifts the player.** At 0.34 m, the capsule copied from the wolf slid under the player on the shore's slope: they
  ended up standing on two rats, out of reach of every bite. It is now a box 0.9 m tall, and `LivingBodyBlocker` turns it off at zero health.
- The wolf's burrow area had been copied into the rat's NavMesh mask: removed (`WolfMeadowTests` caught it).
- The roasted meat's texture and icon are recoloured from the raw ones, without a new generation.

## Verification

EditMode 4,924 / 4,924 (2026-12-26). Play: slope and flat fights logged, a fist fight won, all five killed and reported, loot present.
Not checked: a fight with real input, and sounds.
