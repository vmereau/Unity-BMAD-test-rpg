---
note: 6
session: 2026-12-16
recorded: 2026-12-16T18:53:57
type: improvement
system: ui
status: done
title: Stats tab should list slash, blunt and pierce defense separately
---

# Stats tab should list slash, blunt and pierce defense separately

![screenshot](006.jpg)

**Summary:** The Defense row shows a single number (3) without saying whether it is slash, blunt or pierce; the detail
only appears in the card after clicking the row. The stats list should support sub-rows: Defense, then Slash, Blunt and
Pierce indented below it, each with its value. Possibly collapsed by default and expanded on click, to keep the screen
light.

**Transcript (fr):**
> Longues les défenses dans les stats devraient être composées d'une sous-catégorie en montrant les valeurs slash, blunt et pierce séparément. Actuellement, il faut cliquer sur défense pour avoir la pop-up d'information et voir le détail des statistiques. Ainsi, il y a un 3 qui est affiché, on ne sait pas à quoi ce 3 correspond dans la ligne défense, on ne sait pas si c'est slash, blunt ou pierce. Il faut donc faire en sorte que l'affichage des stats puisse supporter une sous-catégorie et donc avoir défense et un peu en dessous en décalé, indenté, slash, blunt et pierce séparément. Peut-être même le développer quand le joueur clique dessus afin de ne pas surcharger l'interface.

**Context:** Day 1, 09:04 · StartingTown · player (8.5, 0.5, 31.9) facing 254° · nothing aimed at · no dialogue · menu
open on Stats, Defense selected (card: Trained 0, Slash 3, Blunt 3, Pierce 3) · quests: The Warden's Errand (0/2), Five a
Boat (no steps) · audio 54.9 s

**Warnings / errors since the previous note:**
- 18:52:58 (×2) · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 0)`
- 18:52:59 · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 1)`

**Where to look:** `Scripts/UI/Screens/StatsScreenModel.cs` (`Total`: the Defense row shows the lowest of the three values)
and `CharacterStatsUI.cs`.
