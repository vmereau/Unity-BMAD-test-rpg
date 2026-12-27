---
note: 17
session: 2026-12-27
recorded: 2026-12-27T18:04:12
type: improvement
system: combat
status: done
spec: spec-untrained-fists-and-club-swing.md
title: "Untrained fists do more damage than the wooden club"
---

# Untrained fists do more damage than the wooden club

![screenshot](017.jpg)

**Summary:** At the very start of the game, fighting with fists does more damage than fighting with a starter weapon such as the wooden club. Find out why: untrained fists should always do less damage than a weapon.

**Transcript (fr):**
> ici je suis au tout début du jeu et se battre au point mais plus de dégâts que se battre avec une arme de départ comme la wooden club. Regardez pourquoi car en étant pas entraîné les points devraient toujours mettre moins de dégâts que si tu peux le joueur porter une arme.

**Context:** Day 1, 11:02 · StartingTown (the north lake shore) · player (100.8, 0.5, 82.5) facing 36° · aiming at `Monster_GiantRat_Shore_D` ("Loot") · no dialogue · menu closed · quests: The Warden's Errand (0/2), Rats on the Shore (0/1) · audio 19.0 s

**Where to look:** The data agrees with the user: fists have a base damage of 10 (`CombatConfig.asset`, `unarmedDamage`), the club 8 and the butcher's knife 9. `_bmad-output/balance.md` gives, at STR 10, 20 / 20 / 30 per blow for fists, 18 / 27 for the club and 19 / 19 / 28.5 for the knife, and says that a starter weapon "hits about like fists". So this was a balance choice to revise. The arena fights are balanced on the fist values.
