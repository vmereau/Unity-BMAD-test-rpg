# Ground Concepts — reference captures and prompts for the camp ground pass

> Read when generating or judging a ground artwork (G1–G6), or before changing the terrain layers, the terrain paint
> rules or the grass of the starting corner and the docks. Art rules these prompts follow: `Art/ART_DIRECTION.md`;
> camp rules: `CLAUDE.md` (this folder); the places shown: `HOME_YARD_CONCEPTS.md`, `WAREHOUSE_CONCEPTS.md`,
> `QUAY_CONCEPTS.md`. Terrain tool: `Editor/World/CLAUDE.md` → `Build Area 1 Terrain`.

Ground is the one part of the finished camp corners that is still raw: five terrain layers painted at about 1 m per
pixel, no grass or plants at all, no clutter, and the mud layer has a silvery sheen that reads as frost or snow
(its mask map is a roughness/metal/AO pack read as URP's metallic/AO/height/smoothness). This pack fixes the look of
the ground before the terrain work: six captures of the finished sites with nothing changed, and one
image-to-image prompt per capture that **repaints only the ground**.

Scope: the starting corner (the home yard round the fire, the lanes to the huts, the foot of the warehouse's camp
ramp) and the finished parts of the docks (the shelf and bank along the quay, the bank outside the dock gate, the
gang house's camp side). The rest of Area 1 is still blockout and is not part of this pass.

---

## As built

**Built on 2026-12-02** (`spec-area-1-camp-ground-pass`): own terrain layers with fixed masks plus trodden earth, wet
mud and stony mud, rule-based paint and grass in three zones, the user's hand edits captured on top. Pipeline, data
file and hand-edit rules: `Editor/World/CLAUDE.md` → Camp ground. Captures of the build: `Artworks/Starting area/Camp/Ground/built/`
(edit-mode captures with the refs' temporary sun, with the user's captured hand edits).

**As built, differs from the artworks:** no ruts or ash rings (added by the decals pass below); the worn paths are darker
earth, not wetter; the alphamap is 1 m per texel, so path edges are soft.

**Fort foot, 2026-12-15** (`spec-area-1-fort-side-entrance`): a new zone `fort-foot` under the fort's north cliff
(grass, three trodden path lines, stony drop zone, gully and postern threshold, a seep, litter at the cliff foot,
boot prints on the path, sledge ruts to the drop zone). Since this pass the stone and pebble caps are reached
camp-wide. Details: `FORT_SIDE_ENTRANCE_CONCEPTS.md` → As built.

**Timber yard, 2026-12-23** (`spec-area-1-timber-yard`): a new zone `timber-yard` inside the wood gate (packed earth, six
trodden lines, sawyers' ground, prints and two sets of ruts). It scatters no stones or pebbles. Details:
`TIMBER_YARD_CONCEPTS.md` → As built.

**Farm, 2026-12-25** (`spec-area-1-tithe-barn`, `spec-area-1-farm-yard-house-fields`): zones `farm-yard` (packed earth),
`farm-paddock` (trodden), `farm-house` and `farm-garden-way` (grass), eleven worn lines, ruts on the track and out to the lane. No scattered
clutter: straw and chaff are part of the models. Details: `FARM_CONCEPTS.md` → As built.

**Grass tufts, 2026-12-02** (`spec-area-1-camp-ground-follow-ups`): from high up (G6) the bank's clumps read as planted
rows, evenly spaced and of one size. The meadow now gathers into tufts with bare gaps (a ~2 m noise), and clump sizes
vary more, with the bank's clump count kept (about 1,260 in the zones). In `built/`: `G5` / `G6 … built.png` after,
`… before tufts.png` before.

**Clutter, built on 2026-12-02** (`spec-area-1-camp-ground-clutter`, accepted on the G1/G4/G5 captures): about 390
kit pieces under the scene root `CampGroundClutter`: stones and pebbles on Stony ground, at rock and wall feet, in the
broken stretch, the gateway, on the gate path and along the shelf strip; small rubble heaps at rock feet; charcoal and
ash round the two yard fires, the fire basket and the brazier; chips and bark by the woodpile and the gate lean-to;
straw by the shelf's goods. Pipeline: `Editor/World/CLAUDE.md` → Camp clutter. Differs from the artworks: the quay
deck covers most of G4's shelf, so only the strip between the warehouse and the deck carries stones (small from G4's
eye height); ash is flat grey flakes, not a ring.

**Decals, built on 2026-12-02** (`spec-area-1-camp-ground-decals`): 27 draped mesh decals under the scene root
`CampGroundDecals`: two wet cart ruts along the shelf strip (G4: they run on under the deck's edge; the deck, boards, stones and
the fires' ash pieces draw over the marks), boot prints along the gate path (G5), a puddle with a wet sheen on each `wet` spot (the
gateway in G5, the near hut in G1) and a pale ash ring with charcoal flecks under the two yard fires, the fire basket
and the brazier. Textures are drawn from the CC0 mud of the ground layers. Pipeline: `Editor/World/CLAUDE.md` → Camp
decals. Differs from the artworks: the ruts are shallow from G4's eye height (they read close up), and the prints are
faint at G5's distance. `G1` / `G4` / `G5 … built.png` in `built/` now include them.

**Decal routes, built on 2026-12-03** (`spec-area-1-camp-decal-routes`, from the user's sketch
`refs/Ruts and Prints decals example.PNG`: blue = ruts, red = prints, north down): the quay covers the shelf strip,
so its ruts are gone. Ruts now leave the warehouse by its two cart ways: from the camp ramp's foot along the worn
track east of the stage to the inner gate, and from the river ramp's foot along the delivery road to the compound
gate. Prints lie on both of those, on the walk from the home yard to the wilderness gate, on the lane into the home
yard and round its fire, round the stage (a closed ring whose east side runs beside the cart way), along the arrival
path, and as before on the gate path. 104 decals in all. The ruts read from standing height along the whole road; the
prints read within a few metres on dark trodden earth (the home yard) and hardly at all on the pale road ground.
Captures: `built/Decal routes … built.png` (a top view framed like the sketch and seven eye-level shots). Points 2
and 5 of the build brief below still describe the first placement (ruts on the shelf): this paragraph replaces them.

**Stoneworks (2026-12-20):** two zones, seven worn lines, pale stony dust where stone is worked, about 120 clutter
pieces and 23 decals; the clutter caps rose from 899 to 1,040 and the decal cap from 200 to 220. See
`STONEWORKS_CONCEPTS.md` → *As built*.

**The Warren (2026-12-20):** two overlapping zones, eight worn lines, five wet spots, 26 clutter pieces and 20 decals;
the clutter total cap rose from 1,050 to 1,130 and the decal cap from 220 to 240. See `WARREN_CONCEPTS.md` → *As built*.

**Fight pit and lakeside (2026-12-17):** two zones, four worn lines and 16 decals; see `FIGHT_PIT_CONCEPTS.md` → *As built*.

**Gang corner (2026-12-20):** zone `gang-square`, seven worn lines, four clutter anchors, two puddles, two boot-print
routes and an ash ring; the clutter caps rose by 11 pieces (to 1,087) and the decal cap from 240 to 248. See
`GANG_CORNER_CONCEPTS.md` → *As built*.

**Camp gates (2026-12-21):** six trodden 8 × 8 m zones (one per gate), a worn line through each opening, three
stony spots, 111 clutter pieces (stones, pebbles, rubble, chips, bark) and 14 decals; the clutter caps rose to 1,196
(total cap 1,200) and the decal cap from 248 to 262. See `GATES_CONCEPTS.md` → *As built*.

**Forge court (2026-12-22):** zone `forge-court`, four worn lines, nine spots and 17 decals, no clutter; the decal cap rose
from 262 to 279. See `FORGE_STORE_CONCEPTS.md` → *As built*.

**Garrison (2026-12-22):** three packed zones, six worn lines, five spots and 16 decals, no clutter; the decal cap rose from
279 to 300 (294 used). A new clutter recipe `mark` holds no pieces: it only lets an anchor take an ash ring. See
`GARRISON_CONCEPTS.md` → *As built*.

**Short Measure (2026-12-22):** two zones, four worn lines, two wet spots and the prints of two routes, no clutter. The decals
stand exactly at the cap (300 of 300). See `SHORT_MEASURE_CONCEPTS.md` → *As built*.

**Fort keep's archway (2026-12-22):** two small zones (`underkeep-portal`, `keep-foot`), one worn line, two bare spots and a
stony one, rock paint on the steep bank (captured hand edit). No puddle and no prints: the decals are at their cap. See
`FORT_KEEP_CONCEPTS.md` → *As built*.

**Company yard (2026-12-29):** three zones, nine worn or wet lines, eight spots, and the ruts and prints of four routes, no clutter; the decal cap rose from
325 to 365 (349 used). See `COMPANY_YARD_CONCEPTS.md` → *As built*.

---

## The place

- **Who walks here.** Forty-odd workers live round the home yard and cross it at every meal and every shift, carts
  come down the shelf to the quay, guards walk the bank outside the dock gate. The camp was cut out of a grassy
  river meadow a few years ago.
- **Home yard.** Packed, trampled earth in the middle, darker and wetter where people walk most: from each doorway to
  the fire, from the fire to the lanes out of the yard, and up to the warehouse's camp ramp. Mud collects at the
  lowest spots and under the eaves where roofs drip. Grass survives only where no one walks: against hut walls,
  behind huts, round the rocks and along the palisade's foot. Round the fire: ash, charcoal and a ring of
  hard-trodden ground. Near the woodpile and the chopping block: wood chips and bark.
- **Quay shelf.** Churned mud and cart ruts where carts turn onto the deck, wet and dark toward the water, small
  stones and gravel tipped in to firm it, rope ends, straw from packing and a few lost staves. Grass only up the
  bank under the ramp.
- **Outside the dock gate.** A beaten path through rough, wet riverside grass, bare mud in the gateway and round the
  guard's lean-to, stones and boulders sunk in the turf.
- **What stays out.** No paving, no cobbles, no gravel paths laid on purpose, no flower beds: the Company built for
  work, not for show. Nothing green and lush inside the yard.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide the terrain layers, the paint rules
and the grass.

1. **Mud or earth**: how wet the yard is in dry weather — dry packed earth with damp patches, or mud everywhere.
2. **Paths**: whether the worn lines between doors, fire and ramp read as separate paths or the whole yard is worn.
3. **Grass inside the camp**: how far grass reaches in from the hut walls and the palisade (a tuft line, a strip of
   half a metre, or nothing).
4. **Litter**: how much loose matter lies on the ground (wood chips, straw, ash, small stones, bark) and where.
5. **Puddles and ruts**: how many, how big, and whether the quay shelf shows cart ruts.
6. **Grass outside**: height and colour of the riverside grass (short grazed turf or tall rough grass), and how it
   meets the mud at the gate.
7. **Wall bases**: whether mud splashes up the bottom boards of huts and palisade logs, and how high.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Ground/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Ground/`).
4. Generate **G1 first** and judge it before the others: it is the closest view of the yard ground and sets the
   look the rest must match. Then add the accepted G1 as a second reference image to every later view and append
   this sentence to the template's second line:
   `The second image is a ground material reference only: copy its earth, mud, grass and litter, never its camera or layout.`
5. Fill the verdict log at the end.

Nothing in these captures is a placeholder except the few graybox huts with pale flat roofs at the edges of the
overviews (G3, G6), which stay as they are. The NPCs were hidden for the captures.

---

## Template (same for all six views)

Keep every line **verbatim**; only `{VIEW}` changes.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size, shape and surface of every building, wall, roof, tarp, prop, rock, tree, the water and the distant hills exactly as they are. Repaint only the ground: the bare earth, mud and grass on the terrain. Keep the shape of the terrain, its slopes and banks exactly as they are; ignore the hard cast shadows and the silvery shine of the input ground. Do not add, move or remove any building, wall, fence, prop or person, and add no object taller than a hand's width anywhere.
{VIEW}
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood; no saturated colors, no glow.
No cobblestones, no paving, no laid gravel paths, no stepping stones, no flower beds, no flowers, no snow, no frost, no ice, no moss carpets, no lush green, no new props, no carts, no animals, no new people, no fire, no smoke, no fog, no light rays, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### G1 — Home yard (the look-setting view)

Input: `refs/G1 home yard ref.png`. Save as `G1 home yard.png`.

```
Eye-level view across the home yard of a workers' camp, from its east side, looking west over the fire. The board huts all round, the tall log palisade behind, the iron tripod and cauldron over the ring of fire stones, the plank bench, the log seat, the chopping stump, the woodpile with two planks on it in the right foreground, the loose boards on the ground on the left, the stools, the canvas tarps, the trestle and the chest on the right stay exactly as they are. The ground of the yard is bare trampled earth: darkest and dampest on the worn lines from each hut doorway to the fire and out of the yard between the huts; a ring of hard-trodden ground with grey ash and charcoal round the fire stones; a shallow puddle in the low ground in front of the near hut on the left, where its roof drips; pale wood chips and bark scattered round the woodpile and the stump. Along the foot of every hut wall, a thin uneven line of coarse grass tufts and weeds where no one steps, thicker in the corners between huts and under the tarps.
```

### G2 — Home yard to the square

Input: `refs/G2 home yard to the square ref.png`. Save as `G2 home yard to the square.png`.

```
Eye-level view from the doors of the huts on the north side of the home yard, looking south across it toward the camp square. The board huts on both sides and in the distance, the iron tripod over the fire stones, the plank bench, the woodpile with the stump and the log, the broken pallet of boards on the ground in the foreground, the wash table with its bowl, the bucket and the barrel on the right, the stools and the flags stay exactly as they are. The ground is bare trampled earth, worn into a wide darker path from the foreground past the fire to the lane between the huts in the distance; damp mud round the wash table, the bucket and the barrel where water is spilled; ash round the fire; wood chips round the woodpile. A thin line of coarse grass and weeds survives only along the foot of the hut walls.
```

### G3 — Starting corner overview

Input: `refs/G3 starting corner overview ref.png`. Save as `G3 starting corner overview.png`.

```
High view from the south over the starting corner of the camp: the home yard of board huts round its fire in the middle, the large timber warehouse on posts behind it with its long plank ramp, the dark boulders and the mossy bank on the left, the palisade, the river beyond and the meadow and trees on the far bank. All buildings, roofs, tarps, walls, rocks, the river and the far bank stay exactly as they are. Inside the camp the ground is bare trampled earth: worn darker paths link the hut doors, the fire, the lanes between the huts and the foot of the ramp; mud gathers in the low ground under the warehouse and along the eaves; thin lines of grass survive along walls, round the rocks and in the corners no one walks. Outside the palisade, on both banks of the river, the ground is rough meadow grass with a beaten earth path, and the river banks are wet dark mud and stones at the water's edge.
```

### G4 — Quay shelf

Input: `refs/G4 quay shelf ref.png`. Save as `G4 quay shelf.png`.

```
Eye-level view from the east end of the plank quay, looking west along it. The dry-stone wall with its plank door and lantern on the left, the posts and ramp of the warehouse landing above, the plank deck of the quay, the casks on the right, the log piles and the old pier in the water, the river and the far bank stay exactly as they are. The strip of ground between the stone wall and the deck is churned wet mud with cart ruts running along it, small stones and gravel trodden in, loose straw from packing, a frayed rope end and a split stave lying in it; the loose boards laid on the mud stay. Under the ramp, the bank rises in damp earth with coarse grass coming in toward the top. At the far end of the quay, the shelf is dark wet mud down to the water's edge.
```

### G5 — Dock gate from outside

Input: `refs/G5 dock gate from outside ref.png`. Save as `G5 dock gate from outside.png`.

```
Eye-level view from the riverside bank outside the camp, looking west at the dock gate. The big dark boulders on the left, the guard's plank lean-to, the log palisade on the right, the gateway with its two open leaves, the stone wall and the goods seen through it, the iron fire basket on its three legs and the water at the lower right stay exactly as they are. The ground in the foreground is a low bank of rough riverside grass, uneven and straw-coloured at the tips, with a beaten path of bare wet earth running through it to the gateway; in the gateway and round the lean-to the grass is gone and the ground is trodden mud with stones in it; a few stones are half sunk in the turf at the foot of the boulders; toward the water the bank turns to dark wet mud.
```

### G6 — Docks overview

Input: `refs/G6 docks overview ref.png`. Save as `G6 docks overview.png`.

```
High view from over the river, north-east of the camp, looking back at its river corner. The warehouse with its landing and ramp, the plank quay with its goods and the barge, the dock gate and the guard's lean-to, the gang house on its piles on the right, the palisades, the boulders, the old pier, the huts and the fort hill in the distance and the water stay exactly as they are. The bank between the palisade and the river is rough riverside grass, worn into a bare earth path along the shore to the dock gate and to the gang house; the ground inside the gate and on the shelf in front of the warehouse is wet churned mud with stones; the river's edge all along is dark wet mud and pebbles, never a bright band. Inside the camp, beyond the palisade, the ground is bare trampled earth with grass only along walls and in corners.
```

---

## Verdict log

Generated by the user on 2026-12-02 (all six in one batch). **G5 is the reference for the whole pass** (the user's
pick): tall coarse grass in clumps with straw tips right up to the palisade and the lean-to, a trodden path of dark wet
earth with boot prints and shallow puddles, stones sunk in the path and the turf, a straw patch, bark and chips by the
lean-to, ash and stones under the fire basket.

| View | Result | Carry | Ignore | Differs from the capture |
|------|--------|-------|--------|--------------------------|
| G1 | Good | Light dry packed earth in the open yard, darker worn tracks toward the lanes, tall grass tufts along hut feet and thicker in corners, one puddle at the near hut's drip line, ash ring, chips round the woodpile | The chips' size (hand-sized flakes; real chips are a few cm) | Puddle and chips added (asked for) |
| G2 | Good | One curving worn path of darker damp earth through the yard, wet spill round the wash table, grass only at hut feet, dock leaves and twigs at the right wall's foot | The rain haze and the soft distant hills | Ash patch beside the fire moved to the fire's left |
| G3 | Good | Yard reads as bare earth from above, grass in corners and along the outer huts, rough grass on the bank right of the ramp | The far-bank trees and path | Tall grass between the outer huts on the right |
| G4 | Good | Shelf as churned dark mud with two cart ruts, stones and gravel trodden in, straw and chips at the wall's foot, grass up the bank under the ramp | Planks laid across the ruts | Grass under the landing posts |
| G5 | **Reference** | Everything listed above | — | Straw patch and bark pile added |
| G6 | Good | Bank as rough tall grass worn to a bare path, stony wet mud and pebbles at the waterline (no bright band), wet stony mud inside the gate | Chips on the quay deck, planks on the bank, the scrub on the far bank | — |

**Answers to the seven questions** (from the images):

1. **Mud or earth:** dry, lightly crusted packed earth in the open yard (G1, G2); darker damp earth on the worn lines;
   wet churned mud only on the quay shelf, in the gateway and at the waterline (G4, G5, G6).
2. **Paths:** separate worn lines, not a fully worn yard: darker and damper than the yard, about 1.5–2.5 m wide,
   curving between doors, the fire and the lanes (G2), ruts on the shelf (G4), boot prints on the gate path (G5).
3. **Grass inside the camp:** a strip of tall coarse tufts 0.3–1 m out from hut walls and the palisade, thicker in
   corners, under tarps and behind huts (G1, G2, G3); none in the open yard or on paths.
4. **Litter:** ash and charcoal round fires, chips and bark round cut wood, straw by goods and walls, small stones on
   paths and the shelf (all views). Small (a few cm), flat on the ground.
5. **Puddles and ruts:** one shallow puddle per low or drip spot, not a wet yard (G1); two cart ruts along the shelf
   (G4).
6. **Grass outside:** tall rough riverside grass in clumps, olive with straw tips, not grazed turf (G5, G6), meeting
   the mud in a ragged edge with stones in it.
7. **Wall bases:** grass and weeds, not mud splash (G5, G1): no splash decals needed.
