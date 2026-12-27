# Lake Shore Concepts — reference captures, prompts and build brief

> Read when generating or judging a lake shore artwork (B1–B7), or before building the stream's inlet, the night
> fishing cove, the stele row and the banks. Art rules these prompts follow: `Art/ART_DIRECTION.md`; the ancient
> stones: `Art/Environment/ANCIENT_CIVILIZATION.md` (direction open, these stones are placeholders); the wilds' tools
> and data: `Editor/World/CLAUDE.md` → Wilds; site facts: `Scenes/STARTING_TOWN.md` → Quarry road wilds; the stream
> this shore ends: `STREAM_CONCEPTS.md`. Spec: `spec-area-1-wilds-lake-shore`.

The shore of the lake between x 84 and 140, where the cave stream comes out, across the water from the gang house.
Before this pack it was a blockout: a flat plain at y 0.6, one even 34° ramp into the lake along a smooth arc, a box
monolith at (120, 8), nine boxes for the night fishing spot at (105, 12) standing on the ramp, and a stream that
stopped on a mud sill 2 m short of the lake (bed −1.9, lake −2).

---

## The place

- **Nobody's shore.** Wild ground outside the palisade, 80 m of water from the gang house. Rough meadow, a few bare
  trees, boulders, wet gravel.
- **The inlet.** The stream no longer stops at the bank: its last 12 m sink below the lake's level and widen from 5 to
  about 10 m, so still lake water stands in the mouth and the running water dies out into it. A fan of gravel on each
  side.
- **The night fishing cove.** Somebody fishes here after dark, where the cold stream draws the fish (Guard Zoller,
  21:00 to midnight, as a hobby: user, 2026-12-24; fishing is legal for now). A gravel shelf half a metre over the water under a 2 m earth
  bank. What they leave is
  poorer than a hut: a cold fire pit, a log to sit on, two rods propped on forked sticks, a wicker creel, a wicker
  fish trap in the mouth, a small punt pulled up under cut branches. No fire burns: the cove is dark at night.
- **The stele point.** East of the cove a rock headland stands 3.5 m over the plain's edge, with a steep face over
  the water and an easy grassy back. From its top the whole lake, the camp's lake side and the far ruins ridge show.
- **The drowned row.** At the point's foot, in the shallows, stands a monolith of the old world: one piece of cut
  stone, 2.4 m wide, 1.2 m thick, about 5.5 m out of the water, sunk and leaning. Four more stand in a line out
  into the lake, each lower, the last only a slab's corner above the surface. The line runs toward the ruins on the
  ridge across the water (127, 148). It reads as a marked way that went on before there was a lake. What it was for
  is not shown.
- **The banks.** No longer one arc: undercut earth with roots, two low gravel beaches, boulders, ferns on the bank
  tops, driftwood at the waterline, a low grassy rise west of the mouth.

## What the artworks should settle

1. **The stones:** how the cut stone reads beside natural rock (colour, edges, the inscription band), how much moss
   and waterline stain, how far each leans.
2. **The inlet:** how stream water becomes lake water (gravel showing through, where the ripples stop), the shape of
   the gravel fans.
3. **The cove:** how poor and how hidden (the bank's height, the punt under branches), how much kit.
4. **The headland:** bare rock, or rock under turf; how its face meets the water; boulders at its foot.
5. **Banks:** bare earth and roots, grass to the edge, or ferns; reeds at the waterline or none.
6. **Driftwood and litter:** fallen trunks, branches, fish bones and ash at the cove, or none.
7. **From afar:** whether the row reads from the gang house as a line of made things, not rocks.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Lake shore/refs/<name> ref.png`,
   1920 × 1080, 16:9). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Lake shore/`).
4. Generate **B1 first** and judge it before the others: it sets the look. If the tool takes a second reference
   image, add the accepted B1 to every later view and append this sentence to the template's second line:
   `The second image is a material and construction reference only: copy its stone, rock, water, banks and plants, never its camera or layout.`
   If B1 holds an object the model made up, regenerate it before using it as a reference.
5. **B5 is a plan view** and **B7 is a night view:** each replaces the template's fifth line, as given under the view.
6. Fill the verdict log at the end.

In every capture the terrain, the trees, the lake, the far hills, the stream's water and pebbles, and the camp across
the lake are real. Every smooth single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat orange slabs | The ancient standing stones: the stele and its row |
| Dark grey rounded shapes | Natural boulders, on the banks, at the headland's foot and in the shallows |
| Pale grey small rounded shapes | Loose water-worn stones |
| Pale yellow flat ovals | Gravel fans and beaches at the waterline |
| Bright green balls | Ferns and low leafy plants |
| Dark brown poles, log and long box | Timber: the fishing rods on forked sticks, the log seat, driftwood, the punt |
| Dark green flat blobs | Cut leafy branches laid over the punt |
| Off-white small shapes | Wickerwork: the creel on the shelf, the fish trap lying in the water |
| Black disc in a ring of small dark grey stones | The cold fire pit |

The grey patch with pale flecks where the stream meets the lake (B2, B5) is the end of the stream's own water.

---

## Template (same for all views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for B5 and B7). The fishing kit, the punt and
the standing stones are named only in the views that show them (meshy-mcp.md → *Image to image*: every object a
prompt names gets painted).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every shape exactly as they are. The terrain's shape, the trees, the lake, the far hills and the buildings across the water are finished: keep them where they are and repaint their surfaces. Every smooth single-coloured shape is a placeholder: replace each one with what is described below, keeping its position, its size and its direction. Add no object where the input image shows none. Do not add, move or remove rocks, trees, paths or buildings. The lake stays open water.
{VIEW}
The place is the wild shore of a cold mountain lake. The lake is dark, still, grey-green water, clear and pale over gravel in the first metre from the bank. The dark grey rounded shapes are natural boulders of grey-brown rock, rounded by water, dark and wet at the waterline, moss on their tops. The pale grey small shapes are loose water-worn stones of the same rock. The pale yellow flat ovals are low fans of grey and brown gravel and coarse sand, wet, just above the water. The bright green balls are ferns and low leafy plants, dull green, knee high. The banks are bare wet earth and exposed roots above the water, undercut in places, then rough meadow grass, dull olive green with dry straw-coloured tufts. Steep ground is bare grey-brown bedrock, cracked along its beds, with moss and thin turf on its ledges.
Overcast sky, cold diffuse daylight, damp air, no direct sun. Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow.
No bright turquoise or blue water, no waves, no sand beach, no reeds higher than the knee, no mist, no light rays, no flowers, no lush green, no snow, no cobbled or paved ground, no walls, no new buildings, no fences, no jetties, no statues, no carved figures, no runes, no letters, no fire, no smoke, no fish, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

The ancient stones, wherever a view shows them, are described with this sentence (kept verbatim in those views):

```
The flat orange slabs are ancient standing stones: each one a single tall slab of cut grey stone, cooler and more even in colour than the natural rock, with straight sharp edges and flat faces, twice as wide as it is thick, leaning and sunk as placed; a dark wet band and green algae at the waterline, moss only on its top edge, and one narrow band of worn shallow marks across the face at mid height.
```

---

## Views

### B1 — The cove, looking to the stele (the look-setting view)

Input: `refs/B1 cove to the stele ref.png`. Save as `B1 cove to the stele.png`.

```
View from the west end of a small gravel shelf at the lake's edge, at eye level, looking east along the shore. On the right, the shelf of wet gravel and bare earth lies under a steep earth bank; on it, in the lower right corner, the black disc ringed with small stones is a cold fire pit of ash and charcoal, no flame; behind it the dark brown box under dark green blobs is a small flat-bottomed plank punt pulled up against the bank and hidden under cut leafy branches, with a wicker creel in front of it. In the foreground two long thin poles are fishing rods of peeled hazel, each propped on a forked stick pushed into the gravel, their tips out over the water. Beyond the shelf rises a rock headland about three metres high with a grassy top, one boulder on its crest and boulders at its foot. The flat orange slabs are ancient standing stones: each one a single tall slab of cut grey stone, cooler and more even in colour than the natural rock, with straight sharp edges and flat faces, twice as wide as it is thick, leaning and sunk as placed; a dark wet band and green algae at the waterline, moss only on its top edge, and one narrow band of worn shallow marks across the face at mid height. The tallest stands in the shallows at the headland's foot; three more stand in a line out into the lake to the left, each lower than the last. Wooded hills across the water.
```

### B2 — The stream into the lake

Input: `refs/B2 stream into the lake ref.png`. Save as `B2 stream into the lake.png`.

```
View from a footbridge over a shallow stream, looking downstream to the lake. The stream in the foreground is finished: clear running water over grey and brown pebbles between two earth banks, with three real rocks; keep it exactly as it is. Ahead the banks open out and the stream runs into the lake with no bar and no step between them: the running water spreads, slows and becomes the lake's still water, pebbles showing through for a few metres. A low gravel fan lies at the foot of each bank where the mouth opens, with one boulder on the left and one on the right. Ferns along the bank tops. Far right, behind the trees, two orange slabs are ancient standing stones: tall slabs of cut grey stone, leaning, seen small. Across the lake, a grassy hill with a faint path and bare trees.
```

### B3 — Mouth and cove from the lake

Input: `refs/B3 mouth and cove from the lake ref.png`. Save as `B3 mouth and cove from the lake.png`.

```
View from a boat on the lake, low over the water, looking south at the shore. In the middle the stream comes out between two banks into an open inlet of still water; a real plank footbridge on trestles crosses the stream further back and stays as it is. Left of the inlet a low gravel shelf lies under an earth bank about two metres high: on it a log to sit on, two fishing rods propped on forked sticks, a small plank punt hidden under cut leafy branches, a wicker creel; in the water in front of the shelf lies a wicker fish trap, half sunk. Boulders stand on the bank tops and at the waterline, small stones along the gravel. Further left the bank rises into a rock headland with a boulder on its crest; a drift log lies in the water at its foot. On the right of the inlet the bank is lower, with two boulders and a narrow gravel beach. Ferns on the bank tops. At the far left edge, the orange shape is the foot of an ancient standing stone of cut grey stone. Far right, the log palisade and roofs across the water stay exactly as they are.
```

### B4 — From the gang house

Input: `refs/B4 from the gang house ref.png`. Save as `B4 from the gang house.png`.

```
View from high on a house at the lake's west end, looking east across the water over a worn shingle roof in the lower right, which stays exactly as it is. On the far shore a rock headland with a grassy top stands at the water's edge, with boulders round its foot. The flat orange slabs are ancient standing stones: each one a single tall slab of cut grey stone, cooler and more even in colour than the natural rock, with straight sharp edges and flat faces, twice as wide as it is thick, leaning and sunk as placed; a dark wet band and green algae at the waterline, moss only on its top edge. The tallest stands at the headland's foot; four more stand in a straight line out into the lake to the left, each lower, the last only a corner above the water. Right of the headland, small and far, a gravel shelf under a bank with a few sticks and a dark heap of branches on it. Bare woodland and a wooded slope behind the shore.
```

### B5 — From above

Input: `refs/B5 from above ref.png`. Save as `B5 from above.png`.

Replace the template's **fifth line** with:

```
A plan view from straight above: even, soft, cold overcast light with short soft shadows. Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow.
```

View paragraph:

```
Plan view straight down; north is up. The lake fills the top of the frame, the meadow and bare trees the bottom. In the lower left of the middle, the stream comes up from the bottom between two banks and opens into a small inlet of the lake; a gravel fan lies on each side of the inlet, only where the yellow ovals are. Just right of the inlet, a gravel shelf at the water's edge under a bank: on it one black fire pit ringed with stones, one log seat, one small punt under dark green branches, a wicker creel, and two thin fishing rods pointing out over the water; one wicker fish trap in the water at the shelf's left end. Right of the shelf, a rock headland: bare grey rock on its lake side, grass on top. The three flat orange shapes are ancient standing stones seen from above: narrow rectangular tops of cut grey stone, leaning, the first at the headland's foot and the two others in a straight line up into the lake, each showing less above the water. Boulders only where the dark grey shapes are, small stones only where the pale grey dots are, ferns only where the green dots are. One drift log on the gravel beach at the far left, one small one at the headland's foot. The grass stays rough meadow.
```

### B6 — The row from the point

Input: `refs/B6 the row from the point ref.png`. Save as `B6 the row from the point.png`.

```
View from the top of a rock headland, looking north across the lake. In the lower left and lower middle, two rounded boulders on the headland's edge. The flat orange slabs are ancient standing stones: each one a single tall slab of cut grey stone, cooler and more even in colour than the natural rock, with straight sharp edges and flat faces, twice as wide as it is thick, leaning and sunk as placed; a dark wet band and green algae at the waterline, moss only on its top edge, and one narrow band of worn shallow marks across the face at mid height. The nearest and tallest rises from the shallows just below the viewer, on the left; three more stand in a line straight out into the lake, each lower, the last a small corner above the water. The line points at the far shore: an earth bank, a grassy hill with a faint path, bare woodland, a dark wooded ridge above. At the far left, the timber buildings and the small pier across the water stay exactly as they are.
```

### B7 — The cove at night

Input: `refs/B7 cove at night ref.png`. Save as `B7 cove at night.png`.

Replace the template's **fifth line** with:

```
Night, overcast, faint cold moonlight from behind the viewer; the ground and the bank are very dark but their shapes stay readable against the paler water. No light on the shore. Far across the lake, three or four tiny warm points of firelight among the buildings, with short dim reflections on the water. Muted earthy palette: night blues, stone grays, earth browns; no saturated colors, no glow, no pure black.
```

and in the last line replace `no fire, no smoke, ` with `no fire on the near shore, `. View paragraph:

```
View from the back of a small gravel shelf at the lake's edge, at seated eye level, looking west across the water. In the foreground the black disc ringed with small stones is a cold fire pit of ash and charcoal, no flame, no ember; the dark green shape at the bottom edge is a heap of cut leafy branches. Left of the pit a log to sit on. On the right, at the water's edge, two fishing rods of peeled hazel are propped on forked sticks, their tips out over the water, with two wet stones beside them. In the shallow water in front lies a wicker fish trap, half sunk, beside a low gravel fan. On the left a steep dark earth bank with ferns and a boulder on its top. Beyond, the mouth of a stream, a low bank with a boulder and a drift log. Across the lake, the log palisade, the roofs and the pier of the camp stay exactly as they are, dark against the hills.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north), heights in world y. The lake's water stands at y −2. The captures were taken on
ground shaped in memory to these numbers; the terrain rule of phase 2 reproduces them from `wilds.json`.

| Piece | Where | Size / levels |
|-------|-------|---------------|
| Inlet | The stream's last 15 m, centre line from (97, −5) to (100.8, 14) | Bed from −1.0 at z −4 down to −2.6 at z 8 and beyond; half width 2.5 m at z −2 widening to 5 m at z 11; banks ease over 2.2 m |
| Fishing shelf | Centre (109.6, 11.4), 6.8 × 4.4 m | Level at y −1.5; cut bank on its south side rising to 0.6 over 1.1 m; eases into the lake over 2.2 m on the north; its west end slopes into the inlet |
| Headland | Top near (120.5, 10.2) | y 3.7 at the top; west half-length 5.2 m, east 6.5 m; back slope 8 m to the south; face 3.6 m to the north (3.7 → −1.6 between z 10 and z 14) |
| West rise | (88, 4), radius 7 m | +1.1 m |
| Gravel beaches | (89.5, 13.5) radius 4.5 m; (133, 18.5) radius 4 m | y about −1.55, falling 5 cm per metre toward the lake |
| Bank line | x 86..138, outside 12 m of the mouth and 13 m of the headland | The shoreline moved north or south by up to 3 m (two waves, 30 m and 12 m long) |
| Stele | (118.6, 16.2), in 0.9 m of water | 2.4 × 1.2 × 8.4 m, top at y 3.6, leaning (14°, 30°, 9°) |
| Row stones | (119.0, 23), (119.4, 30), (119.9, 37), (120.3, 44) | Same slab; tops at y 1.2, 0.1, −0.9, −1.65 (3.2, 2.1, 1.1 and 0.35 m over the water); each leans its own way |
| Fishing kit | On the shelf | Fire pit (109.2, 10.6); log seat (107.6, 10.0); rods at (108.2, 13.7) and (110.0, 13.8); creel (110.5, 10.5); punt 3.4 × 1.0 m at (112.2, 10.2) under branches; fish trap in the water at (105.2, 12.4) |
| Boulders | 14, radius 0.6–1.6 m | Headland foot (116.2, 14.6), (123.4, 14.8), (121.6, 17.2); crest (122.3, 10.6); (114.6, 9.2); mouth (94.0, 8.6), (105.6, 7.6), (93.0, 13.2), (104.9, 13.9), (100.4, 14.6); banks (86.6, 12.6), (131.0, 15.2), (136.2, 19.6), (126.6, 15.4) |
| Driftwood | (90.8, 15.4) 4.2 m; (115.2, 15.6) 2.6 m | At the waterline |

Constraints:

- **The walk.** The stream bed stays the way down from the ford: water under the knee as far as the inlet's start
  (z −2); the inlet itself is 0.6 m deep at its deepest (no swim: swimming starts at 1.3 m). The shelf is reached
  from the inlet's east side without a jump; the headland's top by its back slope. Proven with the edit-mode walk
  harness: ford → inlet → shelf → headland top and back.
- **Hidden from the fort (dropped 2026-12-10).** The pack asked that the shelf not show from the fort tower's eye
  (0.8, 26.6, −31). The build hides the fire pit and the punt only; the user kept it so, because fishing here being
  forbidden is not a design decision yet. See *As built*.
- **Seen from the camp.** The stele and at least two row stones read against the water from the gang house balcony
  (45, 6, 56): keep trees and tall boulders off that line.
- **The row's bearing.** From the stele toward the ruins arch (127, 148): 3.6° east of north.
- **No light.** Nothing burns on this shore.
- **Stones.** One piece each; `M_Cave_CutStone` with one band of `M_Cave_Inscription`; colliders on all five. They
  are placeholders for the open ancient direction.
- **Ownership.** Sites roots. Pieces under `Wilds/Stele/Pieces` (the stele and each row stone), `Wilds/FishingSpot/
  Pieces` (fire pit, seat, rods, creel, trap, punt), `Wilds/Shore/Pieces` (boulder groups, ferns, driftwood, gravel)
  and the stream's `LakeMouth`.
- **Budget.** 40,000 triangles (the stream's `LakeMouth` holds 5,711 today).
- **Ground.** Outside every zone of `camp-ground.json`: no camp grass, clutter or decals. Paint by the wilds rule:
  Stony on beaches, fans and the shelf; WetMud at the waterline and on cut banks; Rock on the headland's face; Grass
  above.
- **Trees.** None cut. Two stand just south of the headland (x 120..128, z 0..8): the rule keeps the headland's top
  tree-free and leaves them.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| B1 | 2026-12-10 | Yes (look-setting) | **Carry:** the stones (pale cool grey, sharp edges, flat faces, a moss cap on the top edge, a dark algae band at the waterline); the headland as a mossy rock dome with turf and dry tufts on top; the cut bank of bare earth and hanging roots; the shelf of gravel and trodden earth, pebbles showing through the first metres of water; the fire ring of eight dark stones round ash; the plank punt under leafy cover with the creel beside it; rods on forked sticks. **Ignore:** the timber houses on the far shore (invented: the capture shows woods), the horizontal crack across the stele (reads as two blocks: each stone is one piece), ferns in place of cut branches over the punt. |
| B2 | 2026-12-10 | Partly | **Carry:** undercut earth banks with exposed roots, ferns and dry tufts on the bank tops, a mossy boulder each side of the mouth, loose stones at the bank feet. **Ignore:** the gravel bar across the mouth and the lake painted paler and higher behind it (the prompt asked for no bar: the inlet has none), the repainted stream in the foreground (the built stream stays). **Differs from B1:** the two far stones are dark and rough like natural rock. The dark tower on the hill: check against the capture before taking it for the ruins. |
| B3 | 2026-12-10 | No | Placeholders left unpainted (yellow ovals, green balls, the orange slab, the white stones) and a boat's bow invented in the foreground. **Carry** only: the wicker fish trap lying half sunk on stones, the drift log, pebbles under clear shallow water. |
| B4 | 2026-12-10 | Yes | **Carry:** the row reads from the camp as five made things in a line, pale against the water, the headland as a mossy dome behind the tallest; the rooted earth bank along the far shore. **Ignore:** the houses on the hill at the top right (invented or enlarged), the yellow ovals and the green blob left unpainted on the shelf. |
| B5 | 2026-12-10 | Partly | **Carry:** boulders in a loose arc round the headland's foot, cracked rock ground on the headland, ferns and dry tufts scattered thin on the meadow, drift logs at the waterline, a narrow band of pebbles under the shallows all along the shore. **Ignore:** the inlet, lost (the stream's end painted as a grey patch with letter-like marks, the mouth as a plain beach), the punt moved to the water's edge, the missing gravel fans. |
| B6 | 2026-12-10 | Yes | **Carry:** moss caps, algae bands, one or two thin incised lines across each face at mid height and nothing else, boulders half in the water with pebbles between them. **Differs from B1:** the stones taper toward the top (B1: straight slabs). **Ignore:** the yellow oval left unpainted on the right. |
| B7 | | Not generated | The user's image tool hit its limit. The night view settles nothing the brief leaves open (no light on this shore): built without it. |

**Decided by the user on 2026-12-10:** straight slabs (B1), not the tapered stones of B6. B3 and B7 are not
regenerated: the build goes ahead without them. Pipeline: one Blender script (models + parts file), assembled by the
Sites tool on every run, as for the stream. Gravel is terrain paint (Stony) with loose stone meshes on it, not a
gravel mesh. The inlet is built from the brief (no bar, pebbles under still water), with B2's rooted banks.

---

## As built (2026-12-10)

Captures: `Artworks/Starting area/Lake shore/built/` (B1–B6 and a top-down by day; B7 and B1 at 23:00 in Play).
Pieces, data and tools: `Editor/World/CLAUDE.md` → Wilds → Lake shore; site facts: `Scenes/STARTING_TOWN.md`.
25 pieces; 31,412 triangles at the first detail level (983 modelled, the rest pack rocks and ferns), budget 40,000.

Differences from the brief and the artworks:

- **Inlet.** Starts at (98.4, 2), not z −2: the stream gained that point on its own line and a deeper bed at its last
  points (−1.4, −2.25, −2.6). Banks ease over 2.8 m (2.2 could not be climbed). No bar, no sill; deepest wade 0.6 m.
- **Headland.** Top at y 3.4 (brief 3.7). **Shelf.** Eases into the lake over 3.2 m (brief 2.2: the walker stalled
  on its ramp).
- **West rise.** A 2.9 m knoll at (91.5, 4), not +1.1 m at (88, 4): moved to stay inside the zone and raised to
  screen the cove from the fort tower. It hides the fire pit and the punt; the shelf's middle, its lake edge and
  anyone standing there still show from the tower's top at about 117 m. Kept as it is (user, 2026-12-10).
- **West beach** at (89.5, 11.3), on the real waterline (the brief's z 13.5 was under water).
- **Stones.** Straight slabs as decided, plain: no moss cap, no algae band (the cave's cut stone material with one
  inscription band only). From the gang house balcony the stele and row stones 2–4 show; stone 1 stands behind the
  stele from that exact eye.
- **Fishing kit** rearranged on the shelf (fire pit (108.6, 11.2), seat (107.3, 10.2), rods (108.2, 13.2) and
  (110, 13.3), creel (110.2, 11), punt (111.2, 9.95)); the fire ring is eight pack stones round a modelled ash bed;
  cut ferns lie over the punt (B1's ferns, not branches).
- **Boulders** moved off the walks: cove bank (110.6, 6.2), west bank (85.4, 9.2), headland foot (121.8, 15.6).
  Driftwood at (90.6, 12.5) and (115.4, 14.3). Pack rocks lean with the slope.
- **Gravel** is terrain paint (Stony at 0.6–0.85, wet earth above it) with loose pack stones, weaker than first
  painted: at full weight it read as sand. No rooted, undercut bank meshes (B2): banks are terrain.
- **Night.** No light within 40 m of the cove. B7 was built from the brief; its camera was chosen without an artwork.
- **Not built:** fish bones and litter, reeds, the artworks' pebbles under the shallows beyond the painted band.
