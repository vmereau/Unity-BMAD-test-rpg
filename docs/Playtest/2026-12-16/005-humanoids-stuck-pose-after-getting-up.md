---
note: 5
session: 2026-12-16
recorded: 2026-12-16T18:52:29
type: bug
system: ai
status: done
spec: spec-get-up-clip-rest-pose.md
title: Humanoids get stuck in a chest-out, arms-back pose after getting up
---

# Humanoids get stuck in a chest-out, arms-back pose after getting up

![screenshot](005.jpg)

**Summary:** When a humanoid gets back up from the ground, it stays stuck in a strange pose, chest pushed forward and
arms behind. The transitions between the animations should be smoothed to fix this specific case.

**Transcript (fr):**
> Lorsqu'un humanoïde se relève en étant à terre, il reste bloqué dans une position étrange avec le torse bombé vers l'avant et les bras vers l'arrière. Il faut smooth les transitions entre les animations pour régler ce souci spécifiquement sur ce câlin.

The last word, "câlin", is a mishearing (probably "ce cas-là").

**Context:** Day 1, 08:53 · StartingTown · player (6.6, 0.5, 39.6) facing 316° · nothing aimed at; Tam in view on his feet
at about 15 % health, arms held away from the body · no dialogue · menu closed · quests: The Warden's Errand (0/2),
Five a Boat (no steps) · audio 17.6 s

**Where to look:** `Humanoid_Template.controller`: `Unconscious` / `KnockedDown` → `GettingUp` (0.1 s blend) →
`LockOn Locomotion` (0.25 s blend from 90 % of the clip), and the end pose of `Combat/getting up.fbx`. Timing side:
`EntityHealth` and `CombatConfig.getUpDuration` (2.7 s). The cause isn't confirmed: "stuck" may be more than a short
blend, so reproduce it first (knock an NPC out and watch it get up).
