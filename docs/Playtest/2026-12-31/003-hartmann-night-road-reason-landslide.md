---
note: 3
session: 2026-12-31
recorded: 2026-12-31T10:15:25
type: improvement
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Hartmann: nobody goes on at night because of the storm's landslide, not because of a carter's accident"
---

# Hartmann: nobody goes on at night because of the storm's landslide, not because of a carter's accident

![screenshot](003.jpg)

**Summary:** The reason for not going on tonight should be the storm and the landslide it caused: nobody crosses at night because the road is dangerous and hasn't been made fully safe again.

**Transcript (fr):**
> Ici, la raison serait plutôt concernant l'orage, le glissement de terrain qu'il a eu, personne ne traverse de nuit car le chemin est dangereux, il n'a pas été encore 100% ressécurisé.

**Context:** Day 1, 19:42 · StartingTown (the night camp on the pass) · player (-680.4, 60.6, 173.0) facing 63° · nothing aimed at · dialogue with Sergeant Hartmann · menu closed · quests: What Was Sent Ahead (0/1) · audio 13.2 s

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Sergeant()`, topic `Welcome`, the question "I'd rather go on tonight." (`Tonight`), which now speaks of the missing wall and a carter who fell in spring.
