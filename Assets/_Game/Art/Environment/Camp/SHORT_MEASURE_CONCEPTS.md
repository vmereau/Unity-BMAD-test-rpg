# Short Measure Concepts — reference captures, prompts, build brief

> Read when generating or judging a tavern artwork (M1–M7), or before building the tavern. Art rules these prompts
> follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); ground: `GROUND_CONCEPTS.md`. Spec:
> `spec-area-1-short-measure`. Captures: `Artworks/Starting area/Camp/Short Measure/refs/`.

Before: the Short Measure was a one-room alehouse of 11 × 6.5 m and the grain store beside it a barred box on stilts, both
pieces of the garrison prefab (2026-12-22). North of them stood the graybox carpenters' shop.

---

## The place

- **Story.** Two buildings that became one. The Company's alehouse was too small on pay days, so it was raised by a floor,
  a hall was put up against it on the carpenters' plot, and the wall between them was opened. The old road door
  is boarded up. It is the best-loved house of the camp, not the best built: solid timber, cheap boards, much mended.
- **Outside.** Two gables side by side on the fort road: the old house (left, lower) with a balcony over its dead door, the
  new hall (right, taller) with the public door under a hood and a blank hanging board.
- **Common room.** Open to the roof, for everyone. Bar at the far end by the kitchen, hearth on the left, stair on the right
  up to a gallery that looks down into the room. The middle stays empty: this is where fights happen.
- **Guards' corner.** A lower, darker, warmer room behind the hearth, through a wide door. Its own fire, shields on the
  wall, a serving hatch to the cask room, and a door to the garrison yard. The Company's men drink here.
- **Behind.** Kitchen with a door on the back alley and a service stair; the old grain store, now the ration store; the cask
  room; a beer cellar under both, with a barrel hatch on the alley.
- **Upstairs.** Three guest rooms over the guards, a six-pallet dormitory over the kitchen, the keeper's room over the store.

## What the artworks should settle

Answer these from the results, in the verdict log.

1. **Two houses**: how different the old house and the new hall look, in boards, colour and wear.
2. **Gallery and stair**: how heavy the posts, rails and steps are.
3. **Front door**: how it reads as the public door from the road, without lettering.
4. **Guards' corner**: how it is set apart from the common room when its door stands open.
5. **Back alley**: how much kitchen clutter stands there before the way through looks blocked.
6. **Night**: how much light the house shows, being the one lively place after dark.

---

## How to generate

1. Input image: the view's capture in `refs/` (1920 × 1080). Image-to-image, composition kept, 16:9. Route: Tripo Studio
   (Claude in Chrome), Nano Banana Pro, asked for by the user on 2026-12-22.
2. Prompt: the **template** below with the view's paragraph in place of the `{VIEW}` line.
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Short Measure/`).
4. Generate **M1 first** and judge it: it sets the look. Then give the accepted M1 as a second reference image to every
   later view, open the template's second line with `Repaint the first input image.` and append to it:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   Then name M1's own mistakes: `In the second image only, do not copy: the wooden lattice inside the loft window and the small extra shutters on the left house.`
5. **M2, M3 and M4 are interiors and M7 is the night view**: each replaces the template's light line, as given under the view.
   The interiors also leave out the *Ground materials* line: they show no ground.
6. Fill the verdict log.

Finished objects in the captures: the gate tower and its log wall, the tall palisade, the barracks, the staff house with its
serving hatch, the second gate, the forge and store (shingled, bottom right of M6), the stone fort, the rail in the alley.
Every smooth single-coloured shape is a placeholder:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls | Upright plank walls of the tavern, outside and in |
| Light grey strips and boxes | Rubble: sill, hearths, chimneys, kerb of the cellar hatch, step |
| Flat grey-brown slabs | Roofs: shingles outside; their underside on rafters inside |
| Bright orange | Carpentry: posts, beams, rails, stair, floors, doors, shutters, balcony, hood, bar, tables, benches, tub |
| Dark brown boards across a doorway | The planks nailed over the old road door |
| Dark brown round logs, small cylinders, boxes | Firewood; mugs and jugs; crates; a hanging cloak (M4) |
| Dark red discs | Round shields |
| Pale yellow cylinders | Casks |
| Off-white ball | Flour sack |
| Blue disc | Water in the washing tub |
| Black panels | Open doorways and windows into dark rooms; the hearths' mouths; the hatch's hole |
| Small bright yellow boxes | Lanterns |

Dark flat-coloured sheds on the right of M5 and behind the house in M6 are neighbours not built yet.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the light line for M2, M3, M4 and M7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The textured timber buildings, walls of upright sharpened logs and stone walls are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, disc and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No bright orange, blue, yellow or pure red surface may remain anywhere: every one becomes real weathered wood, iron, stone, water or cloth. Any other flat dark brown block is a plain weathered timber shed. Do not add, move or remove buildings. Add no object where the input shows none, and paint no people.
{VIEW}
The place is the tavern of a trading company's labour camp, two timber houses joined into one, solid, worn and much mended. The mid-brown walls are upright weathered planks of uneven width between heavy squared posts, on a low sill of grey rubble. The light grey shapes are rubble masonry: rough grey stones of many sizes in uneven courses with wide joints of earth and lime. The flat grey-brown slabs are roofs of split wooden shingles, grey, weathered and mended, sagging a little. The bright orange shapes are heavy carpentry: squared and round timbers and thick planks, grey-brown, pegged and bound with iron straps. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No brick, no plaster, no half-timbered infill, no glass, no arches, no columns, no carved ornament, no lettering, no emblem, no heraldry, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

Props are named **only in the view paragraphs that show them** (`meshy-mcp.md`: every object a prompt names gets painted).
The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim.

---

## Views

Camera poses are for the built captures (position → look-at point, field of view), in world metres.

### M1 — The front from the fort road (the look-setting view)

Input: `refs/M1 front from the fort road ref.png`. Save as `M1 front from the fort road.png`.
Camera (−2.6, 1.9, −14.2) → (−13.2, 3.9, −22.3), 66°.

```
Eye-level view from a muddy road at a two-storey tavern made of two houses joined side by side, their two gables facing the road. On the right the taller hall, the newer house: broad straight upright planks between heavy squared posts, weathered dull dark brown going grey, never reddish or orange; a wide dark doorway raised on two plank steps, sheltered by a shingled hood on two stout posts, its plank door standing open; an unlit iron lantern beside it; a shuttered window to the right of the door and a wide shuttered loft window above, all their plank shutters open. On the left the lower, older house: narrower upright boards, greyer, warped and patched with nailed-on boards, without any hole or gap, with a wooden balcony on three slanting braces under a dark doorway in the gable, a plain railing round it; below the balcony the old street door, boarded shut with five rough planks nailed across it crookedly, and one small shuttered window. Between the two gables a beam sticks out with a blank unpainted board hanging from it as the tavern's sign. The two shingled roofs meet in a valley between the gables. Both houses stand on the same knee-high sill of grey rubble masonry, plainly visible along the whole front. Left of the tavern a squat timber watchtower and a short wall of upright sharpened logs, then an open log gate and a field shed further off, all finished. Ground: the road is churned brown mud with shallow ruts and puddles; a trodden darker way leads from it to the plank steps; only sparse, low, dull olive grass in small tufts along the foot of the sill.
```

### M2 — The common room from the door

Input: `refs/M2 common room from the door ref.png`. Save as `M2 common room from the door.png`.
Camera (−12, 2.55, −17.55) → (−19.2, 2.9, −19.4), 80°.

Replace the template's light line (`Overcast sky…`) with:
`Interior, dim: cold grey daylight falls from the open door behind the viewer and from high windows, the corners and the roof stay in shadow; both hearth and lanterns are unlit. Muted earthy palette: dark smoked wood browns, stone grays, dull pewter; no saturated colors, no glow.`

```
Interior of a tavern's common room, a tall hall open to its roof, seen from just inside the street door. At the far end a long heavy plank bar with a worn top, behind it four casks lying on a low stand and a shelf of clay jugs, and at its left a dark open doorway to the kitchen. Along the left wall a broad rubble hearth and chimney breast with a stone slab in front, its fire dead, and nearer to the viewer a wide doorway with a plank door standing open into a lower room, where the end of a table shows. A wooden gallery on squared posts runs along the left wall and across the far end above the bar, with a plain railing of square balusters; on the right a steep open plank stair with a handrail climbs along the wall up to it. Heavy collar beams and rafters carry the dark underside of the shingles, and an unlit iron lantern hangs from the nearest collar beam. Two trestle tables with benches stand far back at the sides under the gallery and the stair, with a jug and mugs on them. The bright orange floor is wide worn planks, muddy from the door to the bar, bare and empty in the middle, with old stains and a little scattered straw at the walls.
```

### M3 — The common room from the gallery

Input: `refs/M3 common room from the gallery ref.png`. Save as `M3 common room from the gallery.png`.
Camera (−19.5, 5.85, −14.55) → (−15, 2, −20.8), 74°.

Replace the light line with the one of M2.

```
Interior of the same tavern hall, looking down from the landing at the top of the stair. In the foreground the thick worn handrail and square balusters of the landing, with the open plank stair going down to the left. Across the void the gallery runs along the opposite wall on squared posts, with a plain railing, and behind it three plank doors of guest rooms, closed. Under the gallery the broad rubble hearth and chimney breast with its stone slab, the fire dead, a dark open doorway beside it, and two trestle tables with benches, a jug and mugs. In the left wall the open street door and a window, and a second window higher up, showing grey daylight outside. At the right edge the gallery turns toward the viewer, and below it lie the ends of two casks behind the bar. Heavy rafters and collar beams carry the dark underside of the shingles, and an unlit iron lantern hangs in the void on a rope. The bright orange floor below is wide worn planks, darker and muddy from the street door inward, bare and empty in the middle, stained and scarred by use.
```

### M4 — The guards' corner

Input: `refs/M4 guards corner ref.png`. Save as `M4 guards corner.png`.
Camera (−12, 2.55, −28.1) → (−17.2, 1.85, −24.2), 78°.

Replace the light line with:
`Interior, dim and low: cold grey daylight comes through the open yard door on the left and the wide doorway on the right, the far wall and the ceiling stay in shadow; the hearth and the lantern are unlit. Muted earthy palette: dark smoked wood browns, stone grays, one dull faded red; no saturated colors, no glow.`

```
Interior of the guards' private drinking room behind a tavern hall, low under heavy smoked ceiling beams and the planks of the floor above. From left to right, in exactly this order: an open doorway to a yard outside; the far wall, with a small table and two short benches at its foot, two round wooden shields on it with worn dull red paint, iron rims and no emblem, then a serving hatch, a square opening with a plank counter board and one cask lying behind it in the dark; a cask standing in the corner; then, right of the hatch and of the corner, a rubble hearth and chimney breast with a stone slab in front, its fire dead; directly right of the hearth a heavy plank door standing open into this room; and a wide doorway to the big common room, where a post and the open plank stair show. A long trestle table with two benches, with mugs on it, stands in the room before the hatch and the hearth. At the left edge the shafts of two spears on a rail; at the right edge a dark heavy cloak hanging from a peg rail. An unlit iron lantern hangs from a beam. The bright orange floor is wide worn planks, muddy from the yard door to the table, with straw trodden into it.
```

### M5 — The back alley

Input: `refs/M5 back alley ref.png`. Save as `M5 back alley.png`.
Camera (−30.9, 2.6, −15.4) → (−28.7, 1.3, −22.6), 66°.

```
Eye-level view down a narrow back alley between a tavern's kitchen wall on the left and a finished timber house on a rubble footing on the right, toward an open gateway in a wall of upright sharpened logs, which is finished. On the left the tall upright-plank wall of the tavern on its rubble sill, with a small dark window, and a long narrow lean-to roof of shingles running along it on three plain posts. Under the lean-to a wide wooden washing tub full of grey water stands by the nearest post, then the kitchen door: a heavy plank door standing open outward over a flat stone step, an unlit iron lantern beside it, then two casks upright against the wall. Past the casks, just before the log wall, a cellar hatch in the ground: a low kerb of rubble with two plank leaves, one laid open flat and one propped up, over a dark hole. A worn hurdle rail stands in the alley on the right. The middle of the alley is clear. Ground: a trodden dark muddy way runs from the viewer past the kitchen door and the hatch to the gateway, wettest at the tub and at the hatch, with a shallow puddle at the gateway; coarse grass and nettles along the house on the right and round the rail; a few wood chips near the viewer.
```

### M6 — The tavern from above

Input: `refs/M6 overview ref.png`. Save as `M6 overview.png`.
Camera (−1, 21, −3) → (−22, 0, −19.5), 56°.

```
High view down onto a two-storey tavern standing between a muddy road and a closed yard. It is two long parallel houses joined side by side with two shingled ridge roofs and a valley between them, the nearer one a little taller; a thick rubble chimney rises from the valley near the road and a second one at the back of the nearer roof. On the road side, two gables: on the near house a hooded door with plank steps and open plank shutters, on the far house a wooden balcony, and between them a blank board hanging from a beam. At the far left corner of the tavern the finished squat watchtower. In the right foreground the finished shingled forge and store with an open court; behind them flat dark sheds of weathered timber with board roofs, stacks of sawn planks and logs, and on the far right a small open-fronted carpenters' workshop with a shingled roof, a bench and three casks beside it. Behind, the finished shingled houses of the guards' yard, a steep grassy bank and the tall log palisade. At the top left, small fenced field plots of dry stubble. Ground: the road in front of the tavern is churned mud with ruts and puddles, with a trodden way to the hooded door; a muddy lane with cart ruts runs along the near side of the tavern to the timber sheds, and a narrow worn path goes behind it; grass survives along the tavern's walls, on the verge at the left and on the bank.
```

### M7 — The front at night

Input: `refs/M7 front at night ref.png`. Save as `M7 front at night.png`.
Camera (−4.2, 1.8, −31.5) → (−12.2, 3.6, −22), 66°.

Replace the light line with:
`Night, overcast, no moon showing. The tavern is the only lit place: firelight falls out of the open street door onto the steps and the mud, a lit iron lantern hangs beside the door, and a dimmer warm glow shows in the loft window, in the small lower window and through the balcony door; each lights only a few metres in warm dull orange. Everything else is in deep blue-grey darkness, the roofs black shapes against the sky. Muted palette; no saturated colors, no glow around objects.`

In the last line, remove `no lit lanterns, `.

```
View at night from the road along the front of a two-storey tavern made of two houses joined side by side, their gables facing the road. Nearest, the lower, older house: narrow warped upright boards, a wooden balcony on three slanting braces with a plain railing under a doorway in the gable, below it the old street door boarded shut with five rough planks nailed across, and one small window with open plank shutters. Beyond it the taller hall: a blank board hanging from a beam, a wide loft window with open plank shutters, and the open street door under a shingled hood on two posts with two plank steps, through which a plank stair shows inside. At the left edge the finished corner of a squat timber watchtower and a few upright sharpened logs. On the right, dark finished shingled workshops and bare trees below a black hillside. Ground: churned road mud with shallow puddles that dully catch the light from the door; a trodden way to the steps; coarse grass at the foot of the older house.
```

---

## Build brief (facts the build keeps)

World x, z in metres. The ground is about y 0.6 west of x −16 and 0.16 to 0.2 east of x −13.

| Element | Where | Size |
|---------|-------|------|
| North house | x −27.4..−11.6, z −22.4..−13.6 | Floor y 0.85, eaves and valley 6.45, ridge 9.4 (E–W) |
| South house | x −27.4..−11.6, z −28.9..−22.4 | Floor y 0.85, eaves 6.2, ridge 8.5 (E–W) |
| Upper floor | y 4.05 | 3.2 m above the ground floor; storey under it 2.95 m clear. The captures had the valley at 6.1, which left only 1.9 m for the guest room doors: the eaves went up 0.35 m |
| Common room | x −21.9..−11.6 of the north house | 10.3 × 8.8 m, open to the roof; about 6 m clear in the middle |
| Main door | East wall, z −20.35..−18.85 | 1.5 × 2.2 m, two or three steps, hood 3.5 m wide |
| Bar | x −20.1..−19.4, z −20..−16.1 | 1.1 m high; at least 1 m behind it to the casks |
| Hearths | z −22.4, x −17.9..−15.2, back to back | Mouth 1.6 × 1.25 m; one chimney, top y 10.2 |
| Main stair | North wall, x −12.9 up to −17.7 | 1.4 m wide, 14 risers of 0.23 m |
| Gallery | West side x −21.9..−20.3, south side z −22.4..−20.8, landing x −20.3..−17.7 | 1.5–1.6 m wide, rail 1.05 m |
| Guards' corner | x −19..−11.6 of the south house | 7.4 × 6.5 m; door to the common room x −14.9..−13.3; yard door x −15.6..−14.5 |
| Serving hatch | x −19, z −25.9..−24.5 | Counter at y 1.9 |
| Cask room | x −22.3..−19 of the south house | Door to the common room x −21.5..−20.5; way down to the cellar |
| Kitchen | x −27.4..−21.9 of the north house | Alley door z −20.7..−19.6; service stair; own chimney (−23.8, −14.2) |
| Ration store | x −27.4..−22.3 of the south house | Door from the kitchen x −25.6..−24.5 |
| Cellar | Under the ration store and the cask room | Floor y about −1.7 (water at −2); terrain hole |
| Barrel hatch | x −28.9..−27.5, z −24.6..−22.9 | North of `Wall_Alley_E` (z −25.4), so outside the garrison |
| Guest rooms 1–3 | Over the south house: x −22.3..−18.7, −18.7..−15.1, −15.1..−11.6 | Doors on the south gallery |
| Dormitory | Over the kitchen | Six pallets; door on the west gallery |
| Keeper's room | Over the ration store | Reached from the dormitory's service stair |
| Balcony | x −11.6..−10.2, z −27.2..−23.9, y 4.05 | Room 3; over the boarded old door (z −25.9..−24.5) |
| Yard window | South wall, x −17.4..−16.5, y 5.0..5.75 (0.95 over the floor) | Room 2; a window only, no way out; lean-to roof under it, x −19..−15.8, z −30.6..−28.9 |
| Carpenters' shop | (−41, −1.3), graybox | 9 × 6 m, floor about y 0.35, ridge about 5.3 |

**Constraints**
- Leave the garrison prefab: `ShortMeasure`, `GrainStore`, `Casks`, `AlehouseBench`. `Wall_Alley_E` and `Wall_Tower` are refitted
  to the new corners, and the ring stays closed.
- The alley between the house and the seasoning shed keeps 2 m clear to the second gate and the pay hatch.
- Free to all: common room, gallery, stair. The guards' corner is restricted until the player joins the Company.
- The user's food rack `SM_FoodStorage_01a` moves about 1.5 m into the yard. `Cart_0`, `Cart_1` and `TallyBoard` shift out
  of the carpenters' new plot.
- `Spot_RacketGuard_Night` (−10, −28.3) stays on the road side.
- Night lights (`ClockNightLight`): main door, common room lantern, guards' corner lantern, kitchen door, one candle upstairs; both
  hearths burn as `ClockHearth`.
- Budget 85,000 triangles for the tavern and its cellar (raised from 75,000 by the user on 2026-12-22).

**Ground brief**
- **Zones:** new `short-measure-front` (road side) and `short-measure-alley` (north and west sides), fitted round the walls;
  `garrison-yard` keeps the yard side.
- **Worn lines:** road → main door (−8.5, −19.6) → (−10.4, −19.6), 2 m; lane → kitchen door → second gate (−30, −12.5) →
  (−29.2, −20.1) → (−30, −25.4), 1.5 m. The line `garrison-alehouse` goes: its door is boarded up. A short line leads
  from the yard door (−15, −29.3) to the gate walk.
- **Wet spots:** the tub (−28.3, −18.3), the hatch (−28.2, −23.7).
- **Clutter:** none new (the caps are full).
- **Decals:** prints on both lines, a puddle at the hatch: at most 6, the room left under `MAX_DECALS` 300 (294 used).

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| M1 front from the fort road | 2026-12-22 | Yes, second pass | The first pass had reddish-orange boards, no stone sill and holes in the old house: the paragraph above is the one that worked. **Carry:** the layout as captured; the hall in broad straight brown-grey boards with a visible frame (corner posts, a rail at each floor, one under the gable), the old house in narrower, paler, silver-grey boards; one knee-high rubble sill under both; ledged and braced shutters and door; the hood in the roofs' shingles; mud splashed up the bottom boards; sparse grass tufts. **Ignore:** the lattice inside the loft window; two extra shutters on the old house; one missing board in its gable. **Differs from the capture:** nothing that matters |
| M2 common room from the door | 2026-12-22 | Yes for the look, first pass; layout from M3 and M4 | A second pass that listed the left wall in order kept the doorway but turned the whole picture into a drawing with plaster walls: dropped. **Carry:** squared posts with iron straps at the gallery; square balusters; the chimney breast going up through the gallery to the roof; close rafters over collar beams; the bar as a plain plank counter with casks lying behind it; mud worn in from the door, the middle empty, straw at the walls. **Ignore:** the hearth moved nearer to the door; a large table in the right foreground, under the stair's foot. **Differs:** the doorway to the guards' corner became an open bay |
| M3 common room from the gallery | 2026-12-22 | Yes | First pass. **Carry:** the view down onto an empty floor, with the way worn from the door; guest room doors in the same boards as the wall; the thick worn handrail; the lantern on its rope in the void. **Ignore:** casks standing on the gallery; the bar painted as a long table; glassy windows. **Differs:** the chimney breast rises past the gallery, as in M2 |
| M4 guards' corner | 2026-12-22 | Yes, second pass | The first pass moved the hearth to the middle of the far wall: listing the objects from left to right fixed it. **Carry:** the low ceiling of heavy beams and boards; two shields, the hatch, the cask and the hearth in the captured order; the rubble sill showing inside at the foot of the walls; mud from the yard door to the table; the plank door with ledges and one brace. **Ignore:** the heap of straw in the foreground. **Differs:** a small window beside the yard door, as in the brief |
| M5 back alley | 2026-12-22 | Yes | First pass. **Carry:** the long shingled lean-to on plain posts; the tub, the kitchen door on its flat step, the casks and the hatch with its rubble kerb, all against the wall; the middle clear and trodden dark. **Ignore:** tall nettles on the right (low tufts instead); large pale wood chips; the blue tint of the puddle. **Differs:** the hatch's near leaf looks shut |
| M6 overview | 2026-12-22 | Yes | First pass, layout kept. **Carry:** two parallel ridges with the chimney in the valley; one grey shingle on both; the framed wall along the lane; the house larger than its neighbours but lower than the bank and its palisade. **Ignore:** long boards on the barracks and on the gate tower's roof (both stay as built); lush green on the bank. **Differs:** the balcony stands very close to the tower: 2.1 m between them by the measures, close enough for a jump from the tower's deck |
| M7 front at night | 2026-12-22 | Yes for the light, not the camera | First pass. **Carry:** the open door as the one strong light, falling on the steps and the mud; the lantern under the hood; weaker glows in the loft window and the two lower windows; the old house almost dark. **Ignore:** the shutters copied from M1; the shut-looking balcony door. **Differs:** the camera turned square to the front |

All of them: Tripo Studio, Nano Banana Pro, 1376 × 768, 0 credits, ten generations (M1, M2 and M4 twice). M2–M7 had the
capture first and M1 second.

### Answers to the six questions (agreed with the user, 2026-12-22)

1. **Two houses.** Same timber, sill and shingle; the difference is the boards. Hall: broad, straight, brown-grey, in a visible frame.
   Old house: narrower, warped, silver-grey, patched with nailed-on boards.
2. **Gallery and stair.** Heavy: squared posts of about 0.24 m with iron straps, a thick handrail, square balusters, open plank steps.
   The chimney breast goes up through the gallery and ties the two floors together.
3. **Front door.** The hood on two posts, the steps, the lantern, the blank board on its beam, and the trodden mud. The boarded
   old door beside it says which one is in use.
4. **Guards' corner.** By height and dark, not by a barrier: a ceiling at 2.95 m against a hall of more than 8 m, a heavy plank door
   standing open, shields on the wall.
5. **Back alley.** Everything stands against the wall under the lean-to: tub, two casks, firewood, hatch. Nothing on the other side.
6. **Night.** The open door is the strong light. Lantern, loft window and two small windows are weaker; the rest is dark.

### Build plan (agreed with the user, 2026-12-22)

- **Pipeline:** a generated prefab of its own as the Sites root `Area1_Blockout/ShortMeasure`, with a place command, as the
  garrison and the gang corner. The garrison's script drops its alehouse, grain store, casks and bench and refits two log walls.
- **Pieces, 21:** `House` (both houses with floors, roofs, gallery, stairs, bar, hearths, hood, balcony and lean-tos: they share walls and
  roofs) and `Cellar` (sits in a terrain hole, so it must not be moved); `Table_Window`, `Table_Hearth`, `Table_Bar`,
  `Table_Stair`, `Table_Guards`, `Table_GuardsSmall`; `SpearRail`, `GuardsCask`; `KitchenTable`, `StoreGoods`, `CaskRack`;
  `GuestBed_1`, `GuestBed_2`, `GuestBed_3`, `Pallets`, `KeeperBed`; `WashTub`, `AlleyCasks`, `Firewood`.
- **Doors:** the street door, the guards' door, the yard door and the kitchen door are modelled standing open, as in the artworks. The three
  guest rooms and the keeper's room get the game's own door, unlocked. Beds are furniture until paid rooms have their spec.
- **Cellar:** a stair from the cask room, and a ladder under the open leaf of the hatch: a second way in, off the alley.
- **Triangles, estimated:** 73,000: roofs 23,000 (about 370 m2 at 49 per m2, plus undersides), walls 16,000, furniture 10,000, rubble
  6,000, gallery and stairs 4,000, floors 4,000, cellar 4,000, roof frames 3,000, alley 3,000. That leaves almost no margin under 75,000,
  so the user raised the cap to 85,000. The garrison gives back about 20,000.
- **Ground:** two zones, three worn lines, two wet spots; no clutter; 6 decals at most (294 of 300 used today).
- **Neighbours:** carpenters' shop to (−41, −1.3) as a graybox, two carts and the tally board out of its way; the user's food
  rack 1.7 m into the yard.

---

## As built

**Built on 2026-12-22**: 21 movable pieces, 65,015 triangles (cap 85,000). Captures, and the artworks beside the build:
`Artworks/Starting area/Camp/Short Measure/built/`. Pipeline and contract: `Prefabs/World/ShortMeasure/CLAUDE.md`. The user
judged the look at pause 2 ("Its good").

**Differs from the artworks and the brief:**

- The stone base is darker and plainer than painted, and the shields are plain wood.
- The front at night is darker than M7: the doorway, the hood's lantern and the loft window show, the mud in front hardly.
- The hearths have a bed of glowing coals, no flames.
- Room 2's yard window went down to the floor for a while, a way out onto the lean-to; since 2026-12-23 it is a window like the
  others (the user's choice).
- The common room's clear floor is 6.3 × 3.9 m, not 6 m both ways: `Table_Stair` stands in its north side.
- The cellar holds four casks. The terrain's corners inside its hole are sunk below its floor.
- The food rack moved 1.7 m into the yard. The garrison's restricted area lost its box at the old store's steps, and the one at the
  second gate is narrower.
- The road's paint in front of the main door keeps its grey.
- Jugs and crocks have a clay of their own (`M_Camp_Clay`).

**Ground:** zones `short-measure-front` and `short-measure-alley`; worn lines `short-measure-door`, `short-measure-alley`,
`short-measure-yard` and `short-measure-hatch` (this one only keeps grass out of the hatch's shaft); wet spots at the tub and the hatch;
prints on the routes `short-measure-porch` and `short-measure-kitchen`. Grass 5,278 clumps and clutter 1,178 pieces in the whole
camp; decals 300 of 300.
