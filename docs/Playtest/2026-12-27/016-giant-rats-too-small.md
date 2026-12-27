---
note: 16
session: 2026-12-27
recorded: 2026-12-27T18:03:21
type: improvement
system: assets
status: done
spec: spec-giant-rat-size.md
title: "The giant rats are much too small, they should reach a man's knee"
---

# The giant rats are much too small, they should reach a man's knee

![screenshot](016.jpg)

**Summary:** Esteban says the rats come up to the knee, but the model is far smaller. Make them about the size of a dog, at least knee-high on a humanoid.

**Transcript (fr):**
> Ici le modèle d'Era est beaucoup trop petit, il faudrait qu'il soit plus gros. Le chasseur parle d'Era qui arrive jusqu'au genou, donc faire en sorte qu'il soit de la taille d'un chien on va dire, au moins qu'il arrive au genou d'un humanoïde.

**Context:** Day 1, 10:55 · StartingTown (the north lake shore) · player (68.9, 0.9, 81.0) facing 91° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Rats on the Shore (0/1) · audio 14.5 s

**Warnings / errors since the previous note:**

- 18:02:53 Warning: [Combat] Cannot dodge: insufficient stamina

**Where to look:** `Monster_GiantRat Variant`: `CreatureVisual` scale 0.6, body 0.36 m tall (`Prefabs/Entities/Monsters/CLAUDE.md`). Agent size, colliders and the bite hitbox were set for that size. Esteban's line is `Data/NPCs/LeadHunter/Dialogues/Rats/Text_LeadHunter_Rats.asset`.
