# Wolf Meadow Concepts — reference captures, prompts and build brief

> Read when generating or judging a wolf meadow artwork (M1–M6), or before building the meadow, the den, the drag
> trail or the first patch of designed forest round them. Art rules these prompts follow: `Art/ART_DIRECTION.md`; the
> wilds' tools and data: `Editor/World/CLAUDE.md` → Wilds; site facts: `Scenes/STARTING_TOWN.md` → Quarry road wilds;
> the wolves: `spec-wolf-pair-meadow`. Spec: `spec-area-1-wolf-meadow`.

The wood between the Company farm and the spider cave, south of the quarry road. Before this pack it was a blockout:
four boxes (a body, a pack, bones, one rock) at (75, −125) on a 24° slope, 23 trees within 20 m and so no meadow, and a
forest of three models of one beech spread evenly over one grass paint, with nothing growing under it.

---

## The place

- **A pale hole in a dark wood.** The only open ground between the farm and the hill: a bowl about 28 m wide, level,
  full of dead straw-coloured grass up to the waist. Everything round it is darker than it is.
- **The old beech.** One huge bare beech stands alone at the bowl's east edge, wider than any other tree. It is what
  the player remembers and steers by.
- **The den.** Above the bowl, on a natural shelf in the hill's face, a slab of rock juts out under a big fir. The
  earth under it has fallen away: a low black hole behind a curtain of torn roots. The shelf in front is trodden bare,
  with old bones. Two wolves sleep there and see the whole bowl.
- **The calf.** The wolves broke through the barley field's fence and dragged off one of the farm's calves. The drag
  mark still runs from the broken hurdle through the grass, with tufts of pale hair caught along it.
- **The farmhand.** One of the field gang was sent after the calf and followed the same mark. The pack lies where they
  dropped it, halfway across the bowl. The body lies further on, face down, pointing home.
- **The hilltop.** Over the hill from the cave side a second way comes in, above and behind the den. A small cairn
  stands on the bare rock top; just below it the firs open and the den's roof, the bowl and the farm all show at once.
- **The wood changes with the ground.** By the farm: stumps and thin young beech, cut over for firewood. In the
  middle: old beech in clumps, saplings, fallen logs, brown leaf earth, beds of fern. On the hill: close dark firs,
  boulders, bare rock. In the wet hollows: dead leaning trees, mud, rank fern.

## What the artworks should settle

1. **The bowl's grass**: how pale and how tall, and how sharp its edge is against the wood's floor.
2. **The light**: whether the bowl reads as the brightest thing in the frame under an overcast sky, without sun.
3. **The den's mouth**: how much is rock, how much roots, how much bare earth; how low the hole is.
4. **The kill site**: how much old bone, how flattened the earth, and whether it stays grim without gore.
5. **The drag mark**: a flattened line in the grass, bare wet earth, or both.
6. **The forest floor**: the mix of leaf earth, moss, fern beds and grass between the trunks.
7. **Firs and beech together**: how dark the firs are, and how the two kinds meet at the hill's foot.
8. **The hill's ground**: how much bare rock and moss under the firs.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Wolf meadow/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition, 16:9.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Wolf meadow/`).
   Tripo Studio downloads a WebP named `image.png`: convert it to a real PNG, Unity can't import it as it is.
4. Generate **M1 first** and judge it before the others: it sets the look the rest must match. Then add the accepted
   M1 as a second reference image to every later view and append this sentence to the template's second line:
   `The second image is a material and vegetation reference only: copy its grass, trees, ground, rock and light, never its camera or layout.`
   The reference used is `refs/M1 style reference.png`: M1 with the den's roots recoloured brown, so the orange doesn't spread.
   If a view comes back as the bare capture (M3 did), replace `Repaint the first input image.` with: `The first input image is a rough game-engine capture with stand-in colours. Paint it again from edge to edge as a finished, realistic concept painting with the look, light and materials of the second image: no surface keeps its colour or texture from the capture, and no orange and no mustard yellow is left anywhere.`
5. An object the model invents in M1 comes back in every later view: regenerate M1 rather than carry it.
6. Fill the verdict log at the end.

Tool agreed with the user (2026-12-22): Tripo Studio's image page, in Chrome. Give the credit cost and get a yes
before generating.

**Placeholder colours** (everything else in the captures is a real model or real ground):

| Shape in the capture | Stands for |
|----------------------|------------|
| Orange sticks hanging and fanning at the den | Torn tree roots |
| Black box under the slab | The den's dark hole |
| Dark grey capsules with a ball | A sleeping wolf |
| Dark red capsule | The dead calf |
| Off-white short sticks | Old bones |
| Off-white balls on the ground | Tufts of pale calf hair |
| Blue capsules | The dead farmhand |
| Bright yellow box | The farmhand's pack |
| Bright green balls | Healing plants, low broad leaves |
| Orange beams on the grass | The broken wattle hurdle |
| Dark brown slabs, waist high | The farm's wattle fence |
| Mustard-yellow long boxes | Rows of ripe barley |
| Light grey stacked boxes | A small cairn of flat stones |

---

## Template (same for all views)

Keep every line **verbatim**; only `{VIEW}` changes, and the lines a view says to replace. The wolves, the calf, the
body and the farm are named only in the views that show them (meshy-mcp.md → *Image to image*: every object a prompt
names gets painted).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every shape exactly as they are. The terrain's shape, the trees, the rocks and the far hills are finished: keep them where they are and repaint their surfaces. Every smooth single-coloured shape is a placeholder: replace each one with what is described below, keeping its position, its size and its direction. Add no object where the input image shows none. Do not add, move or remove trees, rocks, paths or buildings.
{VIEW}
The place is an old wild wood in a cold mountain valley, late in the year. The pale grass is dead meadow grass, dry and straw-coloured, waist high, thick, bent by wind and rain, with a little dull olive green at its foot. The smooth grey trunks are old beech trees, almost bare, a few last leaves in dull yellow-brown. The trees with needles are tall firs, very dark dull green, never blue, with rough brown bark, bare dead branches low on the trunk. The forest floor between the trunks is dark brown earth under a mat of wet fallen leaves, with twigs, patches of dull moss and thin rough grass; ferns grow in beds, dull green turning brown. Rock is grey-brown and cracked, damp, with moss on its upper faces. The far slopes are the same wood, dark and close, fading in the damp air.
Overcast sky, cold diffuse daylight, damp air, no direct sun. The wood is dark, the open grass is the lightest part of the image. Muted earthy palette: straw, earth browns, stone grays, dark dull greens; no saturated colors, no glow.
No bright green, no lush meadow, no flowers, no mushrooms, no mist, no light rays, no snow, no water, no path of laid stones, no walls, no new buildings, no standing stones, no carved stones, no runes, no totems, no skulls on poles, no fire, no smoke, no blood, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### M1 — The bowl at eye level (the look-setting view)

Input: `refs/M1 bowl at eye level ref.png`. Save as `M1 bowl at eye level.png`. Generate first.

```
Eye-level view from the edge of the wood, looking south-east across a clearing. The whole middle of the image is a level bowl of pale dead grass, waist high, its near edge breaking into single tufts over dark earth. Behind it, left of the middle, a low hill rises; in its face, small, a slab of grey rock juts out over a low black hole, and the orange sticks are torn roots hanging over that hole. Right of it, at the far edge of the grass, stands one huge old beech, bare, wide and dark against the slope, the biggest tree in the view. Close dark trees stand behind it and all along the far edge, firs on the hill and bare beech on the right. A clump of fern on the left in the foreground. The small blue shape far off in the grass is a heap of dark cloth, hardly noticed.
```

### M2 — The den

Input: `refs/M2 the den ref.png`. Save as `M2 the den.png`.

In the template's last line replace `no animals, ` with `no other animals, `. View paragraph:

```
View from the edge of a small shelf in a hillside, looking up slightly at a wolf den. One thick slab of cracked grey rock juts out of the slope, held by a leaning boulder at each side. Under it is a low black hole, dark inside, hardly a metre high at its lip. The orange sticks are torn tree roots, brown, crooked, of uneven thickness, with earth clinging to them: some hang down in front of the hole like a broken curtain, others grip the top edge of the slab. A tall fir stands on top of the slab. The shelf in front is bare trodden earth, dark brown and flat, with pressed-down dead leaves. The two dark grey shapes are two grey wolves, thin and big-boned, rough-coated, lying curled asleep, one at the left edge and one right at the hole. The dark red shape is a dead brown calf lying on its side against the left boulder, partly eaten, dry, no blood. The off-white sticks are a few old bones, stained brown by earth; the off-white ball in the foreground is a small tuft of pale cattle hair.
```

### M3 — The trail from the farm

Input: `refs/M3 the trail from the farm ref.png`. Save as `M3 the trail from the farm.png`.

```
Eye-level view out through a gap in a farm fence, looking east from a barley field toward a wood. The dark brown slabs on the left and right are a low fence of woven hazel sticks between stakes, weathered grey; between them the fence is broken: the orange beams are its stakes and hurdle, snapped, trodden flat on the ground, one stake still leaning on each side. The mustard-yellow shapes at the bottom edge are the ends of rows of ripe barley. From the gap a drag mark leads away: a line of flattened grass and scraped wet dark earth, half a metre wide, straight over rough short pasture and into the pale waist-high dead grass of a clearing, where it cuts a dark narrow lane. The off-white balls are small tufts of pale cattle hair caught along the mark. Beyond the clearing the mark climbs to a hillside, where a slab of rock juts out over a low black hole with torn roots hanging over it. One huge bare beech stands right of it. Close dark wood behind.
```

### M4 — Inside the forest

Input: `refs/M4 inside the forest ref.png`. Save as `M4 inside the forest.png`.

```
Eye-level view inside an old beech wood, looking south-west down a shallow hollow. Big smooth grey trunks stand in loose groups with thin saplings between them; one old trunk stands close on the right with thick roots spreading over the ground, another, thinner, in the middle. The left foreground is dark brown earth under wet fallen leaves; behind it, a wide bed of waist-high ferns, dull green and brown. Two fallen logs lie half rotten among them, bark coming off, moss on top. The ground rises to a bank on the right. Far off, low between the trunks, a thin strip of pale straw-coloured grass shows an open clearing, the lightest thing in the image. At the far left edge a small part of a rock ledge with torn brown roots shows between the trees.
```

### M5 — From the hilltop

Input: `refs/M5 from the hilltop ref.png`. Save as `M5 from the hilltop.png`.

```
View from the top of a steep wooded hill, looking down west. In the foreground, a hump of bare cracked rock with moss, falling away steeply. Below it, right of the middle, the back of a great slab of grey rock juts out of the slope with one tall fir growing on it; the orange sticks at its left end are torn roots gripping its front edge. Dark firs frame the view on the left and right. Through the gap between them, far below, a clearing of pale dead grass, and at its near edge one huge bare beech. Beyond the clearing lie the fields of a farm: the mustard-yellow stripes are rows of ripe barley and wheat, dull yellow-brown, inside low fences of woven sticks. Bare wood and dull pasture behind.
```

### M6 — From above

Input: `refs/M6 from above ref.png`. Save as `M6 from above.png`.

Replace the template's **fifth line** with:

```
A plan view from straight above: even, soft, cold overcast light with short soft shadows. The open grass is the lightest part of the wood. Muted earthy palette: straw, earth browns, stone grays, dark dull greens; no saturated colors, no glow.
```

View paragraph:

```
Plan view straight down; north is up. On the left, two fenced fields: the mustard-yellow stripes are rows of ripe grain, dull yellow-brown, the dark thin lines round them low fences of woven sticks, broken at one place in the lower field's right side. Right of the fields, in the middle, a round clearing of pale straw-coloured dead grass. A narrow dark drag mark runs from the break in the fence through the clearing to the right, to a small patch of bare trodden earth in front of a grey rock slab under dark firs. The wood round the clearing is bare grey beech in loose clumps, with openings of brown leaf earth and rough grass between them. To the right and lower right the ground rises into a hill covered with close dark firs, with bare mossy rock at its top and one tiny heap of pale stones on it. At the upper right, a steep rock face with pale scree at its foot.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north), heights in world y. The captures were taken on a copy of the terrain dressed in
memory to these numbers; nothing of it was saved.

| Piece | Where | Size / levels |
|-------|-------|---------------|
| Bowl | Centre (63, −126), radius 14 m | Level, y 0.6–0.8 in the west, rising to 2 at x 72; no tree inside 14.5 m |
| Straw grass | The bowl, thinning over its last 3 m | Clumps 0.65–1.1 m high; none within 1 m of the drag mark |
| Old beech | (73, −134), y ≈ 2 | `SM_EuropeanBeech_XL_02` at 1.05: about 24 m high, 18 m wide |
| Shelf | (80..88, −124..−130), y 4–5 | Natural; bare earth 5.5 m round (83.5, −129); no tree within 6.5 m |
| Den | Mouth at (85, −131.5), facing west | Floor at y 5.0: cut 0.8 m at the mouth, more behind; hole 3.4 m wide, about 1.6 m high; slab top y ≈ 8.7; about 7 × 7 m with its boulders |
| Wolves | (81.8, −126.6) and (83.4, −130.6) | Moved from (72, −127) and (78, −122) |
| Calf, bones | Calf built at (83.25, −128.35): (84.6, −127.8), first planned, is inside the left boulder; bone groups 2.2 to 4.7 m from it | No loot |
| Fence break | (43, −126) in the barley field's east fence | One 3 m panel (`Farm` … `Wattle_010` of that field) |
| Drag mark | (42, −126), (50, −125), (57, −127.5), (66, −130.5), (74, −129.5), (81, −128.5), (86, −131) | About 1 m wide; steepest between x 68 and 78, about 16° |
| Pack / body | (56.5, −126.3) / (66.5, −131.2) | The old body and pack keep their role, moved here |
| Healing plants | (59, −135.6), (61.5, −137), (64, −136), (57, −133.5) | `Harvestable_HealingPlant` |
| Hilltop | Cairn and find at (103, −138), y ≈ 17 | No tree within 4.5 m |
| View from the hill | (97.2, −140.6) toward (72, −130) | Firs kept 4.6 m off that line |

**The wood as captured** (x 45..115, z −160..−95, about 165 trees where 64 stand today, plus ferns, logs and boulders):

| Ground | Test used | What stands there |
|--------|-----------|-------------------|
| Hill | y over 5.2, or steeper than 19° south of z −115 | Silver fir, large, medium and small, groups of 3–6 within 6.5 m; a boulder by every second group |
| Farm edge | x under 53 | Stumps (3 in 7), else single small beech |
| Wet hollow | y under 0.95, two times in three | One dead beech leaning up to 13°, 12 ferns round it |
| Middle | The rest | One big beech, 2–4 smaller within 6.5 m, a bed of 14 ferns, a log every second group |

Constraints:

- **Verge and corridors.** The quarry road's bare verge, the sight corridors and the clearings of `wilds.json` stay
  tree-free (`Area1WildsRules.TreeFree`, used for the captures too).
- **Nothing outside the patch changes**, trees, heights and paint alike. The tree draw is seeded per cell: the patch
  needs its own draw, so the rest of the valley keeps its trees.
- **The fight.** At least 10 m of clear ground: the bowl has 28, the shelf about 8. The straw has no collider.
- **Walks.** Farm gap → bowl → shelf, and cave side → hilltop → shelf, without a jump, on the NavMesh.
- **Sightlines.** S10–S13 checked after the trees change (`area_views.py check`).
- **Ground.** Outside every zone of `camp-ground.json`. Paint with the eight layers there are: wet mud on the drag
  mark, trodden earth on the shelf, mud and trodden earth in patches (about 10 m across) under the wood, rock only
  over 30–42°.
- **Fir models to check before planting in numbers.** In the captures the silver fir's needles read blue-grey and its
  trunk shows black bands: its material was made for HDRP. It needs an own URP material copy (kit materials are never
  edited) or another fir.
- **The straw clump.** The captures use the camp's `GrassStraw` detail, taller. It is yellow-green at the foot and thin
  from above: the build replaces it with a fuller clump made in Blender.
- **Cost.** Firs are 11,000–12,000 triangles each at the first detail level: measure the frame in Play before and after,
  and raise ferns and grass step by step (agreed limit: 2 ms).

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| M1 | 2026-12-22 | Yes (user) | Nano Banana Pro, first try, 0 credits. **Carry:** thick wind-bent straw grass in overlapping clumps, breaking into single tufts over wet leaves, moss and twigs; dark dull green firs mixed among bare beech at the hill's foot; the old beech dark and alone against paler air, its wide root foot; the wood fading with distance; mossy bare rock on the hill. **Ignore:** the roots left in the placeholder's orange (they are dark brown), the smooth egg shape of the den's rock (M2 settles it), the thin sapling in front of its mouth, the oversized heap of cloth, the yellow and green specks at the grass's right edge. **Differs from the capture:** firs stand right of the beech, and most trees have lost their leaves. |
| M2 | 2026-12-22 | Yes | First try. Settles the den. **Carry:** one thick cracked slab on a boulder each side; a tall fir gripping its top, roots spilling over the lip; torn roots with clods of earth hanging before a low black hole; bare earth shelf edged with leaves, moss and straw tufts; both wolves curled up; few brown-white bones, no blood. **Ignore:** the big clods that nearly close the hole, the pale tuft standing up like a plant. **Differs:** straw grass climbs the slope on both sides of the shelf (good, keep). |
| M3 | 2026-12-22 | Yes | Second try (the first kept the capture's colours). **Carry:** hurdles trodden flat, a snapped stake leaning each side, the gap 3 m wide; the drag mark as churned wet mud with crushed grass in its middle, narrowing toward the den; the den's black mouth readable from the farm, beside the old beech. **Ignore:** the mark looking like a stone path on the slope, hair tufts as big as rags, two firs close to the fence (the farm edge has stumps and young beech). **Differs:** the marks start at the fence, not at the grass. |
| M4 | 2026-12-22 | Yes | First try. Settles the forest. **Carry:** the floor almost all wet brown leaves, moss in patches on the damp side, twigs; rotten mossy logs; fern beds half green, half brown; bare grey beech with a few yellow-brown leaves; single dark firs among the beech; the clearing glowing between the trunks. **Ignore:** the large rock face on the left, the bowl shown nearer than it is. |
| M5 | 2026-12-22 | Yes, mood only | First try. **Carry:** bare cracked rock underfoot, dark firs framing the drop, the straw bowl bright below, the slab's back with roots at its lip. **Ignore:** the layout (camera, slab, beech and fields all moved), the tidy striped fields, the green between fields. Positions come from the capture. |
| M6 | 2026-12-22 | Yes | First try. **Carry:** the bowl's ragged edge, cut in two by the dark drag mark; brown leaf floor under the beech against near-black firs on the hill; the cairn on moss and bare rock. **Ignore:** barn and hay left in the placeholder yellow, trees lying flat. |

## Answers to the eight questions (agreed by the user on 2026-12-22)

1. **Grass:** straw to dull gold, 0.7-1.1 m, in overlapping clumps bent one way. The edge breaks into single tufts over
   2-3 m; tufts also climb the slope on both sides of the den's shelf.
2. **Light:** the bowl reads as the brightest ground without sun (M1: mean grey 91 against 56 in the wood behind it).
3. **Den's mouth:** mostly rock, one slab; roots across its upper half only; hole about 1.6 m high, kept black.
4. **Kill site:** the calf, three or four small groups of old bones, trodden bare earth, no blood.
5. **Drag mark:** both: wet churned mud with crushed grass in the middle, about 1 m wide.
6. **Forest floor:** about 70 % leaves on dark earth, 15 % moss, the rest ferns, twigs and thin grass.
7. **Firs and beech:** firs very dark dull green, dense on the hill, single ones among the beech at its foot.
8. **Hill:** bare rock and moss at the top and on the steepest faces, leaves and needles between.

## Build plan (agreed by the user on 2026-12-22)

**Pipeline:** parts file assembled by the owning tool, like the lake shore: one Blender script writes the FBX and the
parts file, Sites places the pieces under `Wilds/WolfMeadow/Pieces` and fits them to the ground.

**Pieces that move as one:** `Den` (slab, boulders, roots, dark inside, its fir), `OldBeech`, `Calf`, `Bones_A..C`, `HairTufts`,
`Pack`, `Body`, `Plants`, `Cairn` with the find. The broken fence length stays the farm's.

**What the artworks ask for that the project lacks:**

| Need | Found | Plan |
|------|-------|------|
| Leaf floor | No leaf-litter ground in any pack; all eight terrain layers are taken | Trodden earth and mud paint, covered by flat leaf patches as terrain details, made from the loose brown leaves in the beech atlas (`T_EuropeanBeech_01_D`). No ninth layer |
| Bare late-autumn beech | Pack leaves are fresh green; bare models only as `Dead_M_01/02`, `Dead_XL_01` | Own copy of the atlas and material: most leaves removed, the rest yellow-brown |
| Dark green firs | Silver fir reads blue, black trunk bands (HDRP material) | Own URP material copy |
| Fuller straw | `GrassStraw` is thin | Blender clump |
| Calf | None in the packs | Tripo MCP, 40 credits; `build_meadow_calf.py` |
| Animal bones | Human ones only | Blender |

**Budget:** `SM_EuropeanBeech_XL_02` alone is 38,400 triangles at its first detail level; the other pieces share about 20,000.

**Known seam:** beech outside the patch stays green until the forest look is rolled out to the valley.

**Sightlines before the build:** S10-S13 clear (`area_views.py check`, 2026-12-22).

## As built (2026-12-22)

Accepted by the user on 2026-12-22. Captures: `Artworks/Starting area/Wolf meadow/built/` (M1-M6 and `V1`, the view from
(80, -98), and `H1`, from the hilltop, at 12:00; `N1`, `N2` at 23:00 with a torch), all read back from the Game view in Play. Tools and data:
`Editor/World/CLAUDE.md` → Wilds → Forest patch, Wolf meadow; site facts: `Scenes/STARTING_TOWN.md`.
16 pieces; 59,830 triangles at the first detail level (budget 60,000, `SM_EuropeanBeech_XL_02` alone 38,400).
145 trees (6 of them dead), stumps, logs (4) and boulders. Undergrowth clumps: 1,827 leaf, 675 moss, 2,006 straw,
1,054 fern.

Differences from the brief and the artworks:

- **The calf came later** (2026-12-22, `spec-area-1-wolf-meadow-calf`; accepted from `built/` C1-C5, the other captures
  predate it; it reads from the shelf's edge, not from 10 m by torch): 1.1 m, 2,900 triangles, from a Tripo HD v3.5 model
  of `refs/Calf reference.png`, its shape baked to a normal map, its coat brought to the trail hair's tone. It lies before
  the den's left boulder, out of its noon shadow and broadside to the trail, no collider, not in the bake. Its hair hangs along the mark (`Hair_0..5`) and four bone groups
  lie on the shelf. 170 triangles are left in the budget.
- **Healing plants and the find are scene objects**, not pieces: each needs its own save id. They stand in small bare gaps
  of the straw (`healing plant 1..4` in `clear`), or the grass hides them. The find is a whittled figure by the cairn.
- **A fourth sight lane**, (80, -98) → (73, -134), opened after the first build: trees hid the old beech from the road side.
- **Undergrowth is lit per vertex and casts no shadow** (straw, ferns). At first it cost 3-7 ms a frame; now 1.1-1.5 ms in
  three views (1080p, on against off). The ferns' foot is darkened to stand in for the shadow.
- **Leaf floor thinner than M4.** Flat leaf patches over trodden earth and mud; some slopes read as bare brown ground.
- **The drag mark is fainter than M3's churned black mud**, though it is wet right from the farm's side.
- **The den has an inside** (2026-12-22, `spec-wolf-den-interior`). The black sheet behind the mouth is gone: a passage the
  player crouches through (1.48 m high) leads to a chamber where one can stand, under the hill. Packed earth with wall stones, roots
  through the roof, a flattened straw nest, old bones. No blood. The farmhand's body moved here from the trail. Its materials
  (`M_Wilds_Den*`, shader `Game/DenEarth`) lose sky light and haze with the depth, so the mouth reads black and the inside needs
  a torch. Budget raised to 66,000 triangles.
- **The mouth grows out of the rocks** (2026-12-22, asked by the user: the first one was a flat earth wall with a clean arch cut in
  it, and a strip of light under the slab). One lumpy skin now runs from the boulders and the slab's underside down to the
  passage (`funnel_point`, `funnel_skin`): its outer edge is always inside a rock, the slab is the lintel, two flat stones of the
  slab's rock lean at its sides, roots lie on the earth. No edge between lit and dark earth: the material fades with the depth.
- **From the hilltop the fort is not seen.** Cave mouth, Tooth and ruins show (two lanes opened after the review), but
  the valley's own beeches, outside the patch, stand before the fort: open it with the valley's forest.
- **Den.** Its front is in shade at noon. Slab from the mountain pack, sculpted down in Blender (`den_slab.json`); roots
  hang across the upper half of the hole only.
- **Light.** The game's clear blue sky, not the artworks' overcast; no fog system was added. At 23:00 nothing shows
  without a torch, as everywhere in the valley.
- **Firs and beech** are prefab variants with own materials (`Wilds/Trees/Wood_*`); beech outside the patch is still
  green (known seam, next spec).
- **Fields and fence** stay graybox: the broken length is a flattened box between two leaning stakes.
