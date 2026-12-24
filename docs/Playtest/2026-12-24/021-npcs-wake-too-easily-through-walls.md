---
note: 21
session: 2026-12-24
recorded: 2026-12-24T15:19:18
type: improvement
system: ai
status: done
spec: spec-playtest-2026-12-24-small-changes.md
title: "Sleeping NPCs wake too easily when the player runs past outside"
---

# Sleeping NPCs wake too easily when the player runs past outside

![screenshot](021.jpg)

**Summary:** Running next to houses wakes the people inside too easily. A wall, a door or anything else between the player and the NPC should muffle the steps, perhaps starting with line of sight. Running or walking right next to a sleeper, in the same room and in line of sight, should still wake them. The design rules need another look; the user is open to suggestions.

**Transcript (fr):**
> Ici, le fait de réveiller des NPC en courant à côté des maisons, etc. est trop sensible. Le fait de marcher et courir à côté d'un NPC devrait être attenué par le fait qu'il y a un mur, une porte ou quelque chose qui pourrait bloquer le son entre le joueur et le NPC. Je ne sais pas comment ça pourrait être calculé, mais peut-être commencer par quelque chose avec Line of Sight. Toutes les suggestions sont possibles. Évidemment, si le joueur court ou marche directement à côté d'un NPC dans la même pièce et qu'il y a la ligne de vue, c'est censé le réveiller. Il faut revoir les règles de design de ce côté-là.

**Context:** Day 2, 22:13 · StartingTown · player (3.7, 0.5, 28.9) facing 61° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), Better Work, Better Food (0/4) · audio 51.0 s

**Where to look:** `StealthDetection` and `Scripts/Stealth/CLAUDE.md`. Line of sight already counts: without it, `StealthConfig.asset` halves the hearing radius (`occludedHearingFactor` 0.5), so a run is still heard at 4.5 m through a wall (9 m in the open, walk 4 m). Sleepers use the same radii (`Scripts/AI/NPC/CLAUDE.md` → *Asleep perception*).
