---
note: 4
session: 2026-12-14
recorded: 2026-12-14T16:59:42
type: bug
system: ai
status: planned
spec: spec-arrival-solo-beating.md
title: Guards join Warden Voss's scripted attack on Tam in the arrival sequence
---

# Guards join Warden Voss's scripted attack on Tam in the arrival sequence

![screenshot](004.jpg)

**Summary:** In the introduction sequence, the guards help Warden Voss when he attacks the NPC Tam. Since this is a
scripted beat, the guards should stay out of it and let Voss act alone.

**Transcript (fr):**
> Pendant la séquence introduction, les gardes assistent le Warden Vos alors qu'il attaque le NPC TAM. Les gardes devraient ne pas aider le Warden Vos car c'est une séquence scriptée.

**Context:** Day 1, 08:14 · StartingTown · player (-8.8, 0.0, 24.8) facing 103° · nothing aimed at · no dialogue ·
menu closed · no active quest · Tam lies knocked down on the platform, the Company Guard bark "Walk, new meat" is
showing · audio 19.0 s

**Warnings / errors since the previous note:**
- 16:59:38 · Warning · `[AI] Target lost — disengaging`
- 16:59:38 · Warning · `[AI] Target lost — disengaging`

The two disengages, 4 s before the note, are probably the two guards dropping Tam as a target once he went down.

**Where to look:** `Scripts/World/Story/CLAUDE.md` (`ArrivalSequence`, event-001); `Scripts/AI/RELATIONS.md`
(mutual defense: what makes the guards join Voss's fight).
