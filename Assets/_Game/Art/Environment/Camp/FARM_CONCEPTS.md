# Farm Concepts — shared plan, tithe barn captures, prompts, build brief

> Read when judging a farm artwork (T, Y, H, F), or before changing the look of anything under `Area1_Blockout/Farm`.
> One doc for the four farm sites (barn, yard, manager's house, fields), all built on 2026-12-25; the prefabs' pipeline:
> `Prefabs/World/Farm/CLAUDE.md`. Art rules: `Art/ART_DIRECTION.md`;
> camp rules: `CLAUDE.md` (this folder); ground: `GROUND_CONCEPTS.md`. Specs: `spec-area-1-tithe-barn`, `spec-area-1-farm-yard-house-fields`. Captures:
> `Artworks/Starting area/Camp/Farm/refs/`.

Before: fifteen graybox structures on grass south of the fort (`Area1Farm`): a sealed barn, open sheds, five fields of
crop boxes.

---

## The farm (shared plan)

Agreed on 2026-12-25; the user then asked for an autonomous run with the recommended option at every pause.

- **Season: harvest under way.** The wheat nearest the yard is cut and stands in stooks on the stubble, the rest still
  stands. Barley and oats are uncut. The hay is made and stands in cocks.
- **Who built what.** The Company paid carpenters for the barn and the manager's house: rubble foot, squared timber,
  upright boards, grey shingle. The field gang built the rest itself: poles, wattle, thatch, mended with what lies about.
- **Heights.** The barn is the farm's tallest roof and stays under the fort's ground (y 10). Everything else stays under
  the barn.
- **Crops.** Wheat is the fort's bread, barley the ale and the gruel, oats and hay feed the oxen, the garden feeds the
  canteen.
- **Animals** stay placeholder boxes until they are designed.
- **Four sites, in order:** tithe barn; working yard (threshing floor, ox mill, well, byre, paddock, hay yard, dung heap);
  manager's house with its garden; fields. Each is a generated prefab in movable pieces seated by Sites, graybox as
  fallback.

## The tithe barn

- **Story.** The Company's first large building outside the fort. One tenth went to the crown once; now all of it comes
  here. It was built well and has been propped since: the walls lean out under the grain, so raking timbers hold them.
- **Outside.** Rubble foot, upright boards, one long shingled roof, an owl hole in each gable. Cart doors on the yard, a
  narrow barred plank hatch at the back under the fort's hill.
- **Inside.** A cart bay between the doors. West: grain bins, sacks, the counting table with its tally sticks. East:
  sheaves on the floor and on a loft with a ladder.
- **Tally post** by the farm track: a blank board under a small roof, a rack of scythes, a water barrel. It holds the only
  night light. The doors stay dark: that is why Vogel and Tellier do their business there.

## What the artworks should settle

1. **Walls**: how grey and how rough the boards are on a Company building, and how the raking props meet them.
2. **Roof**: how worn the shingles are on the biggest roof of the farm.
3. **Doors**: how the leaves are made and how they lie open.
4. **Inside**: how full it is at harvest, and how the light falls in.
5. **Back hatch**: how plain it is, and whether it reads as a way in.
6. **Straw**: how far it spreads from the doors.
7. **Night**: whether the shut doors read without a lamp.
8. **Whole farm**: thatch, stooks, hay cocks and crops (used by the three later sites).

---

## How to generate

1. Input image: the view's capture in `refs/`. Tripo Studio, Nano Banana Pro, 16:9, one image
   (`.claude/rules/tripo-studio.md`).
2. Prompt: the **template** with the view's paragraph in place of `{VIEW}`.
3. **T1 first**, from its capture alone. The others get T1 as a second image; the second line then opens with
   `Edit the first input image:` and ends with
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
4. T3 and T3b (inside) and T6 (night) replace the light line, as given under the view.

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls | Plank walls and door leaves |
| Flat grey slabs | Shingle roofs |
| Light grey boxes | Rubble |
| Bright orange shapes | Carpentry: props, frame, loft, ladder, bins, table, cart, posts, rack |
| Yellow capsules | Sheaves |
| Pale yellow cylinders | Casks |
| Off-white capsules and balls | Sacks |
| Purple sticks with dark red ends | Scythes |
| Small bright yellow box | Lantern |
| Dark brown shapes behind | The graybox of the farm's other sheds, fences and fields |

## Template (all farm views)

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the input image: keep exactly the same framing, camera height, perspective and outlines, so that laid over the input every edge would match. Keep the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The stone fort, the walls of upright sharpened logs and the shingled timber houses are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and mound is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No bright orange, purple, yellow, red or flat single-coloured surface may remain anywhere: every one becomes real weathered wood, straw, iron, stone or cloth. Do not add, move or remove buildings. Add no object where the input shows none.
{VIEW}
The place is the farm of a trading company's labour camp at harvest time. The Company's own barn is well built but old and propped up: rough upright boards of uneven width, grey-brown, over a low foot of grey rubble with wide earthy joints, on squared posts, under a long roof of split wooden shingles, grey, weathered, mended in places, sagging a little. The bright orange shapes are heavy carpentry: squared and round timbers, grey-brown like the walls, pegged and bound with iron straps. The sheds round it are the field gang's own work: round poles with their bark, woven wattle, thatch of old grey-brown straw, ragged at the eaves. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, pale dusty straw, earth browns; no saturated colors, no golden light, no glow.
No brick, no plaster, no half-timbered infill, no glass, no towers added, no arches, no columns, no carved ornament, no signboard, no lettering, no numbers, no crosses, no banners, no flags, no heraldry, no blood, no metal machinery, no windmill, no waterwheel, no round hay bales, no scarecrow, no pumpkins, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

Camera poses are for the built captures (position → look-at point, vertical field of view).

### T1 — The barn from the yard (the look-setting view)

Input: `refs/T1 barn from the yard ref.png`. Save as `T1 barn from the yard.png`.
Camera (−7.2, 2.3, −99.5) → (1.8, 3.2, −85), 62°.

```
Eye-level view across a farmyard to one big old barn under a fort's rocky hill. A long wall of upright grey-brown boards on a low rubble foot, held up by heavy raking timber props that lean against it from the ground, under a long steep shingled roof. In the middle a tall wide cart doorway in a heavy timber frame; its two plank door leaves, with iron strap hinges and cross ledges, stand fully open, folded flat against the wall on both sides. Through the doorway a dim barn: stacked sheaves of wheat on the ground and on a loft above, and a ladder. Against the wall at the left three full grain sacks standing in a row and a wooden rain cask at the corner. In the middle of the yard a low well: a square curb of grey rubble with two posts and a windlass bar over it, a stone trough and a worn wooden bench beside it. At the right a two-wheeled wooden farm cart loaded with sheaves, its shafts on the ground, and behind it an open threshing shed: a low roof of old ragged thatch on round poles over a beaten floor with heaped sheaves. Ground: bare trodden earth from the barn doors to the viewer with two worn cart ruts, scattered straw and chaff thickest at the doorway, a damp dark patch round the well, coarse grass at the foot of the walls and in the left foreground.
```

### T2 — From the farm track, past the tally post

Input: `refs/T2 barn from the farm track ref.png`. Save as `T2 barn from the farm track.png`.
Camera (−17.8, 2.4, −75) → (−6, 2.6, −84), 68°.

```
Eye-level view from an earth farm track to the end and the back of one big old barn. Its gable wall of upright grey-brown boards on a low rubble foot, a small round owl hole near the top; along its back wall a row of heavy raking timber props and, between them, one narrow plain plank door, shut. A wooden rain cask at its far corner. On the right by the track a tally post: two squared posts under a tiny shingled roof carrying a bare rough plank board with rows of short knife notches, an unlit iron lantern hanging at its side, a wooden water barrel in front of it, and beside it a rail on two posts with five long-handled scythes leaning in a row. Behind them a wide low roof of ragged thatch on round poles over an ox-driven mill. Ground: a trodden earth track with two cart ruts in the foreground and to the right of the barn; short coarse grass on both sides and along the narrow strip behind the barn; nettles at the foot of the wall.
```

### T3 — Inside, the east bay

Input: `refs/T3 inside east bay ref.png`. Save as `T3 inside east bay.png`.
Camera (−1.7, 2.5, −87.2) → (5, 2, −81.5), 80°.
Light line: `Interior, dim: cold grey daylight falls in from the wide doorway at the right and in thin lines between the wall boards; the roof and the far corners stay in deep shadow, a little dust in the air. Muted earthy palette: dark wood browns, pale dusty straw, stone grays; no saturated colors, no golden light, no glow.`

```
Interior of a big old timber barn at harvest, seen from its cart doorway. Heavy squared posts, tie beams and braces carry a high dark roof with rafters and the underside of shingles. At the far end a loft of rough planks on posts, stacked with sheaves of wheat tied with straw bands, ears outward, and more sheaves stacked under it; a wooden ladder leans on the loft's edge. Walls of upright boards with thin gaps of daylight, on a low rubble foot. At the left edge a narrow plank door with a heavy wooden bar across it. Floor of dark beaten earth and worn threshold planks, loose straw and chaff thick near the sheaves, thin in the middle where carts pass.
```

### T3b — Inside, the west bay

Input: `refs/T3b inside west bay ref.png`. Save as `T3b inside west bay.png`.
Camera (2.9, 2.5, −87.2) → (−4, 1.6, −81.5), 80°. Light line: as T3, with the doorway at the left.

```
Interior of a big old timber barn, the grain side, seen from its cart doorway. Heavy squared posts, tie beams and braces under a high dark roof. Along the back and the end wall deep grain bins of thick planks, filled with threshed grain; in front of them full grey-brown sacks tied at the neck, more sacks near the front. Against the front wall a small rough table with a balance scale's bare wooden beam, a bundle of notched tally sticks and an unlit candle. Walls of upright boards with thin gaps of daylight, on a low rubble foot; in the back wall a narrow plank door with a heavy wooden bar across it. Floor of dark beaten earth, swept near the bins, with spilled grain and chaff along the edges.
```

### T4 — The back hatch

Input: `refs/T4 back hatch ref.png`. Save as `T4 back hatch.png`.
Camera (−9.5, 2.4, −77.5) → (−3, 2.4, −80.6), 72°.

```
View along a narrow strip between the back of a big old barn and the steep rocky foot of a fort's hill. The barn's corner of upright grey-brown boards on a low foot of grey rubble; heavy raking timber props lean against the back wall from the ground; between them one narrow plain door of thick planks in a squared frame, shut, without handle or lock. Quiet and damp, seldom walked. Ground: short coarse grass and nettles along the wall, moss on the rubble, one thin worn line of earth along the hill's foot, a few fallen shingles.
```

### T5 — From the fort's wall

Input: `refs/T5 barn from the fort tower ref.png`. Save as `T5 barn from the fort tower.png`.
Camera (0.8, 28.5, −37) → (1, 1, −88), 42°.

```
View from a high stone tower over a fort's wall to a farm below. The stone walls, the roofed walkway and the rocky hill stay exactly as they are. Below the wall one big barn with a long grey shingled roof, mended in places, props leaning on its back wall. Behind it the field gang's low sheds under ragged grey-brown thatch: a round many-sided mill roof at the right, a long byre, small hay ricks under a light roof. Fields behind low woven wattle fences: standing rows of pale ripe barley and oats, a wheat field half cut, and at the right a mown field with small rounded hay cocks in rows. At the lower right the shingled roof of a house. Ground: trodden brown earth between the barn and the sheds with straw scattered on it, one earth track with ruts, dull short grass elsewhere.
```

### T6 — The doors at night

Input: `refs/T6 doors at night ref.png`. Save as `T6 doors at night.png`.
Camera (−4.5, 2.2, −96.5) → (0.3, 2.5, −88), 70°.
Light line: `Night, overcast, no moon showing, no lamp near. Deep blue-grey darkness with just enough cold light from the sky to read the barn's shape, the grey of its boards and the pale straw on the ground. Muted palette; no saturated colors, no glow.`

```
View at night across a dark farmyard to the shut doors of a big old barn. Two tall plank door leaves closed in a heavy timber frame, cross ledges and iron strap hinges, one thick wooden bar across the middle. Raking timber props against the wall on both sides, three full sacks in a row on the rubble foot, a rain cask at the corner. In the right foreground the rubble curb and the two posts of a well, a stone trough and a worn bench; behind them a cart loaded with sheaves under the edge of a thatched shed. Behind the roof the black shape of a fort. Ground: trodden earth with cart ruts and scattered pale straw.
```

### T7 — The whole farm

Input: `refs/T7 whole farm ref.png`. Save as `T7 whole farm.png`.
Camera (−36, 31, −143) → (4, 0, −94), 52°.

```
View from above over a whole farm below a stone fort at harvest time. In the middle one big barn with a long grey shingled roof, its doors open on the yard, a cart and sacks in front. At the upper left a small shingled manager's house with a kitchen garden of vegetable beds behind a wattle fence. Round the yard the field gang's sheds under ragged grey-brown thatch on poles: a round many-sided ox mill, a long open byre, a threshing shed, a small rick shed with stacked hay, a dung heap. A paddock of rough rails with a few dark blocky shapes in it, which become low feed troughs. Fields inside low woven wattle fences on stakes: two fields of standing ripe grain in uneven pale rows, one wheat field half standing and half cut to stubble, with sheaves standing together in small stooks in rows, and a mown hay field with small rounded hay cocks in rows. Ground: trodden brown earth and straw in the yard, earth tracks with ruts between the fields, short dull grass elsewhere.
```

---

## Build brief (facts the barn keeps)

World x, z in metres; the plot is flat at y 0.62. Sizes are the captures'.

| Element | Where | Size |
|---------|-------|------|
| Barn | x −7..9, z −88..−80, floor y ≈ 0.68 | 16 × 8 m; eaves ≈ 4.5 m, ridge ≈ 7.8 m over the floor |
| Cart doors | x −1..3, z −88 | 4 × 3.6 m; leaves fold flat over x −3.1..−1.1 and 3.1..5.1 |
| Back hatch | x −2.5..−1.4, z −80 | 1.1 × 2.1 m, shut and barred from inside |
| Loft | x 3.6..8.6 | Deck 2.6 m over the floor, ladder on its west edge |
| Loading door (2026-12-31) | x 9, z −85.15..−83.75 | 1.4 × 1.65 m, level with the loft; two leaves, open and shut with the cart doors |
| Hoists (2026-12-31) | Arm over the loading door; arm over the loft's edge at z −86.2 | A pulley, a rope and six sheaves in a sling each |
| Grain side | x −6.6..−1.5 | Bins at the back and end wall, counting table by the front wall |
| Props | Foot 1 m out from the wall | x −6.6, −4, 6, 8.6 front; −5.5, 0.5, 3.5, 7.5 back |
| Tally post | (−14, −82) | Board, scythe rack to its south, barrel to its north, lantern |
| Cart | (8.4, −91.2) | Shafts west |

**Constraints**
- Clear: Vogel's spot (1, −89.6) and the two door triggers, with no light near; the lane behind the barn (≥ 3 m); the walk
  round the west corner (−7, −88); the farm track.
- The doors shut at 20:00 and open at 06:00. Whoever is shut in leaves by the hatch.
- The inside is restricted (Company) at every hour; the yard isn't.
- No way onto the roof from the fort's ramp.
- **Ground:** zone `farm-yard` (no scattered clutter); worn lines doors → well → mill, doors → threshing floor, track →
  doors; ruts from the track to the doors and out to the lane; wet round the well and under the eaves; straw and chaff are
  modelled in the pieces.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| T1 Barn from the yard | 2026-12-25 | Kept, sets the look | Carry: grey-brown upright boards, thin ragged thatch on rough poles, cart ruts, straw in patches, the wet patch, trough and bench by the well, sheaves and a grain heap on the threshing floor. Ignore: the metal rain pipe |
| T7 The whole farm | 2026-12-25 | Kept, sets the three later sites | Carry: shaggy thatch in layers, the mill's round tiered roof, low wattle, dense crop blocks with furrows, stooks on stubble, haycocks. Ignore: bales, the hay field in another place |
| T3 Inside, east bay | 2026-12-25 | Kept | Carry: daylight through the gaps, flared sheaves, straw drifts. Ignore: the red door, the stone floor |
| Y1 Mill and byre | 2026-12-25 | Kept | Carry: ridge pole and cross rods, round posts, open wattle partly daubed, plank stalls, the log trough, the mill's low drum, hopper and sweep, its wet trodden ring, the well's rubble curb and windlass. Ignore: the size of the puddles |
| H1 Manager's house | 2026-12-25 | Kept | Carry: squared frame with braces, knee-high rubble foot, squat rubble chimney, shingled porch on two posts, bench, firewood, rain cask, low wattle garden. Differs: two windows added; the garden stays behind the house, on the layout's plot |
| F1 Wheat field | 2026-12-25 | Kept | Carry: stubble in rows, leaning stooks near the gate, loose sheaves, a dense standing block with a clean cut edge, coarse grass at the fence's foot |

Six artworks, 120 Tripo credits (Nano Banana Pro, 20 each), none retried. T2, T3b, T4, T5, T6 and Y2 were built from their
captures and the accepted views, without an artwork.

**Decided on 2026-12-25** by the user: four sites, barn first; harvest under way; shingle on the Company's buildings and
thatch on the gang's; cart doors open by day and shut at night; a low hatch at the back as the second way. The rest was
chosen by Claude, the recommended option at every pause, for the user to check afterwards.

---

## As built (2026-12-25)

Captures: `Artworks/Starting area/Camp/Farm/built/`, taken in Play at 11:00 and 23:00.

| Site | Pieces | Triangles |
|------|--------|-----------|
| Tithe barn | 8 | 43,394 |
| Working yard | 15 | 34,081 |
| Manager's house and garden | 18 | 25,596 |
| Fields | 63 | 46,586 |

**Differs from the artworks and the brief**
- **Barn:** the roof can be reached by a running jump from the lip of the fort's ramp (over its rail), against the brief.
  Nothing up there opens into the barn. Closing it needs a barrier taller than a jump along some 15 m of the ramp, which would
  hide the staged view of the farm.
- **Loft (2026-12-31, playtest note 20):** a loading door and a hoist in the east gable, a second hoist inside. They lift sheaves in a rope sling, not pressed
  bales. Nothing on them moves. The player can step out of the door by day and drop 2.7 m, unhurt; nobody climbs in by it.
- **Hatch:** its latch reads "Lift the bar", and the bar disappears once lifted.
- **Mill:** the ox is in the paddock, not in the yoke: nobody grinds at harvest, and the box animal hid the mill.
- **Yard:** no light at night, on purpose (Tellier and Vogel do their business "where the lamps aren't"). Only the tally post, the
  house's porch and its hearth burn.
- **House:** open to anyone, nothing to steal, no chest: loot comes with a later spec. Two rooms, 40 furnishings.
- **Fields:** barley and oats are partly cut too, so that each has stooks. The standing crop, stubble and garden beds can be
  walked through; stooks and haycocks are solid.
- **Animals** are in a group of their own (`Farm/Herd`): real ones since spec-ox-livestock.
- **Ground:** zones `farm-yard`, `farm-paddock`, `farm-house` and `farm-garden-way`, eleven worn lines, four spots, two rut routes. No scattered
  stones; straw and chaff are modelled in the pieces.
