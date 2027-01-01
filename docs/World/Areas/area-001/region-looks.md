# Area 1: region looks (draft brief)

> **Status: region map and the four choices below agreed by the user, 2026-12-22.** The user then asked for the first
> spec, `spec-area-1-design-felling-black-firs.md`. **Built and accepted 2026-12-22: regions 3 and 2**, and region 4's rules over its
> whole outline. Region 2 is the Old Beeches (`spec-area-1-design-old-beeches.md`). Next in the build order: the Commons.
> Look and variety pass over the forests and wild ground outside the camp. Sites, landmarks and vistas stay in
> [spatial-design.md](spatial-design.md). Quality reference: the wolf meadow (`WOLF_MEADOW_CONCEPTS.md`).

![Region map](region-looks-map.png)

## Decisions (user, 2026-12-22)

- **Map:** the seven regions as drawn; the Felling and the Black Firs stay one region with a hard line between them.
- **Arrival road:** opened into grazing land with old stumps; a hedge bank keeps the fort tower hidden.
- **Mountain wall:** treated in this pass, each region's look climbing its own stretch. Measure the frame cost.
- **Loops:** each region's spec clears its walkable paths and small sights; bigger sites come later.

## The idea

The camp has been eating the forest outwards. A player who walks away from it reads **old grey stumps, then fresh
stumps, then the standing wall of firs**. North of the river nobody cuts, so the old wood is still there. Height
strips the trees off: heath on the ruins ridge, bare stone at the quarry. The river separates the two halves.

## What the survey found (measured 2026-12-22)

- **97 % of the 4,548 trees are the same three green beeches**, and grass covers 81 % of the playable ground. This is
  why the valley reads as one place.
- **The mountain wall is the largest shape in every view**, and its rock texture repeats visibly every 8 m.
- **The sightline checker is too optimistic.** `area_views.py` gives every tree 10 m; the valley's beeches are 13 to
  25 m before scaling. With real heights several "clear" lines are blocked. Each opens by cutting very few trees:

| Line | Trees to cut |
|---|---|
| S1 (15, 28) → ruins (marked `exists`, blocked today) | 1 |
| Meadow hilltop (103, −138) → fort tower | 5 |
| V1 ruins lip → camp square / player's hut / waterfall | 1 / 2 / 1 |
| V2 quarry rim → lake | 2 |
| V3 fort top → lake | 2 |
| V6 Tooth → tithe barn | 4 |
| S8 hunting camp → watchtower | 14 |

- **Players get lost on two routes.** The wood road shows no landmark from (−92, 8) to the wood camp, and the arrival
  road shows none by day before (−83, 65).
- **The south (z < −190) is empty**: over 10 ha of trees with no site, path or creature. The request did not list it, nor
  the river's east end. Both are assigned below.

## The regions

| # | Region | Size | Trees now | Planned | In one line |
|---|---|---|---|---|---|
| 1 | The Commons | 2.1 ha | 244 | about 40 | Forest the camp already ate |
| 2 | The Old Beeches | 9.6 ha | 857 | 1,217 (built) | A tall, silent hall of trees nobody cuts |
| 3 | The Felling and the Black Firs | 17.7 ha | 2,101 | about 4,500 | Men with axes against a dark wall |
| 4 | The Autumn Wood | 2.3 ha | 296 | about 670 | The last colour in the valley, and wolves in it |
| 5 | The Broken Hill | 3.6 ha | 202 | about 110 | A hill being taken apart |
| 6 | The Heath | 6.7 ha | 477 | about 300 | Wind, stone, and something older than the forest |
| 7 | The Wet Ground | 5.9 ha | 244 | about 415 | Where the river takes the trees back |

Planned total: about 7,200, under the 8,000 cap (region 3 as drafted on 2026-12-22).

### 1. The Commons (arrival road, west gate, farm edge)

- **Trees:** single old beeches, wide and low, about 18 per ha. Old grey stumps, sunk and mossy. No young trees: the
  oxen eat them.
- **Clearings:** it is one clearing. A **hedge bank** with small trees follows the south side of the arrival road.
- **Undergrowth:** short grazed grass, tufts round stumps, bramble and thorn in the hedge and along fences.
- **Ground:** grass, trodden earth on cattle paths, mud at gates.
- **Rocks and shapes:** flat; the hedge bank is about 1 m high. Field stones piled on field corners.
- **Water:** ditches beside the road.
- **Light:** open sky, the brightest region. **Night:** camp fires and gate lights show; it is the safe way home.
- **Danger:** low. The bandits' round stays as it is; the hedge gives them a reason to be there.
- **At 100 m:** no canopy, and you see the sky down to the ground.
- **From the camp and vistas:** a pale ring that sets the camp apart from the forest.

### 2. The Old Beeches (hunting grounds, NW plateau, far north)

- **Trees:** very tall beech, 25 to 30 m, wide apart, about 120 per ha with few young ones. Fir mixes in from y 25 and
  dominates near the watchtower.
- **Clearings:** gaps where one giant fell, its trunk still lying there. Deer paths link them.
- **Undergrowth:** green ferns in drifts, brown ferns higher up. Bare leaf floor between.
- **Ground:** brown leaf floor, moss on north sides, no grass.
- **Rocks and shapes:** long soft swells; mossy boulders, more of them as it climbs.
- **Water:** one or two small runs down to the river, crossed by stepping over.
- **Light:** high canopy, long views between grey trunks, cool light. **Night:** the hunting camp's fire, then nothing.
- **Danger:** rises with height. Snares near the camp, empty snares farther on, then torn ones. "Something takes his
  snares whole" belongs up here: the valley's elite, in a later spec.
- **At 100 m:** pillars, not a wall. The only forest you can see deep into.
- **From the camp and vistas:** a tall pale-brown crown line across the river, darkening to the north-west.

### 3. The Felling and the Black Firs (wood camp, SW highland, the whole south)

- **Trees:** two bands with a **hard edge, the felling line**. North of it: fresh pale stumps, felled logs, brush piles,
  waist-high regrowth, a few standing trees marked for cutting. South of it: dense fir, 16 to 28 m, about 230 per ha.
- **Clearings:** the Felling is open. In the firs only two: a charcoal burner's clearing and a **dark glade** in the south.
- **Undergrowth:** Felling: bracken, straw, chips. Firs: almost nothing, dead lower branches, moss, stumps of windfall.
- **Ground:** Felling: mud, drag ruts, trodden earth. Firs: dark brown needle floor.
- **Rocks and shapes:** ledges and boulders step the highland; root plates of fallen firs.
- **Water:** none, except standing water in the ruts.
- **Light:** open and grey, then dark within 20 m of the line. **Night:** wood camp fires, one red charcoal glow. The
  firs are the darkest place in the valley.
- **Danger:** low at the wood camp, high in the south. Told by claw marks and a half-felled tree with its axe left in it.
- **At 100 m:** the only straight forest edge, almost black.
- **From the camp and vistas:** the dark band under the southern mountains, behind the fort. It makes the fort stand out.
  A thin smoke above it gives the wood road the landmark it lacks.

### 4. The Autumn Wood (quarry road wilds, wolf meadow, cave)

- **Trees:** as built on the patch, spread to the whole region: rust and bare beech of all ages, dark fir on the slopes.
  About 290 per ha, stumps and boulders included.
- **Clearings:** straw meadows; the wolf meadow stays the largest.
- **Undergrowth:** leaf litter first (about 70 %), moss, brown ferns, straw in the openings.
- **Ground:** brown earth under the litter, mud on the trail, rock on steep faces.
- **Rocks and shapes:** knolls, the cave scarp, the Tooth. No change of shape.
- **Water:** the cave stream.
- **Light:** warm, low, filtered. **Night:** only the runaway's hollow and the camp behind you.
- **Danger:** wolves and spiders, as built.
- **At 100 m:** the only warm colour in the valley.
- **From the camp and vistas:** a rust patch between the lake and the grey quarry.

### 5. The Broken Hill (quarry, Ruins 2, goat track)

- **Trees:** snapped trunks, dead trees leaning off the cut edges, a few low pines on ledges. About 30 per ha.
- **Clearings:** the hill is bare; trees stand only where the slope is too steep to work.
- **Undergrowth:** thin dry tufts in cracks, thorn scrub at the foot.
- **Ground:** rock, stony mud, pale dust near the quarry and along the road.
- **Rocks and shapes:** scree fans, spoil heaps, split blocks.
- **Water:** grey pools on the quarry floor.
- **Light:** hard and pale. **Night:** quarry lights; Ruins 2 stays dark.
- **Danger:** falls, then the spiders on the goat track.
- **At 100 m:** grey stone and broken sticks, no green.
- **From the camp and vistas:** the pale scar of the artworks.

### 6. The Heath (ruins ridge, the north-east)

- **Trees:** thin and bent by the wind, 6 to 8 m, all leaning the same way, about 45 per ha and none within 25 m of the
  ruins.
- **Clearings:** open by nature; trees gather only in hollows.
- **Undergrowth:** heather in broad faded patches, dry grass. **Nothing grows close to the old stone.**
- **Ground:** thin grass broken by rock and stony earth.
- **Rocks and shapes:** rock ribs breaking through, long bare crest.
- **Water:** none.
- **Light:** wide sky, moving cloud. **Night:** no light at all, which is what unsettles; the whole camp glows below V1.
- **Danger:** few creatures, all visible from far. The silence is the warning.
- **At 100 m:** low purple-brown ground and leaning trees against the sky.
- **From the camp and vistas:** a bare crest, so the arch stands alone on it.

### 7. The Wet Ground (river, lake, the river's source)

- **Trees:** a thin band in the west; a **drowned wood** in the east, grey dead trunks standing in wet ground. Leaning
  trees over the water. About 70 per ha, half of them dead.
- **Clearings:** gravel bars and flat shores.
- **Undergrowth:** reeds in the shallows, sedge tufts, moss on every trunk.
- **Ground:** wet mud, stony mud at the edge, dark grass behind.
- **Rocks and shapes:** low banks cut by the current, drift logs caught on rocks, shallow hollows in the east.
- **Water:** the region itself; the waterfall at the source ends it.
- **Light:** silver and flat. **Night:** the camp's lights on the water.
- **Danger:** low by the camp, higher in the drowned wood.
- **At 100 m:** pale reeds and grey dead trunks.
- **From the camp and vistas:** a light line through the valley, widening to the east.

## Borders

| Border | How it changes |
|---|---|
| 1 → 3 | Stumps get fresher over about 30 m |
| 3 Felling → Firs | Hard line, on purpose |
| 3 → 4 | Fir thins over about 25 m, first rust beeches inside the firs. The seam round the patch disappears |
| 4 → 5 | Trees break and thin over about 35 m |
| 2 → 6 | Beeches shorten and lean over about 50 m |
| 7 → all | 10 to 15 m of wet bank |

## Landmarks, routes and pacing

New secondary landmarks (all candidates; none rises above the fort tower or the ruins):

- **A** charcoal smoke (−135, −85): moved from (−150, −118), where the firs hide it from the wood road
- **B** split beech (−120, 262): built
- **C** lone old beech (−90, 34)
- **D** bent tree (196, 176)
- **E** drowned wood (232, 66)
- **F** dark glade (−20, −222)

Three loops would end today's dead-end spokes, times at a run:

| Loop | Way | Length | Notes |
|---|---|---|---|
| High | hunting camp → watchtower → river → hunter's fire | 790 m, 130 s | built; since 2027-01-01 it crosses the north arm, on the log bridge and by a 24 m swim: 779 m, 130 s at a run, both ways without a jump |
| East | trail → ruins → source → quarry | 550 m, 90 s | needs a way over the river near (343, 81), and a detour at (256, 151) |
| Fir | wood camp → charcoal → dark glade → wolf meadow | 450 m, 75 s | walkable as it is |

Pacing: one thing to see, take or meet every 100 to 200 m on each loop. The exact beats go into each region's spec.

**Heights:** the firs and heath hold the high ground, the camp the middle, the river the bottom. Shapes change only by
small features (bank, ledges, scree, hollows). The ridges stay.

## Conflicts

1. Opening the Commons shows the fort tower from 250 m away and spoils the arrival reveal. The hedge bank fixes it: in
   the test the tower stays hidden until (−85, 66), against (−68, 54) today.
2. Dense fir costs more than what stands there now. Measured with 7,262 trees (2026-12-22, 1080p, Play): 1.6 ms at most for
   the trees, 1.3 ms for the undergrowth, both inside the densest firs; elsewhere about even.
3. Fog is one setting for the whole valley, so moods come from canopy, colour and ground only.

## Assets

| Need | Source |
|---|---|
| Beech of all ages, rust and bare; fir; dead trees; stump; log; boulders; litter, moss, straw, ferns | already ours, from the wolf meadow |
| Taller fir (44 to 51 m, to be scaled down), saplings, wild grass, fence rails, log piles | Medieval Fantasy Village |
| Bent and broken trees, heather, dry plants, sticks for brush piles, waterfall | The Messenger Mountain (own copies: no LODs, HDRP materials) |
| Cut logs | Bandit Village |
| Scree, cliff rocks, rubble | Docks, Castle of Eternal Mists, Modular Dungeon |
| **Missing:** reeds, thorn and bramble hedge, brush piles, root plates, LODs for the bent trees | Blender, 0 credits |
| **Missing:** deer or other harmless wildlife | nothing in the packs; left out of this pass |

No Tripo or Meshy model is needed. Concept art: 6 look-setting images in Tripo Studio (the Autumn Wood has its own).
The seven wolf meadow images cost 0 credits; check again before generating.

## Technical plan

- `wood` in `wilds.json` becomes a list of regions: outline, soft edge width, stands, paint, undergrowth. The patch's
  rules become the Autumn Wood's.
- Region trees replace the valley's random beeches. Each region gets its own cap, so nothing is thinned at random.
- **No ninth terrain layer.** Brown floors mix the trodden earth and mud layers, as on the patch. This also keeps regions
  apart beyond 80 m, where undergrowth stops drawing.
- Undergrowth stays under 2 ms at 1080p, measured in the densest view of each region.
- `area_views.py` gets the real tree heights; the lines in the table above become checks.
- Each terrain run compares trees and paint before and after, outside the region being built.

## Build order (one spec each)

1. **Done 2026-12-22.** **The Felling and the Black Firs**, with the region tool, the cut sightlines, and the Autumn Wood's existing rules
   spread to its full outline. Largest region, seen from every vista, and it removes the seam.
2. **Done 2026-12-22.** The Old Beeches, with the watchtower's massing, the split beech, the brook and the snares
3. The Commons (also opens the view from the watchtower to the camp square: seven trees between (−93, 77) and (−48, 56))
4. The Heath
5. The Wet Ground
6. The Broken Hill
7. The Autumn Wood: finishing pass only
