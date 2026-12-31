---
note: 5
session: 2026-12-31
recorded: 2026-12-31T10:17:05
type: bug
system: npc
status: done
spec: spec-pass-evening-playtest-fixes.md
title: "Theo comes over and talks to the player during the fist fight with Viktor"
---

# Theo comes over and talks to the player during the fist fight with Viktor

![screenshot](005.jpg)

**Summary:** While the player was in the fist fight he had just started with Viktor, Theo walked up and opened his dialogue. Theo has to wait until the player is free (his dialogue and the fight over) before he comes to talk.

**Transcript (fr):**
> Ici, j'ai eu un souci. Il y a Theo qui est venu me parler pendant le combat à main nu que je déclenchais avec Victor. Revoir la zone d'interaction de Theo pour qu'il ne puisse pas attendre que le joueur ait fini son dialogue pour que Theo interagisse avec le joueur.

**Context:** Day 1, 19:55 · StartingTown (the night camp on the pass) · player (-674.9, 60.4, 170.4) facing 318° · nothing aimed at · no dialogue · menu closed · quests: What Was Sent Ahead (0/1) · audio 20.8 s

**Where to look:** `Scripts/AI/NPC/NpcApproachTalk.cs`: a fight only stops the walk-up from starting (`TickWatching`). Once Theo is on his way, `TickApproaching` / `OpenTopic` no longer check for one, so a walk-up begun just before the first blow still opens the dialogue. From reading the code, not reproduced. Theo's offer becomes ready in `PassOpening` (`OfferReady`).
