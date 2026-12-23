# Fort Walls Concepts — reference captures, prompts and build brief

> Read when generating or judging a fort walls artwork (C1–C7), or before building the fort's curtain wall, keep,
> gatehouse and postern. Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this
> folder); the ancient layer's status and placeholder rules: `../ANCIENT_CIVILIZATION.md`; the model for a build in
> movable pieces: `GUARD_POST_CONCEPTS.md`. Spec: `spec-area-1-fort-walls`.

The fort stands on the hill south of the camp (`Area1_Blockout/Fort`, plateau at y 10, about 50 × 37 m, around
(25, −52)). Before this pack it was a graybox: box walls with timber hoardings facing the camp and the ramp, a
4 × 4 m box tower, a post-and-lintel cart gate, and a log palisade (`CampEdge/hill-palisade`) round the east and
south rims. The bailey is empty and stays empty in this pass. This pack fixes the look of the walls, the keep and
the gates before the build: seven captures with temporary massing shapes, one image-to-image prompt per capture,
and the facts the build must keep.

---

## The place

- **What was there first.** The plateau is a podium of the vanished civilization: a revetment of huge cut blocks,
  close-fitted, with one band of faded carved signs. It shows wherever the rim falls away: under the keep, under the
  camp-facing walls, at the gatehouse piers, under the wall towers. Nobody alive knows what it carried. (The look is
  the placeholder one of the stele row and the cave: `ANCIENT_CIVILIZATION.md`.)
- **Who built on it.** The Company, in two campaigns. First the side that faces the camp and the ramp: the keep and
  rough grey masonry on the old blocks, with a timber hoarding where the guards watch the square. The back was
  closed cheaply in logs. Now quarry stone comes up the hoists and the back is being finished in stone: the same
  masonry, paler and cleaner, with three low open-backed towers.
- **Build quality.** The best masonry in the valley, and still a working fort: patched, streaked, mortar washed
  out of the joints, timber where stone was too slow.
- **The wall-walk.** All the way round at 4.5 m over the bailey, 1.3 m clear, merlons on the outer side, a pole rail
  on the inner side. Two stone stairs climb to it from the bailey; the keep has a door onto it.
- **The keep.** The Company's eye over the camp and the valley's first landmark: square, about 6 m a side, twice
  as tall as the walls. It stays the only tall shape.
- **The cart gatehouse.** At the top of the ramp: two piers on old blocks, a passage 5.5 m wide, a low chamber over
  it that carries the wall-walk, timber leaves standing open, a fire basket each side.
- **The foot postern.** The old way up from the camp passes between two standing ruin pillars. A lintel block lies
  across them and a timber gallery carries the wall-walk over the ruined stretch.
- **The breach.** On the new east wall one stretch came down (or was never finished): stubs of wall, a slope of
  rubble inside and outside, a pole scaffold with two plank decks, dressed blocks waiting. Whoever climbs the rim
  from outside can scramble in over the rubble: the fort's second way in.
- **At night** fire baskets burn at the gatehouse, a lantern hangs at the postern and one at each stair head.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The Company's masonry**: rough rubble in thick mortar, or roughly coursed squared blocks; how the newer back
   stretch differs (paler only, or also cleaner coursing).
2. **The ancient base**: how tall it reads, how its blocks differ from the masonry above (size, joints, colour),
   whether the band of signs shows from a distance, and where it should show.
3. **The parapet**: stone merlons all round, or timber hoarding on the camp side (one stretch of hoarding is in the
   captures, on the north wall).
4. **The gatehouse**: a low chamber under a board roof over the passage, as captured, or an open fighting deck; the
   shape of the passage's head (flat lintel on corbels, or a round arch).
5. **The keep's top**: open with merlons as captured, or a low roof; windows or plain walls.
6. **The low towers**: open-backed with a timber deck as captured, or simpler widenings of the wall-walk.
7. **How ruined and patched**: how much timber repair, lichen, streaking and fallen stone before it stops reading
   as a held fort.
8. **Night**: fire baskets at the gate and a few lanterns, or more; whether the keep shows a lit window.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Fort/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Fort/`).
4. Generate **C1 first** and judge it before the others: it sets the look the rest must match. If the tool takes a
   second reference image, add the accepted C1 to every later view and append this sentence to the template's
   second line:
   `The second image is a material and construction reference only: copy its stone, timber and details, never its camera or layout.`
5. **C7 is the night view**: it replaces the template's fifth line, as given under the view.
6. Fill the verdict log at the end.

In every capture the terrain, the trees, the rocks, the log palisades, the camp's timber buildings, the two rough
ruin pillars of the postern, the timber cranes and the ramp's rail are real. Every smooth single-coloured shape on
the hill is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat mid-grey walls, blocks and steps | The Company's older masonry: the keep, the walls facing the camp and the ramp, the gatehouse, the stairs |
| Flat pale sand-coloured walls and blocks | The same masonry, newer: the back walls, the three low towers, the breach's stubs, the dressed blocks waiting by the breach |
| Flat dark blue bands and blocks | The ancient cut-stone base under the walls, the keep, the gatehouse piers and the towers; the lintel block over the postern |
| Small grey or sand boxes along the wall tops | Merlons of the parapet |
| Orange-brown boxes, slabs, poles and rails | Carpentry: the hoarding on the north wall, the gatehouse's board roof, gate leaves, the timber gallery over the postern and its legs, the inner pole rail of the wall-walk, tower decks and ladders, the keep's doors, the scaffold |
| Dark grey flattened balls | Fallen stone and rubble at the breach |
| Small yellow boxes | Lights: fire baskets at the gatehouse, lanterns at the postern and the stair heads |

The camp's flags (flat dark-red sheets) and the farm's fields (yellow stripes) are graybox too: this pack does not
redesign them.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for C7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The walls of upright sharpened logs, the timber buildings, the rough stacked-stone ruin pillars, the timber cranes and the pole rail along the road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, band, pole and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove walls, towers or buildings, and add no object where the input shows none.
{VIEW}
The place is the stone fort of a trading company's labour camp, built on the cut-stone platform of a much older vanished people. The flat dark blue bands and blocks are that old platform: huge close-fitted blocks of dark grey stone, each as tall as a man, with knife-thin joints and flat faces, their edges chipped, lichen and moss in the joints, and one single band of faded shallow carved signs running along one course; it is plainly older than everything standing on it. The flat mid-grey walls, blocks and steps are the company's masonry: thick walls of rough-cut grey local stone in uneven courses with wide washed-out mortar joints, larger squared blocks at the corners, rain streaks and soot, patched in places with smaller stone. The flat pale sand-coloured walls and blocks are the same masonry built recently: paler, cleaner stone with fresh lime mortar, not yet weathered. The small boxes along the wall tops are plain square merlons of the same stone with worn caps. The orange-brown boxes, slabs, poles and rails are heavy plain carpentry in weathered wood and pitch-stained dark oak: a covered timber fighting gallery of planks on beams with a board roof, gate leaves of thick planks on blackened iron strap hinges, plank decks, pole rails, ladders, plank doors, a scaffold of lashed poles. The dark grey flattened balls are fallen rough stone and rubble with mortar dust. The small yellow boxes are blackened iron fire baskets and iron lanterns, unlit.
Ground materials. The hilltop is short coarse meadow grass in muted olive and straw colours, uneven and tufted, worn to bare packed earth along the walls and where people walk; never lawn, never bright green. The hill's sides are steep grassy banks with rock showing through. Where the ground meets a wall it is darker, damper and grassier, with nettles and a few fallen stones. Stone chips and mortar dust lie under new work.
Overcast sky, cold diffuse daylight, damp air. Muted earthy palette: stone grays, lichen greens, weathered wood browns, earth browns, olive and straw grass; no saturated colors, no glow.
No round towers, no pointed tower roofs, no spires, no turrets, no gothic windows, no stained glass, no statues, no carved figures, no faces, no heraldry, no banners on the walls, no white plaster, no brick, no polished stone, no light coming from the stone, no new paving, no laid gravel paths, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### C1 — The cart gate from the ramp (the look-setting view)

Input: `refs/C1 cart gate from the ramp ref.png`. Save as `C1 cart gate from the ramp.png`.

```
View from the cart ramp, a few metres below the gate, looking up at the fort's south-west corner. The earth ramp climbs from the right foreground toward the gatehouse in the middle of the picture, with a pole rail along its outer edge on the right. The gatehouse is a squat block of masonry standing on the old platform's dark blocks, which show as a tall base under both its piers; its passage is a dark opening wide enough for a cart, with one gate leaf of thick planks standing open inside it and an unlit iron fire basket on a bracket on each side; above the passage a low chamber under a plain board roof. To the left the fort's west wall runs away along the top of a steep grassy bank, its lower courses the old dark blocks with the band of faded signs, the company's rough grey masonry above, square merlons along the top. Worn earth and cart ruts on the ramp, stone chips at the wall foot. Bare trees and a far mountain slope behind on the right.
```

### C2 — From the camp square

Input: `refs/C2 from the camp square ref.png`. Save as `C2 from the camp square.png`.

```
View at eye level from the camp square, looking south along the cobbled road through the camp's inner log palisade and its open gate. The log walls, the plank roof on the left, the gate posts, the torch on its post and the plain dark-red flags on their poles are finished: keep them exactly as they are. Beyond the gate, on its hill, stands the fort: a tall square keep of rough grey masonry with square merlons, rising from a base of the old dark cut blocks above a steep grassy bank; to its left a stretch of wall with a covered timber fighting gallery on its top, then lower wall. Far left, over the palisade, the top of a low square tower of paler new stone. A leafy tree on the hill between them. Mountain slopes behind, grey sky.
```

### C3 — Along the wall-walk

Input: `refs/C3 along the wall-walk ref.png`. Save as `C3 along the wall-walk.png`.

```
View from the top of the fort's new east wall, standing on the wall-walk and looking north along it. The walk is a strip of pale flagged stone, a little over a metre wide; on the right the parapet with its square merlons of pale new stone, the valley beyond; on the left a rail of weathered poles and the drop into the grassy yard. A few steps ahead the wall is broken: the walk ends at a ragged edge, and against the inside of the gap stands a scaffold of lashed poles with two plank decks, with fallen stone and rubble heaped at its foot and a few dressed pale blocks stacked on the grass in the left foreground. Beyond the gap the wall goes on to a low square tower of the same pale stone, open at the back, with a timber deck under its merlons. On the left across the yard, an older wall of grey masonry on a base of dark cut blocks, with the same pole rail. A leafy tree behind it. Far off on a ridge, a ruined stone arch; forested mountains under a grey sky.
```

### C4 — The back from the farm side

Input: `refs/C4 the back from the farm side ref.png`. Save as `C4 the back from the farm side.png`.

```
View from the farm fields south of the fort, looking up at its back. A steep bank of grass and weathered rock fills the lower half of the picture. Along its top runs the new wall of pale stone with square merlons, and in its middle a low square tower of the same stone stands forward of the wall on a block of the old dark cut stone that shows in the bank's face; a second low tower at the right end. At the far left, lower, the gatehouse of older grey masonry on dark blocks, with its board roof and two unlit iron fire baskets. The yellow and brown stripes at the bottom edge are ridges of a ploughed field with stubble. Tall leafy trees on the right, grey sky.
```

### C5 — The bailey and the west stair

Input: `refs/C5 bailey and west stair ref.png`. Save as `C5 bailey and west stair.png`.

```
View from inside the fort's yard, looking north-west into its corner. On the right stands the keep, a tall square tower of rough grey masonry with square merlons, on a base of the old dark cut blocks; a plank door opens from it onto each wall-walk. From the keep the west wall runs to the left: grey masonry on a low band of the dark blocks, and against its inner face a straight stone stair of worn steps climbing to the wall-walk, with no handrail on its open side and an unlit iron lantern on a post at its head. Along the inner edge of the wall-walk a rail of weathered poles; square merlons along the outer edge. On the right, beyond the keep, the north wall with the back of a covered timber gallery under a board roof. The yard is tufted grass worn to bare earth along the wall and at the stair's foot. Mountain tops over the wall, grey sky.
```

### C6 — Overview

Input: `refs/C6 overview ref.png`. Save as `C6 overview.png`.

```
High view from the north over the whole fort on its flat-topped hill. The wall runs all the way round the hilltop: older grey masonry on the near side and the right side, paler new masonry on the left side and the far side, merlons along its outer edge and a pole rail along its inner edge. At the right front corner stands the tall square keep on its base of dark old blocks. Three low square towers of pale stone with timber decks stand on the pale wall: one at the near left corner, one at the far left, one in the middle of the far side with a stone stair beside it inside. At the far right the gatehouse with its board roof and two open plank leaves; a second stone stair against the right wall. On the near wall, a short covered timber gallery beside the keep, then a timber walkway with rails bridging a ruined gap where two rough ruin pillars and a leafy tree stand. On the left wall, one broken stretch with a pole scaffold, fallen rubble and a few dressed blocks. The yard inside is empty grass worn to earth along the walls: add nothing in it. The rocks, the timber cranes and the log palisade below the near side, the timber buildings and the striped fields beyond stay exactly as they are.
```

### C7 — The camp face at night

Input: `refs/C7 camp face at night ref.png`. Save as `C7 camp face at night.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Night, a little after dusk: a dark blue-grey overcast sky, the fort a dark mass with its outline still readable against it, cold faint light on the rocks. The only warm light is one iron lantern hanging in the postern between the ruin pillars and one small lit window slit high in the keep: small, dull orange, lighting only the stone within a few metres. Muted palette: night blues, stone grays, soot blacks, a little warm fire light; no saturated colors, no glow, no bloom.
```

View paragraph:

```
View from the camp's road below the fort, looking up its north face. In the foreground big grey boulders and a steep cobbled and grassy path climbing between them. Above them, left of the middle, two rough ruin pillars of stacked stone stand either side of the path: the fort's foot entrance, with a single huge dark cut block lying across them as a lintel, and behind it a timber walkway with pole rails bridging the gap in the wall. To the right the wall of rough grey masonry runs on a tall band of the old dark blocks with the faded band of signs, square merlons on top and a covered timber gallery near its right end; at the right edge the keep rises out of the picture on its base of dark blocks. On the left a timber crane with a hanging stone block, a leafy tree, the camp's log palisade, and over it a low tower and wall of paler stone.
```

In this view only, the template's last line loses `no lit lanterns` (the lantern and the window are lit).

---

## Build brief (facts the build keeps)

Measured on the site on 2026-12-14 and on the massing used for the captures (world coordinates, x east, z north).
"Outer" is away from the plateau's middle (25, −52).

| What | Value |
|------|-------|
| Plateau | Flat at y 10 inside the rim; the ground falls to y 0.6–2.7 within 3–6 m outside the lines on the east, south and west, and to y 5–8 on the north |
| Wall lines | The layout's `fort-wall-north`, `fort-wall-east`, `fort-wall-west` and `hill-palisade` points, unchanged (about 1.5 m inside the rim); the wall is centred on them |
| Curtain wall | 1.8 m thick; wall-walk at y 14.5; parapet 0.45 m thick on the outer side, 0.9 m high, merlons 0.95 m wide and 0.9 m higher (tops y 16.3), about one per 1.9 m; inner pole rail 0.95 m over the walk; 1.3 m clear between them; the foot goes 0.6 m under the lowest ground on its outer side |
| Ancient base | To y 10.9 under the older walls (0.9 m showing inside the bailey), 0.18 m proud of the masonry; to y 11.5 under the keep; to y 11 under the gatehouse piers; to y 9.5 under the low towers (showing only in the bank's face) |
| Older masonry | Keep; north line (0.8, −31) → (19.2, −35.0); east line (26.6, −33.4) → (39, −37.7); west line (0.8, −31) → (6.8, −63.9); gatehouse; both stairs |
| Newer masonry | `hill-palisade` line (39, −37.7) → (11.3, −68), the three towers, the breach |
| Hoarding (question 3) | North wall, (7, −31.6) → (11, −33): 1.1 m deep, 2.2 m high over the walk, board roof at y 16.9 |
| Keep (now 8 × 8 m with rooms: `FORT_KEEP_CONCEPTS.md`) | 6 × 6 m centred (0.8, −31), masonry top y 25.7, merlons to y 26.6 (landmark L1's height, unchanged); doors 1 × 2.1 m at y 14.5 onto the west walk (south face) and the north walk (east face) |
| Low towers | 5 × 5 m, centres 1.2 m outside the line at (47.5, −36.5), (43.6, −65), (26, −69.5), facing outward; three walls 0.5 m thick from the walk to y 17.6, merlons to y 18.5, timber deck at y 17.5 with a ladder, open at the back |
| Cart gatehouse | Between (6.8, −63.9) and (11.3, −68): two piers 4.2 × 2.5 m, passage 5.5 m wide, head at y 13.4 (about 3.6 m clear), chamber 3.2 m deep over it from y 14.5 to 17.2, board roof; leaves 2.7 × 3.4 m standing open inside; a fire basket each side of the passage outside |
| Postern | Ruin pillars at (23.3, −34.6) (`CompanyCliff`, hand-built, kept); lintel block 4.2 × 1.6 × 0.9 m at y 13; timber gallery 1.6 m wide at y 14.5 from (19.2, −35.0) to (26.6, −33.4), rails both sides, two legs; a lantern at (22.2, 12.3, −36.2) |
| West stair | Against the west wall's inner face, foot at (1.1, −46.5), climbing north to the walk at z −38.9: 18 steps of 0.25 × 0.42 m, 1.4 m wide, solid masonry under it |
| South stair | Against the south wall's inner face, foot at (36.5, −68.5), climbing west to the walk at x 28.9: same steps (the plan's "near (40, −60)" had no straight run long enough) |
| Breach | East wall, x 48.8, z −45.4..−40.6 (4.8 m): stubs at y 11.4, 10.7 and 12.6, rubble 3 m to each side, scaffold inside (decks at y 12.5 and 14.4, 1.6 × 5.6 m), dressed blocks at (44, −46.5) |
| Lights | Two fire baskets at the gatehouse, a lantern at the postern, one at each stair head; `ClockNightLight` |

Constraints:

- **The keep stays the only tall shape** (spatial principle 1): no wall tower's top above y 19. Sightlines S5
  (arrival gate), S6 (camp square) and S12 (the Tooth) end on the keep; C2 is the check for S6.
- **Ways in that must keep working:** ramp foot → cart gate → bailey, and the postern path between the pillars
  (2.1 m clear under the lintel and under the gallery's bearers). `NpcRoutineSpots/Spot_Warden_Night` (21, 9.7, −34)
  stands just inside the postern: keep 1 m clear round it.
- **The wall must not reach down into the chamber around (−3, −44)** outside the west wall (site file).
- **The hoist's rim frame at (33, −33)** stays outside the east line; the cranes are not moved.
- **The joint with the camp's palisade** is at (39, −37.7), where `outer-fence-5` ends: the stone wall closes
  against its last post. `outer-fence-stub` meets the west wall at (0.6, −52).
- **`hill-palisade`** stays in `layout.json`; Camp Edge counts its 32 panels (082–113) and builds none of them when
  the fort prefab is used, so no later `Panel_NNN` changes name.
- **The breach** is passable by the player (jumping) and closed to agents (a Not Walkable strip across it).
- **Walk surfaces** (wall-walk, gallery, tower backs, stairs, gatehouse chamber floor) are separate boxes from the
  drawn stone; merlons, rails, ladders and the scaffold are Not Walkable or out of the bake.
- **Pieces** (each movable by hand under `Fort/Pieces`): `Keep`, `Wall_North`, `Wall_NorthHoarding`, `Wall_East`,
  `Wall_West_A` / `_B`, `Wall_Back_1..n` (one per straight run), `Tower_NE`, `Tower_SE`, `Tower_S`, `Gatehouse`,
  `PosternBridge`, `Stair_West`, `Stair_South`, `Breach`. The final list is fixed with the build plan.
- **Budget:** 150,000 triangles at full detail (pieces carry LODs). Today: `Fort` 936, `hill-palisade` 33,024.
- **Pack pieces** (CastleOfEternalMists): plain wall panels are about 160 triangles; shaped pieces are heavy at
  full detail (round tower head 32,000, buttress 29,000, stairs 11,500): count before placing.

**Ground brief.** No change in this pass: the fort lies outside every zone of `camp-ground.json` (the nearest
window ends at z 23), and its ground comes with the fort interior pass, when the bailey's buildings and walks
exist. Rubble at the breach, stone chips under new work and worn sills in the gateways are modelled into the
pieces.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| C1 cart gate from the ramp | 2026-12-15 (user) | yes, the look | **Carry:** the whole vibe. Old base of big dark blocks (three to four courses, each about 0.5 m) with one carved band, flush joints, moss on the top ledge; above it roughly squared grey stone in uneven courses, larger quoins at the gatehouse corners, a thin string course under the parapet; flat timber lintel over the passage; plank leaf on iron straps; a timber gallery with a board roof on the gatehouse's outer face; iron cressets on brackets. **Ignore:** the lit flames, the slits in the merlons and their wide spacing (the massing's rhythm holds), the watermark. **Differs from the massing:** the board-roof slab became a projecting gallery (kept, question 4). |
| C2 from the camp square | 2026-12-15 (user) | no, a failure | Nothing carried. The keep came out thin and detached on a block podium, the hoarding as a long shed behind it, an orange placeholder and the flat red flags were left unpainted. The view from the square (sightline S6) is checked on the built capture instead. File saved as `C2 from the camp square ref.png` (same name as its capture, one folder up). |
| C3 along the wall-walk | 2026-12-15 | not judged by the user | Claude's reading: **Carry** only the breach's layout (ragged walk end, pole scaffold with two decks, rubble at its foot) and the older wall on its dark base across the yard. **Ignore:** the new stone painted as clean cream ashlar with a paved walk (too new and too flat beside C1; C4 has the new stone), the unpainted blocks and balls. |
| C4 the back from the farm side | 2026-12-15 (user) | ok | **Carry:** the new masonry: buff-grey stone, same uneven coursing as the old, visibly paler and cleaner; low square towers standing forward of the wall; the old dark base as a continuous band at the top of the bank. **Ignore:** the gatehouse turned into a gabled house with an arched door, the roofed gallery and scaffold invented on the back wall, the rubble heap, the lit cressets, the bare trees. **Differs from the brief:** the base runs all along the back, not only under the towers (question 2). |
| C5 bailey and west stair | 2026-12-15 (user) | yes, matches C1 | **Carry:** the keep: plain walls, quoins, a few small slits, open top with merlons; the old base about 1.5 m tall inside the bailey, blue-grey, with the carved band; a worn stone stair with no rail; the pole rail on the walk; the hoarding as a plank-walled gallery on timber brackets under a board roof; a lantern post and a fire basket at the stair head. **Ignore:** the rain, the gallery hanging over the bailey side (it faces the camp), the stair's lower steps set in front of the base rather than on solid masonry. **Differs from the brief:** base 1.5 m, not 0.9 m (question 2). |
| C6 overview | 2026-12-15 (user) | yes, the structure | **Carry:** the plan as captured: full circuit, keep at the north-west corner, three low towers on the pale back, gatehouse at the south-west, two inner stairs, the hoarding beside the keep, the timber bridge over the postern's ruined gap, one breach with its scaffold. **Ignore:** surface detail at this distance, the unpainted farm and camp placeholders. |
| C7 camp face at night | 2026-12-15 | not judged by the user | Claude's reading: **Carry** one dull lantern at the postern lighting a few metres of wall, one lit slit in the keep, the keep's base as a tall plinth of dark blocks. **Ignore:** the hoarding moved onto the keep, the lintel block and the pale walls on the left left unpainted. |

Generated by the user with their own tool on 2026-12-15.

### Answers to the eight questions (proposed by Claude, decided by the user on 2026-12-15)

1. **Masonry:** roughly squared grey stone in uneven courses with quoins at corners and a string course under the parapet (C1, C5). The new back is the same coursing in paler buff-grey stone, cleaner (C4), not C3's ashlar.
2. **Ancient base:** blue-grey blocks about 0.5 m a course, flush, one carved band on the second course from the top (C1, C5). Proposed: 1.5 m showing inside the bailey under the older walls (top y 11.5) instead of 0.9 m, and a continuous band under the new back as in C4 (top y 10, so it shows only on the bank's face).
3. **Parapet:** stone merlons all round; one hoarding, on the north wall beside the keep, built as C5's plank-walled gallery on brackets.
4. **Gatehouse:** stone chamber over a flat timber lintel, with a roofed timber gallery on its outer face (C1) under a low board roof.
5. **Keep:** open top with merlons, plain walls, quoins, a few slits (C5).
6. **Low towers:** as captured (C4, C6).
7. **Wear:** moss and streaks, little fallen stone; timber repair only at the breach and the postern bridge.
8. **Night** (from C7, not judged): fire baskets at the gate, lanterns at the postern and the stair heads, one lit slit in the keep.

**Decided by the user on 2026-12-15:** all eight answers as written. Base 1.5 m inside the bailey (top y 11.5); a continuous base band under the new back (top y 10); the gatehouse gets C1's roofed timber gallery on its outer face; the new stone follows C4, not C3; night lights as in answer 8. C2 is not regenerated. Pipeline: one Blender script → FBX + parts file → `FortWallsBuilder` → prefab seated by Sites as `Fort`, in the pieces listed in the build brief; budget 150,000 triangles.

## As built (2026-12-15)

Built by `build_fort_walls.py` → `FortWalls.fbx` + `FortWalls.json` → `FortWallsBuilder` → `FortWalls.prefab`, seated by
Sites as the `Fort` root: 18 pieces, 43,212 triangles (budget 150,000). Pipeline and contract:
`Prefabs/World/FortWalls/CLAUDE.md`. Captures: `Artworks/Starting area/Fort/built/` (C1–C7 and a top-down by day;
C1, C5 and C7 at 23:00 in Play). Accepted by the user as a first pass on 2026-12-15, after three fixes asked at the
second pause (the back wall's last stretch carried into the gatehouse pier, colliders on the two board roofs, the
ancient lintel over the postern removed), and one more right after: the same stone and the same 1.5 m base all round.

Differences from the artworks and the brief:

- **One stone, one base all round** (user, after seeing the build): the back (`Wall_Back_1`–`4`, its three towers, the
  south stair) is the same grey masonry on the same 1.5 m blue-grey base as the older walls, not C4's paler stone
  on a base flush with the plateau. In the breach the base is
  broken down to the plateau.
- **Stone textures are generated** (`Art/Environment/Fort/Source~/make_fort_textures.py` → `T_Fort_Masonry`,
  `T_Fort_Dressed`): the castle pack's `T_Brick_*` are atlases, not tileable. The ancient base and its carved band use
  the cave's cut-stone and inscription textures tinted blue-grey. On long stretches the masonry still shows a
  faint repeat of its stones.
- **A timber gallery goes round the keep's inner corner**, joining the west and north walks: the keep (then with shut doors and no
  interior) cut the circuit in two.
- **No lintel over the postern.** The brief's ancient block on the ruin pillars read as a stray slab: the piece is the
  timber bridge alone, with its lantern hung under the outer side.
- **The gate's leaves stand open**, folded against the passage's sides (shapes with colliders, not doors).
- **The breach is two low steps** from the bailey (lowest stub y 10.5), not a jump-only climb; outside it the bank
  drops about 6 m. Agents are kept out of the gap; the scaffold deck over it carries the player only.
- **Inner rails stop a walk, not a held jump** (0.95 m); parapets and merlons hold.
- **The south stair** stands on the south wall, reaching the walk at x 28.9 (phase 1's change, kept).
- The towers' ladders are shapes only (the keep's doors are real since `FORT_KEEP_CONCEPTS.md`). No ground pass: paint, grass, clutter and decals wait for
  the fort interior.
- **Open:** the hand-placed tree `CompanyCliff/SM_LeafTree_01_2` at (29.2, −32.8) stands in the east wall-walk beside
  the postern and blocks it (the user's to move); agents do not reach the east walk and the north-east tower until then.
