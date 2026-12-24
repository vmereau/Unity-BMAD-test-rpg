---
note: 5
session: 2026-12-24
recorded: 2026-12-24T14:50:22
type: improvement
system: assets
status: done
spec: spec-playtest-2026-12-24-small-changes.md
title: "The snoring of sleeping NPCs is too loud"
---

# The snoring of sleeping NPCs is too loud

![screenshot](005.jpg)

**Summary:** The snore heard when an NPC sleeps is too loud. Lower it, and perhaps make a new one with ElevenLabs.

**Transcript (fr):**
> Le son quand les NPC dorment de ronflements est trop fort, il faut penser à l'ajuster et peut-être le recréer avec l'aide de Elevenlabs.

**Context:** Day 2, 09:34 · StartingTown · player (-15.6, 0.6, -44.6) facing 298° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), One Calf Short (0/1), What Harl Took (0/3) · audio 13.5 s

**Where to look:** `SleepSound` (`Scripts/AI/NPC/SleepSound.cs`: volume 0.8, heard up to 22 m by default) on Wilf. `SFX/SFX_Snore_Loop.wav` is a stand-in made in code, to be replaced in place (`Art/Sounds/CLAUDE.md`).
