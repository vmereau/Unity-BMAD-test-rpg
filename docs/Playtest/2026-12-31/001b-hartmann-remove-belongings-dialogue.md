---
note: 1b
session: 2026-12-31
recorded: 2026-12-31T10:13:43
type: improvement
system: dialogue
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Hartmann: remove the answer about the player's belongings"
---

# Hartmann: remove the answer about the player's belongings

![screenshot](001.jpg)

**Summary:** Since the belongings stay with the group (note 1a), Hartmann's dialogue about them has to go, and so does "the sergeant's introduction about the rest of the camp". The user confirmed on 2026-12-31: only the part about the things waiting at the camp; his opening line stays.

**Transcript (fr):**
> Ici il faut retravailler la quête concernant le baggage cartes car les affaires du joueur sont censées rester dans le groupe avec lui. Ce n'est pas un problème, donc d'un il ne faut pas que la quête soit concernant le fait de retrouver ses affaires selon directement. Il faudrait qu'elle se lance quand le joueur arrive au camp et que le baggage cartes lui va au doc pour être déchargé. De deux ici il faut supprimer le dialogue concernant ses affaires et l'introduction du sergent concernant le reste du camp.

**Context:** Day 1, 19:28 · StartingTown (the night camp on the pass) · player (-680.4, 60.6, 173.0) facing 63° · nothing aimed at · dialogue with Sergeant Hartmann · menu closed · quests: What Was Sent Ahead (0/1) · audio 38.3 s

**Warnings / errors since the previous note:**

- 10:12:35 Warning: Mesh 'SM_HayPiles_01a_LOD3' has more materials (2) than submeshes (1)
- 10:12:36 Warning: [Ladder] Ladder_Lime (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)
- 10:12:38 Warning: [NpcVoice] Voice_Male3_Philip: no clip for Barks_Hartmann_ComeIn #1 "You there! Come over to the fire, we're closing the gate!" — subtitle only

**Where to look:** Texts are written by `Editor/NPCs/PassCast.cs`, never in the assets: `Sergeant()`, topic `Welcome`, the question "Where are my things?" (`Things`) and the opening line (`first`).
