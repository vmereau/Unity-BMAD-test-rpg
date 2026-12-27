# Stoneworks yard — concept pack

> Read when generating, judging or building the Stoneworks (`Area1_Blockout/WorkshopYard` in `StartingTown`): the
> masons' lodge, the stone yard and saw, the loading bank, the masons' row, the weighing station, the tally post and
> the ox pen. Follows `ART_DIRECTION.md`, `Camp/CLAUDE.md` and `GROUND_CONCEPTS.md`. Spec:
> `_bmad-output/implementation-artifacts/spec-area-1-stoneworks-yard.md`. Reference art of the whole yard, older than
> this plan: `Art/Artworks/Starting area/Camp/Camp carry entrance.png`.

**Before:** a graybox of 1,620 triangles built by `Build Area 1 Sites` (`Area1Stoneworks.cs`): a box lodge, three
block stacks, five box huts, a tool store, a weighing beam, a sledge, a tally hut and a railed pen with two animal
boxes. Grass everywhere but the road. No ground zone, no light, nothing to enter but the lodge.

---

## The place

The Company's stone yard, just inside the quarry opening. Blocks come down the quarry road on sledges, are weighed
and tallied at the opening, dressed in the lodge's cutting bay, stacked by size and dragged along the sledge track to
the cranes at the fort's foot. It was built **by masons for themselves from quarry offcuts**: better than any
worker hut, plainer than the warehouse. It was never finished, because every good block goes up the hill: the
lodge's east wall stopped at waist height years ago and still carries its scaffold.

The masons are skilled Company men, on the Company side of the inner gate. Their row is tidy by camp standards:
huts on a dry stone footing, a shared fire, washing on a line. Nobody here is rich.

| Element | What it is |
|---------|------------|
| **Lodge** | Rubble-stone building, 12 × 8 m. West half: a roofed room (tracing floor of pale plaster, tool rack, the master's table, a candle). East half: the cutting bay under a lean-to roof on posts, open to the road, two bankers (work benches) with blocks on them, a lantern on a post. East wall unfinished at 1.2 m, scaffold poles and a plank inside it |
| **Sharpening lean-to** | Against the lodge's west wall: a treadle grindstone, a quench trough, a chisel rack |
| **Stone yard** | West of the lodge: four stacks of dressed blocks on timber bearers, a stone-saw frame with a block under the blade and a water cask, rough quarry blocks waiting |
| **Loading bank** | Against the lodge's south wall: a rubble bank at sledge-bed height with a ramp, log rollers, a block on them, a hand derrick (a mast and a jib, under 4 m) |
| **Masons' row** | Five board huts on a stone footing along the inner palisade, a doorway and a pallet each. In front, the fire corner: an iron fire basket on a post, two log seats, a bench |
| **Weighing station** | South of the road where the sledge track leaves it: a beam scale in a timber frame with a block on its pan; a loaded sledge parked by the stone yard |
| **Tool store and tally post** | North of the road by the opening: a small store with a hatch and counter, the tally hut, a wash trough, the tally board on two posts with a lantern |
| **Ox pen** | Against the outer palisade: post-and-rail fence, an open shelter with hay, a feed store, a trough, a tack rail with two yokes. The animals are designed later |

## What the artworks should settle

1. **The lodge's stonework:** how rough is it (random rubble, coursed rubble, dressed corners only), and does it
   read apart from the fort's cut stone above it?
2. **The lodge's roofs:** boards, shingles or stone slabs on the room; how light the bay's lean-to is.
3. **The masons' huts:** what sets them apart from worker huts beyond the footing (tighter boards, a real door, a
   smoke hole, turf on the roof as in the older reference art)?
4. **The stacks:** how neat, how high, how many sizes; how different dressed blocks look from quarry-rough ones.
5. **The dust:** how pale the ground is round the bay and the saw, and how far the chips spread.
6. **The lights:** fire basket, bay lantern, tally lantern and a candle in the room. Enough, or too many for a
   work yard at night?
7. **The pen without animals:** does it hold as a place (hay, yokes, churned ground), or does it look abandoned?

---

## How to generate

1. Input image: the capture in `Art/Artworks/Starting area/Camp/Stoneworks/refs/`.
2. Prompt: the template below with the view's paragraph in place of `{VIEW}`.
3. Save the result beside `refs/`, in `Stoneworks/`, under the name given with the view.
4. Generate **Q1 first** and judge it: it sets the look. For every later view, give the accepted Q1 as a second
   reference image, change the second line's opening to `Repaint the first input image.` and add after it:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
5. **Q5 is an interior** and **Q7 is the night view**: each replaces the template's sixth line, as given under the
   view (Q7 also edits the last line). The Q7 capture is lit by day: the prompt turns it to night.

**Placeholder colours** (every smooth single-coloured shape in the captures):

| Colour | Stands for |
|--------|------------|
| Mid grey (walls, footings, the bank) | Rubble stone masonry |
| Off-white blocks | Dressed stone blocks |
| Dark grey tilted blocks | Rough quarry blocks |
| Mid-brown walls | Board walls of the huts, the tool store, the feed store |
| Grey-brown slabs | Roofs |
| Bright orange | Carpentry: posts, frames, bearers, sledges, benches, rails, scaffold, the derrick |
| Pale yellow cylinder | A water cask |
| Pale yellow flat patches | Stone chips and dust; in Q5 the plaster tracing floor |
| Blue boxes | Water troughs |
| Purple disc | The grindstone |
| Dark brown slabs and bars | The saw blade, the tally board, the scale's ropes, tools on the rack, a chest, the yokes |
| Black rectangles | Open doorways and the store's hatch |
| Black box on a post | The iron fire basket |
| Small yellow boxes | Lights: lanterns, the fire, a candle |
| Mustard block | Hay |

The fort's walls and towers, the cranes on the cliff, the rocks, the palisades and the buildings behind them are
finished and stay as they are.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the sixth and last lines for Q5 and Q7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The stone fort walls and towers on the hill, the timber cranes and treadwheel on the cliff, the large grey rocks, the walls of upright sharpened logs and the weathered plank buildings in the distance are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings. Add no object where the input shows none.
{VIEW}
The place is the stone yard of a trading company's labour camp, built by its masons for themselves from quarry offcuts. The mid-grey walls are rubble masonry: rough grey stones of many sizes laid in uneven courses with wide joints of earth and lime, larger squared stones only at corners and doorways, moss and damp at the foot. The off-white blocks are dressed building stone: pale grey, squared, with chisel marks and chipped edges. The bright orange shapes are yard carpentry: heavy squared and round timbers, weathered grey-brown, pegged and bound with iron straps, pale with stone dust. The mid-brown walls are weathered vertical boards and the grey-brown slabs are roofs of overlapping split boards, sagging a little. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No brick, no plaster on outer walls, no glass, no new towers, no arches, no columns, no statues, no carved ornament, no signboard, no lettering, no banners, no flags, no heraldry, no polished or white marble, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

The fourth line names only what most views show. Casks, troughs, the grindstone, the saw, the scale, hay and yokes
are named **in the view paragraphs that show them and nowhere else** (`meshy-mcp.md`: every object a prompt names
gets painted). The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim; the stone dust is this place's own and is
given per view.

---

## Views

### Q1 — the cutting bay from the road (look-setting)

Input: `refs/Q1 cutting bay from the road ref.png`. Save as `Q1 cutting bay from the road.png`.

```
View from the camp road onto a masons' lodge. On the right stands its roofed room: rubble walls, a gable roof, a doorway with a timber lintel. On the left, under a low lean-to roof on two heavy posts, is the open cutting bay: two orange boxes are bankers, low heavy timber work benches, each with a half-dressed block of stone on it, mallets and chisels lying by them. The low grey wall at the bay's left end is the same rubble wall left unfinished at waist height, its top ragged, with scaffold poles and a plank standing inside it. The small yellow box on the right post is an unlit iron lantern on a hook. The pale yellow patch in front of the bay is a spread of pale grey stone chips and dust, thickest at the benches and thinning toward the road. On the far left, behind a post-and-rail fence, an open shelter stands against the log wall with a blue water trough in front of it. On the right edge a timber sledge carries one large dressed block. In the left foreground the two orange posts are the frame of a beam scale, cut off by the frame. Ground: trampled earth dusted pale between the road and the bay, grass in tufts at the lodge's wall foot and round the posts, a dark muddy cart way on the left running back toward the cliff.
```

### Q2 — from the quarry opening

Input: `refs/Q2 from the quarry opening ref.png`. Save as `Q2 from the quarry opening.png`.

```
View west along the camp road from a gap in the log wall. On the right a row of five small board huts on a low rubble footing stands along the log wall, each with a gable roof and an open doorway; in front of them an iron fire basket on a post between two log seats, unlit. In the right foreground the two orange posts carry a tally board, dark planks scored with rows of tally cuts and no writing, with an unlit lantern hooked on one post; the blue box below it is a long wooden wash trough; behind it a small board hut. On the left the masons' lodge: a low unfinished rubble wall with scaffold poles, an open bay under a lean-to roof, the roofed room behind. Between the lodge and the road the orange frame is a beam scale with a stone block on its hanging pan, and the pale patch is stone chips and dust. In the left foreground a post-and-rail fence corner. The road is a wide way of trampled earth with two shallow ruts from sledge runners down its middle; a darker muddy track branches left in front of the lodge; grass on both sides, worn bare in a line to each hut doorway.
```

### Q3 — the masons' row and the fire corner

Input: `refs/Q3 masons row and fire corner ref.png`. Save as `Q3 masons row and fire corner.png`.

```
View of a row of small board huts standing on a low footing of dry rubble stone along a wall of sharpened logs. Each hut has tight vertical boards, a gable roof of split boards with a stone or two weighing its edge, and an open doorway with a plank door hung inside it. In front of the middle huts: an iron fire basket on a short post, unlit, with grey ash and charcoal on the ground under it; two log seats and a short plank bench round it. At the end of the row a small store with a flat sloping roof, a hatch and a plank counter; beyond it another hut, the blue box a long wash trough beside it, and two posts carrying a dark tally board with an unlit lantern. Ground: the wide road of trampled earth in front, a strip of worn bare earth along the doorways with a few flat stones as doorsteps, grass in tufts between the huts and at the footing, a wet patch at the trough.
```

### Q4 — the stone yard and the sharpening lean-to

Input: `refs/Q4 stone yard and sharpening lean-to ref.png`. Save as `Q4 stone yard and sharpening lean-to.png`.

```
View of a stone yard beside a masons' lodge, under a rocky cliff with a ladder and a hanging rope. In the foreground two rough quarry blocks, dark grey, split-faced, with wedge holes along one edge, lie on the grass. Behind them the orange frame is a stone saw: two braced posts and a cross beam, a long toothless iron blade in a wooden bow frame hanging across a large pale block that rests on timber bearers, a slot half cut into the block; the pale yellow cylinder is an open water cask with a ladle, and the ground under the saw is wet pale slurry. Beyond, three stacks of dressed blocks, pale grey with chisel marks, sorted by size, each stack on two timber bearers, some blocks chipped. The lodge's gable wall is rubble masonry with a plain doorway; against it a small lean-to roof on two posts shelters a round grindstone in a timber frame with a treadle, and a rack of chisels hangs on the wall. On the left, by the lodge's corner, a sledge with a large block, a spread of pale stone chips, and far left a small open shelter against the log wall. Ground: grass worn to pale dusty earth between the stacks and round the saw, long grass left standing behind the stacks and at the cliff's foot, a trodden path on the right toward the cliff.
```

### Q5 — inside the lodge room

Input: `refs/Q5 lodge room ref.png`. Save as `Q5 lodge room.png`.

Replace the template's sixth line with:
`Dim interior, lit by cold daylight through the two doorways; the far corners are in shadow. Muted earthy palette: stone grays, weathered wood browns, pale plaster; no saturated colors, no glow.`

```
Inside a masons' lodge room with rubble stone walls and an open roof of rough rafters and boards. The floor is packed earth, not grass. The large pale yellow slab on the floor is a tracing floor: a smooth bed of pale grey plaster, cracked at the edges, scored with fine straight lines and arcs of full-size drawings of arches and window shapes, a long wooden straightedge and a pair of iron dividers lying on it. On the back wall the orange panel is a plank tool rack with iron chisels, punches and two wooden mallets hung on pegs; the dark box below it is a plank chest. The two orange boards leaning on the left wall are thin wooden templates cut to the profile of mouldings. In the right foreground the corner of a heavy plank table, with an unlit candle stub in a clay dish, and a round log stool. Through the doorway on the right, stacks of dressed stone in a grassy yard and plank buildings far off. Stone dust lies pale along the wall feet and in the doorway.
```

### Q6 — from the fort wall

Input: `refs/Q6 from the fort wall ref.png`. Save as `Q6 from the fort wall.png`.

```
View from high on a fort wall down onto the whole stone yard, the camp and the lake behind it; the lake stays open water. In the middle the masons' lodge: a board gable roof over its room on the left, a lower lean-to roof over the cutting bay on the right, rubble walls. Against its near wall a low bank of rubble stone with a ramp at its left end, three log rollers and a dressed block on top; the orange mast with a slanting jib at the bank's right end is a small hand derrick of round poles with a rope and a hook. Left of the lodge: four stacks of pale dressed blocks on timber bearers, a stone saw in a braced timber frame over a block, a water cask, a small lean-to against the lodge wall, dark rough blocks in the grass. Across the road a row of five board huts on stone footings along the log wall, a fire basket and log seats in front of the middle ones, a small store and a further hut with a blue wash trough at the right end. Between the lodge and the road a beam scale in a timber frame. On the right, against the angled log wall, a long post-and-rail pen: an open shelter with a board roof at its near end, a small board store at its far end, a blue water trough, a rail with two wooden yokes. The dark way between the lodge and the pen is a muddy sledge track with runner ruts, coming from the road toward the viewer. Ground: the road is trampled earth; pale stone dust round the bay, the saw and the stacks; worn lines from the hut doorways to the road; grass elsewhere, long at the wall feet; the pen's ground churned dark mud with scattered straw.
```

### Q7 — night from the road

Input: `refs/Q7 night from the road ref.png`. Save as `Q7 night from the road.png`.

Replace the template's sixth line with:
`Night, overcast, no moon showing. The only lights are a low fire in the iron basket in front of the huts, one lantern on a post of the lodge's open bay and one lantern at the tally board in the right foreground: each lights a few metres of ground and wall in warm dull orange, everything else is in deep blue-grey darkness with the fort a black shape against the sky. Muted palette; no saturated colors, no glow.`

In the last line, remove `no fire, no lit lanterns,`.

```
View west along the camp road at night. On the right a row of five small board huts on a low rubble footing along the log wall, their doorways dark; in front of the middle huts a low fire of embers in an iron basket on a post, two log seats beside it. In the right foreground two posts carry a dark tally board scored with tally cuts, a lit lantern hooked on the near post, a long wash trough below. On the left the masons' lodge: the low unfinished wall with its scaffold, the open bay with a lantern lit on its corner post showing a banker and a block, the roofed room dark behind. Between the lodge and the road a beam scale in a timber frame with a block on its pan, barely lit. The road is trampled earth with sledge ruts, wet and dully shining near the lights.
```

---

## Build brief (facts the build keeps)

World x, z in metres; ground y 0.6 over the whole plot (0.5–0.6 measured; no level cut).

| Element | Where | Size |
|---------|-------|------|
| Lodge | Centre (34.5, −12.5), long axis east–west | 12 × 8 m; walls 3 m, 0.5 m thick; ridge y ≈ 6 over the room (x 28.5..34); bay x 34..40.5 under a lean-to at 2.7–3.05 m |
| Lodge doorways | West wall at z ≈ −10.4 (to the stone yard); partition at z ≈ −10.7 (to the bay) | 1.2 × 2.1 m clear |
| Unfinished east wall | x 40.25, z −16.5..−11 | 1.2 m high; scaffold inside it |
| Sharpening lean-to | (27.6, −14.6) against the west wall | 2.1 × 3.6 m, 2.1 m high |
| Stone yard | x 22..27.5, z −17..−3 | Four stacks ≤ 1.5 m high; saw frame at (25, −5.5), 3.4 m wide, 2.4 m high |
| Loading bank | x 32..37, z −18.1..−16.5 | 0.7 m high, ramp at its west end; derrick mast at (37.8, −17.3), 3.8 m |
| Masons' huts | (24 / 29 / 34 / 39 / 44, 6.5), gable and door facing south | 4 × 3.5 m on a 0.3 m footing; eaves 1.75 m, **ridge under y 3.6** |
| Fire corner | (36.5, 3.1) | Fire basket 1.2 m; two log seats, a bench |
| Weighing beam | (43.2, −5.2), yaw 6° | Frame 3.4 m wide, 3 m high |
| Parked sledge | (31.6, −6.4) | 3 × 1.2 m |
| Tool store | (47.9, 5.5) | 3 × 2.5 m, 2.2 m high, hatch south |
| Tally hut, board, trough | (52.5, 2.5), (52.5, −0.1), (49.6, 1.8) | As today |
| Ox pen | (46.9, −18.3), yaw −59.7° | 14 × 4.8 m, rails 1 m; shelter at its south-east end, feed store at its north-west end |

**Constraints**
- Sites owns `WorkshopYard`: the build is a generated prefab seated by Sites under `WorkshopYard/Pieces/<name>`, the
  graybox its fallback. The lodge moved 1 m west of `stone-lodge` in `layout.json`: the feature moves with it.
- Clear and on the NavMesh: the quarry road (4 m, (12.6, 2) → (45.4, −1.5) → (65.1, −10.7)); the sledge track
  (2.5 m, (47, −3.4) → (45, −11) → (42, −18.5) → (38.5, −22) → (37, −24)) and so the 3 m gap between the lodge's
  east end and the pen; the walk to the fort's drop zone (24.7, −19.8).
- Untouched: Gregor and `Spot_Gorm_Quarry` (54.5, −9.5), `Spot_RacketGuard_QuarryGate` (54.5, −4.5), `TollGate_Quarry`
  (56, −5.5), the rubble tip outside the wall, the fort side entrance's pieces and its foot path.
- Nothing a player can stand on within jump reach of a palisade top (y ≈ 5.5; jump 1.27 m): hut ridges under y 3.6,
  props at a palisade under 1.2 m, the pen's roofs sloping down toward the wall or Not Walkable.
- The pen's `Ox_0` / `Ox_1` boxes stay until the animals are designed; the pen keeps `NotWalkable_Pen` unless its
  rails are modelled thick enough for the bake.
- Stone chips, offcut heaps and the saw's slurry are modelled into their pieces (the clutter cap is full: 894 of 900).
- Night lights (`ClockNightLight`): fire basket, bay lantern, tally lantern, the room's candle.
- Budget 60,000 triangles.

**Ground brief**
- **Zone:** new `stoneworks`, about (21, −19)..(58, 9), meeting `fort-foot` at z −19 and `east-court` at x 21..25.
  Trodden earth on the road and at the huts; grass kept behind the stacks, at wall feet and along the palisades.
- **Stony ground (pale dust):** round the cutting bay (38, −8.5) r 3, the saw (25, −5.5) r 2.5, the stacks
  (25, −12) r 3, the loading bank (34.5, −19) r 2.
- **Worn lines:** each hut door → the road (five, 1.5 m); fire corner → lodge room door via the bay (38, 2) →
  (38.5, −8) (2 m); lodge west door → the saw and the stacks (1.5 m); tally post → tool store (1.5 m); the pen's gate
  → the sledge track (2 m). Measured from the built doorways.
- **Wet spots:** the wash trough (49.6, 1.8), the saw's cask (27, −4.8), the quench trough at the lean-to, the pen's
  trough; the pen's ground churned mud.
- **Clutter anchors:** `fire` on `Pieces/FireCorner`; `goods` (straw) on the pen's shelter; nothing else (see cap).
- **Decal routes:** sledge ruts along the quarry road through the yard and along the sledge track (joining the
  three existing `fort-sledge` ruts); prints on the hut-door lines and on the bay line; a puddle at each wet spot; an
  ash ring at the fire basket. `MAX_DECALS` 200 → at most 220.

---

## Verdict log

Generated by the user on 2026-12-19 with their own tool, one pass, no regeneration. **User's verdict:** the feel is
right for a first pass; **every shape left in placeholder orange is ignored** (posts, a bench, a stool, a whole
hut): the model did not repaint them, they are not a colour choice.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| Q1 cutting bay from the road | 2026-12-19 | Yes, sets the look | **Carry:** the lodge's walls: random grey rubble of small flat stones with wide dark joints, and **large squared quoins** at the corners and the door jambs under a heavy timber lintel; the roof of long weathered boards laid down the slope, ragged at the eave; the bay as a light lean-to on dark square posts, with a plank board to the ground behind; two heavy trestle bankers with a pale block each and tools on them; a hanging iron lantern on the bay post; offcuts piled against the room's wall inside the bay; the chips as a low pale heap ringed by loose white chips; pale wood shavings on the trampled earth; puddles on the sledge track. **Ignore:** the block on the sledge painted as white marble; the short dry-stone pier at the bay's left post (the unfinished wall was painted away, Q2 and Q7 show it). **Differs:** the beam scale is one post with an iron arm, chains and a round pan, not a two-post frame |
| Q2 from the quarry opening | 2026-12-19 | Yes | **Carry:** the unfinished east wall as ragged rubble at waist height with a scaffold of dark poles and rails over it, and a quoined pier at its end; the road as dark earth with two long runner ruts and stones worked up between them; the sledge track branching off as deep mud with puddles; the fire basket as a round cage of iron straps on a short leg over grey ash, upright log stumps as seats; the tally board as dark planks scored with rows of cuts; grass long at the fence and the hut feet. **Ignore:** the orange posts of the tally board, the scale and the derrick, and the trough left blue; the mound left pale yellow |
| Q3 masons row and fire corner | 2026-12-19 | Yes | **Carry:** the masons' huts: tight vertical boards darkened at the foot, a **ledged-and-braced plank door standing open** on each, a dry rubble footing two or three courses high that spreads a little wider than the wall, board-and-shingle roofs with flat stones laid on them, a door frame of squared timber; the fire: three long logs laid round the basket, ash and charcoal ringed with stones, straw and chips trodden in; the store as an open-fronted shed with a counter; the wash trough as a plank box on the mud with a puddle beside it; churned boot prints everywhere. **Ignore:** the orange bench; the roof stones are round boulders (`Camp/CLAUDE.md`: use flat offcuts, small). **Differs:** the fire has three log seats, not two and a bench |
| Q4 stone yard and sharpening lean-to | 2026-12-19 | Yes | **Carry:** the saw frame: two heavy posts, each with two raking braces, a cross beam lashed and pegged on top, a lower rail; the rough quarry blocks, dark grey, split-faced, with a row of square wedge notches along the top edge; stacks of pale blocks of one size per stack on timber bearers, three or four courses, a frame saw left leaning on one; the open cask with a ladle; pale slurry and chips under the frame; the lodge's gable in boards above the rubble; the lean-to as a small board roof on two posts. **Ignore:** three huts, a fire basket, benches and a hay heap invented at the cliff's foot, one hut left orange; the saw blade hung on the stack instead of in the frame; a second shed painted at the lodge's left. **Differs:** the lodge's gable ends are boarded, not stone (cheaper: keep) |
| Q5 lodge room | 2026-12-19 | Partly | **Carry:** the room: coursed rubble inside with moss low on the wall, open rafters on a timber wall plate, a floor of pale packed earth dusted with stone; the tracing floor as a raised pale slab scored with arcs and lines, a long straightedge and iron dividers beside it; the tool board with chisels and three mallets on pegs; a dark plank chest; templates leaning in the corner; the plank table with a candle in a dish; chips swept to the wall feet. **Ignore:** the near wall and the doorway wall left as smooth grey placeholder; the orange stool; the buildings beyond the door left unpainted |
| Q6 from the fort wall | 2026-12-19 | Yes, the layout | **Carry:** the whole yard reads as planned: the lodge's shingled roof with the bay as a lower pitch, the pale dust apron under the saw and the stacks and nowhere else, the row with worn ground in front, the sledge track as a wet rutted trench between the lodge and the pen, the pen's ground dark with straw, its two roofs in boards. **Ignore:** the loading bank painted as a stepped stone platform (keep the plain rubble bank); a plank bench invented on the road by the saw; the derrick reduced to one leaning pole. **Differs:** the bay's lean-to was painted as shingles like the room (Q1's boards are kept: the bay is the lighter roof) |
| Q7 night from the road | 2026-12-19 | Yes | **Carry:** three lights are enough: embers in the basket lighting about 3 m of ground, a lantern on the bay's quoined pier lighting the banker and the wall, a lantern at the tally board; everything else blue-grey; the banker standing just outside the bay with offcuts stacked at its foot. **Ignore:** the tally board painted with words and figures ("no text" not obeyed: cuts only, as in Q2); the room's candle does not show from the road (keep it, it is for the inside) |

### Answers to the seven questions

1. **Stonework:** random rubble of small flat grey stones, wide dark joints, moss at the foot; large squared quoins at
   corners, door jambs and the pier that ends the unfinished wall. It reads apart from the fort: the fort is big
   regular coursed blocks, the lodge is small and irregular with only its corners squared.
2. **Roofs:** the room in long weathered boards down the slope (Q1), gable ends boarded above the rubble (Q4); the
   bay a lighter lean-to in the same boards on dark square posts. No slabs.
3. **Masons' huts:** the hut family's boards, plus a spreading rubble footing, a framed doorway with a real ledged
   and braced door standing open, and small flat stones on the roof. No turf.
4. **Stacks:** one block size per stack, three or four courses, on two bearers, a few chipped; rough blocks dark,
   split-faced, with wedge notches.
5. **Dust:** pale only where stone is worked (bay front, saw, stacks): a low heap ringed by loose chips, thinning
   within about 3 m. The road and the row stay dark earth.
6. **Lights:** basket, bay lantern, tally lantern, and the candle inside. Enough.
7. **The pen:** holds as a place through dark churned ground, straw, the trough and the two roofs. The yokes barely
   read: make the tack rail larger or leave it out.

### Decided by the user on 2026-12-19

- The look is accepted as a first pass.
- Orange shapes in the artworks are unpainted placeholders: ignored in every view.
- **"Build it"**: the build plan below is agreed.
  - **Pipeline:** one Blender script (`models/stoneworks/Source~/build_stoneworks.py`, on the fishery's and the
    warehouse's helpers) → `Stoneworks.fbx` + parts file → `StoneworksBuilder` → prefab, seated by `Build Area 1
    Sites` as the `WorkshopYard` root (the fishery's pipeline). Without the prefab, Sites builds the graybox yard.
  - **Pieces (26):** `Lodge` (room with its interior and candle, bay with two bankers, scaffold, bay lantern),
    `SharpeningLeanTo`, `Stack_0`–`3`, `StoneSaw`, `RoughBlocks`, `LoadingBank`, `Derrick`, `Hut_0`–`4` (each with
    its bed), `FireCorner`, `WeighingBeam`, `Sledge`, `ToolStore`, `TallyHut`, `TallyBoard` (with its lantern),
    `WashTrough`, `PenRails`, `PenShelter`, `FeedStore`, `PenTrough`.
  - **Kept from the graybox, under the same root:** the two ox boxes (`Oxen`, until the animals are designed) and
    `RubbleTip`.
  - **Away from the artworks:** the weighing beam is one post with an iron beam and two hanging pans (the trestle
    of Q2 read as a gallows); no tack rail in the pen (answer 7); the tally board carries cuts only (Q7's writing
    ignored).
  - **Ground:** a new `stoneworks` zone, stone dust where stone is worked, worn lines from the built doorways,
    wet spots at the troughs and the saw's cask; the decal cap raised from 200 to at most 220.

---

## As built

**Built on 2026-12-19 and 20** (`spec-area-1-stoneworks-yard`): 29 pieces under `WorkshopYard/Pieces`, 49,050
triangles (budget 60,000). Pipeline, contract and how to move a piece: `Prefabs/World/Stoneworks/CLAUDE.md`. Captures:
`Artworks/Starting area/Camp/Stoneworks/built/` (Q1–Q6 and a top-down Q8 by day in edit mode with the refs' sun; Q7
at 23:00 in Play, all four lights on).

**Differs from the brief**
- The lodge stands at (34.5, −12.5) as planned, but the prefab's origin stays on the layout's `stone-lodge`
  (35.5, −12.5): `layout.json` is unchanged.
- The huts stand at x 23, 28, 33, 38, 43 (not 24..44), on a 0.25 m footing with a 0.13 m doorstep. Each holds a free
  `Bed_FloorPallet`.
- The fire basket stands at (35.5, 3.1) with three log seats, each a piece of its own (`FireSeat_0..2`): 29 pieces,
  not 26.
- The rough blocks moved to (22.6, −3.9), out of the road's lane; the tally hut stands at (51.8, 2.2).
- The pen has no tack rail (answer 7). It keeps a Not Walkable volume, and the two ox boxes stay graybox.
- Dressed stone (quoins, jambs, stacks) is the fort's `M_Fort_DressedNew`; the rubble is `M_Camp_Rubble`.

**Differs from the artworks**
- The weighing beam is one post with an iron beam and two pans (Q1), not Q2's two-post frame.
- The bay's roof is boards (Q1), not Q6's shingles; the gable ends are boarded (Q4).
- Roof stones are small flat offcuts, not Q3's boulders. The loading bank is a plain rubble bank, not Q6's steps.
- The tally board carries cuts only. No orange shape of any view was built.
- The chip heaps are modelled offcut blocks and chips in their pieces; the first try read as a millstone.

**Ground** (`camp-ground.json`)
- Zones `stoneworks` ((21, −19)..(57, 8.5), packed earth) and `stoneworks-pen` (trodden). Seven worn lines: the row,
  the lodge door, the yard aisle, the bay, the store, the tally, the sledge gap.
- Five stony spots (bay, saw, stacks, bank, rough blocks), one mud (the pen's gate), four wet (wash trough, the saw's
  cask, the quench trough, the pen's trough).
- Clutter: anchors on `FireCorner` (basket, under cover), `PenShelter` and `FeedStore` (straw); areas at the bay, the
  saw, the stacks and the bank. About 120 new pieces on the plot. The brief planned none (the caps were full): the
  user had the caps raised at the second pause, 899 → 1,040 (guard 900 → 1,050), and no other site lost a piece.
- Decals: sledge ruts on the sledge gap, prints on the row and the bay, a puddle per wet spot, an ash ring under the
  basket: 23 on the plot, 219 in the camp (cap 200 → 220).
- The litter is fine from standing height: pebbles cull at about 10 m, so the dust reads mostly through the paint.

**Checks** (2026-12-20): a scripted walker reached all five huts, the lodge room, the tally hut, the fire, the saw,
the stacks' aisle, the bank, the derrick, the weighing beam, the feed store, the sledge and the quarry opening from
the road without a stall; held-jump sweeps from the ground and from every roof found no way over a palisade. Not
walked by hand.
