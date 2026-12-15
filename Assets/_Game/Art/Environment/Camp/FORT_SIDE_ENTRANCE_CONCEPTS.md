# Fort Side Entrance Concepts — reference captures, prompts and build brief

> Read when generating or judging a fort side entrance artwork (P1–P7), or before building the cliff under the
> fort's north wall, the cranes and the foot path to the postern. Art rules these prompts follow:
> `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the walls above it: `FORT_WALLS_CONCEPTS.md`; the
> ground's camp-wide answers: `GROUND_CONCEPTS.md`; the model for a build in movable pieces:
> `GUARD_POST_CONCEPTS.md`. Spec: `spec-area-1-fort-side-entrance`.

The site is the fort hill's north side above the Stoneworks yard, x 8..42, z −19..−35 (plateau y 10, yard y 0.5).
Before this pack it was a graybox: a 10 m cliff of bare terrain with stretched texture, a rock **promontory**
(top x 24..26, z −24..−29, y 9, vertical on three sides) standing out from the rim just outside the postern, two
box cranes (`WorkshopYard/Hoists`: one on the promontory, one in the yard at (37, −25.5) whose rim frame stood
outside the east wall and led nowhere), and an undressed foot path up the west slope. The user's starting
reference is `Art/Artworks/Starting area/Refs/Fort cranes entrance.PNG`. This pack fixes the look before the
build: seven captures, one image-to-image prompt per capture, and the facts the build must keep.

---

## The place

- **Why it exists.** The Company is finishing the fort's back wall in stone. Blocks are dressed in the Stoneworks
  yard below, lifted up the cliff and carried in through the foot postern, the gap in the north wall under the
  timber bridge. The cart ramp on the far side is for carts and guards; this side is for stone and for people on
  foot.
- **The cliff** is the hill's own rock: big brown-grey blocks with lichen, split along beds and joints, stacked
  as they weathered. It is not quarried: the stone comes from the quarry by sledge. Grass and ivy hold the
  ledges, one dead tree clings to the rim, dark seeps run down from the wall foot and from one drain spout.
- **The great crane** stands on the promontory on a timber landing stage: a treadwheel crane (one man walking
  inside a wheel 3.3 m across), a mast and a jib over the north face, a 9 m lift. Roller logs, a stone sled and
  stacks of dressed blocks wait on the stage; a pole rail runs round its open sides. A bell on the mast calls the
  yard. It is Company carpentry, as well built as the warehouse.
- **The wall hoist** is a small jib and windlass on a timber bracket outside the east wall's parapet, lifting
  mortar tubs from the gully 12 m below.
- **The foot path** is older than the fort: worn earth and bedrock up the west slope, one bend, log and stone
  risers set by the workers, a pole rail on the exposed side. At the bend a levelled landing holds a log bench
  and a cairn: the one place a worker may sit and look over the camp.
- **The drop zone** in the yard under the jib: timber bearers, waiting blocks, a rope on posts to keep people
  out, spalls, one block that fell and cracked.
- **The postern** stays an open gap. A sentry lean-to and a brazier stand beside it (the Warden's night post),
  with the lime and mortar corner: two barrels, a tub, a heap under a tarp.
- **At night** a lantern burns at the bend, one on the crane, the brazier and the postern lantern at the gap.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is built.

1. **The rock**: the captures show the real kit rocks (large rounded blocks). Does the cliff want that, or flatter
   bedded faces with ledges; how much of it is bare against grass, moss and ivy.
2. **Green**: how much ivy, grass and scrub before the cliff stops reading as rock; the dead tree or none.
3. **The great crane**: a treadwheel as captured, or a simpler windlass crane; how heavy its frame; whether the
   stage is a full plank deck or beams on rock.
4. **The wall hoist**: a bracketed platform outside the parapet as captured, or only a beam through a crenel.
5. **The path**: log risers, stone risers or both; the rail (poles as captured, or rope on posts); how worn.
6. **The postern's threshold**: open gap with the lean-to as captured, or a wicket of poles as well.
7. **The cliff foot and drop zone**: how much fallen rock and rubble; whether the drop zone reads as a work place.
8. **Night**: three small lights as described, or more.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Fort side entrance/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Fort side entrance/`).
4. Generate **P1 first** and judge it before the others: it sets the look the rest must match. If the tool takes
   a second reference image, add the accepted P1 to every later view and append this sentence to the template's
   second line:
   `The second image is a material and construction reference only: copy its rock, timber and details, never its camera or layout.`
5. **P7 is the night view**: it replaces the template's light line (the sixth, "Overcast sky…"), as given under the view.
6. Fill the verdict log at the end.

In every capture the terrain, the trees, the fort's stone walls and timber bridge, the log palisades, the pale
grey boulders beside the path and **the brown rocks of the cliff** are real (the cliff rocks are kit pieces placed
for these captures: their kind is what the build will use, their exact places are not final). Every smooth
single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Orange-brown boxes, beams, poles, discs and rails | Carpentry: the landing stage, the treadwheel, the crane's frame, mast and jib, the wall hoist, rails, risers on the path, the bench, the lantern post, the lean-to, bearers, posts, the sled, tubs |
| Flat mid-grey boxes | Dressed stone blocks (on the stage, in the drop zone, hanging from the crane) |
| Dark grey flattened balls and small dark boxes | Loose stone: spalls at the cliff foot, the cairn; the bell; the brazier's stand |
| Thin dark brown lines | Ropes |
| Pale yellow cylinders | Lime barrels |
| Off-white flattened ball | A heap under a tarp |
| Small yellow boxes | Lights: the lantern at the bend, the one on the crane, the brazier |

The Stoneworks' buildings in the yard (flat brown and grey boxes, stepped grey blocks) are graybox too: this pack
does not redesign them. Bare green faces with stretched texture between the rocks are terrain the build will
cover: the prompts paint them as rock.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the light line for P7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The stone walls with their square merlons, the timber bridge between the wall ends, the walls of upright sharpened logs and the roofed timber gallery on the wall are finished: keep them exactly as they are. Every smooth single-coloured box, beam, pole, disc, ball and cylinder is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove walls, towers, cranes or buildings, and add no object where the input shows none.
{VIEW}
The place is the cliff under the stone fort of a trading company's labour camp, where cut stone is hauled up to the walls. The cliff is the hill's own rock: large brown-grey blocks split along beds and joints, stacked as they weathered, with grey and pale green lichen, dark damp seeps running down from the wall foot, grass and weeds on the ledges and a little ivy; wherever the input shows a bare smooth green slope between the rocks, paint it as the same rock. The orange-brown boxes, beams, poles, discs and rails are heavy plain carpentry in weathered wood and pitch-stained dark oak, pegged and bound with blackened iron straps: a plank landing stage on beams, a large wooden treadwheel with spokes and a plank rim, a crane's A-frames, mast and jib with a wooden pulley block, a small jib and windlass on a bracketed platform, rails of lashed poles, half-buried logs set across the path as steps, a split-log bench, a lantern post, a small lean-to of boards, timber bearers, short posts, a low stone sled, wooden tubs. The flat mid-grey boxes are freshly dressed blocks of pale grey building stone with chisel marks and sharp edges. The dark grey flattened balls are rough broken stone and chips; the small pile of them is a cairn of stacked stones. The thin dark brown lines are thick hemp ropes. The pale yellow cylinders are old barrels crusted white with lime; the off-white heap is a patched canvas tarp over sacks. The small yellow boxes are blackened iron lanterns and an iron fire basket, unlit.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The foot path is worn bare earth with bedrock showing through, not paved. Under the crane and at the cliff foot the ground is stony: pale stone chips, dust and broken pieces trodden into the earth.
Overcast sky, cold diffuse daylight, damp air. Muted earthy palette: rock browns and grays, lichen greens, weathered wood browns, earth browns, olive and straw grass; no saturated colors, no glow.
No cobblestones, no paving, no laid gravel paths, no stone staircases, no carved rock, no quarry faces, no caves, no waterfalls, no round towers, no pointed roofs, no banners, no statues, no metal cranes, no chains, no gears, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### P1 — The crane and the cliff from the yard (the look-setting view)

Input: `refs/P1 crane and cliff from the yard ref.png`. Save as `P1 crane and cliff from the yard.png`.

```
View from the work yard at the foot of the cliff, looking up. The whole middle of the picture is the cliff: huge brown-grey rock blocks piled and split, about ten metres high, a grassy bank at its left foot. On top of it, right of the middle, a timber landing stage juts out over the rock with a pole rail round it; on the stage stands a crane with a large wooden treadwheel, a mast and a long jib reaching out to the right, a thick rope hanging straight down from its tip past the right edge of the cliff. Behind the cliff the fort's grey stone wall with square merlons runs across the top left, with an angled bastion; on the wall at the top left a small timber hoist on a bracketed platform leans out over the drop, its rope hanging down the face. Between the bastion and the crane, the end of a timber bridge with pole rails. At the bottom right, on worn earth strewn with stone chips, the ends of timber bearers and a dressed stone block. Bare trees, a log palisade and a far mountain slope at the right edge.
```

### P2 — High view from the north-west (the user's reference angle)

Input: `refs/P2 high view from the north-west ref.png`. Save as `P2 high view from the north-west.png`.

```
High view over the yard toward the fort's north wall. In the middle a rock promontory stands out from the hill, clad in big brown-grey blocks; on its flat top a timber landing stage with a pole rail carries a treadwheel crane whose jib reaches out to the left over the drop, a rope hanging to a dressed stone block just above the yard. On the stage, two small stacks of dressed blocks and a stone sled. Behind it the fort wall runs across the picture with a gap bridged by a timber walkway: the foot entrance; beside the gap a small board lean-to, two lime-crusted barrels, a tub and an unlit iron fire basket. On the right a worn earth path climbs the grassy slope in two legs between pale grey boulders, with half-buried log steps across it, a pole rail on its outer side on the upper leg, and at its bend a levelled landing with a split-log bench, a cairn of stacked stones and a lantern post. On the wall at the far left, by the log palisade, a small timber hoist on a bracket. In the yard below the crane: three timber bearers, a few waiting blocks, a rope on short posts, scattered stone chips. The plain box buildings in the lower left stay as they are.
```

### P3 — From the camp square

Input: `refs/P3 from the camp square ref.png`. Save as `P3 from the camp square.png`.

```
View at eye level from the camp square, looking south along the road through the camp's inner log palisade and its open gate. The log walls, the plank-roofed hut on the left, the crates, the gate posts, the torch on its post and the plain dark-red flags on their poles are finished: keep them exactly as they are. Over the palisade, in the middle distance, only the tip of a timber crane's jib shows as a thin dark shape against the hill, far smaller than the keep. On the right the fort's tall square stone keep and a stretch of wall with a roofed timber gallery stand on their rocky hill. Through the gate, pale grey boulders at the foot of the slope. Forested mountain slopes behind, grey sky.
```

### P4 — Up the foot path

Input: `refs/P4 up the foot path ref.png`. Save as `P4 up the foot path.png`.

```
View from the foot of the path, looking up the slope. A worn earth path with bedrock showing through climbs from the bottom middle toward the upper right, with half-buried logs laid across it as steps every pace, mud and small stones between them. On the left a huge brown-grey rock mass overhangs the path's foot, with smaller fallen blocks under it; on the right a cluster of pale grey boulders with tufts of grass between them and a rough rail of thin poles. At the top of this leg, a levelled landing with a split-log bench and a small cairn of stacked stones. Above, the path's upper leg runs left along the slope behind a rail of lashed poles with a lantern post, toward the fort's grey stone wall on its dark base, which fills the upper middle; a roofed timber gallery hangs on the wall and the square keep rises at the upper right. Grassy bank, bare trees and a mountain slope on the right.
```

### P5 — Down from the postern bridge

Input: `refs/P5 down from the postern bridge ref.png`. Save as `P5 down from the postern bridge.png`.

```
View from the timber bridge over the foot entrance, looking down and out over the camp. The bridge's plank deck and its pole rail in the foreground are finished: keep them exactly as they are. Just below, on a rock promontory, the back of the treadwheel crane: the large wooden wheel seen almost edge-on between its A-frames, the mast and jib beyond it reaching out over the yard, on a plank landing stage with dressed stone blocks stacked at its near end and a stone sled. Rock blocks drop away on both sides of the stage. At the bottom left the upper end of the worn earth path with its log steps and pole rail, between pale grey boulders. Beyond and below, the work yard with its plain box buildings, the log palisades, the camp's huts and red flags, and the lake at the top right: all of that stays exactly as it is.
```

### P6 — Overview

Input: `refs/P6 overview ref.png`. Save as `P6 overview.png`.

```
View straight down from high above, north at the top. Along the bottom the fort's stone wall runs from left to right, with the timber bridge over the foot entrance in the middle and the square keep at the bottom left corner. From the entrance a rock promontory reaches up into the picture, clad in brown-grey rock blocks on all sides, with one timber landing stage on its top carrying the treadwheel crane, its jib pointing up toward the yard; only one crane. A band of the same rock runs from the promontory to the right along the cliff under the wall, as far as the log palisade; on the wall near its right end, one small timber hoist. Left of the promontory a worn earth path with log steps climbs in two legs between pale grey boulders, with a pole rail on the upper leg and a bench, a cairn and a lantern post at the bend. By the entrance, a small lean-to, two barrels, a tub and a tarp heap. Above the promontory, in the yard: three bearers, waiting blocks, a rope on posts and stone chips. Worn earth tracks cross the yard; the plain box buildings at the top and the right stay as they are.
```

### P7 — From the yard at night

Input: `refs/P7 from the yard at night ref.png`. Save as `P7 from the yard at night.png`.

Replace the template's light line (the sixth, "Overcast sky…") with:

```
Night, a little after dusk: a dark blue-grey overcast sky, the rock and the fort dark masses with their outlines still readable against it, cold faint light on the rock faces. The only warm light is three small dull orange points: an iron lantern on the crane's mast, an iron lantern on a post at the bend of the path on the right, and a low fire basket by the entrance under the bridge, each lighting only the rock, timber or wall within a few metres. Muted palette: night blues, rock grays, soot blacks, a little warm fire light; no saturated colors, no glow, no bloom.
```

View paragraph:

```
View from the work yard, looking up at the rock promontory from the north-west. A great stack of brown-grey rock blocks rises in the middle; over its top shows the jib of a timber crane, reaching up to the left with a rope hanging from its tip down to a dressed stone block just above the ground, and a corner of the landing stage's pole rail. Behind the rock, the timber bridge of the foot entrance spans between two ends of the fort's stone wall; the wall runs on to the right with a roofed timber gallery. On the right the worn earth path climbs between pale grey boulders with log steps, a pole rail, a bench and a cairn. At the foot of the rock on the left: timber bearers, a few dressed blocks and a rope on short posts. A plain box building at the left edge stays as it is. Log palisade and a low stone tower in the left distance.
```

In this view only, the template's last line loses `no fire, no lit lanterns` (the two lanterns and the fire basket
are lit).

---

## Build brief (facts the build keeps)

Measured on the site on 2026-12-15 and on the massing used for the captures (world coordinates, x east,
z north). The terrain is not sculpted.

| What | Value |
|------|-------|
| Plateau and yard | Plateau y 10 (flat from z −33 southward), yard y 0.5–0.6 |
| Promontory | Top y 9.0 at x 24..26, z −24..−29, joined to the plateau at z −30; faces: west x 22–23 (foot at y 2–3 on the slope), north z −23, east x 27 (9 m, vertical) |
| Rim face | z −29.5 from x 27 to 33 (9–10 m), then south-east: x 33–35 from z −31 to −34 |
| Gully | x 35..41, z −27..−35: a natural ramp from the yard (y 1) to the rim (y 8 at z −34); its east wall x 39–42; the palisade `outer-fence-5` (panels 077–081) stands on the spur east of it |
| West slope | x 8..21, z −22..−32, y 1 → 9, 20–30°: the path's slope; hand-placed rocks of `CompanyCliff` and `Decor` stay |
| Foot path | Yard (22, −21) → bend (12.6, −27.2), y 5.9 → postern (20, −33), y 9.2: the baked NavMesh path today; 1 m lane kept clear |
| Postern gap | Between the bridge's legs, x 19.9..26.1, 4.2 m clear under the deck (y 14.2); `Spot_Warden_Night` (21, 9.7, −34) |
| Landing stage | Deck top y 9.26, x 23.0..27.4, z −23.3..−30.1 on five cross beams; pole rail 1.05 m on the west, north-west, north-east and east edges; open at the south (to the postern) and under the jib |
| Great crane | Treadwheel 3.3 m across, 0.55 m wide, axle along x at (25.2, 11.1, −26.3) between two A-frames; mast 0.32 m from the deck to y 14.2 at (25.2, −24.2); jib to (25.2, 15.7, −20.6); bell and lantern on the mast at y 11; **top 15.7, under the parapet's 16.3** |
| Wall hoist | On `Fort/Pieces/Wall_East` at x 35.2 (outer face z ≈ −35.2): platform 1.8 × 1.3 m at y 14.5 outside the parapet on two brackets, frame 2.2 m, jib tip (35.2, 17.1, −32.3), rope to the gully floor (y 1.8). Moved from the plan's (31, −34.5): at x 31 the rim is 5 m out from the wall, at x 35 it is 2 m |
| Path dressing | Risers every 0.22 m of rise, 1.7 m wide, on both legs (the walk stays terrain: risers flush, under 0.1 m proud); pole rail 0.95 m on the upper leg's downhill side, posts every 1.95 m |
| Bend landing | Bench 1.7 m at (11.2, −27.6) facing north; cairn at (11.6, −25.4); lantern post 2.3 m at (13.9, −27.2) |
| Sentry lean-to | 2.1 × 1.9 m at (26.9, −32.3), open to the west; brazier at (25.3, −32.6); lime barrels, tub and tarp heap at (27.6..29, −30.5..−31.4) |
| Drop zone | Bearers at (24..26.4, −19.6..−21.4); waiting blocks at (27.8..28.9, −17.7..−18.9); rope line (22.2, −17.6) → (27, −16.9); cracked block (23.4, −19.6) |
| Dead tree | `SM_EuropeanBeech_Dead_M_01` at 0.75 on the rim at (30.2, −31.3): top y ≈ 15.4 |
| Lights | Lantern at the bend, lantern on the crane, brazier; the postern lantern stays; `ClockNightLight` |

Cliff rocks as placed for the captures (pivot position, yaw, uniform scale; kit `SM_Rock_01` / `_02` of
BanditVillage, `SM_Rock_07` / `_08` / `_09` of TheMessengerMountain, one brown-grey stone, each with its own
collider):

| Rock | Position | Yaw | Scale |
|------|----------|-----|-------|
| `SM_Rock_02` | (24.22, 0.37, −25.02) | 0 | 0.85 |
| `SM_Rock_02` | (25.42, 0.37, −27.44) | 200 | 0.85 |
| `SM_Rock_02` | (22.38, 1.49, −26.09) | 100 | 0.70 |
| `SM_Rock_01` | (21.53, 2.34, −27.58) | 110 | 0.50 |
| `SM_Rock_01` | (28.55, 1.80, −25.80) | 250 | 0.55 |
| `SM_Rock_09` | (24.60, 4.66, −22.60) | 200 | 1.40 |
| `SM_Rock_01` | (30.56, −0.18, −31.17) | 180 | 0.80 |
| `SM_Rock_01` | (29.29, 1.96, −30.63) | 30 | 0.60 |
| `SM_Rock_02` | (33.42, 1.87, −32.36) | 300 | 0.80 |
| `SM_Rock_07` | (30.40, 3.51, −28.20) | 70 | 1.30 |
| `SM_Rock_02` | (36.95, 1.87, −35.02) | 90 | 0.80 |
| `SM_Rock_02` | (40.63, 2.49, −31.62) | 250 | 0.70 |
| Scree and foot (`SM_Rock_07` / `_08` / `_09` at 0.6–0.8) | (35.5, −30), (37, −31.5), (36.4, −28), (38.6, −30.2), (29.6, −23.6), (20.6, −22.8), (31.5, −27), (33, −27.6) | | |

Constraints:

- **Budget.** The spec asks first above 60,000 triangles. The twenty capture rocks alone are **74,120** (the big
  pieces are 4,500–6,300 each and have no LODs), and bare terrain still shows between them. The build plan must
  choose: a higher budget, decimated copies with LODs (own meshes, kit textures), or fewer and larger pieces.
- **The jib must clear the rock.** In the captures the rock at the promontory's north foot reaches z −21 and the
  load hangs at z −20.6: keep the north face's rock south of z −22, or lengthen the jib.
- **The keep stays the only tall shape:** crane top 15.7, dead tree 15.4, wall hoist 17.1 (as high as the
  hoarding's roof, 16.9). P3 is the check: from the camp square only the jib's tip shows over the palisade.
- **Ways that must keep working:** yard → path → postern → bailey on the NavMesh; the stage open to the postern;
  1 m clear round `Spot_Warden_Night`; the wall-walk past the hoist (its platform is outside the parapet).
- **Rocks must not stand in the palisade** (`outer-fence-5`, x 42..46, z −26..−35) or above y 10 in front of the
  wall's base band.
- **Climbing.** Terrain never stops a held jump, and kit rocks have mesh colliders: the cliff will be climbable
  in places. It leads only to the stage and the postern, which are open anyway.
- **Ownership.** `WorkshopYard/Hoists` is built by Sites from the layout's `fort-hoist`: Sites skips it while the
  generated prefab exists. Everything of this site goes under the hand-owned `Area1_Blockout/FortSideEntrance`.
- **Pieces** (each movable by hand): `Crane` (with its lantern and bell), `Stage`, `WallHoist`, `PathRail`,
  `Risers_Lower`, `Risers_Upper`, `Bench`, `Cairn`, `BendLantern`, `LeanTo`, `Brazier`, `LimeCorner`, `DropZone`,
  `DeadTree`, and the rock groups `Cliff_Promontory`, `Cliff_Rim`, `Cliff_Gully`, `Cliff_Scree`. The final list
  is fixed with the build plan.
- **The graybox Stoneworks** below will be redesigned later: nothing of this site stands further north than
  z −16.5.

**Ground brief.** The plot lies outside every zone of `camp-ground.json`.

- **Zone** `fort-foot`, new: (8, −35)–(42, −19), ground `grass`, edge 2.
- **Worn lines:** `fort-path-lower` (22, −21) → (17.5, −23.6) → (13, −26.3), width 1.6; `fort-path-upper`
  (12.6, −27.2) → (13.4, −28.3) → (16.6, −30.5) → (19.9, −32.7) → (22.5, −33.8), width 1.6; `fort-stage`
  (25.2, −30.2) → (24.5, −32) → (23, −33.8), width 1.8.
- **Stony spots:** the drop zone (25.2, −20.4) radius 3.5; the gully floor (37.5, −30.5) radius 3; the postern
  threshold (23, −33.8) radius 2. **Wet spot:** under the drain spout at the rim face's foot (31, −28.5).
- **Grass** stays on the west slope and at rock feet; none on the lines, the stony spots or under the stage.
- **Clutter anchors** (by piece path): `FortSideEntrance/Pieces/Brazier` (recipe `basket`),
  `Pieces/DropZone` and `Pieces/LimeCorner` (recipe `goods`), `Pieces/Bench` (recipe `wood`, a few chips).
  **Areas** of loose stone: the cliff foot x 21..34, z −27..−21 and the gully.
- **Decal routes:** boot prints on both path legs (the worn lines' points); sledge ruts from the yard's
  `path-sledge` to the drop zone, ending at (25.2, −18.5).

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| P1 crane and cliff from the yard | 2026-12-15 (user) | no, the cliff is a mess | **Carry** only the carpentry: a spoked treadwheel between A-frames on a deck with a pole rail, a mast with a braced jib and a wooden block, the wall hoist as a small bracketed frame with a drum. **Ignore:** the cliff (the capture's rocks repainted as they stood: overhanging slabs, dark hollows under them, a mushroom block on the right), the barrels and bench invented at its foot, the lit lanterns, the unpainted orange bearers. The fault is the capture's rock layout from below, not the paint. |
| P2 high view from the north-west | 2026-12-15 (user) | yes, the look (the best one) | **Carry:** the whole vibe. The promontory as one compact stack of faceted blocks, brown-grey with paler grey ones among them, grass and scrub in the joints and round its foot; a small plank stage sitting tight on the rock with its beams' ends showing and a boarded face under its outer edge; the treadwheel between two A-frames, a short stout mast and jib with a block, two block stacks; the wall hoist as a gallows post with a pulley on the wall top; the lean-to against the wall with barrels and tubs; a dirt path with log risers, a plank bench, a tall cairn (about 1.3 m), a lantern post; the drop zone as bearers, loose blocks, a rope coil and a wide fan of pale spalls; puddles in the gateway; wet dark earth everywhere. **Ignore:** the yard buildings repainted (not this site), the second cairn, the watermark. |
| P3 from the camp square | 2026-12-15 (user) | no, a complete failure | Nothing carried: treadwheels painted on the hut and the fence, a crane and a rock wall invented inside the camp, the keep's wall cut. The view's point (only the jib's tip shows from the square) is checked on the built capture. |
| P4 up the foot path | 2026-12-15 (user) | yes | **Carry:** the path: dark wet earth with whole logs half buried across it every pace, stone chips and wood chips at its foot, pale boulders close on both sides with grass at their feet, ivy on the rock's foot, a rail of posts and poles on the upper leg, a lantern on a bracket post; a stone sled and a stack of rough blocks at the foot. **Ignore:** the second treadwheel painted on the slope, the crane moved onto the wall, the barrels. |
| P5 down from the postern bridge | 2026-12-15 (user) | the crane yes, the path no | **Carry:** the treadwheel's build seen from behind: two rims of curved planks, treads between them, spokes to a square axle, heavy A-frames, the stage's planks; blocks stacked on the bridge end. **Ignore:** the foot path (risers left as loose poles), the yard's litter of barrels. |
| P6 overview | 2026-12-15 (user) | fine, but the path is wrong | **Carry:** the plan: one stage and one crane on the promontory, the rock band from it east under the wall to the palisade, scrub and grass between rock and wall, block stacks and sledge ruts in the yard north of it, mud tracks. **Ignore:** the foot path (risers left orange, a plank walk invented west of it), the lean-to moved inside the wall, the wall hoist lost. |
| P7 from the yard at night | 2026-12-15 (user) | yes | **Carry:** small dull lanterns: one hanging under the jib, one on a post by the path's rail, one at the bend, a glow at the gateway; the big rock dark against the sky; timber props under the rock's overhang and a ladder against its side; the drop zone's posts and rope, a tarp over sacks, a fan of pale spalls, boot prints in mud; the plank bench. **Ignore:** the wheel shrunk and set low, the extra lanterns among the boulders. |

Generated by the user with their own tool on 2026-12-15.

### Answers to the eight questions (proposed by Claude)

1. **The rock:** the kit's faceted blocks, kept, but as P2 shows them and not as P1 does: packed tight against the faces, each block resting on the one below, no overhang wider than about half a metre and no dark hollow under a block; brown-grey with a few of the site's paler boulders at the foot. From the yard the captures' layout failed (P1): the build lays the rocks again and checks them from P1's camera first.
2. **Green:** grass and scrub in the joints and all round the foot, ivy on the lowest two metres in two or three places (P4, P7), no ivy sheets on the upper faces. The dead tree is dropped: no artwork kept it.
3. **The great crane:** the treadwheel (P2, P5): wheel 3.3 m, two plank rims with treads, A-frames, a stout mast with a braced jib and a wooden block. The stage is a full plank deck, smaller than captured (about 4 × 5.5 m), tight on the rock, with a boarded face and props under its outer edge (P2, P7): the timber hides the last bare terrain under it.
4. **The wall hoist:** the simplest form, a post and jib with a pulley standing in a crenel (P2), no platform outside the parapet.
5. **The path:** whole logs as risers, dark wet earth, chips at the foot (P4); rail of posts and poles on the upper leg only; a plank bench.
6. **The postern:** open gap, the lean-to against the east wall end with barrels and tubs (P2); no wicket.
7. **The cliff foot:** a wide fan of pale spalls under the jib, bearers, loose and stacked blocks, a rope coil, posts and a rope (P2, P7); props under the rock where a block leans out; a ladder against the rock (scenery).
8. **Night:** four small lights: under the jib, at the bend, on the path's rail post, the brazier at the gateway (plus the postern lantern already there).

**Decided by the user on 2026-12-15:** all eight answers as written. Pipeline: one Blender script → FBX + parts
file (carpentry, dressed stone, and each kit rock's pose) → `FortSideEntranceBuilder` → prefab, placed by
`Tools/World/Place Fort Side Entrance` under the hand-owned `Area1_Blockout/FortSideEntrance`, in the pieces
`Crane`, `Stage`, `WallHoist`, `PathRail`, `Risers_Lower`, `Risers_Upper`, `Bench`, `Cairn`, `BendLantern`,
`RailLantern`, `LeanTo`, `Brazier`, `LimeCorner`, `DropZone`, `RockProps`, `Ladder`, and the rock groups
`Cliff_Promontory`, `Cliff_Rim`, `Cliff_Gully`, `Cliff_Scree`. Budget raised to **100,000 triangles** at full
detail, the big kit rocks carrying decimated copies as LODs (own meshes, kit materials untouched). The wall hoist
stands at x 35.2 in a crenel; the dead tree is dropped; props under the rock and a ladder are added; the stage is
about 4 × 5.5 m.

---

## As built

**Built on 2026-12-15**, accepted by the user at the second pause ("fine for now", after moving a few things by
hand). Pipeline, pieces and contract: `Prefabs/World/FortSideEntrance/CLAUDE.md`. Captures:
`Artworks/Starting area/Fort side entrance/built/` (P1–P7 by day in edit mode, P6 top-down, P2 / P4 / P7 at 23:00 in
Play). 78,930 triangles: model 8,182, 61 kit rocks 70,748.

Differs from the artworks and the brief:

- **Rock:** slab rocks of the mountain pack (`SM_Rock_07/08/09`) laid flat on the faces steeper than 50°, one skin
  about a metre proud, instead of big stacked boulders: P1's overhangs and hollows are gone, and no LOD copies were
  needed. The capture's rock table above is obsolete: the plan is `cliff_cladding.py`. The gully's east spur and
  patches of the rim stay grass. No ivy, no seep streaks, no drain spout, no dead tree.
- **Stage and crane:** centred on x 24.7 (the promontory's top is x 22.7–26.3); stage x 22.2..26.7, z −29.6..−24.1,
  deck y 9.26; jib tip at (24.7, 15.56, −19.8), under the merlons. The west lane is the walk; block stacks stand on
  the east side.
- **Wall hoist:** a post on the ancient base's ledge against the east wall's outer face at (35.1, −35.9), top y 17.5,
  jib 2.3 m over the gully with a tub on its rope: the wall-walk is 1.2 m wide and there is no crenel to stand in.
- **Postern corner:** the lean-to (1.8 × 1.3 m) against the east wall end's north-west face at (26.9, −32.1). The
  brazier and the lime corner were moved by the user (to about (25.8, −32.5) and (25.7, −34.8)), and so were the
  bench and the cairn at the bend (to about (6.7, −25.6) and (10.2, −23.6)); the user also raised the ground a
  little at x 24..27, z −33.5..−29.5 and added one rock to the promontory.
- **Path:** the lines are (22, −21) → (17.5, −23.6) → (13, −26.3); (12.6, −27.2) → (13.4, −28.3) → (16.6, −30.5) →
  (19.9, −32.7) → (22.5, −33.8); to the stage (23, −33.8) → (23.9, −31.8) → (24.2, −30.3). Risers are logs every
  pace, 6 cm proud, without colliders.
- **Ground:** zone `fort-foot` as briefed; stony spots smaller (2.5, 2 and 1.5 m) to spare the clutter caps; a
  trodden spot at the bend; the wet spot is a seep at (31, −27.6); areas `fort-cliff-foot`, `fort-gully`,
  `fort-path-foot`; anchors on the brazier, drop zone, lime corner and bench; prints on both path legs; ruts
  `fort-sledge` (37, −24) → (26.6, −18.2). The grass is the camp's clumps and reads tall at the rock feet. Stones
  (260) and pebbles (400) are at their caps camp-wide since this pass.
- **Night:** four lights (jib lantern, rail lantern, bend lantern, brazier), not three.
