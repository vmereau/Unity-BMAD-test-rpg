---
note: 11
session: 2026-12-14
recorded: 2026-12-14T21:20:06
type: improvement
system: player
status: done
spec: spec-adaptive-interior-camera.md
title: Third-person camera hugs the walls in confined interiors
---

# Third-person camera hugs the walls in confined interiors

![screenshot](011-2.jpg)

**Summary:** In a confined interior the third-person camera ends up too close to the walls: in the screenshot the
whole view is log wall and lintel, with the player out of frame. The user asks how to make the camera handle tight
indoor spaces better, and which strategies third-person RPGs commonly use for interior cameras; this needs a short
research / design pass before a spec.

**Transcript (fr):**
> La caméra dans le lieu confiné est trop proche des bords. Comment faire pour améliorer la caméra à la troisième personne pour mieux gérer les espaces confinés en intérieur ? Quels sont les stratégies couramment utilisées dans les jeux de rôle à la troisième personne pour gérer les caméras en intérieur ?

**Context:** Day 1, 08:24 · StartingTown · player (34.9, −1.7, 54.3) facing 278°, below ground level (likely the
warehouse cellar side room, z ≈ 54–55) · camera (34.9, 0.4, 54.5), 2.1 m above the player's feet and almost straight
above them, looking west · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 22.0 s

**Warnings / errors since the previous note:**
- 21:18:27–21:19:26 · Warning ×5 · `[Combat] Cannot attack: insufficient stamina (combo step 0–2)`
- 21:18:28 · Warning · `[Combat] Cannot block: insufficient stamina`
- 21:18:50 · Warning · `[SfxPlayer] Sound cue 'Cue_PerfectBlock' has no clips — silent`
- 21:19:10–21:19:14 · Warning ×3 · `[SfxPlayer] Sound cue 'Cue_WaterSplash' / 'Cue_SwimStroke' / 'Cue_WaterExit' has no clips — silent`

**Where to look:** `Scripts/Player/CAMERA.md` — `CinemachineThirdPersonFollow` with `CameraDistance 4.5`,
`ShoulderOffset (0.3, 0.5, 0)` and collision through its `AvoidObstacles` only (radius 0.2); the doc forbids
`CinemachineDeoccluder` / `CinemachineDecollider` (past bugs) and the old pitch-driven `FollowOffset` fake.
`CameraController` / `CameraRigMath` own the zoom writes.

**Common approaches to weigh (for the research pass):** interior volumes that blend to a shorter arm, lower shoulder
offset and wider FOV while the player is inside (trigger boxes per room, or a ceiling raycast); a minimum camera
distance with the player mesh faded or hidden when the arm collapses, rather than letting the camera sit in the wall;
a larger collision radius plus a near-clip tweak so the lens never shows the inside of a log; pulling the camera
along the arm toward the player instead of sliding it sideways; and, in very small rooms, switching to a near first-
person framing.
