---
note: 3
session: 2026-12-14
recorded: 2026-12-14T16:59:15
type: improvement
system: ui
status: planned
spec: spec-remove-dialogue-escape-hint.md
title: Remove the "ESC Leave" hint from the dialogue box
---

# Remove the "ESC Leave" hint from the dialogue box

![screenshot](003.jpg)

**Summary:** During a dialogue, the "[ESC] LEAVE" hint in the top-right corner of the dialogue box looks odd and is
badly placed. It should be removed.

**Transcript (fr):**
> Pendant un dialogue, le bouton échappe et livre est bizarre et mal placé, il devrait être supprimé.

**Context:** Day 1, 08:10 · StartingTown · player (-8.9, 0.0, 25.5) facing 103° · nothing aimed at · in dialogue
with Warden Voss (arrival sequence) · menu closed · cursor unlocked · no active quest · audio 12.3 s

**Warnings / errors since the previous note:**
- 16:58:56–16:59:01 · Warning ×7 · `[Combat] Cannot attack — airborne, blocking or drawing / sheathing`

**Where to look:** `Scripts/UI/Dialogue/DialogueUI.cs` (the `"[ESC] LEAVE"` hint field, shown while Escape closes the
dialogue); `Scripts/UI/Dialogue/CLAUDE.md`.
