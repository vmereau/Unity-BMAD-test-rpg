---
note: 9
session: 2026-12-24
recorded: 2026-12-24T14:56:50
type: improvement
system: ui
status: done
spec: spec-playtest-2026-12-24-fixes.md
title: "In every dialogue, a choice that gives a quest item should say \"Give …\""
---

# In every dialogue, a choice that gives a quest item should say "Give …"

![screenshot](009.jpg)

**Summary:** Same problem as note 7, seen with Wat: "(A Pair of Crutches)". As a general rule, a reply that hands over a quest item should say "Give" before the item, not only its name.

**Transcript (fr):**
> Même problème que pour la note précédente, de manière générale, lorsque le joueur donne un objet de quête à travers un dialogue, il ne faut pas juste le nom de l'objet quête entre-parantel, il faudrait quelque chose comme give the quest object.

**Context:** Day 2, 10:26 · StartingTown (Wretches' Corner) · player (-9.0, 0.6, 35.2) facing 306° · nothing aimed at · dialogue with Wat · menu closed · quests: The Warden's Errand (0/2), One Calf Short (0/1), A Pair of Crutches (0/1), What Harl Took (0/3) · audio 20.0 s

**Where to look:** Same place as [note 7](007-give-item-choice-label-pim.md): `DialogueOptionFormat.ChoiceCostLabel`.
