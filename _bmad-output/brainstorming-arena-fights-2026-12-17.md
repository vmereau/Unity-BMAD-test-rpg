---
title: 'Game Brainstorming Session: Area 1 Arena Fights'
date: '2026-12-17'
author: 'Valentin'
version: '1.0'
stepsCompleted: [1, 2, 3, 4]
status: 'complete'
---

# Game Brainstorming Session: Area 1 Arena Fights

## Session Info

- **Date:** 2026-12-17
- **Facilitator:** Game Designer Agent
- **Participant:** Valentin

---

_Ideas will be captured as we progress through the session._

## Design decisions (Valentin, 2026-12-17)

- The pit is **not illegal**. The Company frowns on it but tolerates it: the workers vent and keep themselves occupied.
- Fights happen at **dusk, after work hours** (not at night).
- The Company's one condition: the workers can still work the next day. As long as they can, it does not intervene.
- Some guards even bet on the outcomes.

Updated to match: `area-001-company-encampment.md`, `narrative-design.md`, the lakeside note in `layout.json` / `layout.seed.json`.

## Facts from the current build

- NPC day routines mostly end at 21:00; sunset is 22:00 with a one-hour twilight fade (`DayNightConfigSO`).
- The pit's fires use `ClockNightLight`, so they fade in from 21:00 to 22:00.
- One game hour is about 7.5 real minutes (180-minute day).

## Brainstorming Approach

**Selected Mode:** Guided

**Techniques:** Player Fantasy Mining, Failure State Design, Emergence Engineering, Economy Thought Experiments, Player Agency Moments, Emotion Targeting

**Focus Areas:** rules, opponent ladder, rewards, betting, reputation, Company tolerance, Kingpin and Fighter arcs

## Ideas

### Player Fantasy Mining

1. The player arrives in the camp as a nobody, comes across the pit and learns he is allowed to take part.
2. A ranked ladder: as a nobody he must fight the lowest-ranked fighters before he may face better ones.
3. The ladder is a quest chain that ends with the fight against the champion; beating him means besting the arena.
4. The champion is the Arena Fighter of `narrative-design.md`.
5. Three fighters must be beaten before the champion: four fights in all.
6. The first opponent is a worker who needs the money.
7. After the title, some NPCs acknowledge it. No larger consequences.
8. **Purpose of the feature:** a way for the player to earn money and experience through skilled fist fights. This sets the scope.

### Rules, stakes and failure

9. Skill first: parry and dodge matter, and perfect play lets the player beat harder fighters without getting stronger.
10. A small entry fee per fight; the winner gets it back with a bonus.
11. The player can retry as long as the evening's window is open.
12. Losing costs the entry fee, and the opponent loots the player as in a normal fight.
13. Winning lets the player loot his opponent.
14. Drawing a weapon or leaving the arena cancels the fight at once and forfeits the fee. He can try again.
15. No rematches and no challengers after the title, for now.
16. XP is paid once per man (knockout) and once per quest (fight won).
17. The player must undress (no armour) to fight.
18. Consumables are allowed during a fight, and later fighters may use them too.

### Deeper fist fighting (new combat systems)

19. A strong attack or a kick that breaks a block and staggers the opponent.
20. That attack could knock him down when his stamina is empty or drained enough (compare the two-handed weapon rule).
21. A fistfighting skill that unlocks a longer combo (4 hits).
22. The skill may also give a better stance, perhaps quicker attacks (undecided).
23. Harder fights come from better AI, not only more damage and health.
24. **Kick skill** (one tier only): a special attack that breaks stance and drains stamina, made for enemies who block constantly.
25. **Fistfighting skill** (tiers): unlocks the fourth attack of the combo. The other tiers are still to define.
26. A **trainer NPC** near the arena teaches both, perhaps only after the first win ("proving ourselves").
27. The player takes his armour off himself and cannot start a fight while wearing any.

### Flow of a fight

28. The player talks to the **organiser** and pays the fee.
29. A scripted sequence starts: the fighter walks into the arena and waits for the player.
30. The player talks to the fighter. The line that starts the fight only appears if he meets the requirements (no armour, no weapon).
31. Selected NPCs from nearby go to the stands and watch.
32. Spectators may have animations and barks that comment on the fight as it goes.

### Fighter AI

33. Harder fighters have more health and damage, **and** gain tools: the kick, the fourth combo hit, consumables.
34. The champion uses all three, and punishes the player when he retreats or tries to heal.

_Assumption to confirm: the player cannot bet on other men's fights._

### The people

35. **Organiser:** works for the Kingpin and watches from the arena's entrance. The Kingpin stays in his box.
36. **Fighter 1:** the worker who needs the money.
37. **Fighter 2:** a heavy quarryman, slow, whose hits break you. The answer is to dodge.
38. **Fighter 3 = the Arena Fighter:** still an active fighter, also the trainer (kick, fistfighting), and the future companion. _Replaces idea 4: he is not the champion._
39. **Champion:** a new character, close to the Kingpin, a gang member and an arrogant asshole.

### Fistfighting tiers

40. Besides the fourth hit, the tiers give cheaper stamina and more damage.
41. Quicker attacks are wanted but still need designing.

_Technical note on 41:_ a higher clip speed would carry the hit events, combo window and travel with it, since they live in the clip. It also shortens the wind-up and the combo input window. Option to compare: keep the strike, and shorten only the recovery between hits. Attack speed has no setting today.
42. The kick animation comes from Mixamo. The fourth hit still needs a source.

## Session Summary

- **Core:** a dusk ladder of four fist fights (worker, quarryman, the Arena Fighter, the Kingpin's champion) that pays money and XP for skilled play.
- **Runner-up:** deeper fist combat (kick, fourth hit, fistfighting skill), which improves every brawl in the game.
- **Key insight:** the man who teaches the kick is the third opponent. The player uses the kick on him, then on the champion.
- **Next:** `specs/spec-arena-fights/`, in three builds: fist combat, the arena, the crowd.
