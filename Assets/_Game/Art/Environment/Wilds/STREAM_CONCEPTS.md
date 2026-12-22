# Stream Concepts — reference captures, prompts and build brief

> Read when generating or judging a wilds stream artwork (S1–S5), or before building the stream, its ford and its
> footbridge. Art rules these prompts follow: `Art/ART_DIRECTION.md`; the stream's tools and data:
> `Editor/World/CLAUDE.md` → Wilds → Stream; site facts: `Scenes/STARTING_TOWN.md` → Quarry road wilds.
> Spec: `spec-area-1-wilds-stream`.

The cave stream runs from the spider cave's mouth (120, −112) down the scarp's foot to the lake at (100, 10), about
130 m. Before this pack it was a blockout: twelve opaque water boxes on a flat 5 m bed, four rocks at the falls, four
box stepping stones and a box footbridge. A 30 m test reach built in engine on 2026-12-10 fixed how the water looks
and moves (captures: `Artworks/Starting area/Stream/test/`; accepted by the user). This pack fixes the rest: rocks,
banks, the cascade, the ford and the bridge.

---

## The place

- **Nobody's work.** A cold spring stream out of the cave: clean gravel, grey mossy boulders, ferns on the banks.
  Ankle deep in the runs, knee deep in two pools, never deeper.
- **The cascade.** Under the scarp the bed drops 6.8 m over 15 m, between (115, −93) and (108, −82): white water over
  rock steps, boulders on the scarp side, a dry path up the west bank. It is what the walker sees from the ford.
- **The ford.** The quarry road crosses at (95, −24). Carts cut the banks down; the water spreads wide and thin over
  gravel. Four flat stepping stones a metre north of the wheel line.
- **The footbridge.** At (95.5, −17.5), thrown across by quarry workers who wanted dry feet: planks on two log
  bearers, a post at each end, low over the water. Poor work, between a hut and a fence in quality.
- **The ends.** At the mouth, boulders round the dark opening (the cave pack's V5 settled those). At the lake, the
  bed widens and the stream runs out into still water.
- **No light.** Nothing burns here: at night the stream is dark.

## What the artworks should settle

1. **Rocks:** how many and how big along an ordinary reach, how mossy, how they sit in the banks.
2. **The bed:** gravel bars and stones against open water (how much of the bed shows dry).
3. **Banks:** bare wet earth, grass to the edge, or ferns; how high the plants stand.
4. **The cascade:** rock steps or a chute; how white; how the boulders frame it; how the dry path reads.
5. **The ford:** how the cart crossing reads (ruts into the water, gravel, a cut bank), the stepping stones.
6. **The footbridge:** planks, bearers, posts; a handrail or none; how worn.
7. **Driftwood and litter:** a fallen log, branches caught on rocks, or none.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Stream/refs/<name> ref.png`,
   3840 × 2160, 16:9). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Stream/`).
4. Generate **S1 first** and judge it before the others: it sets the look. If the tool takes a second reference
   image, add the accepted S1 to every later view and append this sentence to the template's second line:
   `The second image is a material and construction reference only: copy its rocks, water, banks and plants, never its camera or layout.`
   If S1 holds an object the model made up, regenerate it before using it as a reference.
5. **S5 is a plan view:** it replaces the template's fifth line, as given under the view.
6. Fill the verdict log at the end.

In every capture the terrain, the trees, the far hills and the rock scarp are real. Every smooth single-coloured
shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat blue | The stream's water: clear, shallow, running |
| Flat white strip | White water of the cascade |
| Dark grey rounded shapes | Natural boulders and rocks, on the banks and standing in the water |
| Pale grey small rounded shapes | Loose stones and cobbles of the bed, breaking the surface |
| Pale yellow flat ovals | Gravel bars, just out of the water |
| Bright green balls | Bank plants: ferns and low leafy plants |
| Grey flat boxes in the water | Stepping stones of the ford |
| Dark brown boards and posts | The plank footbridge |

The pale band across the grass in S4 and S5 is the quarry road (real paint). Placeholders were cleared off it.

---

## Template (same for all views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for S5). The footbridge, the stepping stones
and the cart road are named only in the views that show them (meshy-mcp.md → *Image to image*: every object a prompt
names gets painted).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every shape exactly as they are. The terrain's shape, the trees, the rock face and the far hills are finished: keep them where they are and repaint their surfaces. Every smooth single-coloured shape is a placeholder: replace each one with what is described below, keeping its position, its size and its direction. Add no object where the input image shows none. Do not add, move or remove rocks, trees, paths or buildings. The stream stays open water along its whole length.
{VIEW}
The place is a cold stream in wild hill country. The flat blue is shallow clear running water, ankle deep, over a bed of grey and brown gravel and cobbles that show through it; darker and green-brown where it is knee deep; small ripples running downstream, a thin line of pale foam where it meets a stone. The dark grey rounded shapes are natural boulders of grey-brown rock, rounded by water, dark and wet at the waterline, moss on their tops and north sides. The pale grey small shapes are loose water-worn stones of the same rock, wet. The pale yellow flat ovals are low bars of gravel and coarse sand, damp. The bright green balls are ferns and low leafy plants, dull green, knee high. The banks are bare wet earth and exposed roots at the water's edge, then rough meadow grass, dull olive green with dry straw-coloured tufts.
Overcast sky, cold diffuse daylight, damp air, no direct sun. Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow.
No waterfall higher than the input shows, no deep water, no lake where the input shows a stream, no bright turquoise or blue water, no mist, no light rays, no flowers, no lush green, no snow, no cobbled or paved ground, no walls, no buildings, no fences, no bridges, no boats, no fish, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### S1 — Mid reach, looking upstream (the look-setting view)

Input: `refs/S1 mid reach upstream ref.png`. Save as `S1 mid reach upstream.png`.

```
View from the middle of the stream at eye level, looking upstream between two grassy banks about two metres high. The foreground is the knee-deep pool: darker water, a few stones just breaking its surface. One large boulder sits low in the right bank at the water's edge, a smaller one on the left further up. Beyond the pool the stream narrows and turns left, shallow over stones. In the distance, at the foot of the dark rock scarp on the left, the white strip is a cascade of white water coming down over rock steps. Ferns stand along the tops of both banks. Bare trees on the right bank and on the hill behind.
```

### S2 — From the ford to the falls

Input: `refs/S2 from the ford to the falls ref.png`. Save as `S2 from the ford to the falls.png`.

```
View from the stream at the cart ford, at eye level, looking upstream. In the foreground the water is wide and very shallow over gravel, with many small stones breaking the surface and one low gravel bar on the right; a second gravel bar at the bottom left edge. One dark boulder stands in the water on the left. The stream runs away between low grassy banks, narrowing, to the white cascade in the middle distance at the foot of the wooded rock scarp. On the skyline at the upper left, the tall bare rock crag stays exactly as it is. Ferns along both banks.
```

### S3 — The falls from below

Input: `refs/S3 the falls from below ref.png`. Save as `S3 the falls from below.png`.

```
View from the pool at the foot of the cascade, at eye level, looking up it. The white strip is white water running fast down a rough ramp of rock steps and ledges, about seven metres high over fifteen metres of length, never a sheer drop; the dark shapes inside it are wet rocks standing out of the white water. Large mossy boulders stand on both sides at its foot and along its edges. On the left rises the steep rock scarp with two real rocks in it, which stay. The right bank is a grassy slope with a faint trodden path going up beside the water. Ferns among the boulders. The bottom of the frame is the pool's darker water.
```

Delete `no waterfall higher than the input shows, ` from the last line for this view.

### S4 — Ford and footbridge

Input: `refs/S4 ford and footbridge ref.png`. Save as `S4 ford and footbridge.png`.

```
View from the cart road on the west bank, looking north-east across the stream. The pale bare-earth band in the foreground and on the far bank is the cart road: packed earth with two wet wheel ruts running down into the water and out the other side, the banks cut low by wheels, gravel at the water's edge. The water at the crossing is wide and ankle deep over gravel. The four grey flat boxes in a row in the water are flat-topped stepping stones, just out of the water. Behind them, the dark brown boards are a makeshift footbridge: three rough split planks side by side on two bark-covered log bearers, low over the water, one short post at each end, weathered grey-brown wood, no handrail. Upstream of the bridge, on the left, boulders, small stones and a gravel bar in the shallow water. On the far bank, the standing stone among the trees and the grassy mound on the right stay exactly as they are.
```

Delete `no bridges, ` from the last line for this view.

### S5 — Over the ford

Input: `refs/S5 over the ford ref.png`. Save as `S5 over the ford.png`.

Replace the template's **fifth line** with:

```
A plan view from straight above: even, soft, cold overcast light with short soft shadows. Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow.
```

and delete `no bridges, ` from the last line. View paragraph:

```
Plan view straight down; north is up. The stream runs from the bottom of the frame to the top. The pale band crossing the frame from the upper left to the lower right is the cart road of packed earth: where it meets the water, two wheel ruts run in and out and the banks are cut low, with gravel at the edges; the stream is open shallow water right across the road. Just above the road, the four small grey squares in a curved row are flat stepping stones. Above them, the long dark brown bar across the stream is the plank footbridge, three planks wide, with a small post at each end. Above the bridge: one gravel bar in the left half of the stream, two boulders at the left bank, small stones. Below the road: small stones and one boulder near the right bank. Ferns on the bank tops, only where the green balls are. The grass on both sides stays rough meadow.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north), heights in world y. Stream line and bed heights: `layout.json` `wild-stream`,
`wilds.json` `stream` (unchanged by this pass, except the new `relief` block).

| Piece | Where | Size / levels |
|-------|-------|---------------|
| Water ribbon | The whole line, 0.5 m inside the mouth to the lake | Surface = bed + depth; edges stop 0.35 m inside the bank, at most 4.5 m from the centre; fades out over 3 m at y −2 |
| Bed relief | Inside the bed's 5 m, except the cascade and 3.6 m either side of the road's line | Channel 0.12 m deeper winding ±0.9 m with a 22 m wavelength; bars up to 0.27 m at 1.5 m on the inside of each bend; nothing past 2.5 m; no deepening where the water is 0.4 m or more |
| Cascade | Along 20–33 m from the mouth, (115, −93) → (108, −82) | Bed 7.1 → 0.3; white water where the surface drops over 0.3 m per metre |
| Ford | Road crossing at (95, −24) | Open water 0.2 m deep, no stepping stones (user, 2026-12-10) |
| Footbridge | (94.5, −16.3), yaw 0 | Trestle walk bank to bank, deck 0.75 m over the water, 1.2 m wide, a ramp on the west bank (user, 2026-12-10) |
| Pools | Points 4 (108, −82) and 7 (97, −50) | Water 0.55 and 0.6 m |

Constraints:

- **The walk.** The bed is the way to the cave: a 1.5 m lane with no collider in it, nothing over 0.3 m; rocks with
  colliders stand outside it. Proven with the edit-mode walk harness, lake → mouth → lake.
- **The road.** No rock, stone with a collider, bar or plant within 3.6 m of the road's line at the ford.
- **Sightlines.** S13: the white water must read from the ford (64 m). S11: nothing tall at the ford.
- **Ownership.** `Wilds/Stream` is a Sites root; everything is built by `Area1Wilds` as pieces under
  `Stream/Pieces`: `Water`, `Bed`, `MouthApron`, `Falls`, `Reach_1..6`, `Ford`, `Footbridge`, `LakeMouth`.
- **Budget.** 50,000 triangles. The test reach cost 43,000 for 30 m with the pack's mossy rocks at full detail
  (900–2,000 each): the build uses fewer large rocks, their lower detail levels, and the 150–300 triangle small stones.
- **Assets tried in the test reach.** Kept: Medieval_Docks `SM_Small_Rock_A/B/D/E` (mossy, render in URP),
  `SM_bigRockA/B_a1`, `SM_smallStoneA–E_a1`, `SM_Plant_01`, `SM_EagleFern_S_01`. Left out: `SM_Fern_01` (reads
  orange). `SM_Plant_03` reads yellow: to judge against the artworks. Never `SM_Rock_0x_1` (140,000–280,000 triangles).
- **Water material** (accepted on the test reach): `M_Stream_Water` on `Game/StreamWater`, clarity 1.5 m, depth
  range 0.9 m, minimum tint 0.22, ripple strength 0.16, flow 0.9 m/s. White water: *As built*, 2026-12-22.
- **Ground.** Outside every zone of `camp-ground.json`: no camp grass, clutter or decals. The terrain tool already
  paints the bed Stony and the banks WetMud.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| S1 | 2026-12-10 | Yes | **Carry:** the bed of rounded grey-brown cobbles and pebbles seen through clear water, the pebble bar on the inside of the bend, bare earth banks under grass, one big mossy boulder sunk in the bank, ferns in a band on the bank tops, thin foam at stones. **Ignore:** the green balls and grey dots left at the cascade (placeholders not repainted), the pale flat stones in the pool. |
| S2 | 2026-12-10 | No | The stones and bars stayed pale yellow placeholders. Nothing new over S1. |
| S3 | 2026-12-10 | Yes | **Carry:** the cascade as four or five low rock steps with white water between dark wet rocks, boulders of 0.6-1.5 m along both edges, the largest at the foot, a gravel fan in the pool, the trodden path up the east slope. **Differs from** the plan: the white strip is narrower than the massing and split by rocks. |
| S4 | 2026-12-10 | Partly | **Carry:** the cart road's two wet ruts into the water, pebble beach on both sides of the crossing, plank deck on log bearers with a post pair at each end. **Ignore:** the stepping stones and the bridge ending on a rock in mid-stream (both rejected by the user), the pond on the left. |
| S5 | 2026-12-10 | Partly | **Carry:** pebble margins widening at the ford, ruts across, boulders set back from the road, ferns only on the bank tops. **Ignore:** the yellow bar left unpainted, the stepping stones, the moss patches in mid-stream. |

Said by the user on 2026-12-10: the rocky bed is the look to get, a better texture than the terrain's; the ford's
stepping stones go (the crossing stays shallow water carts can pass); the footbridge must cross the whole stream and
not end on a rock.

**Decided by the user on 2026-12-10:** (1) the bed is a draped mesh strip with Poly Haven *Ganges River Pebbles*
(CC0), not a terrain layer; (2) the stepping stones are removed, the ford stays 0.2 m of open water; (3) the
footbridge becomes a 14 m trestle bridge across the whole stream (deck about 0.6 m over the water, trestles in the
stream), and the walk up the bed leaves the water at the ford and passes round the bridge's west end.

## As built (2026-12-10)

Captures by day: `Art/Artworks/Starting area/Stream/built/`. Rules and pieces: `Editor/World/CLAUDE.md` → Stream pieces.

- **Water:** one flow ribbon (1,548 triangles, 2,124 since the cascade rework), clear over the shallows, darker in the pool (tint capped so stones
  still show), white on the cascade and seen from the ford.
- **Bed:** a draped pebble strip (3,048 triangles) on Poly Haven *Ganges River Pebbles*, darker where wet, fading into
  the banks. The terrain's own paint is unchanged under it.
- **Relief:** a channel 0.12 m deeper winding 0.9 m either side of the line every 22 m, a 0.27 m gravel bar inside
  each bend; none at the ford, the cascade or the ends.
- **Ford:** open water 0.2 m deep, no stepping stones; two boulders set back from the road.
- **Footbridge:** trestle walk, deck 12.8 m plus a 2.6 m ramp on the low west bank, top 0.75 m over the water (the
  brief said about 0.6), three trestles in the stream, end posts, camp wood. The user had it moved off the cart road
  after the first build: the point is now (94.5, −16.3).
- **Rocks and plants:** dock-pack and village-pack rocks in eleven groups; eagle ferns only (the mountain pack's
  plants are straw coloured). 48,958 triangles in all at full detail.
- **Differs from the artworks:** no ruts or gravel on the
  road's approaches (S4, S5); ferns are a sparse line, not a band (S1); no trodden path up the east slope (S3).

**Cascade reworked (2026-12-22, `spec-stream-cascade-look`):** the user found it too white (an even white sheet with its
own light). It now follows S3: five or six ledges with threads of falling water, dark wet gaps between them, churned
feet and foam drifting about 7 m into the pool, all lit by the scene (dark at night). The ledges are the water's only: the
rock under it is still an even ramp. The captures in `built/` are from before.
