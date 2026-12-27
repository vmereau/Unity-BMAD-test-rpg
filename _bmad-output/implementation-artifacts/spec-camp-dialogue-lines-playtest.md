---
title: "Four camp dialogues say what the player asked for"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Four camp dialogues say what the player asked for

## Intent

**Problem:** Playtest notes 2026-12-27 / 11, 12, 15 and 18: Hobb's weapon advice was too precise, Fabien answered "Are you alright?" with his name, Esteban's reason for the rat job made little sense, and Nando talked about fighting while he worked on the quay.

**Approach:** Hobb stays general (workers own no weapons, tools and a wooden club are let pass, there is a branch by the fire); the club now leans on the fire's log seat. Fabien answers the question. Esteban says the rats are a nuisance, that the player is up to it and that he has more important things to do. Nando has a work line by day (06:00 to 19:00) and keeps the fight answer for the evening. The user approved the lines. They are subtitles only until recorded.

## Suggested Review Order

- Hobb
  [`Text_TentMate_Weapon.asset:15`](../../Assets/_Game/Data/NPCs/TentMate/Dialogues/Weapon/Text_TentMate_Weapon.asset#L15)

- Fabien
  [`Choice_BeatenWorker_Greetings.asset:15`](../../Assets/_Game/Data/NPCs/BeatenWorker/Dialogues/Greeting/Choice_BeatenWorker_Greetings.asset#L15)

- Esteban
  [`Choice_LeadHunter_Rats.asset:15`](../../Assets/_Game/Data/NPCs/LeadHunter/Dialogues/Rats/Choice_LeadHunter_Rats.asset#L15)

- Nando by day
  [`Text_Ebb_QuayWork.asset:15`](../../Assets/_Game/Data/NPCs/Ebb/Dialogues/QuayWork/Text_Ebb_QuayWork.asset#L15)

## Checked

Full EditMode suite: 5097 of 5098, the one failure being a list of allowed UpperBody states that did not know the new idles; fixed, and its class passes with `NpcActivityTests` and `CampMarksTests` (98 of 98). `quest_report audit`: no error. In Play: Nando offers the quay line at 08:00 and the fight line at 19:30; Esteban offers his work talk first, then the snares job. The new lines have no voice clip yet.
