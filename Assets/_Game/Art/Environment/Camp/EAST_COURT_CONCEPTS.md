# East Court Concepts — reference captures, prompts and build brief

> Read when generating or judging an east-court artwork (T1–T7), or before building the worker hut family or the
> court. Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder), in particular
> *Hut shell*, *One wood*, *Density*, *Scale* and *Weight*; hut shell contract: `Prefabs/World/Huts/CLAUDE.md`; ground:
> `GROUND_CONCEPTS.md`. Spec: `spec-area-1-east-court-hut-family`.

The east court is the ring of worker huts east of the camp square in `TentCamp/PlayersZone` (x 7..25, z 10..30),
between the kit log wall `Camp/WallRun`, the inner palisade and the gang's quarter. Before this pass it was 15 copies
of the one 3 × 3 m board hut, fused wall to wall round a graybox fire, all empty, with no way in from the square and
none out to the gang side. The whole worker half is built from that one hut (40 in `PlayersZone`). This pack fixes
the look of a **hut family** (twin hut, bunkhouse, sleeping shed, a kit of variations) and of the court rebuilt with
it, before the build: seven captures with temporary massing shapes, one image-to-image prompt per capture, and the
facts the build must keep.

---

## The place

- **Who built it.** The home yard north of here is the oldest corner: single huts, one family of boards each. The
  work gangs that came later were bigger and got less. The Company handed each gang a cartload of boards and a day:
  one long bunkhouse for six, a shared twin hut, an open shed against the palisade for those who came last. Still
  the poorest building in the camp, a step under the home yard: fewer posts, more patches, bark where boards ran out.
- **The yard.** One fire with a kettle, three log seats, a chopping block and a woodpile, a water barrel by the shed.
  A lantern on a tall pole stands inside the gateway: it is the court's mark at night, seen from the square.
- **The gateway.** Two pieces of the log wall were pulled out so the gang reaches the square and the morning call
  without walking round. A Company flag stands in the opening. The cart that leaned there was pushed aside.
- **Bunkhouse** (south-west corner, 4.5 × 7 m). Five pallet beds along the side walls, a crate table with a candle
  between the beds at the far gable, sacks, a peg rail, one box. Doors to the yard and to the gateway.
- **Twin hut** (north-east, 3 × 6.2 m). Two rooms, two doors on the yard side, one with a porch on two posts, a
  plank bench between the doors.
- **Long hut** (east, 3 × 4 m) and **three single huts** (kept from before), each with a small difference: a
  bark-slab roof, a canvas patch, a plank door, a cloth flap, a wattle panel where boards were missing.
- **Sleeping shed** (south, 2.5 × 5.5 m). A board roof on six posts against the inner palisade, open to the yard,
  three beds of straw and sacking on the ground.
- **The hidden passage.** Between two huts on the east side an old tarp hangs across a 1.2 m gap. Behind it the gap
  runs through to the gang's side. It must read as a rag drying or a draught screen, not as a door.
- **At night** the fire and the lantern. Nothing else: nobody here owns a candle worth burning.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **Bunkhouse**: does it read as poorer than the cookhouse and as one building, not two huts joined? Roof boards
   with weight poles like the huts, or bark slabs?
2. **Roof variants**: boards with weight poles, bark slabs, boards with a canvas patch. Which hold together as one
   wood, and which to drop.
3. **Porch and doors**: how much a porch on two posts, a plank door or a cloth flap changes a hut's silhouette from
   across the yard (T6, T7).
4. **Sleeping shed**: open on one side only (as massed) or on three; board roof or bark.
5. **Night**: the fire and one lantern on a pole. Enough to mark the court from the square, or does it need a second
   light at the gateway?
6. **The gateway**: bare log ends as cut, or a rough lintel pole across the opening.
7. **The hidden passage**: does the hanging tarp read as ordinary (T2)? Should something stand in front of it (a
   barrel, a bundle)?
8. **Closed gaps**: boards or wattle between buildings that stand too close to walk between.
9. **Ground** (where it differs from the camp-wide answers of `GROUND_CONCEPTS.md`): how worn a yard this big is, and
   how far grass comes in from the palisade and the shed.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/East court/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/East court/`).
4. Generate **T1 first** and judge it before the others: it sets the look the rest must match. Then add the accepted
   T1 as a second reference image to every later view, change the second line's opening to
   `Repaint the first input image.`, and append these two sentences to that line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   `Add no object where the first image shows none.`
5. **T5 is an interior** and **T4 is the night view**: each replaces the template's fifth line, as given under the
   view (T4 also edits the last line).
6. Fill the verdict log at the end.

In every capture these are real and finished: the small board huts with pole-weighted board roofs, the tall log
palisade, the lower wall of upright logs beside the gateway, the cart, the warehouse and its ramp, the flags, the
fort tower and the ruins in the distance. The dark plain buildings without texture behind the east huts are graybox
and stay as they are. Every smooth single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls and gables | Board walls of the new buildings (bunkhouse, twin hut, long hut), the shed's two end walls, the boards closing a gap |
| Grey-brown slabs | Roofs: the buildings' two slopes, the shed's single slope, the porch |
| Light orange-brown poles, beams, boxes and cylinders | Carpentry: the shed's posts, the porch's posts, the lantern pole and its arm, the plank bench, a peg rail, the pallet bed frames; the three long cylinders lying round the fire are log seats, the short upright one a log stool |
| Dull grey-green slabs | Wool blankets on the beds |
| Dark brown boxes; dark brown short cylinder | Plank crates and boxes; the tall long block against the bunkhouse is a stack of split firewood; the short cylinder is a chopping block |
| Pale yellow cylinders | Water barrels; the small one is a bucket |
| Off-white flattened balls | Full sacks |
| Flat pale straw-yellow slabs | Trodden straw on the floors and under the shed's beds; outside, wood chips round the chopping block |
| Grey low disc | A ring of fire stones |
| Black ball on three black rods | An iron kettle on a tripod |
| Dull beige upright slab under an orange-brown pole | An old canvas tarp hanging from a pole across a gap between two huts |
| Small yellow box | A lantern; on a crate, a tallow candle |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for T4 and T5, the last line for T4).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure and object exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The small board huts with board roofs weighted with lashed poles, the tall wall of upright sharpened logs, the lower wall of upright logs, the cart, the large timber warehouse and its ramp, the plain faded dark-red flags on their poles, the stone tower and the ruins in the distance are finished: keep them exactly as they are. Every smooth single-coloured wall, slab, pole, box, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings.
{VIEW}
The place is a yard of a trading company's labour camp, where work gangs live in the poorest buildings of the camp, knocked together in a day from rough boards. The mid-brown walls are walls of weathered grey-brown boards nailed to a frame of dark posts, uneven, with gaps and patches, the gables boarded vertically. The grey-brown slabs are roofs of rough boards laid down the slope with ragged ends, held down by lashed poles. The light orange-brown shapes are plain camp carpentry in weathered, split wood: posts with the bark half on, a plank bench, a tall pole with a short arm, log seats and a log stool, low pallet beds of rough planks. The dull grey-green slabs are coarse wool blankets. The dark brown boxes are small plank crates and boxes, old and patched; the tall long block is a stack of split firewood under a few loose boards; the dark brown short cylinder is a chopping block with an axe scar. The pale yellow cylinders are old oak barrels with rusted iron hoops and a wooden bucket. The off-white flattened balls are sacks of rough undyed linen, stained and patched. The flat straw-yellow slabs are trodden straw on a dirt floor, or wood chips on the ground. The grey disc is a ring of soot-blackened fire stones, the black ball a soot-blackened iron kettle on an iron tripod. The small yellow box is a small blackened iron lantern, or a stub of tallow candle in a clay dish. The dull beige slab is an old patched canvas tarp, stained and frayed. Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone buildings, no brick, no plaster, no glass windows, no chimneys, no furniture beyond what is described, no rugs, no decorations, no banners except the plain faded dark-red flags, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lanterns, no lit candles, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### T1 — The court from the square (the look-setting view)

Input: `refs/T1 court from the square ref.png`. Save as `T1 court from the square.png`.

```
View at eye level from the camp square, looking east through a gap in a wall of upright logs into a yard. On the left, the cart and the log wall stay as they are. In the gap, close to the viewer, a flag pole stays as it is. On the right, behind the log wall, the gable end of a long bunkhouse of rough boards, with a doorway in it and a pallet bed seen inside. Through the gap, in the middle of the yard, an iron kettle on a tripod over a ring of fire stones, cold, with three log seats and a log stool round it, and a tall pole with a small iron lantern hanging from its arm, unlit. Behind the fire, the board huts on the far side of the yard stay as they are, and an old canvas tarp hangs across the gap between two of them. The ground in the gap and across the yard is trampled earth, darkest on the line from the gap to the fire, with a thin line of coarse grass at the foot of the log wall.
```

### T2 — The court to the ruins

Input: `refs/T2 court to the ruins ref.png`. Save as `T2 court to the ruins.png`.

```
View at eye level from the south-west of the yard, looking north-east across it. In the foreground, the iron kettle on its tripod over the ring of fire stones, cold, with three log seats and a log stool. On the left, a tall pole of rough wood with a small iron lantern, and two small board huts that stay as they are, the warehouse behind them. In the middle, beyond the fire, a twin hut of rough boards with two doorways, and right of it a longer board hut with a water barrel beside its doorway. Between that hut and the dark board hut on the right, an old canvas tarp hangs from a pole across a narrow gap. Far off above the roofs in the middle, the pale ruins on their ridge stay exactly as they are. The yard is trampled earth with worn darker lines from the fire to each doorway and to the opening between the huts in the middle; coarse grass stands at the hut walls on the left.
```

### T3 — Overview

Input: `refs/T3 overview ref.png`. Save as `T3 overview.png`.

```
High view from the north-west over the yard. In the middle of the yard, the kettle on its tripod over the ring of fire stones with three log seats round it, and a tall lantern pole. At the right, a long bunkhouse of rough boards with a doorway facing the yard, a stack of firewood and a chopping block on wood chips beside it; right of the bunkhouse, a gap in the curved wall of upright logs with a flag in it, and the cart outside. At the top, against the tall log palisade, an open shed: a board roof on posts over three beds of straw and sacking, with a water barrel and a bucket at its corner. At the top left, a twin hut and a longer hut of rough boards. The two small board huts at the bottom, the dark plain buildings at the top, the palisade and the flags stay as they are. The yard is bare trampled earth, with worn darker lines from the gap in the log wall to the fire and from the fire to each doorway; grass survives along the palisade and the log wall and behind the huts.
```

### T4 — The court at night

Input: `refs/T4 court at night ref.png`. Save as `T4 court at night.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Two small warm lights only: the low fire under the kettle in the middle of the yard, and the iron lantern on its pole. Their orange light falls a few metres on the ground, the log seats and the nearest walls, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lanterns, no lit candles, ` from the last line. View paragraph:

```
View at night from the north-east of the yard, looking south-west across it. In the middle, the fire burning low under the kettle on its tripod, with three log seats and a log stool round it. Behind it, the long bunkhouse of rough boards with two dark doorways, a stack of firewood and a chopping block against its wall. Right of the bunkhouse, the gap in the log wall, and inside it the tall pole with the lit lantern hanging from its arm. On the left, against the tall log palisade, the open shed: a board roof on posts over three beds of straw and sacking, in shadow, a water barrel and a bucket at its corner. On the right, close to the viewer, a small board hut stays as it is. Above the palisade, the dark stone tower stays as it is, against the night sky.
```

### T5 — Bunkhouse interior

Input: `refs/T5 bunkhouse interior ref.png`. Save as `T5 bunkhouse interior.png`.

Replace the template's **fifth line** with:

```
Interior, dim: cold grey daylight falls in through the doorway on the left and from behind the viewer, the far end and the roof stay in shadow. Unlit candle. Muted earthy palette: dark wood browns, sackcloth greys, earth browns; no saturated colors, no glow.
```

View paragraph:

```
Interior of a long bunkhouse of rough boards, seen from its end doorway. Board walls on a frame of dark posts, an open roof of rafters and boards with daylight showing through a few gaps, a dirt floor covered with trodden straw. Five low pallet beds of rough planks with coarse wool blankets stand along the two side walls, three on the right and two on the left. On the left, a doorway opens onto the yard, and a plank box stands on the floor between the beds. At the far end, between the beds, a small crate used as a table with a candle stub in a clay dish and a wooden bowl, and a linen sack on each side of it. On the right wall, a peg rail of rough wood. Poor, bare and crowded.
```

### T6 — Twin hut and porch

Input: `refs/T6 twin hut porch ref.png`. Save as `T6 twin hut porch.png`.

```
View at eye level across the north-east corner of the yard. In the middle, a twin hut of rough boards under one roof, with two doorways: over the left one, a small porch roof of boards on two posts with the bark half on; between the doorways, a low plank bench against the wall. On the right, close to the viewer, the side of a longer board hut with a doorway and an oak water barrel beside it; at the right edge, an old canvas tarp hangs from a pole. On the left, the small board huts, the plank ramp and the warehouse stay as they are. Coarse grass and weeds stand at the foot of the twin hut's wall and in the corner on the left; the ground in front of the doorways is trampled earth.
```

### T7 — Hut variants

Input: `refs/T7 hut variants ref.png`. Save as `T7 hut variants.png`.

This capture holds no placeholder: it shows two existing huts, and the prompt asks for two variations on them. In the
template's second line, replace `The small board huts with board roofs weighted with lashed poles, the tall wall` by
`The tall wall`, and use this view paragraph:

```
View at eye level of the fronts of two small board huts standing side by side, the planks and the stack of firewood in the foreground stay as they are. Keep the size, the frame of dark posts and the board walls of both huts. The hut on the left has a roof of overlapping slabs of rough bark instead of boards, held down by the same lashed poles, and a door of three rough planks on leather hinges standing half open in its doorway. The hut on the right keeps its board roof, with a patch of stained canvas tied over one corner of it, a flap of sackcloth hung in its doorway, and one panel of woven wattle in its front wall where boards are missing. Trampled earth in front of the doorways, coarse grass at the wall feet.
```

---

## Build brief (facts the build keeps)

Measured on the site and on the massing used for the captures (world coordinates, x east, z north; the ground is
flat at y 0.47 over the whole court).

| What | Value |
|------|-------|
| Bunkhouse | Centre (9.85, 13.45), 4.5 (x) × 7.0 (z) m, eave 2.5 m, ridge 4.3 m over the ground (y 4.8), ridge north-south. Doors: east wall at z 13.45, north gable at x 9.85. Five pallets: west wall at z 11.1, 13.3, 15.5; east wall at z 11.1 and 15.5 |
| Sleeping shed | Centre (18.9, 11.0), 5.5 (x) × 2.5 (z) m, six posts, roof 2.75 m at the palisade down to 2.15 m at the front, open to the north, end walls east and west, three floor beds |
| Twin hut | Centre (21.5, 28.4), 6.2 (x) × 3.0 (z) m, doors south at x 19.95 and 23.05, porch over the west door (1.5 m deep), bench between the doors |
| Long hut | Centre (23.1, 24.1), 3.0 (x) × 4.0 (z) m, door in the west wall at z 23.2 |
| Singles kept | `worker-hut-15` (23.22, 18.85), `worker-hut-13` (11.53, 25.07), `worker-hut-14 (2)` (13.54, 27.62) |
| Removed | `worker-hut-08`, `09`, `10`, `10 (1)`, `10 (2)`, `11`, `12`, `14`, `14 (1)`, `14 (3)`, `worker-tarp-south`, the graybox `Fire` (16.25, 18.25) |
| Gateway | `Camp/WallRun/SM_Wall_A (1)` and `(2)` out: opening z 18.0..21.8 at x 9. `Flag_3` (8.31, 19.29) stays in it. `SM_Cart_02` moved 5.2 m north in the captures; `SM_Crate_02` and `SM_crateLogs` hidden, to be re-placed |
| Hidden passage | x 21.7..24.8, z 20.7..21.9, tarp on a pole at its west mouth (x 21.7), board sides; comes out in the gang's tarp bay `worker-tarp-mafia (1)` (26.6, 22.0) |
| Fire | (16.8, 19.7): ring, tripod and kettle; log seats at (17.1, 21.6), (18.7, 19.3), (16.2, 17.9); stool (15.05, 20.6) |
| Lantern pole | (13.3, 21.3), 3 m, lantern at 2.6 m on an arm toward the north |
| Woodpile, block | Stack 0.6 × 1.7 m at (12.6, 15.9) against the bunkhouse; chopping block (13.6, 16.8) on chips |
| Water | Barrel (15.5, 12.7) and bucket (16.1, 13.0) at the shed's west corner; a barrel by the long hut's door (21.2, 25.3) |

Constraints:

- **Sightline S1.** From the yard the ruins show over the twin hut's roof (T2). Nothing taller than a single hut
  (ridge about y 4.0) goes north-east of (15, 28); the bunkhouse is the tallest roof and stands in the south-west.
- **Fort tower.** It shows over the inner palisade from the north-east of the yard (T4): keep the shed's roof under
  the palisade's top.
- **North entrance** x 15.8..18.4, z 27..30 stays open (the walk to the warehouse ramp and the home yard).
- **Closed, not walkable:** the 0.8 m between the long hut and the twin hut, the corner between the bunkhouse and the
  log wall, the strip between the bunkhouse and the palisade. Boards or wattle (question 8).
- **Neighbours not touched:** `MafiaQuarters` (x 21.8..28.6, z 9.4..17.1), the gang's huts 27, 29, 30 and its tarp
  bay, every other `Camp/WallRun` piece, `Flag_4`.
- **Movable pieces:** each building, the shed, the gateway dressing, the passage, the fire, the lantern pole, the
  woodpile, each barrel: one piece each under `PlayersZone/EastCourt/Pieces`.
- **Budget:** the ten huts removed draw about 131,000 triangles today (13,100 each, most of it weight poles and
  lashings). Target for everything new: under 60,000.

**Ground brief** (to be turned into `camp-ground.json` data after the verdicts):

- **Zone** `east-court`, about x 7..25, z 9.5..26, ground `packed` (north of z 26 the court is already inside
  `starting-corner`).
- **Worn lines** (trodden, 1.5–2 m): gateway (9, 19.9) → fire; fire → north entrance (17, 28.5); fire → bunkhouse
  east door (12.3, 13.5); fire → shed front (18.9, 12.5); fire → twin doors; fire → long hut door; a faint one
  from the fire to the tarp (21.6, 21.3).
- **Trodden spot** round the fire, radius about 2.2 m. **Wet spots:** the bunkhouse's east drip line by its door, the
  water barrel at the shed.
- **Grass:** along the inner palisade, behind and beside the shed, at the log wall, behind the twin hut.
- **Clutter anchors:** the fire (`fire`), the woodpile and the chopping block (`wood`), the shed's sacks (`goods`).
- **Decal routes:** boot prints gateway → fire → north entrance, a closed ring of prints round the fire, an ash ring
  under the fire, a puddle on each wet spot. No cart ruts: no cart comes in.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| T1 court from the square | 2026-12-08 | yes | Carry: the gateway as bare cut log ends with no lintel, the flag pole in it, the bunkhouse gable in vertical boards with a patched doorway, the fire and the lantern pole in line through the gap, grass only at the log wall's foot. Ignore: the pale chips strewn over the whole ground, the hole in the bunkhouse roof. Differs from the plan: the bunkhouse roof has no weight poles; the tarp reads as a sheet leaning on a hut, not across a gap |
| T2 court to the ruins | 2026-12-08 | yes | Carry: the ruins clear over the roofs, the fire with ash and stones, log seats as half-barked trunks, the lantern on an arm with a brace, grass thick at the kept huts and thin elsewhere, prints round the fire. Ignore: the rut line (no cart comes in), the red stain on the tarp. Differs from: the twin hut came out as two gabled roofs side by side; the tarp hangs on the long hut's wall beside the barrel, like a door curtain (which hides the passage well) |
| T3 overview | 2026-12-08 | yes | Carry: the yard as one open bare floor, the shed's straw beds under a board roof on posts, barrels at its corner, grass in tufts at wall feet only. Ignore: the pale sand colour of the ground, the second chopping block and chips painted outside the wall, the flags drawn as large banners, the graybox quarter painted as a board hall, the fourth log seat |
| T4 court at night | 2026-12-08 | yes | Carry: the fire lights about 3 m of ground and the seats, the lantern marks the gateway and is the brighter point from afar, the shed stays dark, the fort tower over the palisade. Ignore: the house painted beside the tower, ash strewn too wide. Differs from: the bunkhouse reads short (its length is hidden end-on) |
| T5 bunkhouse interior | 2026-12-08 | yes | Carry: five pallets with grey-green blankets, the crate table with candle and bowl between two sacks, the peg rail, straw thin over a dirt floor, pole rafters under roof boards, cloth patches nailed over gaps. Ignore: the sky through large roof holes (a few sun stripes only), the half-height plank gate in the doorway, the second opening on the right wall |
| T6 twin hut porch | 2026-12-08 | yes | Carry: the porch as a flat lean-to of boards on two thin posts, changing the hut's outline clearly from across the yard; roofs of ragged boards under lashed poles; the barrel with rusted hoops; the tarp on its pole at the edge. Ignore: the red cloth on the warehouse. Differs from: no bench between the doors (a small box instead) |
| T7 hut variants | 2026-12-08 | yes | Carry: all four variations hold on the one wood: bark slabs under the same lashed poles, a plank door with a diagonal brace on strap hinges, a canvas patch tied over a roof corner, a sackcloth flap, a wattle panel. Ignore: the yellow barrel left unpainted in the background, the planks drawn as a bench over the woodpile |

Generated through Meshy (`nano-banana-pro`, 16:9, 9 credits a view, 63 in all, no regeneration): T1 from its capture
alone, T2–T7 with the capture first and T1 second, six calls sent together.

### As built (2026-12-08, accepted by the user at the second pause with two changes)

> **Changed 2026-12-27** (`spec-camp-district-landmarks`): the fire has no tripod and no kettle, a wood stack with a cartwheel (`Firewood`) stands behind a log
> seat, the lantern pole is 5.5 m with a cartwheel on top; 23 pieces.

Captures: `Artworks/Starting area/Camp/East court/built/` (T0 top-down, T1–T7 by day, T8 the shed's beds, T1 and T4
at 23:00 in Play). 22 pieces, about 21,000 triangles. Differences from the artworks and the brief:

- **The user's two changes:** the sleeping shed's beds are the game's `Bed_FloorPallet` (usable), and
  `worker-hut-13` has the game's interactable door, not a modelled leaf. No fake door anywhere; the plank-door
  variation of T7 is that real door.
- **Bunkhouse** at (9.38, 13.2): first moved 0.25 m south so its roof clears the kept `SM_Wall_A`, then 0.47 m west
  by the user.
- **Twin hut:** one ridge; its east door is on the north wall (T6 shows two doors on the porch side): the long hut
  stands before that half and a south door opened onto a closed 0.8 m strip.
- **Long hut** carries the bark roof; hut 14 (2) too.
- **Lantern pole** at the gateway's inner edge (9.95, 21.5). **Gateway** clear way about 2.2 m, not 2.5: `Flag_3`
  and the log crate stand in its south part (the flag was not moved).
- **Straw** on floors is the camp's clutter straw patch, a few small ones; blankets are rumpled sheets in
  `M_Camp_WoolGrey`.
- **Night:** the fire's light is 1.5 m up; the yard stays dark past about 4 m, as in T4.
- **Ground:** as the brief, with one more worn line to the twin hut's north door; 515 clutter pieces and 143 decals
  in all of Area 1 afterwards, no cap raised.

### Answers to the nine questions (decided by the user on 2026-12-08: all seven kept, answers and build plan accepted)

1. **Bunkhouse:** one building, vertical-board gables, horizontal boards on the long walls, patched. Roof of boards
   with weight poles (T1's bare roof reads unfinished beside the huts).
2. **Roof variants:** all three hold. Boards with poles stay the default; bark slabs on about one hut in four; a
   canvas patch on about one in five.
3. **Porch and doors:** the porch changes the outline most (T6): one on the twin hut, a few in the home yard. Plank
   door, cloth flap and wattle panel read only up close: use them freely, they cost little.
4. **Sleeping shed:** open on the yard side only, board roof, end walls kept (T3, T4).
5. **Night:** the fire and the one lantern are enough (T4). The lantern pole moves to the gateway's inner edge so it
   shows from the square.
6. **Gateway:** bare cut ends, no lintel (T1).
7. **Hidden passage:** the tarp reads as ordinary when it hangs flat against a wall line with the barrel in front
   (T2): hang it flush with the long hut's south wall, barrel beside it.
8. **Closed gaps:** boards (wattle is kept for hut repairs).
9. **Ground:** bare packed earth over the whole yard, dark; grass only as tufts at wall feet, along the palisade and
   behind the shed; prints round the fire and on the gateway line; no ruts.
