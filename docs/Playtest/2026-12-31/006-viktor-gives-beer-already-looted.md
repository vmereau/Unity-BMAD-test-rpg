---
note: 6
session: 2026-12-31
recorded: 2026-12-31T10:17:41
type: bug
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Viktor still offers his beer after the player took it from him while he was down"
---

# Viktor still offers his beer after the player took it from him while he was down

![screenshot](006.jpg)

**Summary:** After the fight Viktor gives the player his beer as a reward, but the player had already taken it from him while he lay on the ground. Nothing is handed over. He should react to the theft instead.

**Transcript (fr):**
> Ici Victor propose la bière au joueur car pour ce qu'il a gagné, alors que le joueur l'a déjà pris la bière dans un avantage alors qu'il était à terre. On peut voir une réaction en conséquence.

**Context:** Day 1, 20:00 · StartingTown (the night camp on the pass) · player (-678.8, 60.0, 178.5) facing 311° · nothing aimed at · dialogue with Viktor · menu closed · quests: What Was Sent Ahead (0/1) · audio 13.3 s

**Warnings / errors since the previous note:**

- 10:17:38 Warning: [DialogueHandover] Viktor: doesn't carry Beer (any more), nothing to hand over

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Fighter()`, topic `Thanks`, whose only conditions are a won fight and the beer not given yet. `DialogueHandover` logged the warning above when it found no beer on him: here it is about this remark.
