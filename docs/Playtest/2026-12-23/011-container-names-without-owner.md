---
note: 11
session: 2026-12-23
recorded: 2026-12-23T15:40:33
type: improvement
system: world
status: done
spec: spec-camp-playtest-fixes.md
title: "Container names should be generic, without an owner"
---

# Container names should be generic, without an owner

![screenshot](011.jpg)

**Summary:** A container's name shouldn't say whose it is ("Worker's box", "Company chest"). It should only say what the
thing is: Chest, Box, or another generic container word.

**Transcript (fr):**
> Les noms des conteneurs ne devraient pas avoir d'adjectif signifiant leur appartenance comme Worker Box ou Company Chest. Ils devraient simplement s'appeler comme ce qu'ils sont, c'est-à-dire Chest ou Box ou n'importe quel autre contenant générique.

**Context:** Day 1, 21:16 · StartingTown (gang house, by the bunks) · player (45.4, 2.2, 51.7) facing 45° · aiming at
`GangHouseBunkBox` ("Locked", "Worker's box") · no dialogue · menu closed · quests: The Warden's Errand (0/2), Strange
Note (0/0) · audio 20.0 s

**Warnings / errors since the previous note** (not about this remark):
- 15:40:49–15:40:52 (×10) · Warning · `Too many additional punctual lights shadows to look good, URP removed 4–22 shadow maps ...` → [note 18](018-shadow-atlas-warnings-back.md)

**Where to look:** the two worker box prefabs and the names in `Editor/World/InteriorKitBuilder.cs`, then the names set on
instances in `StartingTown`: Edwy's chest, Tam's box, Hobb's box, Bren's box, Pim and Gerrit's box, Dock guard's chest,
Guard's footlocker, Company strongbox, Store chest, Brann's crate, "A crate marked for the barge". Check quest texts that
send the player to a container by its name.
