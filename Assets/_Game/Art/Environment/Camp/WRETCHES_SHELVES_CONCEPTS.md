# Wretches' Shelves Concepts — reference captures, prompts and build brief

> Read when generating or judging a Wretches' Corner artwork (W1–W7), or before building the Shelves. Art rules these
> prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder), in particular *One wood*, *Cloth*,
> *Density*, *Scale* and *Weight*; ground: `GROUND_CONCEPTS.md`; the closest built precedent: `EAST_COURT_CONCEPTS.md`.
> Spec: `spec-area-1-wretches-shelves`.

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
- **Not touched:** the Sites-owned `Latrine`, the palisade panels, `ArrivalGate`, Bren's hut `worker-hut-02 (5)`, the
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

