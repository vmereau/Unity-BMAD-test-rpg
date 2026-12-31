---
note: 2
session: 2026-12-31
recorded: 2026-12-31T10:14:51
type: improvement
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Hartmann: his explanation of why the convoy takes the pass isn't needed"
---

# Hartmann: his explanation of why the convoy takes the pass isn't needed

![screenshot](002.jpg)

**Summary:** The answer that explains the road over the pass (the barge, the storm, the blocked river) isn't needed: an introduction cinematic before the gameplay will have explained it. It can probably be removed.

**Transcript (fr):**
> Ici, ce dialogue n'est pas nécessaire non plus car l'explication des chemins via la passe aura expliqué via une cinématique d'introduction avant le début du gameplay, donc elle est possiblement retirée.

**Context:** Day 1, 19:37 · StartingTown (the night camp on the pass) · player (-680.4, 60.6, 173.0) facing 63° · nothing aimed at · dialogue with Sergeant Hartmann · menu closed · quests: What Was Sent Ahead (0/1) · audio 17.6 s

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Sergeant()`, topic `Welcome`, the question "How far is it to the camp?" (`Far`). Lorenz (`River`) and Hartmann's bark on the road (`Slide`) tell the same thing. I found no introduction cinematic in the design documents: until there is one, these lines are the only explanation.
