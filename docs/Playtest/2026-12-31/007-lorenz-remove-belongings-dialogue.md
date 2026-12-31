---
note: 7
session: 2026-12-31
recorded: 2026-12-31T10:18:28
type: improvement
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Lorenz: rework his answer about the player's belongings"
---

# Lorenz: rework his answer about the player's belongings

![screenshot](007.jpg)

**Summary:** Same remark as note 1, for Lorenz: his answer about the belongings must be reworked, because the player's things and those of the other workers stay with the carts in the camp.

**Transcript (fr):**
> Ici encore une fois, on voit la diolo concernant les affaires du joueur, car les affaires du joueur des autres travailleurs restent avec les cartes dans le camp.

**Context:** Day 1, 20:06 · StartingTown (the night camp on the pass) · player (-668.6, 60.0, 178.9) facing 99° · nothing aimed at · dialogue with Lorenz · menu closed · quests: What Was Sent Ahead (0/1) · audio 10.3 s

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Carter()`, topic `Load`, the question "And our things?" (`Things`). `Data/NPCs/Lorenz/CLAUDE.md` also says he is the one who explains the baggage cart.
