# Guard Post Concepts — reference captures, prompts and build brief

> Read when generating or judging a dock guard post artwork (G1–G6), or before building the post.
> Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the canteen, whose
> build quality this place shares: `CANTEEN_CONCEPTS.md`. Spec: `spec-area-1-guard-post-yard`.

The dock guard post stands in the palisade corner by the compound gate, on the Company's north bank
(`Area1_Blockout/GuardPost`, around (−33, 50)). The Dock Guard stands in front of it by day. Before this pack it
was a graybox: a house on stilts astride the bank, a closed cage, a solid tally shed, loose yard shapes, and the
compound gate's lean-to holding the Dock Guard's bedroll and chest. This pack fixes its look before the build: six
captures with temporary massing shapes, one image-to-image prompt per capture, and the facts the build must keep.

---

## The place

- **Who built it.** The Company, for its own men. It is better built than the workers' huts (squared posts, tight
  boards, a real roof) and plainer than the warehouse. Four guards live here and nobody inspects it: worn, a bit
  slack, never new.
- **The fence.** A chest-high wooden fence along the delivery road marks the guards' ground. One gateway, never
  shut, with the Company's banner pole as one of its posts, an alarm bell and a lantern.
- **The whole fenced ground is off limits** to the player at all hours (owner: the Company).
- **The sentry shelter.** A plank box set in the fence beside the gateway, open to the road, with a bench: where the
  guard on duty stands out of the rain.
- **The guardhouse.** One room, 6.5 × 3.8 m, its back to the palisade bank and its door to the yard: two double
  bunks, a small rubble hearth, a table and stools, the Dock Guard's pallet and his chest in the far corner.
- **The store.** An open-fronted lean-to on the house's north-east gable, seen over the fence from the road: what
  the guards have seized (crates, sacks, a cask) and their spears on a rack.
- **The cage.** A timber lockup, two metres square, against the west bank. Empty and shut.
- **The yard.** A fire pit with a spit and a pot, two log seats, a trestle table with benches. In the corner behind
  the house: the privy, the woodpile, a chopping block and a drying line.
- **At night** the yard fire burns, the gateway lantern is lit and the hearth shows through the door: the post is
  empty while the Dock Guard walks the docks.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The fence**: sharpened palisade offcuts lashed to two rails, a pole-and-wattle fence like the canteen's alley,
   or plain rails; how tall it reads next to a man.
2. **House walls and roof**: horizontal boards between squared posts under split shingles (as the canteen and the
   warehouse), or plainer.
3. **The gateway**: two posts and a lintel as captured, or posts alone; where the bell and the lantern hang.
4. **The sentry shelter**: a plank box with a bench as captured, or a lighter lean-to roof on posts.
5. **The store**: open-fronted as captured, or closed with a door.
6. **The cage**: all timber bars, or timber with iron straps.
7. **How much yard dressing** before it stops reading as a working post.
8. **Night**: three warm lights (yard fire, lantern, hearth through the door) or fewer.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Docks/Guard Post/Refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `Refs` folder under the name given (`Artworks/Starting area/Camp/Docks/Guard Post/`).
4. Generate **G1 first** and judge it before the others: it sets the look the rest must match. If the tool takes a
   second reference image, add the accepted G1 (or `Canteen/K1 from the square`) to every later view and append this
   sentence to the template's second line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
5. **G4 is an interior** and **G6 is the night view**: each replaces the template's fifth line, as given under the
   view.
6. Fill the verdict log at the end.

In every capture the tall log palisade, the earth banks, the trees, the iron-bound chest and the straw pallet are
real. The large flat dark-brown slabs and blocks at the compound gate are its graybox posts and open leaf: this pack
does not redesign them. Every smooth single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat mid-brown walls | Plank walls: the guardhouse, the store's back and end, the sentry shelter, the privy |
| Flat grey-brown slabs | Roofs: guardhouse, store lean-to, sentry shelter, privy |
| Grey boxes and the grey disc | Rubble hearth and chimney; the ring of stones of the fire pit |
| Light orange-brown boxes, slabs and poles | Carpentry: the fence and its posts, gateway posts and lintel, the banner pole, cage bars, bunks, tables, benches, stools, door leaf, shutter, doorstep, spit, spear rack, drying post and line, the plank floor |
| Light orange-brown lying cylinders | Log seats |
| Pale yellow cylinders | Barrels: the rain barrel by the door, the cask in the store |
| Off-white flattened balls | Sacks |
| Off-white slabs and sheets | Straw mattresses on the bunks; shirts on the drying line |
| Dark brown boxes | Crates; the long one against the bank is a stack of split firewood, the short cylinder a chopping block |
| Tall dark-red sheet | The Company's banner on its pole |
| Small yellow box | Lantern on the gateway post |
| Black box, black balls | The alarm bell at the gateway; iron pots on the spit and the hearth |

The Dock Guard is hidden in the captures (in edit mode he stands in a T-pose).

---

## Template (same for all six views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for G4 and G6).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the steep earth banks at their foot, the iron-bound chest and the straw pallet are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Any other flat dark-brown slab or block not described below is a heavy plain timber gate post or gate leaf of the same camp. Do not add, move or remove buildings, and add no object where the input shows none.
{VIEW}
The place is the guard post of a trading company's labour camp, in a corner of its log palisade. The flat mid-brown walls are plank buildings: squared posts of pitch-stained dark oak with the frame showing, tight horizontal weathered planks between them, vertical boards in the gables, a low sill on a single course of rough grey rubble. The flat grey-brown slabs are roofs: split wooden shingles on the guardhouse, grey and weathered, with a few paler shingles where it was mended; rough overlapping boards on the lean-to, the sentry shelter and the privy. The grey boxes are a hearth and chimney of rough local rubble bound with clay, blackened with soot at the top; the grey disc is a ring of fire-blackened stones round a bed of ash. The light orange-brown slabs along the road are a chest-high fence of weathered timber: short sharpened stakes lashed with rope to two pole rails between heavier posts, uneven, a few stakes replaced. The other light orange-brown boxes and poles are plain camp carpentry in weathered wood: gateway posts and a lintel, a tall flag pole, a cage of thick squared timber bars with a plank roof, bunk beds, trestle tables with benches, stools, a plank door and a shutter on blackened iron strap hinges, a spear rack, a drying line on a post. The lying cylinders are log seats with the bark on. The pale yellow cylinders are old oak barrels with rusted iron hoops. The off-white flattened balls are full sacks of rough undyed linen, stained and patched; the off-white slabs are straw mattresses in sackcloth and worn linen shirts hung to dry. The dark brown boxes are plain plank crates; the long one against the bank is a stack of split firewood, the short cylinder a chopping block with an axe scar. The tall dark-red sheet is a plain faded dark-red banner of coarse wool hanging from the pole's arm. The small yellow box is an iron lantern on a bracket; the black box is a small dull bronze bell on an iron arm; the black balls are soot-black iron pots. Bare trodden earth with worn paths, puddles and wood chips.
Overcast sky, cold diffuse daylight, damp air, wet mud. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no half-timbered infill, no glass windows, no upper storey, no towers, no signboard, no painted sign, no heraldry on the banner, no fresh or new-looking timber, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no prisoners, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### G1 — From the delivery road (the look-setting view)

Input: `Refs/G1 from the delivery road ref.png`. Save as `G1 from the delivery road.png`.

```
View at eye level from the delivery road, looking south at the guard post. Across the picture runs the chest-high stake fence. In the middle is its gateway, two posts and a lintel: the left post is the tall flag pole with the faded dark-red banner hanging at the top of the picture and an iron lantern on a bracket, the right post carries a small bell on an iron arm. Right of the gateway, set in the fence, is the sentry shelter: a narrow plank box open toward the viewer with a board roof and a bench inside. Behind the fence on the left stands the guardhouse, long side to the viewer under its shingled roof, with the rubble chimney at its left end, a small window with a propped plank shutter, and the plank door standing open at the right, a rain barrel beside it; through the door, the corner of an iron-bound chest. On the guardhouse's left end is the low board roof of an open lean-to store on posts. Behind the fence at the far right, the plank roof of a timber cage. The tall log palisade closes the whole background on its earth bank. The large dark-brown slab at the right edge is the open leaf of the camp's cart gate.
```

### G2 — The yard through the gateway

Input: `Refs/G2 yard through the gateway ref.png`. Save as `G2 yard through the gateway.png`.

```
View at eye level from just outside the gateway, looking south into the yard between its two posts and under its lintel. On the left post an iron lantern on a bracket; from the right post a small bell hangs on an iron arm. At the left edge, the stake fence; at the right, close to the viewer, the open front of the sentry shelter with its bench. Through the gateway, on the left, the guardhouse's long plank wall under the eave of its shingled roof, with a small window under a propped shutter, a rain barrel, and the plank door standing open onto a plank doorstep; the iron-bound chest shows inside the door. Straight ahead, at the far end of the yard, a drying line with a shirt on it, a chopping block and a stack of firewood against the earth bank. On the right behind the gateway post, the edge of a trestle table. The log palisade rises behind everything.
```

### G3 — Fire, mess and cage

Input: `Refs/G3 fire mess and cage ref.png`. Save as `G3 fire mess and cage.png`.

```
View from inside the yard, looking south-west toward the corner where the two palisades meet above their earth bank. In the foreground a trestle table of thick split planks with a bench on each side. Behind it on the right, the fire pit: a ring of blackened stones, a spit on two forked posts with an iron pot hanging from it, cold, and two log seats beside it. In the middle stands the cage: thick squared timber bars set close, a plank roof, shut and empty, on bare earth. Left of the cage, a stack of split firewood and a chopping block, and a drying line with a linen shirt on a post. At the left edge, the open plank door of the guardhouse and its doorstep, and above it the corner of its shingled eave. The log palisade and its two pole rails run across the background.
```

### G4 — Guardhouse interior

Input: `Refs/G4 guardhouse interior ref.png`. Save as `G4 guardhouse interior.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Interior, dim: cold grey daylight falls in through the open doorway and the small window, the corners stay in shadow. Unlit hearth. Muted earthy palette: dark wood browns, soot blacks, stone grays; no saturated colors, no glow.
```

View paragraph:

```
Interior of the guardhouse, one narrow room, seen from its back corner. Plank walls on squared posts, an open roof of pole rafters and the underside of the shingles, a floor of wide worn planks. Along the right wall stand two double bunk beds of rough squared timber, end to end, each with two straw mattresses in sackcloth and a folded grey wool blanket. At the far end, the grey block is the rubble chimney breast of a small hearth, with a soot-black iron pot. In the middle of the room a plain plank table and two stump stools, with a clay jug and wooden mugs. On the left wall, the doorway stands open onto the yard, which stays as it is; further along it a peg rail with two cloaks and a small window with its shutter propped open. In the lower left corner, the lid of an iron-bound chest, which stays.
```

### G5 — Overview

Input: `Refs/G5 overview ref.png`. Save as `G5 overview.png`.

```
High view from the north over the corner of the camp where two log palisades meet. In the corner, on a flat floor of trodden earth below steep earth banks, lies the guard post, closed toward the viewer by the chest-high stake fence. In the fence, right of the middle, the gateway with its tall flag pole and faded dark-red banner, and beside it the board roof of the small sentry shelter. Behind the fence on the left, the guardhouse seen from above: a shingled gable roof with the rubble chimney near its left end, the plank door open at its right end, a rain barrel at the wall. On its left end the lower board roof of the lean-to store, with sacks, a cask, crates and a spear rack under it. Right of the guardhouse, the cage with its plank roof; in front of it a trestle table with benches, and the fire pit with its spit, pot and two log seats. In the far corner behind the guardhouse, the small board roof of the privy, a drying line with a shirt, a chopping block and a stack of firewood. The dark-brown slabs at the right are the cart gate's posts and open leaf. Beyond the palisade at the top left, the huts and flags of the workers' camp stay as they are.
```

### G6 — Night, from the road

Input: `Refs/G6 night from the road ref.png`. Save as `G6 night from the road.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Three small warm lights only: the iron lantern on the gateway's flag pole, a low fire in the yard's fire pit seen through the gateway, and the hearth fire inside the guardhouse showing through its window and open door. Their orange light falls a few metres on the fence, the posts and the mud, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lanterns, ` from the last line. View paragraph:

```
View at night from the delivery road, looking south-west at the guard post. The stake fence runs across the picture, dark, lit only near the gateway. In the middle the gateway: the tall flag pole with the lit lantern on its bracket, the lintel, and the second post with the small bell. Right of it the sentry shelter, open toward the viewer, empty, its bench in shadow. Through the gateway, the glow of the yard fire on a trestle table and a bench. On the left behind the fence, the guardhouse as a dark shape under its shingled roof and chimney, a little hearth light in its window; further left the low roof of the lean-to store in shadow. Behind, the black line of the log palisade against the night sky; at the right, the dark slab of the cart gate's open leaf and pale birch trunks in the moonlight.
```

---

## Build brief (facts the build keeps)

Measured on the site on 2026-11-29 and on the massing used for the captures (world coordinates, x east, z north).
The guardhouse's own frame is turned −45°: its long axis runs south-west to north-east, its front faces north-west.

| What | Value |
|------|-------|
| The pad | Flat at y 2.5. Limits: the compound fence's bank on the west (x −39 for z 48..53, x −37 at z 46), the palisade bank's foot on the south-east (flat while x − z ≤ −78, from (−33, 45) to (−29, 49), then (−27, 50), (−26, 52), (−25, 53)), open to the north as far as z 59 for x ≤ −30 |
| Fence | On z 54.5: east part x −33.3..−24.5, west part x −38.2..−36.7 (the compound gate's open south leaf lies on z 54.4 from x −38.2 to its post at −41); 1.3 m high, posts 1.45 m |
| Gateway | x −34.9..−33.3 (1.6 m clear), lintel underside 2.35 m; east post is the banner pole (6 m) with the lantern at 1.85 m; west post carries the bell |
| Sentry shelter | x −36.7..−35.1, z 53.6..54.9, open to the north, roof 2.2–2.4 m, a bench inside |
| Guardhouse | 6.5 × 3.8 m, centre (−31.25, 49.75), yaw −45°; corners (−32.2, 46.1), (−27.6, 50.7), (−30.3, 53.4), (−34.9, 48.8); floor 0.15 m above the ground, walls 2.4 m, ridge about y 6.15 (pitch 30°), eaves 0.35 m |
| Door | Front (north-west) wall, 1.0 × 2.1 m, 1.0–2.0 m from the south-west corner; world about (−33.65, 50.0); leaf standing open |
| Window | Front wall, 0.8 × 0.6 m, sill 1.2 m, 3.85–4.65 m from the south-west corner; top-hung shutter |
| Inside | Two double bunks end to end along the back wall; hearth 0.9 × 1.3 m on the north-east end wall with the chimney through the front slope; table 1.2 × 0.7 m and two stools; `DockGuardBed` along the south-west end wall, head to the back, `DockGuardChest` at its foot beside the door |
| Store lean-to | On the north-east gable, 2.8 m long, 1.9 m deep from the back wall line, open to the north-west, roof 2.5 → 2.1 m; its outer back corner at (−25.6, 52.7), its front corner at (−26.9, 54.0) |
| Cage | 2 × 2 × 2 m, centre (−37.6, 49.3), closed |
| Fire and mess | Fire pit centre (−37.7, 52.0), 1.2 m across; log seats at (−38.6, 52.6) and (−37.6, 50.95); table 0.7 × 1.7 m at (−36.0, 51.7) with a bench each side |
| Back corner | Privy 1.2 × 1.2 m at (−34.8, 44.8); woodpile 2 m long at (−36.9, 47.0); chopping block (−35.8, 47.4); drying post (−36.6, 45.6) with a line to the house's south-west gable |
| Rain barrel | Against the front wall, 3.35 m from the south-west corner |

Constraints:

- **The ground is already flat** (hand-flattened to y 2.5; the terrain asset holds it, the sculpt capture does not
  yet: capture before the build). No cut is needed. The house's back wall stands 0.2–0.4 m inside the flat ground.
- **The walk from the gateway to the door** (x −34.9..−33.3 from z 54.5 to z 50) stays clear: the table stands west
  of x −35.2.
- **The strip between the guardhouse's north corner and the fence is about 1 m wide**: the store is reached along
  it. Agents need not path there.
- **The delivery road** and the compound gate's 5 m opening (z 54.5..59.5) stay clear: nothing is built north of
  z 54.9 except the banner's arm.
- **No way over the palisade**: the bank top behind the house is y 5.5 and the palisade stands 4 m above it. Keep
  the ridge under y 6.5.
- **Restricted volume** `RestrictedAreas/RA_GuardPost`: the pad south of the fence (z ≤ 54.5), yard and house,
  owner `Faction_Company`, all hours. It must not reach north of the fence. `RA_Docks/RA Guard post` (the 21–06
  child box) is removed.
- **Things that move with the build**: `SmugglersTunnel/DockGuardBed` (−36.8, 53.9) and `DockGuardChest`
  (−35.7, 54.1) → the guardhouse; `NpcRoutineSpots/DockGuard_GuardPost` (−34.4, 53.5) → the sentry shelter's mouth,
  about (−35.9, 55.2), facing north. `NpcPatrolRoutes/DockGuard/WP_Docks_GuardPost_Gate` (−36.4, 57.2) stays.
- **Removed by the build**: the graybox house, `Lockup`, `TallyShed`, the yard shapes and bell post of
  `Area1_Blockout/GuardPost`; the lean-to `CompoundGate/GuardPost`; the boards of `Walkways/walkway-guard-post`
  (re-laid from the door to the gateway, or dropped). The 25 `GuardPost/*` rows of `hand-edits.json` then match
  nothing: untick them in the Hand Edits window.
- Doorways at least 2.1 m high and 1 m wide, steps under 0.3 m (`STARTING_TOWN.md` → Camp centre).

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (what to carry into the build, what to ignore) |
|------|------|-------|-------------------------------------------------------|
| G1 from the delivery road | 2026-11-29 (user) | yes | **Carry:** the whole look: fence of sharpened stakes roped to two pole rails between heavier posts; low house of dark horizontal planks between posts on a rubble sill, grey shingles, rubble chimney; top-hung shutter; banner pole with the lantern on an iron bracket; sentry box of vertical boards with a bench; open-fronted store. **Ignore:** the fire ring, logs and wood chips on the road, the sacks and the cloth outside the fence (invented), firewood under the store |
| G2 yard through the gateway | 2026-11-29 (user) | yes | **Carry:** gateway of two heavy squared posts and a lintel, caged iron lantern on a bracket, bronze bell on an iron arm with a pull rope, plank door on iron strap hinges, plank doorstep, barrel by the door, moss on the shingles, stakes set close. **Ignore:** the masonry at the top left corner |
| G3 fire mess and cage | 2026-11-29 (user) | yes | **Carry:** cage of close squared timber bars between a top and a bottom frame under a plank roof, all wood; trestle table of thick planks with benches on log feet; ring of stones, spit on forked posts with an iron pot; bark log seats; chopping block with an axe, firewood, a shirt on the line. **Ignore:** the second firewood heap at the door |
| G4 guardhouse interior | 2026-11-29 (user) | yes, walls closed | **Carry:** open rafters and shingle underside, rubble hearth with a timber mantel, wide plank floor, peg rail with cloaks, small shuttered window, plank table with stump stools, jug and mugs, sacks and kegs by the wall. **Ignore:** the open right-hand wall with its stake fence (user: full walls, closed inside), the missing bunks (they are built), the pale plastered pier beside the hearth, the second building seen through the door |
| G5 overview | 2026-11-29 (user) | yes | **Carry:** the layout as planned: fence, gateway and banner, house with the store on its end, cage, table, fire, privy and line in the corner. **Ignore:** barrels and crates outside the fence, the missing sentry shelter, a second gate leaf in the fence |
| G6 night from the road | 2026-11-29 (user) | yes | **Carry:** three warm lights (lantern on the pole, yard fire through the gateway, hearth in the window), light dying within a few metres. **Ignore:** the goods outside the fence, the rail fence on the left (differs from G1: stakes everywhere), sacks by the gate leaf |

Generated by the user with their own tool.

**Decided by the user on 2026-11-29:** "overall the feel is good with some minor discrepancies. The guardhouse
interior has an open air wall, this needs to be ignored (full walls, closed inside)."

On the build proposed from the images the user answered "agreed, drop the walkway. proceed" (2026-11-29):

1. **Fence**: sharpened stakes roped to two pole rails between heavier posts, set close, about 1.3 m (G1, G2).
2. **House**: horizontal planks between squared posts on a rubble sill, shingles, rubble chimney; four closed walls.
3. **Gateway**: two heavy squared posts and a lintel; caged lantern on the banner-pole post, bronze bell on the other.
4. **Sentry shelter**: the box of vertical boards with a bench.
5. **Store**: open-fronted lean-to.
6. **Cage**: all timber, close squared bars between a top and a bottom frame under a plank roof.
7. **Dressing**: as G3, inside the fence only.
8. **Night**: three warm lights (lantern, yard fire, hearth).
9. **Interior**: the two double bunks are built (G4 lost them); hearth with a timber mantel, peg rail, table and stump stools.
10. **`walkway-guard-post`** is dropped from the layout.
