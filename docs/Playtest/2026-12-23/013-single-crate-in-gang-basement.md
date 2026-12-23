---
note: 13
session: 2026-12-23
recorded: 2026-12-23T16:43:10
type: improvement
system: quest
status: done
spec: spec-camp-playtest-fixes.md
title: Only one crate, named "Crate", in the gang's basement
---

# Only one crate, named "Crate", in the gang's basement

![screenshot](013.jpg)

**Summary:** Two crates that open stand side by side in the gang's basement, "Brann's crate" and "Crate". The gold and the
quest item are in "Crate". There should be a single one, named "Crate".

**Transcript (fr):**
> Pourquoi il y a deux caisses ici ? L'une s'appelle Brands Crate et l'autre s'appelle juste Crate et c'est dans Crate qu'on trouve l'or et l'objet de quête. Il ne devrait y avoir qu'une seule caisse qui s'appelle Crate.

("Brands Crate" is "Brann's crate".)

**Context:** Day 1, 08:05 · StartingTown (gang house basement) · player (43.8, -0.5, 53.4) facing 179° · aiming at
`BasementCrate` ("Open", "Crate") · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 16.9 s

**Warnings / errors since the previous note** (not about this remark):
- 16:42:23 (×4) · Assert · `Assertion failed on expression: 'manager != NULL'`
- 16:42:28 · Warning · `[Ladder] Ladder_Hatch (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)`

**Why there are two:** they serve two quests. `BasementCrate` ("Crate") holds the dock tally of `SmugglersTunnel`. `RunCrate`
("Brann's crate") is for Brann's night run (`GangNightRun`) and stays empty until the player accepts it.

**Where to look:** `Scenes/STARTING_TOWN.md` → Gang run, and `BasementCrate` above it. Merging them has to keep: opening is
legal only during the run, the fact set on taking the bundles, the tally's own fact, and the Warden's seizure, which empties
both.
