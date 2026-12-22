---
note: 1
session: 2026-12-18
recorded: 2026-12-18T23:54:16
type: improvement
system: scenes
status: done
title: Cut the console spam about reduced light shadow resolution
---

# Cut the console spam about reduced light shadow resolution

![screenshot](001.jpg)

**Summary:** The console fills with the URP warning that additional light shadow resolution was reduced to fit the
shadow map atlas ("increase shadow atlas size"). Find a fix so it stops spamming: a larger atlas, lower shadow
resolutions, or fewer shadow-casting lights in view at once.

**Transcript (fr):**
> Il faut réduire le spam de l'ogue de la console concernant les lights-shadow-resolution avec la ShadowMap, trouver une solution increase-shadow-atlas-size.

"le spam de l'ogue" is read as "le spam de log".

**Context:** Day 2, 09:25 · StartingTown · player (46.2, 0.6, 41.6) facing 69° (by the fight pit's crowd fire) · nothing
aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 15.6 s

**Warnings / errors since the previous note:** (the shadow warning isn't among them: the recorder keeps the last 10)
- 23:46:32–23:47:48 (×6) · Warning · `[NpcVoice] ... no clip for Barks_Crowd_Loss / _Start / _Win ... — subtitle only` (the arena crowd's unvoiced lines)
- 23:47:41 · Warning · `[SfxPlayer] Sound cue 'Cue_Block' has no clips — silent`
- 23:52:05 · Warning · `[Combat] Cannot kick: insufficient stamina`
- 23:52:16, 23:52:22 · Warning · `[Combat] Cannot block: insufficient stamina`

**Where to look:** the additional-lights shadow atlas and shadow resolution tiers on `Assets/Settings/PC_RPAsset`, and the
shadow-casting point lights in StartingTown (fire baskets, lanterns, kit lights: `Scripts/Rendering/CLAUDE.md`,
`Art/Environment/Camp/CLAUDE.md` → kit lights).

**Resolved:** fixed by `708af653`. Checked in Play on 2026-12-22 at 22:30, turning round at the same spot by the crowd's fire: no shadow warning.
