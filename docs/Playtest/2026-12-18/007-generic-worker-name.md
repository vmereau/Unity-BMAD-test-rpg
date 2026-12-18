---
note: 7
session: 2026-12-18
recorded: 2026-12-18T23:58:22
type: improvement
system: npc
status: done
title: Generic Company workers should all be named "Worker"
---

# Generic Company workers should all be named "Worker"

![screenshot](007.jpg)

**Summary:** The nameless workers who hang around the arena in the evening are named after their work site ("Field
Hand", "Quarryman", "Woodcutter"). They should simply be called "Worker", and that name should be the same for every
generic NPC who works for the Company.

**Transcript (fr):**
> Les noms des travailleurs qui traînent au niveau de l'arène de combat le soir devraient juste s'appeler workers au lieu de l'endroit où ils travaillent ou compagnie workers. Ce nom doit être le même pour tous les NPC génériques qui travaillent pour la compagnie.

**Context:** Day 2, 20:02 · StartingTown · player (48.2, 1.2, 40.8) facing 79° · aiming at `CampWorker_Field` ("Talk") · no
dialogue · menu closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 22.2 s

**Where to look:** `entityName` of `Data/NPCs/CampWorker/NPC_CampWorker_Quarry` / `_Timber` / `_Field`
(spec-arena-fights-7-crowd); other generic Company workers in `Data/NPCs/`.

**Done (2026-12-19):** The three camp workers are named "Worker"; no other generic Company worker exists yet (Pim, Gerrit, Bren are named).
