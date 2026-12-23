---
note: 1
session: 2026-12-23
recorded: 2026-12-23T02:26:10
type: improvement
system: player
status: done
spec: spec-ladder-walk-up.md
title: The player should walk up to a ladder before getting on, not snap to it
---

# The player should walk up to a ladder before getting on, not snap to it

![screenshot](001.jpg)

**Summary:** When the player uses a ladder from within reach, the character should first walk until he stands facing it,
and only then play the animation of getting on. Today he is moved in front of the ladder while the animation already
plays, which looks like a teleport. Any action should cancel this short walk, as actions do for a player already
holding on to a ladder.

**Transcript (fr):**
> Quand le joueur interagit avec une échelle, et qu'il a une certaine portée de l'échelle, il faut que le personnage se déplace jusqu'à être face à l'échelle avant de déclencher l'animation, où il s'attache à l'échelle. Au lieu de tout simplement le téléporter face à l'échelle en déclenchant l'animation directement. Cette petite marche qui permet d'adapter le modèle de l'humanoïde face à l'échelle doit pouvoir être cancelable avec n'importe quelle action, comme un joueur qui se tient sur une échelle normalement.

**Context:** Day 1, 08:23 · StartingTown (garrison yard) · player (-16.0, 0.2, -31.4) facing 84° · aiming at
`Ladder_Tower (climb)` ("Climb up") · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 40.5 s

**Warnings / errors since the previous note** (not about this remark):
- 02:23:05, 02:23:13 (×2) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 02:23:08 (×4) · Assert · `Assertion failed on expression: 'manager != NULL'`

**Where to look:** `Scripts/Player/PlayerClimbing.cs` and `Scripts/World/Ladders/LadderClimb.cs`: the `GettingOn` stage
slides the body from where it stands to the ladder (`Vector3.Lerp`) with the CharacterController already off and the climb
pose playing. The walk would come before that stage. Jump / Dodge let go on the rungs today, but not during `GettingOn`
(`Scripts/Player/PLAYER_STATES.md` → Climbing). NPCs share `LadderClimb` (`Scripts/World/Ladders/CLAUDE.md`).
