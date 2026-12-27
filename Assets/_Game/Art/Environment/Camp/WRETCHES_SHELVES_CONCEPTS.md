# Wretches' Shelves Concepts — reference captures, prompts and build brief

> Read when generating or judging a Wretches' Corner artwork (W1–W7), or before building the Shelves. Art rules these
> prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder), in particular *One wood*, *Cloth*,
> *Density*, *Scale* and *Weight*; ground: `GROUND_CONCEPTS.md`; the closest built precedent: `EAST_COURT_CONCEPTS.md`.
> Spec: `spec-area-1-wretches-shelves`. The second pass (rooms set into the bank, views R1–R4,
> `spec-area-1-wretches-shelves-rooms`) is the last section of this file.

Wretches' Corner is the north-west of the worker half, the first thing on the left inside the arrival gate. This pack
covers its cluster against the bank (`TentCamp/WretchesCorner`, x −32..−10, z 33..51). Before this pass it was 14
graybox hovels (1.8 × 1.7 m boxes) and 7 tarp bays on flat ground round a graybox fire, in front of a 5 m bank of
rock and mud that nothing used. Like every tent area of the camp it had no height. This pack fixes the look of
**the Shelves** before the build: seven captures with temporary massing shapes, one image-to-image prompt per
capture, and the facts the build must keep.

---

## The place

- **Who built it.** The flat ground was taken first. Whoever came last or fell lowest (the sick, the indebted, the
  ones no gang wants) was pushed against the wet bank, and then up it. They built with what the camp throws away:
  scavenged poles, bark slabs, wattle, split boards, rags. Nothing is square, nothing is new. It is the poorest
  building in the camp, a step under the east court.
- **Height is not rank here.** Everywhere else the Company builds high and the workers low. Here the top is the worst
  bed: windy, a climb, and right under the Company's wall, with the guard post behind it.
- **The ground row.** Six hovels in a loose row along the north side of the arrival lane, each a low lean-to hut of
  boards and bark a man cannot stand up in (about 2 × 2.4 m, walls 1.2 m). Between the row and the bank, an open
  wet yard.
- **The shelf.** A plank deck on rough posts against the bank, 2.2 m over the yard: about 10 m along the bank, round
  the corner, 8 m more. Four hovels stand on it with their backs in the bank. A pole rail runs along its edge, with a
  gap over a heap of old straw: the fast way down.
- **Under the shelf.** Three beds of straw and sacking on the ground behind two hanging tarps, out of the rain.
- **The perch.** One small platform higher still at the shelf's west end, by a steep plank stair: a plank seat and a
  bedroll. From it a man sees the square, the stage and the fort over every roof, and the arrival gate below.
- **Ways up.** A steep stair of split logs at the west end; a long plank ramp at the east end.
- **The burrow.** Under the shelf's north arm, a hollow dug into the bank and shored with posts and a lintel, about
  4 m wide and 2 m deep. Dark, dry, boarded at the back.
- **The fire and the lean-to.** The Wretches' fire stays where it is, at the east end of the row, with two log
  seats. North of it, an open lean-to on four posts over a bed of straw. Two finished board huts stand beside it
  (moved there from the middle of the plot).
- **At night** the fire, and one tallow lamp on a post at the shelf's corner. Nothing else.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The shelf's carpentry**: round poles with the bark on and lashings, or split posts and nailed boards; how
   crooked it may be and still read as something a man would walk on.
2. **Hovels**: one small model with variations (bark roof, board roof, rag over the doorway, wattle side). Do the
   shelf's hovels and the ground row read as the same family, and as poorer than the east court's huts?
3. **The shelf against the bank**: does the deck read as leaning on the rock (W2), and what closes the gap between
   boards and bank (nothing, rubble, wattle)?
4. **Under the shelf**: hanging tarps as massed, or sides of wattle and boards; how dark it may be (W6).
5. **The burrow's mouth**: shoring posts and a lintel as massed, or a rag across it; does it read as a hole men dug,
   not a mine (W1)?
6. **Rail**: one pole rail as massed, a rope, or nothing.
7. **The perch**: bare platform with a seat, or a rag roof over it; how it reads against the palisade from the
   arrival gate (W2) and the square (W3).
8. **Night**: the fire and one lamp on the shelf. Enough to draw the levels in the dark (W7)?
9. **Ground** (where it differs from the camp-wide answers of `GROUND_CONCEPTS.md`): how wet the yard under the bank
   is, how far grass and weeds come down the bank face, what lies under the shelf.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Wretches shelves/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Wretches shelves/`).
4. Generate **W1 first** and judge it before the others: it sets the look the rest must match. Then add the accepted
   W1 as a second reference image to every later view, change the second line's opening to
   `Repaint the first input image.`, and append these two sentences to that line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   `Add no object where the first image shows none.`
5. **W6 is under the shelf** and **W7 is the night view**: each replaces the template's fifth line, as given under
   the view (W7 also edits the last line). **W5 holds no placeholder** but a sliver of roof: see its note.
6. Fill the verdict log at the end.

**As generated (2026-12-08, Meshy `nano-banana-pro`, 7 × 9 credits).** W1 came from the template as written. It
painted what the template names and the view does not show: a fire ring in the middle of the yard, two red flags on
the shelf, a stone tower over the palisade, chips all over the ground. For W2–W7 each prompt was therefore cut to
its view: only the finished objects and placeholders in frame, the hovels given as "waist-to-chest high", litter as
"sparse", and `no tower above the palisade, no flags, no fire stones, no wood chips strewn over the ground` in the
last line. Use that cut form for any regeneration; the template below is the full list to cut from.

In every capture these are real and finished: the tall log palisade, the board huts with pole-weighted board roofs,
the rock bank and the mossy boulder, the stage, the cookhouse, the flags, the fort tower. The two tall dark plain
blocks (the arrival gate's towers), the dark plain screen at the boulder's foot and the small huts with pale striped
roofs on the right are graybox and stay as they are. Every smooth single-coloured shape is a temporary massing
placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown boxes | Walls of the hovels: rough boards, bark slabs and wattle |
| Grey-brown slabs | Roofs: a single slope on each hovel, the lean-to's roof |
| Light orange-brown slabs, poles, bars and ramps | Carpentry: the shelf's plank decks and posts, the pole rails, the perch and its seat, the steep plank stair to the perch, the log stair (the short wide ramp at the left end), the long plank ramp, the burrow's two posts and lintel, the lean-to's posts, the lamp's post; the two cylinders lying by the fire are log seats |
| Dull beige upright slabs | Old canvas tarps hanging from the shelf's edge |
| Flat pale straw-yellow slabs; the big straw-yellow mound | Beds of straw on the ground; a heap of old straw |
| Dull grey-green slabs | Coarse wool blankets |
| Black box under the shelf | The dark mouth of the burrow |
| Pale yellow cylinder | A water barrel |
| Off-white flattened balls | Full sacks |
| Grey low disc | A ring of fire stones |
| Small yellow box | A tallow lamp |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for W6 and W7, the last line for W7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure and object exactly as they are. Keep the shapes of the terrain, the rock bank and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall wall of upright sharpened logs, the board huts with board roofs weighted with lashed poles, the rock bank and the mossy boulder, the timber buildings, the plain faded dark-red flags and the stone tower in the distance are finished: keep them exactly as they are. The two tall dark plain blocks, the dark plain screen and the small huts with pale striped roofs stay as they are. Every smooth single-coloured box, slab, pole, bar, ramp, cylinder, mound and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings.
{VIEW}
The place is the poorest corner of a trading company's labour camp, where the lowest workers live against a wet bank of rock and mud, in shelters knocked together from what the camp throws away. The mid-brown boxes are hovels too low to stand in: walls of split grey-brown boards, slabs of rough bark and woven wattle on a few crooked poles, patched with rags. The grey-brown slabs are their roofs, a single slope of bark slabs and ragged boards held down by lashed poles and stones. The light orange-brown shapes are rough camp carpentry in weathered, split wood: decks of uneven planks on posts with the bark half on, lashed with old rope; rails of thin poles; a steep stair of planks; a stair of split logs; a long ramp of two planks with nailed cross-battens; log seats. The dull beige slabs are old patched canvas tarps, stained and frayed, hanging from the deck's edge. The straw-yellow slabs are beds of old straw and sacking on the ground, the straw-yellow mound a heap of old grey straw. The dull grey-green slabs are coarse wool blankets. The black box is the dark mouth of a hollow dug into the bank, shored with two posts and a lintel. The pale yellow cylinder is an old oak barrel with rusted iron hoops. The off-white flattened balls are sacks of rough undyed linen, stained and patched. The grey disc is a ring of soot-blackened fire stones. The small yellow box is a tallow lamp in a clay dish. Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone buildings, no brick, no plaster, no glass windows, no chimneys, no ladders, no furniture beyond what is described, no rugs, no decorations, no banners except the plain faded dark-red flags, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lamps, no lit candles, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### W1 — The shelves from the yard (the look-setting view)

Input: `refs/W1 shelves from the yard ref.png`. Save as `W1 shelves from the yard.png`.

```
View at eye level from the middle of a yard, looking north-west at a bank of wet rock and mud about five metres high, with the tall log palisade standing on its top. Against the bank, a long deck of rough planks on posts, a little over two metres above the yard, runs across the whole picture and turns a corner on the right. Four low hovels of boards, bark and wattle stand on the deck with their backs against the bank, two left of the corner and two right of it; a rail of thin poles runs along the deck's edge, with a gap above a heap of old straw lying on the ground in the middle. At the corner a thin post carries a small unlit tallow lamp. At the left end, a higher small platform on tall posts with a plank seat, reached from the deck by a steep stair of planks; below it, a stair of split logs comes down from the deck to the yard. Under the deck on the left, two old canvas tarps hang from its edge, with beds of straw on the ground behind them. Under the deck on the right, the dark mouth of a hollow dug into the bank, shored with two posts and a lintel, and an oak barrel beside it. At the right edge, the foot of a long plank ramp. The yard is dark trampled earth, wet and churned along the foot of the deck where the boards drip, with a shallow puddle there; coarse grass and weeds hang down the bank face above the deck and grow at the foot of the posts.
```

### W2 — From the arrival gate

Input: `refs/W2 from the arrival gate ref.png`. Save as `W2 from the arrival gate.png`.

```
View from just inside the camp's gate, on a low rise, looking north-east along a bank of rock and mud on the left, with the tall log palisade on its top. Against the bank, close to the viewer, a small high platform on tall posts with a plank seat and a folded blanket; below and behind it, a long deck of rough planks on posts runs away along the bank, with low hovels of boards and bark on it and a rail of thin poles. A stair of split logs comes down from the deck toward the viewer, and further off a long plank ramp comes down from it to the yard. Under the deck, beds of straw behind hanging canvas tarps, and a heap of old straw on the ground in front. On the right, two low hovels of boards and bark with single-slope roofs. The board huts, the timber building with the flag and the hills in the distance stay as they are. The ground is bare trampled earth sloping down from the gate, darker and wet along the foot of the deck; rough grass on the bank at the left.
```

### W3 — From the square

Input: `refs/W3 from the square ref.png`. Save as `W3 from the square.png`.

```
View at eye level from the camp square, looking north-west across open ground. In the foreground on the right and in the middle, three low hovels of boards and bark with single-slope roofs, too low to stand in, and a log seat lying on the ground at the right. Behind them, against a bank of rock with the tall log palisade on top, a long deck of rough planks on posts with four low hovels on it and a rail of thin poles; at its left end, a higher small platform on tall posts. At the far right, one board hut and the edge of an open lean-to stay where they are. The two tall dark blocks on the left stay as they are. The ground in front is pale dry packed earth, worn darker on a line passing left of the hovels toward the bank.
```

### W4 — Overview

Input: `refs/W4 overview ref.png`. Save as `W4 overview.png`.

```
High view from the south-east over the corner of the camp, the curved log palisade on its bank behind. Against the bank in the middle, an L-shaped deck of rough planks on posts with four low hovels on it; at its left end, a small higher platform, and below it a stair of split logs coming down to the yard; from the deck's right arm, a long plank ramp coming down toward the viewer. Under the deck's left arm, two hanging canvas tarps; in front of it on the ground, a heap of old straw. Under the right end of the deck, two sacks. In the foreground, a loose row of six low hovels of boards and bark with single-slope roofs. On the right, two board huts stay as they are, and beside them an open lean-to: a roof of bark and boards on four posts over a bed of straw. Lower right, a ring of fire stones with two log seats. The huts with pale striped roofs on the right, the two dark blocks on the left, the dark screen at the foot of the mossy boulder and the river stay as they are. The yard between the row of hovels and the deck is dark trampled earth, wet along the foot of the deck, with worn darker lines from the fire to the foot of the ramp and to the foot of the log stair; grass survives at the hovels' backs, round the fire's edge and on the bank.
```

### W5 — From the perch

Input: `refs/W5 from the perch ref.png`. Save as `W5 from the perch.png`.

The capture holds no placeholder except the two flat orange-brown slabs at the lower left edge (hovel roofs seen from
above). It shows what the perch looks at: use it as the mood view of the camp from the Wretches' seat.

```
High view from a small platform at the edge of a labour camp, looking south-east over its roofs: board huts with pole-weighted roofs in the foreground, a long timber cookhouse with a chimney, a plank stage in the square with flag poles, the inner log palisade behind, and beyond it a grey stone tower on a low hill against forested hills. Everything stays exactly as it is. The two flat orange-brown slabs at the lower left edge are roofs of bark slabs and ragged boards held down by poles. The ground of the camp is pale packed earth, worn darker on the lines between the buildings.
```

### W6 — Under the shelf

Input: `refs/W6 under the shelf ref.png`. Save as `W6 under the shelf.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Deep shade under a low plank deck, cold grey daylight coming in from the left, the bank and the far end dim. Muted earthy palette: dark wood browns, wet stone greys, sackcloth greys, earth browns; no saturated colors, no glow.
```

View paragraph:

```
View from under a low deck of rough planks, looking along it. Overhead, the underside of the deck: uneven planks on round joists, with daylight in the cracks. On the right, the wet face of the bank, rock and mud with a few roots and weeds. On the left, a row of posts with the bark half on, and an old canvas tarp hanging between two of them; beyond the posts, the open yard and the board huts stay as they are, and the foot of a stair of split logs shows between the posts. On the ground against the bank, two beds of old straw, each with a folded wool blanket. In the near left corner, the edge of a heap of old straw. The ground is damp dark earth, wet at the foot of the bank, with a thin line of weeds there.
```

### W7 — The shelves at night

Input: `refs/W7 shelves at night ref.png`. Save as `W7 shelves at night.png`.

Replace the template's **fifth line** with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Two small warm lights only: a low fire in the foreground at the bottom edge, between the two log seats, lighting the grass, the seats and the nearest walls for a few metres and no further; and far off one small tallow lamp on the deck against the bank, lighting a little of the planks and of one hovel. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lamps, no lit candles, ` from the last line. View paragraph:

```
View at night from beside a camp fire, looking north-west. In the foreground, two log seats on trampled earth with tufts of coarse grass. On the left, two low hovels of boards and bark with single-slope roofs. On the right, two board huts stay as they are, and at the right edge an open lean-to on posts over a bed of straw with a blanket. In the distance between them, against the dark bank under the tall log palisade, a deck of rough planks on posts with a low hovel on it, a small higher platform at its left end with a steep plank stair, a stair of split logs coming down to the yard, two canvas tarps hanging from the deck's edge and a heap of straw on the ground. The two tall dark blocks at the left stay as they are.
```

The capture hides the shelf's corner (where the lamp stands) behind the board hut: the lamp will be painted
somewhere on the visible deck. Judge only whether one small light is enough.

---

## Build brief (facts the build keeps)

Measured on the site and on the massing used for the captures (world coordinates, x east, z north). The yard is flat
at y 0.6. Along the diagonal bank, places are given as **s** metres from F0 = (−31, 41.5) along (0.731, 0.682) and
**off** metres out from the bank's foot along (0.682, −0.731).

| What | Value |
|------|-------|
| Bank foot | Diagonal F0 (−31, 41.5) → (−23.5, 48.5); then z ≈ 49.7 for x −21..−17 and z ≈ 50.5 for x −16..−12. Crest y 5.0–5.9, about 1.5–2 m in from the foot |
| Palisade | `outer-fence-3/Panel_047`–`056`: box bottoms y 2.6–4.3, tops y 9.3–10.8; log feet about y 2.0 on the north bank |
| Shelf, diagonal arm | Top y 2.8; s 0.5..10.3, off −0.6..+2.4 (3.0 m deep, centre (−26.44, 44.52), yaw 47°); posts on off 2.25 at s 0.7, 3.1, 5.5, 7.9, 10.1 |
| Shelf, north arm | Top y 2.8; x −23.5..−15, z 47.4..50.4; posts on z 47.55 at x −23, −20.5, −18.3, −15.2 |
| Shelf hovels | 2.0 × 1.5 m, walls 1.4 m, backs in the bank: s 5.2 and s 8.3 (off 0.15); (−20.6, 49.65) and (−16.7, 49.65). Walk left in front: about 1.5 m |
| Perch | Top y 4.4; 2.0 × 2.2 m at s 0.5, off 0.6, i.e. about (−30.2, 41.4); plank seat on its bank side; steep plank stair from the shelf, s 1.6..4.0 along the bank |
| Log stair (west) | From the shelf's edge at s 2.0 (about (−27.9, 41.1)) out 2.8 m to the yard at (−26.0, 39.1); 1.1 m wide, steps under 0.3 m |
| Plank ramp (east) | From the north arm's edge at (−17.5, 47.4) south to (−17.5, 43.0); 1.2 m wide, 26.6° |
| Straw heap (drop) | About (−22.9, 44.8), 2.4 × 2.0 m; the rail is open above it, s 7.9..9.1 |
| Bays under the shelf | Three straw beds at s 3.6, 6.0, 8.6 (off 0.9); tarps from the deck's edge at s 3.6 and 6.1 |
| Burrow | Mouth 2.2 m wide, 1.8 m high at (−19, 49.75), posts at x −20.25 and −17.75; hollow about x −21..−17, z 50.3..52.2, floor y 0.6; barrel at (−22.3, 48.5); sacks at (−16.1, 49.3), (−15.6, 48.8) |
| Ground hovels | 2.0 × 2.4 m, walls 1.2 m: (−12.5, 34.0), (−11.6, 31.3), (−15.2, 31.9), (−17.6, 35.0), (−21.6, 34.4), (−24.8, 36.7) |
| Lean-to | Roof 3.2 × 2.6 m on four posts at (−8.8, 42.3), open to the south, one straw bed |
| Fire | Stays at (−8.5, 36.5); log seats at (−8.2, 38.2) and (−10.3, 36.1) |
| Shelf lamp | On a post at the corner, (−22.9, 47.6), 1.6 m over the deck |
| Shell huts moved | `PlayersZone/worker-hut-02 (4)`: (−22.0, 37.7) → (−12.2, 41.2); `worker-hut-02 (3)`: (−13.5, 41.8) → (−11.8, 45.0). Door sides to be set in the build |
| Removed | `WretchesCorner`: `worker-hut-19`, `19 (1)`, `19 (2)`, `20`, `21`, `22`, `22 (1)`, `22 (2)`, `23`, `23 (1)`–`(4)`, `24`, `worker-tarp-wretches`, `(1)`–`(6)`, `Fire`; `PlayersZone/worker-tarp-north (6)` |

Constraints:

- **The shelf is 3.0 m deep, not the 2.4 m first planned**: with 1.5 m hovels on it, 2.4 m left a 0.9 m walk, too
  narrow to bake a NavMesh on.
- **No way over the wall.** No walkable surface above y 4.6 (the perch is at 4.4; a jump adds 1.27 m; the lowest
  palisade top is y 9.3). Hovel roofs on the shelf reach about y 4.7: Not Walkable, and not reachable from the perch.
- **Arrival sight lane:** its north edge passes (−29.3, 34.5), (−23.5, 32.3), (−17.7, 30.1). The ground row stands
  1.2 m or more north of it. Check `Lane_L_*` paths after the rebake.
- **Kept clear:** `Spot_QuarryWorker_Night` (−7.2, 37.8) at the fire; the walk from the fire past the lean-to to the
  latrine (−10, 48.7); 1.9 m between the ramp and the moved shell huts.
- **Not touched:** the Sites-owned `Latrine`, the palisade panels, `ArrivalGate`, Stefan's hut `worker-hut-02 (5)`, the
  east row `worker-hut-16`–`18`, the south-west groups of `WretchesCorner`.
- **The burrow is a terrain hole** (cells of 1 m): its sides, roof and back are modelled. The back wall stands
  before the palisade's line (z 52.4); behind it, about 2 m of earth to the compound side. Opening it is a later spec.
- **Fitted to the bank:** the model is built against a ground capture, like the warehouse. The place command
  refuses when the bank has changed since.
- **Movable pieces** (first list, settled at the second pause of the spec): each shelf arm with its posts, rail and
  bays; each shelf hovel; the perch with its stair; the log stair; the ramp; the straw heap; the burrow's shoring;
  each ground hovel; the lean-to; the fire; each log seat; the lamp post; the barrel. Beds are `Bed_FloorPallet`
  (the lean-to's, the three bays', the perch's bedroll is a plain prop).
- **Budget:** what stands there today draws about 9,000 triangles. Target for everything new: under 40,000.

**Ground brief** (to be turned into `camp-ground.json` data after the verdicts):

- **Zone** `wretches-corner`, about x −32..−14, z 30..51, ground `packed` (east of x −14 the plot is inside
  `starting-corner`).
- **Worn lines** (trodden, 1.5–2 m): fire (−8.5, 36.5) → ramp foot (−17.5, 43); fire → log stair foot (−26, 39.1)
  through the yard; ramp foot → burrow mouth (−19, 49.5); along the foot of the diagonal arm from the stair to the
  corner; fire → latrine past the lean-to; yard → arrival lane between the hovels at (−19.5, 33).
- **Trodden spot** round the fire, radius about 2 m. **Wet spots:** the drip line of the diagonal arm at about s 5
  and s 9 (off 2.6), the foot of the north arm by the barrel, the ramp foot.
- **Grass:** on the bank face (outside the camp's wall strip rule: check what the painter gives on a slope), at the
  hovels' backs, round the shell huts, at post feet; none in the yard.
- **Clutter anchors:** the fire piece (`fire`; replaces `wretches-fire`), the straw heap and the sacks (`goods`).
  An area of loose stone and rubble at the bank foot west of the log stair.
- **Decal routes:** boot prints fire → ramp foot → burrow, and along the yard to the log stair; a closed ring of
  prints round the fire; an ash ring under the fire; a puddle on each wet spot. No ruts.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| W1 shelves from the yard | 2026-12-08 | Yes | Carry: bark-on posts lashed with rope, uneven planks, thin pole rail; hovels of boards, wattle and rag with bark-and-board roofs; torn tarps with straw and sacks behind; the burrow as a plain dark mouth with a barrel; wet drip line with puddles, grass only on the bank's lip and at post feet. Ignore: the stone tower, the two red flags, the fire ring in the yard, the chips. Differs from the massing: hovels door-height (kept 1.4 m in the build), straw heap painted as twigs |
| W2 from the arrival gate | 2026-12-08 | Yes | Carry: the perch as a bare platform with a seat and a blanket over its edge, no roof; the shelf leaning on the rock with nothing closing the gap; log stair of half-logs on two stringers; churned wet yard. Ignore: the rain haze, the tall dark slab at the right |
| W3 from the square | 2026-12-08 | Yes | Carry: **the ground hovel** — a lean-to roof of bark slabs on lashed poles over walls of upright boards and wattle, chest high, open under the roof: the best hovel of the set. The shelf's hovels read as the same family above them. Ignore: loose boards lying in front of each hovel, the lamp left as a yellow mark |
| W4 overview | 2026-12-08 | Yes | Carry: the layout reads (L-shaped shelf, perch, stair, ramp with cross-battens, row, lean-to, fire); worn dark yard, grass at hovel backs and round the shell huts. Ignore: a second fire ring in the yard and two flags (copied from W1), chips. Differs from W3: ground hovels as closed boxes with near-flat roofs |
| W5 from the perch | 2026-12-08 | Yes | Mood view only: the stage, the cookhouse and the fort tower over every roof. The view is worth the climb. Ignore: the fort's details, the chips |
| W6 under the shelf | 2026-12-08 | Yes | Carry: round joists under wide planks with daylight in the gaps, rope-lashed bark posts, one torn tarp, straw beds with a folded blanket, wet rock with roots, nettles at the foot. Dark but readable without a light. Ignore: the stair painted as leaning poles; the hovel in the yard left with a plain roof |
| W7 shelves at night | 2026-12-08 | Yes | Carry: one lamp is enough to mark that there is a level up there; the fire lights the seats and the nearest walls only. The shelf's shape itself is lost in the dark: accepted, or a second lamp at the perch (question 8) |

**Decided by the user on 2026-12-08:** all seven kept. Answers to the nine questions: (1) round posts with the bark
on, lashed with rope, under uneven nailed planks; (2) one hovel family, W3's: a lean-to roof of bark slabs on
lashed poles over low walls of upright boards and wattle, the shelf's hovels the same and shallower, 1.4 m at the
wall (not W1's door height); (3) nothing closes the gap between deck and bank; (4) hanging tarps, no wattle sides;
(5) the burrow's mouth is two posts and a lintel, no rag, a barrel beside it; (6) one thin pole rail, open over the
straw heap; (7) the perch is a bare platform with a seat and a blanket, no roof; (8) the fire and one lamp at the
shelf's corner, none at the perch; (9) a wet churned yard with puddles on the drip line, grass only on the bank's
lip, at post feet and hovel backs, sparse straw, no chips.

### As built (2026-12-08; closed as built by the user, hovels to be remade in a later spec)

27 pieces, about 30,000 triangles; contract and pipeline: `Prefabs/World/WretchesShelves/CLAUDE.md`.

- **Differs from the brief:** the burrow is 2.9 × 1.75 m, not about 4 × 2 m, and its mouth 1.9 m clear, not 2.1
  (the bank is a ridge about 2 m thick with the palisade on it; the deck's underside sits over the mouth); the perch
  is 2.6 m square with a 1.3 m stair (smaller did not bake); the lamp is the kit lantern on a pole from the ground;
  the bank is faced with eleven kit rocks in a hand-owned group; no worn line to the latrine.
- **Judged by the user at the second pause:** the hovels are too small to enter, and the shelf hovels and the bay
  beds cut into the bank. Answer 2 (shelf hovels 1.4 m deep at the wall) is withdrawn. Their idea for the remake:
  each hovel a visible front built into the stone, with the rest of the room in a terrain hole behind it, and the
  lower level (the bays) widened the same way. The limit to design round: the palisade stands 0.9 m behind the
  west foot line and at z 52.1–52.5 behind the north bank.
- Captures: `Artworks/Starting area/Camp/Wretches shelves/built/` (W1–W6 and W8 top-down by day, W7 and W7b at 23:00).

---

## Second pass — rooms set into the bank (R1–R4)

> Spec: `spec-area-1-wretches-shelves-rooms`. The first pass was closed with hovels nobody could enter and with
> shelf hovels and bay beds cut by the terrain. This pass makes every hovel a room. The seven W artworks stand: only
> the fronts in the rock, an alcove under the shelf and a room's inside are painted again.

### The place, second pass

- **What changed in the story.** Nothing. The Wretches dug where they could not build: the bank is the Company's
  wall footing, so they hacked back the metre of rock the wall leaves them and closed each hole with a front of
  boards and wattle. A room is half hut, half hole.
- **Shelf rooms (four).** A front on the deck, about 2.8 m wide and 2.25 m high, with a doorway a man walks
  through (1.0 × 2.1 m). The room is about 2.6 × 2.3 m inside; its back metre is in the rock. A lean-to roof runs
  from the front up into the rock just under the bank's crest. One bed on the floor along the back.
- **Alcoves (three).** Under the west arm, one per bay between the posts: a hollow about 2.4 m wide, 1.4 m deep
  and 2 m high, hacked into the foot of the bank, with one bed. Under a shelf room, the alcove's roof is the
  room's floor.
- **The burrow** grows wider (about 4.9 m, two beds) under the north arm; its mouth stays as built.
- **The west deck** is 0.8 m deeper, so 1.6 m stays to walk in front of the fronts.
- **Stone round every front and every mouth.** Rock closes on the boards: no gap, nothing leaning on the bank.
- **Ground hovels.** Four instead of six, each a room (about 2.6 × 2.9 m outside, a doorway of 1.0 × 2.1 m, one
  bed), door-height as W1 painted them. No new artwork: W1 and W3 give their walls and roof.
- **Why only a metre.** Measured: the palisade's camp face stands 0.94 m behind the west foot line with the guard
  post's terrace right behind it, and at z 52.4 behind the north bank with its log feet at y 2.0. No room passes
  the wall.

### What the second-pass artworks should settle

10. **The front's wall:** upright boards, a wattle panel, or both; what hangs in the doorway (a rag, nothing).
11. **Roof into rock:** how the lean-to roof ends against the bank (bark slabs run under an overhang of rock, a
    packed line of rubble and earth, turf).
12. **The stone round a front:** rock hacked back with picks, loose rubble packed into the gaps, or boulders
    left standing each side (R1, R2).
13. **The alcove's mouth:** bare hacked rock, or two posts and a lintel like the burrow; a tarp over one bay or
    none (R3).
14. **Inside a room:** where boards end and rock begins; the floor (deck planks in front, bare rock or earth at
    the back); how dark it is with no light of its own (R4).
15. **Ground under the shelf:** what lies at an alcove's mouth (trodden earth, a sill log, straw dragged out).

### How to generate (second pass)

1. Input image: the capture in `refs/` (1920 × 1080). Second reference image, for **all four views**: the accepted
   `W1 shelves from the yard.png`. The template's second line already says which is which.
2. Prompt: the template below with the view's paragraph in place of `{VIEW}`. R3 and R4 replace the fifth line.
3. Save beside `refs/` under the name given.
4. Generate **R1 first** and judge it. If its stone and fronts are accepted, use R1 instead of W1 as the second
   image for R2–R4.
5. Each view paragraph names only what that view shows: add nothing to it (a named object gets painted).

In these captures the deck, its posts and rails, the stairs, the ramp, the straw heap, the burrow, the palisade,
the bank and the kit rocks are **finished**. Placeholders, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Dark brown boxes | Fronts and inner walls of rough boards and wattle |
| Grey-brown slabs | Lean-to roofs of bark slabs and ragged boards (R4: the underside of that roof) |
| Plain light-grey blocks, slabs and balls | Natural rock of the bank, hacked back round a front or a mouth |
| Black rectangles | A dark doorway (on a front) or the dark inside of an alcove (at the bank's foot) |
| Straw-yellow slabs | Beds of straw and sacking on the ground |
| Dull grey-green slabs | Coarse wool blankets |
| Light orange-brown slab (R4 only) | The room's floor of deck planks |
| Off-white ball (R4 only) | A full sack |

### Template (second pass)

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the first input image. Keep the camera, the composition and the position, size and proportions of every structure and object exactly as they are. The tall wall of upright sharpened logs, the plank decks on bark posts with their pole rails, the stairs, the plank ramp, the heap of straw, the rock bank and its mossy boulders are finished: keep them exactly as they are. Every smooth single-coloured box, slab, block, ball and rectangle is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. Add no object where the first image shows none.
{VIEW}
The place is the poorest corner of a trading company's labour camp, where the lowest workers live against a wet bank of rock and mud. They have hacked shallow hollows into the rock and closed each with a front knocked together from what the camp throws away. The dark brown boxes are those fronts: walls of split grey-brown upright boards and woven wattle on crooked poles, patched with rags. The black rectangle on a front is its open doorway, dark inside. The grey-brown slabs are lean-to roofs of bark slabs and ragged boards held down by lashed poles, running back into the bank. The plain light-grey blocks, slabs and balls are the natural rock of the bank where it has been hacked back with picks: rough, wet, dark grey-brown stone with pick marks, roots and moss, with loose rubble and earth packed into the gaps, closing tight round the boards; never built stonework. The black rectangles at the foot of the bank are the dark insides of shallow hollows dug into the rock. The straw-yellow slabs are beds of old straw and sacking, the dull grey-green slabs coarse wool blankets. Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no arches, no glass windows, no chimneys, no ladders, no doors on hinges, no furniture, no rugs, no decorations, no banners, no flags, no tower above the palisade, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no fire stones, no lit lamps, no lit candles, no smoke, no fog, no light rays, no wood chips strewn over the ground, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Views (second pass)

#### R1 — Shelf fronts in the rock (the look-setting view)

Input: `refs/R1 shelf fronts in the rock ref.png`. Save as `R1 shelf fronts in the rock.png`.

```
View at eye level from a yard, looking north-west at a bank of wet rock about five metres high with the tall log palisade on its top. A deck of rough planks on bark posts runs across the picture, a little over two metres above the yard, with a rail of thin poles; a higher small platform and a stair of split logs stand at the left. On the deck, two fronts of boards and wattle are set into the bank side by side, each with one dark open doorway a man can walk through and a lean-to roof of bark slabs running back into the rock; rock hacked back with picks closes round each front, between the two and above their roofs. At the right edge, part of a third front. Under the deck, at the foot of the bank, three shallow hollows are dug into the rock between the posts, dark inside, each with a bed of straw and a folded blanket at its mouth; rough rock stands between them. In the foreground right, the heap of old straw stays as it is. The yard is dark trampled earth, wet under the deck's edge.
```

#### R2 — North fronts over the burrow

Input: `refs/R2 north fronts over the burrow ref.png`. Save as `R2 north fronts over the burrow.png`.

```
View from a yard looking up and north at a deck of rough planks on bark posts against a bank of wet rock, the tall log palisade on its top. On the deck, two fronts of boards and wattle are set into the bank side by side, each with one dark open doorway and a lean-to roof of bark slabs running back into the rock; a rib of hacked rock stands between the two fronts and rock closes on their outer sides. Under the deck, the boarded hollow with its two posts and lintel, the straw and the sacks stay exactly as they are. The plank ramp at the right, the small dark object on the rock at the left and the boulders stay as they are. The ground is dark trampled earth with tufts of coarse grass at the right.
```

#### R3 — An alcove under the shelf

Input: `refs/R3 alcove under the shelf ref.png`. Save as `R3 alcove under the shelf.png`.

Replace the template's **fifth line** with:

```
Deep shade under a low plank deck, cold grey daylight coming in from the left, the hollows on the right dim and their far ends dark. Muted earthy palette: dark wood browns, wet stone greys, sackcloth greys, earth browns; no saturated colors, no glow.
```

View paragraph:

```
View from under a low deck of rough planks on round joists, looking along the foot of a bank of wet rock on the right. Two shallow hollows are hacked into the rock side by side, each about as wide as a bed is long and as high as a man, dark inside, with rough pick-marked rock standing between them and over them as a lintel of natural stone. In each hollow a bed of old straw and sacking lies on the ground with a folded wool blanket at its near end, half inside the hollow. On the left, the row of bark posts, the yard beyond, the stair of split logs and the board huts stay exactly as they are. The ground is damp dark trodden earth, worn bare in front of each hollow, with a little straw dragged out.
```

#### R4 — Inside a room

Input: `refs/R4 room interior ref.png`. Save as `R4 room interior.png`.

Replace the template's **fifth line** with:

```
Dim interior, cold grey daylight coming from the doorway behind the viewer and through cracks between the boards, the back of the room in shadow. Muted earthy palette: dark wood browns, wet stone greys, sackcloth greys; no saturated colors, no glow, no lamp.
```

View paragraph (the plain strip of landscape at the lower left edge is outside the room: paint it as a dark board wall):

```
View from the doorway into a very small room, half hut and half hole. The near half is built: walls of rough upright boards and wattle on the left and right, a low sloping ceiling of bark slabs on thin pole rafters overhead, a floor of uneven planks. The far half is dug into rock: the back wall, the far ends of both side walls and the ceiling above them are rough natural rock, wet and pick-marked, with two lumps of rock left standing out of it. Along the back wall, on the bare rock floor, a bed of old straw and sacking with a folded wool blanket at its left end. In the near right corner, one full sack of stained linen on the planks. Nothing else in the room.
```

### Build brief, second pass (facts the build keeps)

World coordinates; `s` / `off` as in the first brief. Measured in the scene on 2026-12-08.

| What | Value |
|------|-------|
| West wall (`outer-fence-3/Panel_047`–`051`) | Centre line off −1.24, camp face off −0.94, 0.6 m thick; box bottoms and log feet y 3.4–4.3; tops y 10.2–10.8 |
| Behind the west wall | A terrace at y 2.5 from off −2.5: the guard post's house, store, the dock guard's bed and chest stand against the wall |
| West bank face | off +0.7 at yard level, off +0.35 at deck level for s 4–9; leans back to off −0.2 for s 1–3; crest y 5.5–5.8 from off −0.5 to −1.5 |
| North wall (`Panel_052`–`056`) | Camp face z 52.4; log feet y 2.0–2.1 under 053 and 054 (x −20.7..−15.1), y 3.2–3.3 under 055 and 056 |
| North bank face | z 50.0 (x −20..−19) to z 51.0 (x −16..−10) at yard level; z 50.7–51.3 at deck level; crest y 4.9 at z 52–52.5 |
| East of x −14.7 | The bank holds the `Environment/Rocks/NorthShore` kit rocks: nothing is dug there |
| Room limits | Back boards no further than off −0.7 (west) and z 52.15 (north) |
| West deck | off −0.6..3.2 (3.8 m), s 0.5..10.3, top y 2.8; outer posts on off 3.05 |
| Shelf rooms, west arm | Massed at s 4.3 and s 8.3: front 2.8 m wide from off 0.2 to off 1.6, 2.25 m high; doorway 1.0 × 2.1 m; roof from y 5.1 at off 1.9 to y 5.5 in the rock |
| Shelf rooms, north arm | Massed at x −20.2 and x −16.6: front 2.8 m wide, its face at z 49.75; walk left on the deck 2.35 m |
| Alcoves | Massed at s 4.3, 6.7, 9.0 (one per bay): mouth 2.2–2.4 m wide, 2.0 m high at off 0.7; back at off −0.7 |
| Burrow | Five cells wide (about x −21.5..−16.6), back as today (z 51.76); ceiling 10 cm lower |
| Ground hovels | Four, about 2.6 × 2.9 m outside, in the band between the sight lane's north edge + 1.2 m and the yard walk (3.9 m deep at x −24, 6–7 m at x −18..−13) |
| NavMesh agent | Height 1.8, radius 0.3, climb 0.75; terrain cell 0.977 m |

Constraints:

- **No room passes the wall**, and no terrain corner is sunk where it would change the ground height under a
  panel's box (Camp Edge reads that height for the logs' feet).
- **The west bank is diagonal on a square grid:** its holes are staircases of cells, wider than the rooms; the
  rebuilt bank (`M_Camp_BankRock`) covers each hole's cells and carries the collar.
- **Roofs:** the fronts' roofs reach about y 5.5. Not walkable for agents; a player on one stays 3.8 m or more under
  the lowest wall top (9.3).
- **Corner:** agents cross from the west deck to the north deck on the decks (today they go round by the yard).
- **Kit rocks:** `Environment/Rocks/WretchesBank` is stood again once for this layout (agreed: hand moves in that
  group are lost). In the captures the four rocks crossing a front are hidden.
- **Tarps:** hidden in the captures; kept or dropped by answer 13.
- **Pieces:** each shelf room with its collar, hole lining and bed; each alcove with its collar and bed; the
  burrow; each ground hovel with its bed; the arms, perch, stairs, ramp, heap, lean-to, fire, seats, lamp post,
  barrel and sacks as in the first pass.
- **Budget:** 30,040 triangles today; estimate for the second pass 38,600; cap 40,000.

**Ground brief, second pass:**

- **Worn lines:** `wretches-stair` and `wretches-arrival` end at the stair's new foot (about (−25.4, 38.5));
  `wretches-bays` runs along the alcove mouths 0.8 m further out; `wretches-hovels` follows the new row; a new
  `wretches-latrine`: fire (−8.5, 37.9) → (−6.6, 41) → (−6.6, 44.5) → latrine (−9.5, 48), about 1.5 m wide, with
  prints.
- **Wet spots:** the drip line moves out with the deck's edge (off 3.4).
- **Clutter anchors:** paths of pieces that are renamed or gone are removed; straw anchors at the alcove mouths
  if answer 15 asks for it.
- **Decals:** prints on the latrine line; no new puddle or ring. Counts are checked against the caps before the run.

### Verdict log, second pass

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| R1 shelf fronts in the rock | 2026-12-08 | Yes | Carry: fronts of upright boards with a low wattle panel beside each open doorway, rags pinned to the boards; a roof of ragged boards and bark running into the rock; alcoves as rounded hacked mouths with rock piers behind the posts, rubble at their feet, beds half out. Differs from the massing: one long roof over both fronts (not built: a roof per room) |
| R2 north fronts over the burrow | 2026-12-08 | Yes | Carry: the same front family seen from below, a roof per front, rubble packed at the bank's foot beside the burrow. Ignore: the strip of pale light between the two fronts (a rib of rock stands there) |
| R3 alcove under the shelf | 2026-12-08 | Yes | Carry: bare hacked rock with an overhanging natural lintel, no timber; the bed lying along the mouth, straw and sackcloth dragged out, loose stones at the pier's foot, roots; the far end dark |
| R4 room interior | 2026-12-08 | Yes | Carry: boards and wattle for the near half, pick-marked rock for the far half; planks up to the bed, a ceiling of boards on pole rafters, one sack; readable with no light. Ignore: the square slab on the back wall (reads as a cut block) |

**As generated (2026-12-08, by the user with their own tool).** The prompts used were cut to each view: only the
finished objects and placeholders in frame, R3 with `no shoring timbers, no hanging cloth` added, R4 with nothing
from outside the room. Use that cut form for any regeneration.

**Decided by the user on 2026-12-08:** all four kept. Answers: (10) upright boards with a low wattle panel beside
the doorway, nothing in the doorway, rags pinned on the boards; (11) the roof runs straight into the rock under an
overhang; (12) rock hacked back, a rib of rock between neighbouring fronts, rubble at the foot, no modelled
boulders (the kit rocks stay the boulders); (13) bare hacked mouths, rounded, no posts or lintel of their own, **no
tarps**; (14) boards to the middle of the room and rock beyond, planks up to the bed, no light inside; (15) trodden
earth at each mouth with straw and sacking dragged out and a few stones at the piers. **A roof per room**, not
R1's long roof: each room is a piece that moves with its whole roof.

### As built, second pass (2026-12-09; approved by the user on sight)

- 26 pieces, 30,963 triangles, 14 floor beds. Contract: `Prefabs/World/WretchesShelves/CLAUDE.md`.
- **Shelf rooms:** two twins on the west arm (2.1 m wide, sharing a wall), two on the north arm over the burrow
  (2.5 m wide, 2.3 m deep). A front of upright boards with a low wattle panel and a pinned rag beside a 2.1 m
  doorway, a roof of boards and bark per room running into the rock, a floor of planks then rock, one bed, one sack.
- **Alcoves:** three under the west arm, 1.4–1.55 m wide, bare rock with squared mouths (R1's were rounded), the
  bed lengthwise and half out, a split log and straw before it, a few stones at each rib's foot.
- **Burrow:** 4.6 m wide, two beds, ceiling 2.05 m, mouth 1.97 m clear.
- **Hovels:** four, 2.6 × 2.9 m, W3's family made enterable; `Hovel_1` in the hollow south-east of the yard.
- **Rock:** one rebuilt piece per arm on `M_Camp_BankRock`, not a collar per front; eleven kit rocks at its ends
  and in the crest. It reads darker and rougher than the terrain bank beside it: accepted.
- **No tarps**, a roof per room (user). Night: the fire and the one lamp; the rooms are dark.
- **Agents** reach every doorway, hovel, alcove mouth and the burrow, cross the corner between the arms on the deck
  and walk to the latrine; on the west arm they use only the deck half of the rooms (no terrain corner can be sunk
  there). The player enters everything; jump runs from the decks, the perch, the roofs and the crest stay inside.
- **Ground:** `wretches-stair`, `-bays`, `-arrival` and `-hovels` moved; new `wretches-hollow` and
  `wretches-latrine` (with prints).
- Captures: `Artworks/Starting area/Camp/Wretches shelves/built/` (R1–R8 by day, R1, R2 and R9 at 23:00).
