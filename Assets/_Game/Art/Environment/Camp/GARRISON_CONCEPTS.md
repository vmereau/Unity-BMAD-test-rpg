# Garrison Concepts — reference captures, prompts, build brief

> Read when generating or judging a garrison artwork (L1–L7), or before building the garrison. Art rules these prompts
> follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); ground: `GROUND_CONCEPTS.md`. Spec:
> `spec-area-1-garrison`. Captures: `Artworks/Starting area/Camp/Garrison/refs/`.

Before: four graybox buildings round an open yard (`Area1_Blockout/Garrison`: barracks, staff house, the Short Measure
alehouse, grain store), with pells, butts, a well and a bell post. Anyone walked through it, the staff house's door had
been turned to the yard by hand, and nothing said who lived there.

---

## The place

- **Story.** The Company's men live better than the workers, and know it: sound roofs, clean water, meat on the fire.
  They built it for themselves, so it is sturdier than the huts, but nobody paid for more than was needed: rougher than
  the warehouse. It is slack, because nobody inspects it.
- **Enclosure.** The backs of the buildings are most of the wall. Upright logs close what is left: the front on the fort
  road, the north alley, the staff house's west end to the bank, and two short gaps (by the armoury, by the tower).
- **Main gate and tower.** A 3 m gateway on the fort road under the Company's plain red banner. Against it, on the
  alehouse side, a squat gate tower: the sergeant's room at the foot, a ladder, a roofed deck with the alarm bell.
- **Barracks.** One long room: six beds along the back wall, a hearth and a table at the far end; the stone armoury is
  behind the hearth wall, with its own door on the yard.
- **Staff house** (the chiefs). Raised on a rubble sill, with a covered porch looking down on the yard. Workers never go
  in: they are paid through a hatch in the east gable, on the alley, outside the second gate.
- **The Short Measure.** The alehouse is part of the wall: a public door on the fort road, a guards' back door on the
  yard. That back door is the player's second way in.
- **Yard.** Pells, butts and the well; a guards' mess under canvas by the fire; an arms bench with a grindstone. The
  grain store stands on its stilts over the alley, its underside boarded shut.

## What the artworks should settle

Answer these from the results, in the verdict log.

1. **Walls**: boards or logs for the barracks, staff house and alehouse, and how much they differ from the workers' huts.
2. **Roofs**: shingles or long boards, and whether the staff house is better roofed than the barracks.
3. **Tower**: solid log walls or a boarded frame; how heavy the breastwork is; where the bell hangs.
4. **Gate**: how heavy the leaves are, what the lintel looks like, how large and how worn the banner is.
5. **Porch**: how a chiefs' porch shows rank without ornament.
6. **Alehouse front**: how it reads as a public door in a closed wall without lettering.
7. **Yard**: how much gear lies about before it looks abandoned rather than slack.
8. **Ground**: where drill has worn the yard bare, and where grass survives.
9. **Night**: whether the gate, the alehouse door and the tower window are enough from the road.

---

## How to generate

1. Input image: the view's capture in `refs/` (1920 × 1080). Image-to-image, composition kept, 16:9. Route: Tripo Studio
   (Claude in Chrome), Nano Banana Pro, agreed with the user on 2026-12-22.
2. Prompt: the **template** below with the view's paragraph in place of the `{VIEW}` line.
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Garrison/`).
4. Generate **L1 first** and judge it: it sets the look. Then give the accepted L1 as a second reference image to every
   later view, open the template's second line with `Repaint the first input image.` and append to it:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   Name L1's own mistakes after that sentence: `In the second image only, do not copy: …`.
5. **L4 is an interior and L7 is the night view**: each replaces the template's light line, as given under the view.
6. Fill the verdict log.

Finished objects in the captures: the tall log palisade, the fort's stone walls, the fields gate, the camp's shingled
huts, the fire ring with its tripod, the small hurdle fences, the trestle table, the cart, the beds and chests (L4), the
well bench. The man by the well is an NPC: no people are painted. Every smooth single-coloured shape is a placeholder:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls | Plank walls of the barracks, staff house, alehouse and grain store; the tower's breastwork |
| Dark brown round posts side by side | The garrison's own wall of upright sharpened logs, lower than the palisade |
| Dark brown flat walls under the tower's deck | The tower's walls of squared logs |
| Light grey walls and boxes | Rubble: the armoury, sills, hearth, chimneys, the well's ring |
| Flat grey-brown slabs | Roofs |
| Bright orange | Carpentry: posts, beams, gate leaves, porch, ladder, tables, benches, racks, doors, pells, floor boards (L4) |
| Dark red ball and discs | The bronze alarm bell; round shields |
| Red sheet | The Company's plain cloth banner |
| Off-white | Canvas over the mess; bedding; shirts on pegs |
| Pale yellow cylinders / squares | Casks / straw archery butts |
| Purple disc, blue box | Grindstone and its water box |
| Black panels | Open doorways and windows into dark rooms; the hearth's mouth |
| Small bright yellow boxes | Lanterns |

Dark flat-coloured sheds past the wall (the carpenters' shop, the seasoning shed, the cooper) are neighbours not built yet.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the light line for L4 and L7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall wall of upright sharpened logs on the bank, the stone fort and the shingled huts far off are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, disc and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No bright orange, blue, purple, yellow or pure red surface may remain anywhere: every one becomes real weathered wood, iron, stone, water or cloth. Any other flat dark brown block is a plain weathered timber shed. Do not add, move or remove buildings. Add no object where the input shows none, and paint no people.
{VIEW}
The place is the closed quarter where the hired guards of a trading company's labour camp live, sturdy, plain and a little neglected. The mid-brown walls are thick weathered planks between squared posts of dark oak, on a low sill of grey rubble. The dark brown round posts standing side by side are a wall of upright logs with sharpened tops, bark mostly gone. The light grey walls are rubble masonry: rough grey stones of many sizes in uneven courses with wide joints of earth and lime. The flat grey-brown slabs are roofs of split wooden shingles, grey, weathered and mended, sagging a little. The bright orange shapes are heavy carpentry: squared and round timbers, grey-brown, pegged and bound with iron straps. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns, one faded red cloth; no saturated colors, no glow.
No brick, no plaster, no half-timbered infill, no glass, no arches, no columns, no carved ornament, no lettering, no emblem, no heraldry, no battlements on the timber tower, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

Props are named **only in the view paragraphs that show them** (`meshy-mcp.md`: every object a prompt names gets painted).
The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim.

---

## Views

Camera poses are for the built captures (position → look-at point, field of view).

### L1 — The gate from the fort road (the look-setting view)

Input: `refs/L1 gate from the fort road ref.png`. Save as `L1 gate from the fort road.png`.
Camera (−3.2, 1.9, −37.5) → (−14, 2.7, −32.8), 62°.

```
Eye-level view across a muddy road at the closed front of a guards' quarter. In the middle a gateway: two thick round posts, a heavy squared lintel with a narrow board roof, two stout plank gate leaves standing open inward, and a plain faded red cloth banner without any emblem hanging from the lintel, frayed at its lower edge. Against the right post a squat square watchtower: walls of squared horizontal logs between corner posts, one small dark barred window, a jutting plank deck with a chest-high boarded breastwork, four posts and a low shingled hip roof, and under the roof a small dark bronze bell. Left of the gate a wall of upright sharpened logs, twice a man's height, runs to the rubble corner of a long shingled building with a squat rubble chimney. Right of the tower a few logs close a narrow gap, then the plank gable of an alehouse: a dark open doorway under a small shingled hood on two posts with a plank step, a blank unpainted board hanging from a beam as its sign, a small shuttered window, two casks and a plank bench. Unlit iron lanterns hang on the left gatepost and beside the alehouse door. Through the gateway, a yard with a well and a tripod over a fire ring. Ground: the road is churned brown mud with shallow ruts and puddles; a trodden darker patch leads through the gateway and another to the alehouse step; coarse grass only along the foot of the log wall and in the foreground verge.
```

### L2 — The yard from the gate

Input: `refs/L2 yard from the gate ref.png`. Save as `L2 yard from the gate.png`.
Camera (−14.5, 2, −35.6) → (−30, 1.7, −32.2), 78°.

```
Eye-level view into the guards' yard from just inside its gate. In the left foreground a round sandstone grindstone in a heavy timber frame with a small wooden water trough. Behind it, on the left, the long front of the barracks: plank walls between dark posts on a rubble sill, a small shuttered window, a plank door standing open further along, a long shingled roof. In the middle a ring of stones with charred logs and low embers under an iron tripod, which keeps its place and shape; right behind it a patched canvas awning on four rough poles over a trestle table with two benches and a cask. Beyond, a stone well with a windlass and a plank bench beside it, then three square straw archery butts before a steep grassy bank with the tall log wall on top. On the right the plank back wall of the alehouse with a closed shutter and a bench of planks along its foot; further on, a small grain store on stone stilts with plank steps, and the covered porch of a raised house at the end of the yard. Ground: hard trampled brown earth, bare and boot-printed in the middle; darker worn lines from the viewer to the barracks door, to the fire and to the well; grey ash and charcoal round the fire; a wet muddy patch at the well; coarse grass only along the walls.
```

### L3 — The porch and the north alley

Input: `refs/L3 porch and north alley ref.png`. Save as `L3 porch and north alley.png`.
Camera (−29.6, 1.95, −31.8) → (−34.2, 2.1, −25), 76°.

```
Eye-level view across the yard at the house of the company's chiefs and the back gate beside it. On the left a long plank house raised on a rubble sill, better kept than its neighbours: a deep covered porch along its whole front, a plank deck two steps above the mud, squared posts with plain braces, a handrail of one pole, a shingled roof, a heavy plank door standing open, closed shutters, a bench and a cask against the wall. On the far left a square straw archery butt and a low hurdle fence before a steep grassy bank with the tall log wall above. Right of the house a closed wall of thick upright sharpened logs, twice a man's height, exactly where the dark brown round posts stand side by side in the first image: it runs without any gap from the corner of the house to the left gatepost, and from the right gatepost to the right edge of the image, and hides everything behind it; no rail fence and no building stand there. The gateway in it has two round posts, a plain lintel and one plank gate leaf standing open inward against the log wall on the right. Through the gateway a narrow alley with a plank queue rail along the house's gable, and timber sheds beyond. Ground: trampled brown earth in the yard, a darker worn line to the porch steps and another through the gate, one shallow puddle; coarse grass and nettles along the porch, the log wall and the foot of the bank.
```

### L4 — The barracks

Input: `refs/L4 barracks ref.png`. Save as `L4 barracks.png`.
Camera, in the barracks' frame (root (−23, 0.77, −41.7), 17.2°): (−6.95, 1.85, 0.4) → (1.8, 0.95, −0.25), 78°.

Replace the template's light line (`Overcast sky…`) with:
`Interior, dim: cold grey daylight comes through the open doorway on the left and two small windows, the corners and the far end stay in shadow. Muted earthy palette: dark wood browns, wool greys, stone grays; no saturated colors, no glow.`

```
Interior of a guards' barracks, one long low room seen from its door end. Along the right wall a row of plank beds with straw mattresses, wool blankets and bolsters, which keep their shape and place; above each bed a short peg rail with one linen shirt hanging from it. At the foot of the beds two plank chests, which stay as they are. On the left the plank front wall with two small windows and a rail holding four spears, and further along one round wooden shield on a peg. At the far end a rubble wall with a broad rubble hearth and chimney breast, its fire dead; in front of it a trestle table with a jug, a mug and a candle, and one bench. Heavy tie beams cross the room under open rafters and the underside of shingles; an unlit iron lantern hangs from the farthest one. The bright orange floor is wide worn planks, muddy from the door to the table, with scattered straw at the beds. It is warm, solid and untidy: men who are never inspected live here.
```

### L5 — The tower and the sergeant's room

Input: `refs/L5 tower and sergeant room ref.png`. Save as `L5 tower and sergeant room.png`.
Camera (−19.4, 1.9, −34.2) → (−12.9, 3.2, −32), 66°.

```
Eye-level view from inside the yard at the back of the gate tower. In the middle the squat square tower: walls of squared horizontal logs between thick corner posts on a rubble sill, a pole ladder fixed to its wall leading up through a gap in the boarded breastwork to the deck, a low shingled hip roof on four posts, a small dark bronze bell hanging under it. Beside the ladder a low plank door stands open, showing a cramped room: the end of a narrow cot with a wool blanket and a plank desk under a small barred window. Right of the tower the gateway: two thick round posts, a heavy lintel with a narrow board roof, two stout plank gate leaves standing open toward the viewer, and a plain faded red cloth banner without any emblem hanging in the opening. On the far right a wall of upright sharpened logs, with the edge of a round wooden shield. On the left the plank back wall of the alehouse on its rubble sill, a dark doorway with one plank step. Through the gateway the muddy road and the mossy rock under the stone fort, whose walls stand high behind, exactly as they are. An unlit iron lantern hangs by the tower door. Ground: trampled brown earth, darker and wetter in the gateway, a worn line to the tower door and to the alehouse step, a shallow puddle at the ladder's foot; thin grass along the walls.
```

### L6 — The whole garrison from above

Input: `refs/L6 overview ref.png`. Save as `L6 overview.png`.
Camera (−6, 19, −13) → (−26.5, 0, −33.5), 58°.

```
High view down onto the guards' closed quarter inside a corner of the camp's log palisade. Its buildings and short stretches of upright sharpened logs form one ring round a yard: in the front the long shingled alehouse with a tall rubble chimney, a hooded door, a hanging blank board, two casks and a bench on the road side; at its left end the squat square watchtower with a low hip roof beside the open gateway; along the back the long barracks, grey rubble at its left end; on the right a raised house with a rubble chimney whose near gable has a serving hatch with a counter board and a propped shutter, over a queue rail in a narrow alley. In the yard a fire ring with an iron tripod, a canvas awning over a trestle table, a stone well with a windlass, five drill posts with crossbars, three straw archery butts against a steep grassy bank. In the right foreground plain weathered timber sheds with board roofs. Outside the palisade, at the top left, sheds and small fenced field plots of dry stubble. Ground: the road on the left is churned mud with ruts; the yard is hard bare earth worn darkest between the gate, the barracks door, the fire, the well and the porch, with a trampled ring at the drill posts; grass survives in a band along the walls, behind the buildings and on the bank.
```

### L7 — The gate at night

Input: `refs/L7 gate at night ref.png`. Save as `L7 gate at night.png`.
Camera (−5.2, 1.8, −28.5) → (−13, 2.6, −33.7), 68°.

Replace the template's light line (`Overcast sky…`) with:
`Night, overcast, no moon showing. The only lights are one lantern on the far gatepost, one lantern beside the alehouse door on the right, and a faint candle glow behind the tower's small barred window; each lights only a few metres of wall and ground in warm dull orange. Everything else is in deep blue-grey darkness, the roofs black shapes against the sky. Muted palette; no saturated colors, no glow around objects.`

In the last line, remove `no lit lanterns, `.

```
View at night from the road along the closed front of a guards' quarter. In the middle the squat square watchtower: walls of squared horizontal logs between thick corner posts on a rubble sill, one small barred window, a jutting deck with a boarded breastwork, a low shingled hip roof, a small dark bell under it. Left of it, seen edge-on, the gateway with its lintel, open plank leaves and a plain red cloth banner, then a wall of upright sharpened logs and the rubble corner of the barracks; an old cart stands by the road further on, and the big log gate of the camp and a low shed are dark in the distance. Right of the tower four upright logs close a narrow gap, then the plank wall of the alehouse on its rubble sill with a blank board hanging from a beam and a lit iron lantern beside the hooded door at the right edge. Ground: churned road mud with shallow puddles that dully catch the lantern light; coarse grass at the wall feet.
```

---

## Build brief (facts the build keeps)

World x, z in metres; the ground is about y 0.6 west of x −18 and 0.16 east of it. The frame of a building is its root.

| Element | Where | Size |
|---------|-------|------|
| Barracks | Root (−23, 0.77, −41.7), 17.2° | 15 × 5.5 m; eaves 3.0, ridge about 4.9 above the floor. Door at local x −5.6, on the yard. Six beds along the back, local x −6.3..1.7. Hearth on the armoury wall |
| Armoury | Barracks' local x 3.6..7.4 | Stone; own door on the yard, local x 5.45 |
| Staff house | Root (−39, −22.6), 180.7°, floor y 1.1 | 12 × 5.5 m; door on the porch at x ≈ −37.4; pay office at the east end (x −36..−33), ledger room at the west end (x −45..−41.2) |
| Pay hatch | East gable, x −33, z −22.8..−21.5 | Counter board at y 2.05; queue rail in the alley at x −31.3 |
| Porch | z −27.6..−25.4, along the whole front | Deck y 1.1, two steps at x ≈ −37.4 |
| Short Measure | Root (−17, 0.62, −25.6), 180° | 11 × 6.5 m; road door z −25.7..−24.5; yard door x ≈ −15 |
| Grain store | Root (−24.96, 0.62, −24.66), 86° | 5 × 4 m on 1.1 m stilts; steps on the yard side; boarded below on the alley and north sides |
| Main gate | x −12.4, z −36.25..−33.45 | 3 m, lintel at y 4 |
| Tower | (−12.4, −31.6) | 3.2 × 3.2 m; deck y ≈ 5.5, roof top y ≈ 8.7 (1.2 m higher since 2026-12-23, to clear the inn's south ridge); door and ladder on the yard side |
| Second gate | (−30, −25.4) | 2 m |
| Log walls | (−12.4, −36.5) → (−15, −41.4); (−33, −25.4) → (−31.2, −25.4); (−28.9, −25.4) → (−27.1, −25.4); (−45.3, −25) → (−49.3, −25); (−16.2, −46.3) → (−16.9, −47.2); (−11.4, −29) → (−11.1, −29.8) | About 3.2 m high, tops ± 0.1 |
| Guards' mess | x −23.4..−19.9, z −37.1..−34.4 | Canvas 2.4–2.9 m over one table and two benches |
| Arms bench | Rack along the front log wall at (−15.2, −38.9); grindstone (−17.6, −37.6) | The user's table at (−17.7, −39.5) is the bench |

**Constraints**
- Sites owns `Area1_Blockout/Garrison`: the build is a generated prefab in movable pieces, the graybox its fallback.
- Kept where they stand: pells, butts, well, `Seat_Well_Bench`, and the user's own props in `Outskirts/SouthWestCamp`
  (fences, archery storage, fire, table, food storage, cart). Its barrel (−15.1, −40.7) and crate (−14.5, −41.2) stand in
  the front log wall and move beside the arms bench (agreed with the user on 2026-12-22).
- **The beds stand on the graybox's 0.7 m bunk blocks** (bed y 1.47 and 1.62): the place command lowers all six to the
  floor. They were lowered in memory for the captures.
- Clear and on the NavMesh: the fort road, inner gate → fields gate, the Timberworks lane.
- Restricted: yard, barracks, staff house and tower until the player joins the Company; armoury and ledger room always.
  The alehouse and the alley with its pay hatch never.
- Props within 2 m of the palisade stay under 1.2 m; no roof gives a jump over it.
- Night lights (`ClockNightLight`): main gate, second gate, porch, alehouse door, barracks, sergeant's room.
- Budget 75,000 triangles (raised from 60,000 by the user on 2026-12-22).

**Ground brief**
- **Zone:** new `garrison-yard`, about (−49, −47)..(−10, −22). Trodden earth in the yard; grass strips at wall feet and
  toward the bank.
- **Worn lines:** road → main gate (−9, −34.9) → (−15, −34.9), 2.5 m; gate → barracks door (−27.5, −37.2), 2 m; gate →
  well (−26.6, −33.5) → porch steps (−37.4, −28.4), 2 m; well → second gate (−30, −25.4) → hatch (−32, −22), 1.5 m; barracks
  door → pells (−33, −38), 1.5 m; road → alehouse door (−10.4, −25.1), 1.5 m.
- **Wet spots:** the well (−26.6, −32.5), the main gate (−12.4, −34.9), the second gate (−30, −25.4).
- **Clutter:** none new (the stone and pebble caps are full).
- **Decal routes:** prints on the gate → well → porch line and gate → barracks; a puddle per wet spot; an ash ring at the
  fire (−18.3, −35.1). `MAX_DECALS` 279 → at most 300.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| L1 gate from the fort road | 2026-12-22 | Yes, sets the look (user) | Tripo Studio, Nano Banana Pro, first pass, 0 credits. **Carry:** the layout as captured; squared horizontal logs between corner posts on a rubble footing for the tower; upright boards on the alehouse; one grey shingle on every roof, gate and hood included; the lower log wall in browner, rounder logs than the palisade; the frayed plain banner; churned road mud with ruts through the gate. **Ignore:** lit lanterns by day; the row of stones under the deck's edge; shingles on the barracks' gable; big curled leaves on the ground. **Differs from the capture:** the bench stands under the cooper's shed; the mess canvas and the drill gear are hardly visible through the gate |
| L2 yard from the gate | 2026-12-22 | Look yes, layout no | First pass. **Carry:** barracks of thick horizontal planks between squared posts on a rubble footing, against the alehouse's upright boards; a mended shingle roof with one lifted patch; the patched canvas sagging between its poles; the grindstone's heavy frame with a water trough; ruts and puddles crossing the middle, charcoal spread round the fire, grass only at wall feet. **Ignore:** a second watchtower at the far end; a fourth butt; the staff house and the grain store shifted, the store without its boarded underside; two loose planks by the fire; cart ruts inside the yard (no cart enters: prints only). **Differs:** the arms bench shows only its grindstone |
| L3 porch and north alley | 2026-12-22 | Yes, second pass | The first pass dropped the log wall beside the gate; the paragraph above is the one that worked. **Carry:** the porch as captured, squared posts with plain braces, a rubble sill under the deck, one-pole handrails, bench and cask; closed log wall with bark left on, tips cut paler; nettles and grass at the wall and sill; the hurdle fence and the straw butt. **Ignore:** pale discs on the mud; the handrails hanging in the air at the steps. **Differs:** nothing that matters |
| L4 barracks | 2026-12-22 | Yes | First pass. **Carry:** horizontal planks between dark posts, open rafters over tie beams, the rubble hearth wall, worn planks muddy from the door to the table, straw spilled round the beds, spears on a rail, one round shield, a shirt on pegs over each bed. **Ignore:** straw mattresses in place of the finished beds; the second row of spears across the window; the jugs' glassy shine. **Differs:** very dark: the lantern and the hearth must carry it in Play |
| L5 tower and sergeant room | 2026-12-22 | Yes | First pass, the best of the set. **Carry:** squared logs between corner posts, the deck on the jutting log ends, a chest-high breastwork of three wide planks with the gap at the ladder, the bell under the roof's peak, the narrow shingled roof over the gate, plank leaves with two ledges and a brace. **Ignore:** the lantern lit by day; new yellow wood and a stone-flag floor in the room (worn planks instead); big curled leaves. **Differs:** nothing that matters |
| L6 overview | 2026-12-22 | Yes | First pass, layout kept almost exactly. **Carry:** one ring of roofs round the yard, the same grey shingle on the four houses and the tower, long board roofs left to the Timberworks; the propped hatch shutter; yard worn darkest between the doors, green left behind the buildings. **Ignore:** round butts; upright boards on the barracks and the staff house (L2, L3 and L4 agree on horizontal); wood chips on the road. **Differs:** no trampled ring at the pells |
| L7 gate at night | 2026-12-22 | Yes | First pass. **Carry:** three small warm points in a dark wall (gatepost, alehouse door, barred window), each lighting only a few metres; everything else blue-grey; the light caught in the road's puddles. **Ignore:** a second lantern under the alehouse's sign; the pale sky glow over the hill. **Differs:** nothing that matters |

L2-L7: Tripo Studio, Nano Banana Pro, the capture first and L1 second, 0 credits; one retry used of three (L3).

### Answers to the nine questions (agreed with the user, 2026-12-22)

1. **Walls.** The guards' own buildings (barracks, staff house, tower) are horizontal: thick planks, or squared logs for
   the tower, between dark squared posts on rubble. The Short Measure and the grain store keep upright boards, so the
   public house reads apart from the guards' quarter. The huts' thin boards are nowhere in it.
2. **Roofs.** One grey split shingle on all of them. Rank shows in the mending: a lifted patch and pale repairs on the
   barracks, none on the staff house.
3. **Tower.** Squared logs, solid; breastwork of three wide planks at chest height; the bell under the roof's peak.
4. **Gate.** Two ledged and braced plank leaves, a squared lintel under a narrow shingled roof; the banner about 1.1 m
   wide and 1.6 m long, faded, frayed at the foot, no emblem.
5. **Porch.** Rank is height, depth and order: a deck two steps up on a rubble sill, even squared posts with braces, a
   bench and one cask, nothing lying about.
6. **Alehouse front.** The hood, the step, the blank hanging board, casks and a bench; at night the one lit door.
7. **Yard.** Three groups only: the mess by the fire, the arms bench by the front wall, the drill gear. Bare between.
8. **Ground.** Bare and darkest between the gate, the barracks door, the fire, the well and the porch; a trampled ring
   at the pells (from the brief, no artwork shows it); grass at wall feet, behind the buildings and on the bank.
9. **Night.** Enough: gatepost, alehouse door, barred window from the road; second gate, porch and barracks inside.

### Build plan (agreed with the user, 2026-12-22)

- **Pipeline:** a generated prefab as the Sites root `Area1_Blockout/Garrison`, with a place command for the gameplay
  objects, as the forge and store.
- **30 pieces:** `Barracks` (with the armoury), `StaffHouse` (with porch and hatch), `ShortMeasure`, `GrainStore`;
  `Tower`, `MainGate`, `MainGate_Leaf_N`, `MainGate_Leaf_S`, `SecondGate`; `Wall_Front`, `Wall_Alley_W`, `Wall_Alley_E`,
  `Wall_Bank`, `Wall_Armoury`, `Wall_Tower`; `MessShelter`, `Grindstone`, `ArmsRack`, `Well`, `QueueRail`,
  `AlehouseBench`, `Casks`; `Pell_0`-`4`, `Butt_0`-`2`.
- **Triangles:** about 65,000-75,000, estimated from the forge's and the cookhouse's counts: roofs 25,000 (about 380 m2
  of shingles at the forge's 49 per m2, plus undersides), walls 15,000, tower 7,000, furniture 7,000, rubble 6,000, log
  walls 5,000, floors and yard 6,000. The user raised the cap from 60,000 to 75,000.
- **Ground:** zone `garrison-yard`, six worn lines, three wet spots; 13 stretches of prints, 3 puddles and 1 ash ring:
  278 + 17 = 295 decals, `MAX_DECALS` to 300. No clutter.
- **User's props:** the barrel (−15.1, −40.7) and the crate (−14.5, −41.2) move about 2 m into the yard, beside the arms
  bench; the rest of `Outskirts/SouthWestCamp` stays.

## As built

**Built on 2026-12-22**: 31 movable pieces, 74,244 triangles (cap 75,000). Captures, and the artworks beside the build:
`Artworks/Starting area/Camp/Garrison/built/`. Pipeline and contract: `Prefabs/World/Garrison/CLAUDE.md`. The user
judged the look at pause 2 ("Looks right"). **Later the same day** the alehouse, the grain store, the casks and the bench gave way
to the tavern (`SHORT_MEASURE_CONCEPTS.md`): 27 pieces and 53,930 triangles are left.

**Differs from the artworks and the brief:**

- One piece more than planned: the second gate has a leaf of its own (`SecondGate_Leaf`).
- The butts are straw bound with rope rings, in a pale straw of their own (`M_Camp_StrawPale`).
- The log wall at the tower is longer than in the brief and closes the 0.8 m gap to the alehouse.
- The grain store's door stands off centre, clear of the user's food rack, and is barred.
- The porch steps are 2.6 m wide and both ends of the porch have a rail: guards could walk up its open end, the player not.
- The step at the armoury is lower than the others, because the ground falls there.
- The barrel of `Outskirts/SouthWestCamp` moved 0.55 m, the crate about 5 m. The six beds came down to the floor.
- **Ground:** three zones (`garrison-yard`, `garrison-pells`, `garrison-front`) instead of one, fitted
  along the slanted palisade; six worn lines, three wet spots, two trodden spots (fire, pells), 16 decals (294 of 300 in all),
  no clutter. The fire's ash ring uses a recipe of its own, `mark`: a decal and no litter.
