---
note: 18
session: 2026-12-24
recorded: 2026-12-24T15:14:46
type: improvement
system: world
status: done
spec: spec-playtest-2026-12-24-small-changes.md
title: "The arena's sparring should alternate with two nameless workers, not with Jean"
---

# The arena's sparring should alternate with two nameless workers, not with Jean

![screenshot](018.jpg)

**Summary:** Replaces note 17: Jean can't be busy fighting in the arena when the player wants to talk to him or train. Instead, the sparring should alternate with two nameless workers standing near the arena. The real fights stay with Jean, Ebb and Gorm.

**Transcript (fr):**
> Mais à coups de pas pour la note d'avant Jean ne peut pas être occupé à combattre dans la reine si jamais le joueur veut lui parler et s'entraîner il faut donc pas le faire et trouver une autre solution c'est à dire faire alterner disons les combats de sparring avec deux workers nameless qui se situe à côté de la reine mais les seuls vrais combats restent avec jean heb et orn

**Context:** Day 2, 21:36 · StartingTown (above the fight pit) · player (44.5, 0.7, 30.7) facing 98° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), What Harl Took (1/3) · audio 39.3 s

**Where to look:** `Data/Arena/ArenaSpar_Area1` (`ArenaSparSO` holds one fixed pair, Ebb and Gorm) and `ArenaSparring` (`Scripts/World/Arena/CLAUDE.md` → *Sparring*).
