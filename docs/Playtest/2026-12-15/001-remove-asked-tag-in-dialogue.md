---
note: 1
session: 2026-12-15
recorded: 2026-12-15T16:53:56
type: improvement
system: ui
status: done
spec: spec-drop-redundant-ui-words.md
title: Remove the "ASKED" tag from dialogue options
---

# Remove the "ASKED" tag from dialogue options

![screenshot](001.jpg)

**Summary:** A dialogue option that was already played is greyed out, which is enough to show it. The "ASKED" word at
the right end of the row is redundant and should go.

**Transcript (fr):**
> lorsqu'un dialogue a déjà été joué et grisé pour montrer qu'il a déjà été joué donc le tag asked n'est pas nécessaire

**Context:** Day 2, 02:42 · StartingTown · player (29.7, 3.3, 48.7) facing 35° · nothing aimed at · in dialogue with
Edwy Marl, "What do you guard here?" greyed with ASKED · menu closed · quests: The Warden's Errand (0/2) · audio 11.2 s

**Warnings / errors since the previous note:**
- 16:47:34 · Warning · `Mesh 'SM_RockBench_UV_LOD0' has more materials (3) than submeshes (1)`
- 16:48:41 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassAlert #2 "Who let you in here?!" — subtitle only`
- 16:48:44 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassScold #2 "This place is off-limits. I'm telling you once." — subtitle only`
- 16:48:45 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassWatch #1 "Keep walking. I'm right behind you." — subtitle only`
- 16:49:03 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassAlert #1 "You! Get out!" — subtitle only`
- 16:49:06 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassScold #1 "You've no business here, and you know that. Out." — subtitle only`
- 16:49:07 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassWatch #3 "I'm not going anywhere until you do." — subtitle only`
- 16:50:19 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_Woken #1 "Do you have to stomp about like that? Some of us have work to get up for." — subtitle only`
- 16:51:29 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_SneakWarning #1 "What are you creeping about for?" — subtitle only`
- 16:51:34 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_TrespassPunish #3 "Back again? You'll pay for it this time!" — subtitle only`

The voice warnings predate commit `cd2002d3` (21:59 the same day), whose message says all 84 Sawyer lines are recorded.

**Where to look:** `Scripts/UI/Dialogue/DialogueOptionRowUI.cs` (`_askedWord`), the `Asked` child of
`Prefabs/UI/Dialogue/TopicButtonPrefab`, and the slate builder that creates it; `Scripts/UI/Dialogue/CLAUDE.md`
describes the word. Unavailable rows use the same second colour as asked ones, so without the word the two differ only
by hover (and the cost parts in the danger colour): check that they still read apart.
