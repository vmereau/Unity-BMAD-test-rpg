---
note: 12
session: 2026-12-27
recorded: 2026-12-27T17:57:11
type: improvement
system: dialogue
status: done
spec: spec-camp-dialogue-lines-playtest.md
title: "Fabien gives his name when the player only asks if he is alright"
---

# Fabien gives his name when the player only asks if he is alright

![screenshot](012.jpg)

**Summary:** The player asks "Are you alright?" and Fabien starts with "Fabien.", as if he had been asked who he is. The dialogue should be changed so that he doesn't introduce himself straight away.

**Transcript (fr):**
> Ici, la première réponse de ce dialogue ne fait pas de sens car le jour le demande s'il va bien et il répond directement par Fabien, il ne demande pas qui il est et donc le dialogue doit m'amener une miage en conséquence pour d'abord qu'il s'introduise pas directement.

**Context:** Day 1, 10:06 · StartingTown (Kettle Yard) · player (6.2, -0.1, 40.2) facing 81° · nothing aimed at · dialogue with Fabien · menu closed · quests: The Warden's Errand (0/2) · audio 20.5 s

**Warnings / errors since the previous note:**

- 17:56:56 Warning: [NpcVoice] Voice_OldMale1_Finley: clip outdated, its words changed for Text_TentMate_Work #0 "Whatever they tell me, same as you'll be doing. I've been here for years, so if you're looking for a place, ask me. If you want to know about the people here, ask Fabien." — subtitle only
- 17:57:08 Warning: [NpcVoice] Voice_Male3_Philip: clip outdated, its words changed for Choice_BeatenWorker_Greetings #0 "Fabien. And yes, that was the Warden. It's not the first time and I doubt it'll be the last, so don't fret over me. I'll be fine, I just need to sit a while and let the ground stop moving." — subtitle only

**Where to look:** `Data/NPCs/BeatenWorker/Dialogues/Greeting/Choice_BeatenWorker_Greetings.asset`. The player learns his name there today, so check where else it is given. Its voice clip is already outdated (recorded with his old name).
