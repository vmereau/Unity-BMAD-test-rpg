---
note: 18
session: 2026-12-27
recorded: 2026-12-27T18:05:23
type: improvement
system: dialogue
status: done
spec: spec-camp-dialogue-lines-playtest.md
title: "Nando says he is waiting for a fight while he works on the quay"
---

# Nando says he is waiting for a fight while he works on the quay

![screenshot](018.jpg)

**Summary:** On the quay by day, Nando answers "Waiting for something?" with "For a fight" and says he fights "here". That answer should be kept for the evening, around the fight pit. By day, while he works, he needs another dialogue about the task he is doing.

**Transcript (fr):**
> Ici, lorsque le joueur interagit en Nando, avec Nando, lorsqu'il se trouve sur les quets des Docs et qu'il demande qu'est-ce qu'il attend, Nando répond qu'il attend un combat. Son dialogue devrait changer selon que si le joueur lui pose cette question en soirée lorsqu'il est autour du Fighting Pit, et en journée, lorsqu'il travaille, il devra avoir un autre dialogue en rapport avec la tâche qu'il devait que l'échancer à voir en cours.

**Context:** Day 1, 11:12 · StartingTown (the warehouse quay) · player (14.9, 0.0, 63.2) facing 263° · nothing aimed at · dialogue with Nando · menu closed · quests: The Warden's Errand (0/2), Rats on the Shore (1/1) · audio 26.1 s

**Where to look:** `Data/NPCs/Ebb/Dialogues/Greeting/` (`Start_Ebb_Greeting`, `Text_Ebb_Greeting`); Nando's files keep the name Ebb. His routine: 06–19 `Spot_Ebb_Quay`, 19–23 `Spot_Ebb_FightersCorner`.
