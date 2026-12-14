---
note: 10
session: 2026-12-14
recorded: 2026-12-14T20:05:14
type: improvement
system: ui
status: done
spec: spec-drop-esc-enter-caps-from-buttons.md
title: Drop the Esc key cap from the confirm dialog's Cancel button
---

# Drop the Esc key cap from the confirm dialog's Cancel button

![screenshot](010-2.jpg)

**Summary:** In the "Quit without saving?" confirm dialog, the Cancel button carries an inline `ESC` key cap, which
makes the button look odd and cluttered. Remove the cap and keep plain "Quit" and "Cancel" labels, then check every
other button for the same inline key cap and remove it there too.

**Transcript (fr):**
> Le bouton quitter et échappe cancel ne devrait pas avoir la miniature escape pour signifier un raconcié. Le bouton devient trop bizarre et trop surchargé à cause de ça, donc supprimer le ESC du bouton. Juste laisser equit and cancel. Et regardez s'il y a d'autres boutons qui subissent le même problème.

**Context:** Day 1, 08:16 · StartingTown · player (16.7, 0.5, 33.6) facing 50° · nothing aimed at · no dialogue ·
Game Menu open, Quit confirm dialog showing · quests: The Warden's Errand (0/2) · audio 27.5 s

**Warnings / errors since the previous note:**
- 20:00:15 · Warning · `The referenced script (Unknown) on this Behaviour is missing!`
- 20:01:23 · Warning · `The referenced script on this Behaviour (Game Object '') is missing!`
- 20:01:23 · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 20:01:25 · Warning · `Mesh 'SM_RockBench_UV_LOD0' has more materials (3) than submeshes (1)`
- 20:01:26 · Warning ×2 · `BoxCollider does not support negative scale or size.`

**Where to look:** `ConfirmDialogUI` (`Scripts/UI/Screens/ConfirmDialogUI.cs`, prefab `Prefabs/UI/ConfirmDialog.prefab`):
"No is Cancel with an Esc cap", and an Enter cap on the Yes button when the dialog isn't `permanent`
(`Scripts/UI/Screens/CLAUDE.md`). The dialog is shared by Overwrite / Load / Delete / Quit (Game Menu, Main Menu,
Options, save slot list), so one change covers them all. Other key caps to review: the `ESC` cap beside RESUME in the
Game Menu (visible in the screenshot, drawn next to the row rather than inside a framed button). Note 3 already removed
the "ESC Leave" hint from the dialogue box.
