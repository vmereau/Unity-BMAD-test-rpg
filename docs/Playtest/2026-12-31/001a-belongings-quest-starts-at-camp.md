---
note: 1a
session: 2026-12-31
recorded: 2026-12-31T10:13:43
type: improvement
system: quest
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "The belongings quest should start at the camp, when the baggage cart goes to the dock to be unloaded"
---

# The belongings quest should start at the camp, when the baggage cart goes to the dock to be unloaded

![screenshot](001.jpg)

**Summary:** The player's belongings are supposed to travel with his group, so nothing is missing yet on the pass and the quest must not start there as "find my belongings". It should start when the player reaches the camp and the baggage cart goes to the dock to be unloaded.

**Transcript (fr):**
> Ici il faut retravailler la quête concernant le baggage cartes car les affaires du joueur sont censées rester dans le groupe avec lui. Ce n'est pas un problème, donc d'un il ne faut pas que la quête soit concernant le fait de retrouver ses affaires selon directement. Il faudrait qu'elle se lance quand le joueur arrive au camp et que le baggage cartes lui va au doc pour être déchargé. De deux ici il faut supprimer le dialogue concernant ses affaires et l'introduction du sergent concernant le reste du camp.

**Context:** Day 1, 19:28 · StartingTown (the night camp on the pass) · player (-680.4, 60.6, 173.0) facing 63° · nothing aimed at · dialogue with Sergeant Hartmann · menu closed · quests: What Was Sent Ahead (0/1) · audio 38.3 s

**Warnings / errors since the previous note:**

- 10:12:35 Warning: Mesh 'SM_HayPiles_01a_LOD3' has more materials (2) than submeshes (1)
- 10:12:36 Warning: [Ladder] Ladder_Lime (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)
- 10:12:38 Warning: [NpcVoice] Voice_Male3_Philip: no clip for Barks_Hartmann_ComeIn #1 "You there! Come over to the fire, we're closing the gate!" — subtitle only

**Where to look:** `docs/World/Quests/StolenBelongings.md` and `Quest_StolenBelongings`: the quest starts with the game (`WorldFact_Origin_HadBelongings`) and its journal entries say there is no cart at the camp. The same premise is in `docs/World/player-origins.md` and in Brossard's belongings topic (`Data/NPCs/Warden/CLAUDE.md`). Same change of story as notes 1b and 7.
