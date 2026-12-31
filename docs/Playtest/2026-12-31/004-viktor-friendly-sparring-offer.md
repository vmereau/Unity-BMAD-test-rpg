---
note: 4
session: 2026-12-31
recorded: 2026-12-31T10:16:10
type: improvement
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Viktor should simply offer a friendly sparring match after a long day of walking"
---

# Viktor should simply offer a friendly sparring match after a long day of walking

![screenshot](004.jpg)

**Summary:** Rework Viktor's offer. Remove "we're still friends after it", and have him just ask whether the player would like a little friendly sparring, to loosen up his hands and feet after a long day of walking.

**Transcript (fr):**
> Ici, revoir le dialogue, enlever la partie, lui dit, on est toujours ennemi après le combat et juste dire parce que ça t'intéresserait de faire un petit sparring amical juste pour se dégradir les mains et les pieds après une longue journée de marche.

**Context:** Day 1, 19:48 · StartingTown (the night camp on the pass) · player (-680.2, 60.0, 178.0) facing 6° · nothing aimed at · dialogue with Viktor · menu closed · quests: What Was Sent Ahead (0/1) · audio 18.4 s

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Fighter()`, topic `Fight` (`ask`). The transcript's "ennemi" is a mishearing of "amis": the line on screen says "still friends". "Sitting on salt sacks for three days" doesn't fit a day of walking either, and the sample line in `Data/NPCs/Viktor/CLAUDE.md` repeats the sentence to remove.
