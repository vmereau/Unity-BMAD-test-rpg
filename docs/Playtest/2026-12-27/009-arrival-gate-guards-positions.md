---
note: 9
session: 2026-12-27
recorded: 2026-12-27T17:52:57
type: improvement
system: npc
status: done
spec: spec-arrival-guards-posts.md
title: "The two arrival gate guards should face the camp and the outside, and move around"
---

# The two arrival gate guards should face the camp and the outside, and move around

![screenshot](009.jpg)

**Summary:** One of the two guards faces a wall. One should look into the camp, and the other should stand in the gateway and look outside. Perhaps their routines could also make them move from time to time, for example up to the top of the towers.

**Transcript (fr):**
> Ici, il faut reprendre la position de ces deux gardes, car il y en a un qui fait face au mur, il faut en faudrait plutôt un qui regarde à l'intérieur du camp et un qui soit positionné dans la porte et qui regarde à l'extérieur. Et peut-être remettre à jour leur routine pour que de temps en temps ils se déplacent, ils aillent en haut des tours, etc.

**Context:** Day 1, 09:32 · StartingTown (the arrival gate) · player (-33.3, 1.2, 33.0) facing 304° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 22.0 s

**Where to look:** `CompanyGuard_ArrivalLeft` / `CompanyGuard_ArrivalRight` at `Spot_ArrivalGuard_Left` / `_Right`. They already climb their towers, but only at night (left 20–02, right 02–08): `Scripts/AI/NPC/CLAUDE.md`.
