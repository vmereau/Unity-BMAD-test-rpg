---
title: 'Torch key, snoring, sleepers and sparring from the 2026-12-24 playtest'
type: 'feature'
created: '2026-12-24'
status: 'done'
baseline_commit: '1279a3fa'
context:
  - '{project-root}/Assets/_Game/Scripts/Stealth/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Inventory/CLAUDE.md'
---

## Intent

**Problem:** Notes 3, 5, 18 and 21: taking the torch out needs the inventory, the snore is too loud, only Ebb and Gorm ever spar, and running
past a house wakes the people inside.

**Approach:**

| Note | Change |
|------|--------|
| 3 | **T** equips the first torch carried, or puts it away (`ActionBarSystem.ToggleTorch`, same gates as the quick bar). The shield it took the place of comes back with the second press. Listed in Options, Controls |
| 5 | `SleepSound`: volume 0.8 to 0.3, silent from 12 m instead of 22 m. Same clip |
| 18 | `ArenaSparSO` holds pairs. After three bouts the next pair takes the ring: Ebb and Gorm, then two nameless workers who already stand by the pit in the evening (`CampWorker_Quarry`, `CampWorker_Field`). Never Jean |
| 21 | A sleeper with no line of sight to the player hears a run within 1.6 m instead of 4, a walk within 0.8 m instead of 2 (`asleepOccludedHearingFactor` 0.2). In his room nothing changes. People awake hear as before |

## Boundaries

- No new sound: a recorded snore costs ElevenLabs credits, the user decides.
- The real arena fights stay with Ebb, Gorm, Jean and Cassius.
- The two workers get `DetectionRange` 8 like every fighter: at 0 `StartBrawl` refuses them. They now fight back when attacked.
- The nameless workers keep no topic of their own, sparring or not.

## Verification

- Unity EditMode tests: all pass, no `error CS`.
- Play, 19:00: Ebb and Gorm fight three bouts, leave, the two workers walk in and spar, nobody loses health, Jean stays out of the ring.
- Play, key T pressed three times with a torch and a shield carried: torch in hand, shield back on the arm, torch in hand.
- Play, 02:00, six sleepers, the player running for 4.5 s about 3 m away: behind a wall none woke, with a clear view all six woke. Of the 45
  men asleep, 43 have walls that block the line of sight.
- The snore's loudness was set by its numbers (volume, distance), not by ear.
