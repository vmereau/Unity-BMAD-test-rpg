---
note: 19
session: 2026-12-27
recorded: 2026-12-27T18:09:22
type: improvement
system: combat
status: done
spec: spec-untrained-fists-and-club-swing.md
title: "The wooden club uses the old attack animations, without a step forward"
---

# The wooden club uses the old attack animations, without a step forward

![screenshot](019.jpg)

**Summary:** The club's attacks look like the old animations, in which the body doesn't move forward. Compare them with the ones used for the butcher's knife and the short sword, which are more recent and better made.

**Transcript (fr):**
> Quels sont les animations d'attaque du wooden cub ? Ça a l'air d'être les vieilles animations où le modèle de l'humanoid ne fait pas de part en avant lorsqu'il attaque. Regardez par rapport aux animations utilisées pour le butcher's knife ou la shortsword qui sont une animation plus récente et mieux travaillée.

**Context:** Day 1, 11:44 · StartingTown (the square) · player (4.5, 0.5, 25.7) facing 210° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Rats on the Shore (1/1) · audio 19.8 s

**Warnings / errors since the previous note:**

- 18:07:12 Warning: [SfxPlayer] Sound cue 'Cue_WaterSplash' has no clips — silent
- 18:07:12 Warning: [SfxPlayer] Sound cue 'Cue_SwimStroke' has no clips — silent
- 18:07:29 Warning: [SfxPlayer] Sound cue 'Cue_WaterExit' has no clips — silent
- 18:09:39 Warning: [Combat] Cannot attack: insufficient stamina (combo step 1)

**Where to look:** Confirmed in the data: `Archetype_OneHandedClub` uses `Axe_AnimatorOverride` with `rootMotionScale` 0 on every attack step (a scripted step), while `Archetype_OneHandedSword`, which the knife uses, has its own clips with `rootMotionScale` 1. `Archetype_OneHandedAxe` (the hatchet) is set up like the club. See also `docs/IDEAS.md` → *Root motion hybride*.
