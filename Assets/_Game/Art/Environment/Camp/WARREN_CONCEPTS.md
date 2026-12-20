# Warren Concepts — reference captures, prompts and build brief

> Read when generating or judging a Warren artwork (N1–N7), or before building the Warren. Art rules these prompts
> follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder), in particular *Hut shell*, *One wood*,
> *Density*, *Scale* and *Weight*; the hut family it reuses: `EAST_COURT_CONCEPTS.md`; decks against a bank:
> `WRETCHES_SHELVES_CONCEPTS.md`; ground: `GROUND_CONCEPTS.md`. Spec: `spec-area-1-warren`. **Not built yet.**

The Warren is the plot behind the canteen in `Area1_Blockout/TentCamp` (x −50..−22, z 9..30): flat ground at y 0.55
between the canteen's back alley, the inner palisade (south), the west bank with the outer palisade on top of it, and
the lane from the arrival gate to the square (north). Before this pass it held 12 copies of the one board hut in
rows, 9 graybox hovels and 9 graybox tarp bays, a hand-placed copy of the latrine against the bank, and nothing to
do: no theme, no height, and a dead end in its south-west corner. This pack fixes the look of the quarter rebuilt
**upward**, before the build: seven captures with temporary massing shapes, one image-to-image prompt per capture,
and the facts the build must keep.

---

## The place

- **Who built it.** The first work gangs were given this corner when the camp was one fence and a cook fire. When
  the Company walled the ground in and the gangs kept coming, there was nowhere left to spread, so the corner grew
  the only way it could: up the bank and over itself. Each floor was added by whoever needed a roof, from whatever
  boards were going. Nothing is square, nothing matches, and all of it has stood for years. The workers call it the
  Warren. Build quality: the huts' wood, a step rougher than the east court, with more props, braces and patches.
- **The bank row** (west). A plank gallery on bark posts along the foot of the bank, 2.5 m over the ground. Three
  board huts stand on it with their backs to the bank; under it, three sleeping bays of straw and sacking for those
  who came last. A stair of split logs climbs to it from the court.
- **The loft house** (middle). The one two-storey building of the worker half: a board house 4.5 × 5.5 m whose
  upper room has no stair of its own. It is reached only by the two plank bridges, from the gallery and from the
  stilt hut. Men who do not want to be found by a foreman sleep up there.
- **The stilt hut** (east). A twin hut lifted on posts, with a landing along its side and a plank stair down to the
  south lane. Two beds on the ground under it.
- **The lookout** (north end of the gallery). A bare platform on four tall posts, one bench, a rail. From it a man
  sees who comes through the arrival gate before the gate guard has finished with them.
- **The court** (south). One fire ring with two log seats, a straw heap under the gallery's end (the quick way
  down), and against the inner palisade **the den**: an open shed with a still on a stone firebox, three casks, one
  trestle table and two benches. What is drunk here is not sold by the Company.
- **The sleeping shed** (south-east), as in the east court: a board roof on posts against the palisade, three beds
  on the ground. **A lean-to** with one bed fills the pocket by the kept huts.
- **The latrine corner** (south-west, behind the den's end wall): a trench and a plank bench behind a board screen.
- **Kept huts.** Eight of the single board huts stay where they stand: the row of three and the pair along the
  arrival lane, and the three by the canteen's alley. The Warren is what stands behind them.
- **At night** three lights: the court fire, the glow of the still's firebox, and one lantern on the west bridge.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **Huts on a deck**: does the bank row read as huts stacked by poor men, not as a fort's wall-walk? Bare bark
   posts, or posts with diagonal braces and props?
2. **The loft house**: one building of two floors, or two huts stacked? Upper floor flush with the lower, or
   jutting out on beam ends? Board roof with weight poles like the huts, or bark?
3. **The stilt hut**: open underneath with beds (as massed), or half boarded in?
4. **Bridges and rails**: pole rails lashed to posts (as massed), a rope, or one plank with no rail on the short
   east bridge?
5. **The lookout**: a bare platform with a bench (as massed), or with a scrap of roof?
6. **The den**: how open it is, how much the still shows from the court, and whether it reads as the workers' own
   place and not a second canteen.
7. **Night**: are the fire, the still's glow and the bridge lantern enough to carry the court (N4)?
8. **The latrine corner** (decided by the user on 2026-12-20: it stays in the Warren, in the south-west corner
   behind the den): how much screen it needs to sit beside the den (N3).
9. **Ground** (where it differs from the camp-wide answers of `GROUND_CONCEPTS.md`): how dark and wet the ground is
   under the gallery and the bridges, and how much grass the bank's foot keeps.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Warren/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Warren/`).
4. Generate **N1 first** and judge it before the others: it sets the look the rest must match. Then add the accepted
   N1 as a second reference image to every later view, change the second line's opening to
   `Repaint the first input image.`, and append these two sentences to that line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   `Add no object where the first image shows none.`
5. **N4 is the night view**: it replaces the template's fifth line and edits the last line, as given under the view.
6. Fill the verdict log at the end.

In every capture these are real and finished: the small board huts with pole-weighted board roofs, the tall log
palisades (one on top of the grass bank, one along the south side), the grass bank itself, the canteen's roofs, cart
and fence, the faded dark-red flags, the stone fort and its tower, the timber buildings of the camp in the distance.
Dark plain boxes and buildings without texture outside the plot (the tall blocks by the arrival gate, the sheds
beyond the south palisade) are graybox of other sites and stay as they are. Every smooth single-coloured shape inside
the plot is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls and gables | Board walls: the huts on the gallery, the loft house (two floors), the stilt hut, the end walls of the den and the sleeping shed, the latrine's screen, the boards closing a gap |
| Near-black upright panels in a wall | Open doorways (dark inside) |
| Grey-brown slabs | Roofs: two slopes on the huts and houses, one slope on the den and the shed |
| Light orange-brown slabs, poles, beams and boxes | Carpentry: the gallery's deck, the bridges, the landing and the lookout's platform (rough planks on beams), their posts, the pole rails, the sloping slabs (stairs: split logs on the west, planks on the east), the band round the loft house at floor height (beam ends), the den's posts, table and benches; the long cylinders lying by the fire are log seats |
| Dull grey-green slabs | Wool blankets on the beds |
| Flat pale straw-yellow slabs; the big pale yellow mound | Straw beds on the ground under the gallery, the stilt hut, the shed and the lean-to; the mound is a heap of loose straw |
| Pale yellow cylinders | Casks standing on end; the small one catches the still's drip |
| Dull orange ball on a grey block, with a thin orange rod | A small copper still: a dented copper pot on a firebox of stacked stones, a thin copper pipe leading down from it |
| Off-white flattened balls | Full sacks |
| Dark brown box | A small plank crate |
| Grey low disc | A ring of fire stones |
| Dull beige tilted slab on two poles | An old canvas tarp stretched as a lean-to |
| Small yellow box | A lantern (on the bridge's pole); on the grey block, the firebox's mouth |
| Black-brown low slab behind a screen | The latrine's trench |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth and last lines for N4).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure and object exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The small board huts with board roofs weighted with lashed poles, the tall walls of upright sharpened logs, the steep grass bank, the shingled cookhouse and its cart, the plain faded dark-red flags on their poles, the stone fort and its tower and the timber buildings in the distance are finished: keep them exactly as they are. Dark plain untextured boxes in the distance stay exactly as they are. Every other smooth single-coloured wall, slab, pole, box, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings.
{VIEW}
The place is the oldest corner of a trading company's labour camp, where the work gangs ran out of ground and built upward: huts on a plank gallery, a house of two floors, plank bridges between them, all knocked together over years from rough boards and whatever poles were going, crooked, propped and patched. The mid-brown walls are walls of weathered grey-brown boards nailed to a frame of dark posts, uneven, with gaps and patches, the gables boarded vertically; the near-black panels in them are open doorways, dark inside. The grey-brown slabs are roofs of rough boards laid down the slope with ragged ends, held down by lashed poles. The light orange-brown shapes are rough camp carpentry in weathered, split wood: decks and bridges of uneven planks on round beams, carried on posts with the bark half on, some braced with a diagonal pole; rails of thin poles lashed with rope; a stair of split logs, a stair of planks with nailed cleats; a trestle table and plank benches; log seats. The dull grey-green slabs are coarse wool blankets. The flat straw-yellow slabs are beds of trodden straw and sacking on the ground, the pale yellow mound a heap of loose straw. The pale yellow cylinders are old oak casks with rusted iron hoops. The dull orange ball on the grey block is a small dented copper still on a firebox of stacked soot-blackened stones, with a thin copper pipe. The off-white flattened balls are sacks of rough undyed linen, stained and patched. The dark brown box is a small plank crate. The grey disc is a ring of soot-blackened fire stones. The dull beige slab is an old patched canvas tarp, stained and frayed. The small yellow box is a small blackened iron lantern. Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone buildings, no brick, no plaster, no glass windows, no chimneys, no furniture beyond what is described, no rugs, no decorations, no signs, no banners except the plain faded dark-red flags, no fresh or new-looking timber, no sawn square beams, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lanterns, no lit candles, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### N1 — The court and the bank row (the look-setting view)

Input: `refs/N1 court and bank row ref.png`. Save as `N1 court and bank row.png`.

```
View at eye level from the middle of a small court, looking west at a steep grass bank with a tall log palisade on top of it, which both stay as they are. In the foreground, a ring of fire stones, cold, with two log seats lying beside it. On the left, the open front of a low shed with a single-slope board roof on bark posts: under it, a small copper still on a firebox of stacked stones, two linen sacks on the ground beside it, and the end of a trestle table with a plank bench. In the middle, a stair of split logs climbs from the left up to a plank gallery carried on bark posts along the foot of the bank; on the gallery stands a small board hut with a dark doorway and a rail of lashed poles in front of it. Under the gallery, in its shadow, beds of straw and sacking lie on the ground, and in front of it a heap of loose straw. On the right, close to the viewer, the corner of a board house of two floors, with a dark doorway at ground level and a row of beam ends at the height of its upper floor. The court is trampled earth, darkest round the fire and at the foot of the stair, muddy under the edge of the gallery, with coarse grass and nettles at the foot of the bank.
```

### N2 — From the arrival gate

Input: `refs/N2 from the arrival gate ref.png`. Save as `N2 from the arrival gate.png`.

```
View from the camp's arrival gate, looking south over the roofs of three small board huts in the foreground, which stay as they are. Behind them rise two taller buildings of rough boards with pole-weighted board roofs: on the left a long hut standing on posts, in the middle a house of two floors, a plank bridge with a pole rail between them and a small unlit iron lantern on a pole on the bridge to its right. On the right, along the foot of the grass bank, a plank gallery on bark posts carries a row of three small board huts with dark doorways; at its near end, a bare lookout platform of planks stands higher still on four tall bark posts, with a pole rail and a short plank stair. Under the gallery, a bed of straw on the ground. On the left in the distance, the stone fort and its tower stay exactly as they are and stand clear above every roof. The tall log palisades stay as they are.
```

### N3 — Overview

Input: `refs/N3 overview ref.png`. Save as `N3 overview.png`.

```
High view from the north-east over a crowded corner of the camp, closed by tall log palisades that stay as they are. The eight small board huts with wooden roofs in the foreground and on the left, the shingled cookhouse and its cart at the bottom left, the timber yard beyond the palisade at the top left and the dark plain boxes on the right stay as they are. In the middle, a board house of two floors with a pole-weighted board roof; in front of it, a long board hut raised on posts with a plank landing along its side and beds of straw on the ground under it; a short plank bridge joins the two, and a second plank bridge, with a lantern on a pole, joins the house to a plank gallery behind it. The gallery runs along the foot of the grass bank on bark posts and carries a row of three small board huts; at its right end, a bare lookout platform on four tall posts with a pole rail. Behind the house, against the far palisade, two open sheds with single-slope board roofs on posts: under the left one, three beds of straw on the ground. At the bottom, beside the huts, an old canvas tarp stretched on two poles over one bed of straw. The ground between the buildings is trampled earth with worn darker lines along the lanes; grass survives at the foot of the bank, along the palisades and behind the huts.
```

### N4 — The court at night

Input: `refs/N4 court at night ref.png`. Save as `N4 court at night.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Three small warm lights only: the low fire in the ring of stones in the court, the iron lantern on its pole on the plank bridge, and a dull red glow from under the roof of the open shed on the right, where a firebox burns low. Their orange light falls a few metres on the ground, the log seats, the planks and the nearest walls, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lanterns, no lit candles, ` from the last line. View paragraph:

```
View at night from the head of a stair on a plank gallery, looking east and down into a small court. In the foreground, the uneven planks of the gallery and its rail of lashed poles. On the left, a plank bridge with pole rails leads from the gallery to the dark doorway of the upper floor of a board house of two floors; a lit iron lantern hangs from a leaning pole on the bridge. Below, in the court, a low fire burns in a ring of stones with two log seats beside it. On the right, the single-slope board roofs of two open sheds on bark posts, against a tall log palisade that stays as it is; a dull red glow comes from under the nearer roof. Beyond the house, a second plank bridge and a plank stair, and the small board huts and the camp's roofs in the distance stay as they are. The stone walls on the hill at the top right stay as they are, against the night sky.
```

### N5 — The den

Input: `refs/N5 den ref.png`. Save as `N5 den.png`.

```
View at eye level into an open shed built against a tall log palisade, which stays as it is and forms its back wall. A low single-slope roof of rough boards is carried on bark posts along the open front. Under it, on the left, three old oak casks standing on end; in the middle, a trestle table of rough planks with a plank bench on each side; right of the table, a small dented copper still on a firebox of stacked soot-blackened stones, cold, with a thin copper pipe running down to a small cask, and two stained linen sacks lying beside it. On the right, the shed's end wall of rough boards, and beyond it a stair of split logs climbing to the right against the grass bank. In the foreground, a log seat lying on the ground. The floor under the roof is dry packed earth with scattered straw and a dark wet stain under the casks; in front of the shed the ground is trampled earth with boot prints.
```

### N6 — On the gallery

Input: `refs/N6 gallery ref.png`. Save as `N6 gallery.png`.

```
View at eye level along a plank gallery, looking north. On the left, close to the viewer, the board walls of three small huts standing in a row on the gallery, each with a dark open doorway, their board roofs overhanging; above them, the tall log palisade stays as it is. The gallery's deck is uneven rough planks, worn pale down the middle. Along its right edge, a rail of thin poles lashed to posts; in the foreground on the right, a plank bridge with pole rails leads off to the dark doorway in the upper floor of a board house, and a small unlit iron lantern hangs from a pole on the bridge. At the far end of the gallery, a short plank stair climbs to a higher platform. Below on the right, the small board huts with pole-weighted roofs stay as they are. The mountains, the palisade and the two tall dark plain boxes in the distance stay exactly as they are.
```

### N7 — The view from the lookout

Input: `refs/N7 lookout view ref.png`. Save as `N7 lookout view.png`.

This capture holds almost no placeholder: it shows what the lookout sees. Only the rail and the platform's corner in
the foreground are repainted.

```
View from a high lookout platform, looking north-east over the camp. In the foreground, the corner of the platform of rough planks and its rail of thin poles lashed to a bark post. Just below, the board roofs of three small huts weighted with lashed poles stay as they are. Beyond them, everything stays exactly as it is: the bare trampled lane coming in from the left, the plank shelves and hovels built up the grass bank on the left, the board huts, the faded dark-red flags, the timber hall and the roofs of the camp, the log palisade and the mountains. The large dark plain block at the top left stays exactly as it is.
```

---

## Build brief (facts the build keeps)

Measured on the site and on the massing used for the captures (world coordinates, x east, z north). The ground is
flat at y 0.55 over the plot (0.0–0.4 at the canteen alley, x −18); the west bank rises to y ≈ 6 within about 2 m of
its foot. The upper level's deck is at y 3.05 (2.5 m over the ground, 2.3 m clear under the beams).

**The bank row's frame.** Origin O = (−49.0, 14.5), `u` along (0.295, 0.956) (yaw 17.1°), `v` outward
(0.956, −0.295), toward the court. World = O + u·(0.295, 0.956) + v·(0.956, −0.295).

| What | Value |
|------|-------|
| Gallery | Deck u 2.0..12.9, v 0..4.2 (corners (−48.4, 16.4), (−45.2, 26.8), (−41.2, 25.6), (−44.4, 15.2)), top y 3.05. Posts at u 2.1, 5.35, 8.5, 11.6, 12.8 on v 2.7 and v 4.1. Walk v 2.7..4.2; pole rail on the outer edge, 0.95 m, open at the bridge (u 4.6..6.0) and over the straw heap (u 2.0..3.2) |
| Gallery huts | Three, 2.8 (u) × 2.6 (v) m at u 2.4..5.2, 5.5..8.3, 8.7..11.5, v 0.1..2.7 (centres (−46.5, 17.7), (−45.6, 20.7), (−44.7, 23.7)); eave y 5.05, ridge y 5.95 along u; a door each in the court-side wall |
| Bays under the gallery | Three floor beds at u 3.8, 6.9, 10.1, v 1.1, heads to the bank |
| Log stair | 1.3 m wide on v 3.45, from the ground at u −1.57 (−46.2, 12.0) up to the deck's south end at u 2.0 (−45.1, 15.4): 2.5 m over 3.6 m (35°) |
| Lookout | Deck 2.6 × 2.6 m at u 13.0..15.6, v 0.3..2.9 (centre (−43.26, 27.69)), top y 4.25, four posts to y 5.25 carrying rails on the north and east sides, bench on the bank side. Steps from the gallery at u 11.6..13.0, v 1.45..2.85. **The mouth by the gate passes under it** (2.3 m clear between its posts) |
| Loft house | Centre (−38.6, 19.5), 4.5 (x) × 5.5 (z) m. Ground floor to y 3.05, upper walls to y 5.2, ridge north-south at y 6.5. Ground door in the south gable (x −38.6); upper doors west and east at z 19.5 |
| West bridge | x −43.5..−40.85 at z 19.5, 1.2 m wide, pole rails; lantern on a pole on its north rail at (−42.0, 20.07), y 4.8 |
| East bridge | x −36.35..−35.0 at z 19.5, 1.2 m wide, pole rails |
| Stilt hut | Centre (−32.4, 19.4), 2.8 (x) × 6.2 (z) m, floor y 3.05 on six posts (x −33.7 and −31.1; z 16.4, 19.4, 22.4), eave y 5.05, ridge north-south y 5.95; doors west at z 17.6 and 21.0. Landing x −35.0..−33.8, z 16.3..22.5 with a rail on its west edge, open at the bridge. Two floor beds under it at z 17.6 and 21.0, a crate at (−31.5, 19.3) |
| Plank stair | Head (−34.4, 15.75) at the landing's south end; 1.0 m wide along z 15.7, from (−35.0, y 3.05) down east to (−31.4, y 0.55): 2.5 m over 3.6 m |
| Den | Centre (−42.3, 11.2), 6.0 (x) × 3.2 (z) m, x −45.3..−39.3, z 9.6..12.8, open to the north on three posts, end walls west and east, single slope 2.9 m at the palisade down to 2.3 m at the front (top y 3.45). Still (−44.4, 10.5) with its catch cask (−43.6, 10.5); casks (−40.0, 10.2), (−40.85, 10.15), (−40.1, 11.1); table 1.6 × 0.6 m at (−42.3, 10.9), benches at z 10.25 and 11.6; sacks (−44.8, 11.9), (−44.7, 11.3) |
| Sleeping shed | Centre (−34.5, 10.8), 7.0 (x) × 2.5 (z) m, open to the north on four posts, end walls, slope 2.7 → 2.15 m; three floor beds at x −36.7, −34.5, −32.3. The 1.3 m between it and the den is boarded shut at z 12.0 |
| Court | Fire ring (−41.2, 14.6); log seats (−39.8, 14.9), (−41.6, 13.4); straw heap (−43.6, 15.7), 1.8 m across, under the gallery's open end |
| Lean-to | Tarp 2.4 × 2.6 m on two poles at (−27.2, 23.2), one floor bed under it |
| Latrine corner | Trench and bench 2.2 m long at (−47.5, 10.0); board screens on its north (z 11.5, x −48.7..−46.1) and east (x −46.1, z 10.3..11.5). First pose only: the bank already rises here (y 1.85 at x −48.6), so the build shortens it or turns it |
| Kept | `PlayersZone/worker-hut-02 (6)`, `(7)`, `(8)`, `(9)`, `(10)`, `(11)`, `(12)`, `(13)` |
| Removed | `PlayersZone/worker-hut-02 (14)`–`(17)`; `WretchesCorner/worker-hut-21 (1)`–`(4)`, `(6)`–`(10)`; `worker-tarp-wretches (7)`–`(15)`; the hand-placed `Area1_Blockout/Latrine (1)` (−47.4, 15.3) |

Constraints:

- **Sightline S5** (arrival gate → fort tower). The two tall roofs (loft house y 6.5, stilt hut y 5.95) stand west
  of the line; from the gate the tower shows clear to their left (N2). Nothing over y 4 goes on the line or beside
  the inner palisade (the den and the shed stay under y 3.5; the inner palisade's tops are y 5.2–7.6).
- **No way over a wall.** The outer palisade's tops are y 10.2–11.3 on the bank, 4 m above the gallery huts'
  ridges. The lookout's rail (y 5.2) is the highest standing point; the jump run of the play test proves it.
- **Lanes kept open** (at least 1.5 m, or boarded shut): the south lane z 13.2..15.2 from the canteen alley to the
  court (the plank stair's foot lands on its north edge); the middle lane x −31.0..−29.0; the walk from the court to
  the gate, **under the west bridge** (2.2 m between the loft house and the gallery's posts) and out under the
  lookout; the passage under the east bridge and the landing (2.65 m between the loft house and the stilt hut's
  posts); the back lane z 22.3..24.2.
- **The bank is not cut.** The gallery's inner posts and the huts' back walls stop where the bank starts; the
  script fits them to a ground capture of the bank's foot, as the Wretches' Shelves do.
- **Usable beds** are `Bed_FloorPallet` instances with no owner: three under the gallery, two under the stilt hut,
  three in the shed, one in the lean-to. Nothing else is usable: the still, the casks, the table and the loft are
  dressing.
- **Night lights** (`ClockNightLight`): the court fire, the still's firebox, the west bridge's lantern.
- **Pieces** (each moves as one; first list, settled at the second pause): `BankRow` (gallery, its three huts, the
  bays, the log stair), `Lookout`, `LoftHouse`, `Bridge_West` (with the lantern), `Bridge_East`, `StiltHut` (with
  its landing and plank stair), `Den`, `SleepingShed`, `CourtFire`, `StrawHeap`, `LeanTo`, `LatrineCorner`, each
  boarded gap.

### Ground brief

The plot lies outside every zone of `camp-ground.json` today (grass everywhere). The camp-wide answers of
`GROUND_CONCEPTS.md` hold; the points below are where the data goes.

- **Zone** `warren`: x −50..−22, z 9..30, trampled by default, grass kept at the bank's foot, along both palisades,
  behind the kept huts and round the lean-to.
- **Worn lines** (measured again from the built doorways): the south lane, alley (−22, 14.3) → (−31, 14.3) →
  (−38.5, 14.4) → the fire; the gate walk, fire → (−42.0, 19.5) under the west bridge → (−41.5, 24) → (−42.8, 28.5)
  → the arrival gate; the middle lane (−30, 15) → (−30, 26); the back lane (−30, 23.2) → (−41, 23.2); fire → the
  den's table; fire → the log stair's foot; the plank stair's foot → the south lane; under the east bridge
  (−35.7, 16) → (−35.7, 23).
- **Wet spots:** the drip line under the gallery's outer edge, under both bridges, the den's casks, the latrine.
- **Stony ground:** none.
- **Clutter anchors:** `Warren/Pieces/CourtFire` (`fire`); `Warren/Pieces/StrawHeap` and the bays under
  `Pieces/BankRow` (`goods`: straw); `Pieces/Den` (`goods`, `underCover`).
- **Decals:** prints on the south lane and the gate walk, an ash ring at the fire, one puddle under the gallery's
  edge. The camp stands at 219 of 220 decals and 1,026 of 1,050 clutter pieces: the build asks before raising a cap.

---

## Verdict log

Artworks generated by the user on 2026-12-20 (own tool, from `WARREN_PROMPTS.md`), judged the same day.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| N1 | 2026-12-20 | Yes ("fine"), the look | **Carry:** bark posts, a pole rail lashed with rope, the hut on the gallery with a ragged board roof; the log stair as split-log steps on a log stringer with a pole handrail; the loft house as one flush wall of patched boards with **round beam ends** sticking out at floor height; the copper still with a swan neck on stacked stones; the straw heap; nettles and ferns thick at the bank's foot; a puddle at the stair's foot; ash, charcoal and bark round the fire. **Ignore:** the barrel lying by the loft door, the lit lantern on the den's table and the fire in the firebox (a day view) |
| N2 | 2026-12-20 | No (failed) | **Differs from the brief:** both bridges gone, the lantern left as a yellow box, the stilt hut turned and half left in placeholder colour, the loft house painted as a barn, two stills invented in the lane, sagging rope rails on the gallery. Nothing carried. What it had to show (the tower clear of the roofs from the gate) is checked on the capture and again on the build |
| N3 | 2026-12-20 | Yes ("fine") | **Carry:** every roof in boards with weight poles (no bark); the density and the crooked lines of the whole; both bridges with rails; the stilt hut open underneath; the lookout as a bare railed platform; muddy lanes with puddles and prints, grass in tufts off the lanes and along the bank and the palisades. **Ignore:** a still and pots invented by the kept huts near the canteen, a table in the arrival lane, barrels by the kept huts, a ladder in place of the plank stair. The latrine corner cannot be seen: it is hidden well enough |
| N4 | 2026-12-20 | Yes ("good"), the night look | **Carry:** three lights carry the court (fire, the still's red glow under the den's roof, the lantern on a leaning pole by the loft's upper door); worn grey deck planks; rail posts with rope lashings. **Ignore:** the stair painted from the loft's upper door down to the court (the upper room stays reached by the bridges only), the sheds' flat roofs |
| N5 | 2026-12-20 | Yes ("fine") | **Carry:** three casks on end, a trestle table with two benches, the still on a firebox of stacked stones with its pipe to a small cask, two sacks, a dark wet stain under the casks, straw on the dry floor, the log stair as stacked round logs. **Ignore:** the castle and the timber hall painted beyond the end wall (the bank is there), the brown panel left in placeholder colour (the latrine's screen), wood chips |
| N6 | 2026-12-20 | Yes ("fine") | **Carry:** the huts' roofs overhanging the walk with lashed poles, dark doorways, planks worn pale down the middle, a rail of thin poles lashed with rope, the lantern on a tall thin pole at the bridge. **Ignore:** the stone base painted under the loft house (no masonry), grass growing on the deck, a second still and pots below, the goods on the right |
| N7 | 2026-12-20 | No (failed, ignored) | The huge graybox gate blocks beside the lookout were painted as black walls, a second shelf with a still was invented on the bank. Nothing carried. The lookout's view is judged on the build |

**A fault of the template, for the next pack:** it names the still in the shared materials paragraph, so a still was
painted in four views that show none (N2, N3, N6, N7). An object that stands in one place belongs in that view's
paragraph only.

### Answers to the questions (proposed from the artworks)

1. **Huts on a deck:** they read as poor huts stacked on a shelf (N1, N6). Bark posts, with a diagonal pole brace at
   every second post.
2. **Loft house:** one building, flush walls of patched boards, round beam ends showing at floor height, a board
   roof with weight poles. No stone base.
3. **Stilt hut:** open underneath, beds on the ground (N3).
4. **Bridges and rails:** thin pole rails lashed with rope to bark posts, on both bridges, the gallery, the landing
   and the lookout.
5. **Lookout:** a bare platform with a bench and a rail (N3). No roof.
6. **Den:** as massed: open to the court, the still in plain sight at its west end (N1, N5).
7. **Night:** the three lights are enough (N4). The lantern hangs from a leaning pole at the west bridge's loft end.
8. **Latrine corner:** stays behind the den's end wall, small, behind a board screen; no view shows it.
9. **Ground:** wetter than the camp-wide answer: puddles at the log stair's foot, under the gallery's edge and on
   the gate walk; nettles and ferns thick along the bank's foot; grass in tufts everywhere off the lanes.

**Decided by the user on 2026-12-20:** the nine answers above; N2 and N7 are not regenerated; the stair N4 painted
from the loft's upper door is dropped. Pipeline: one Blender script → FBX + parts file → generated prefab → place
command, as the east court, fitted to a ground capture of the bank's foot; placed as hand-owned `TentCamp/Warren` in
the pieces listed in the build brief. The ground caps may rise by up to 20 decals and 80 clutter pieces.

---

## As built

**Built on 2026-12-20** (`spec-area-1-warren`): 14 movable pieces, 43,120 triangles, nine floor beds, three night
lights. Pipeline, pieces, how to move one and known limits: `Prefabs/World/Warren/CLAUDE.md`. Captures:
`Artworks/Starting area/Camp/Warren/built/` (N1–N3, N5–N7 by day, N8 top-down with north at the bottom, N9 the south
lane; N1, N3, N4, N5 at 23:00 in Play).

**Differs from the brief and the artworks:**

- Upper huts on the east court shell: eaves 2.5 m over their floor, so roofs 0.3–0.6 m higher (ridges to y 6.9).
- Lookout at u 13..15.6, v 1.1..4.1 (centre (−42.3, 27.4), floor y 4.3), out of the bank and over the eave of
  kept hut `(13)`; its steps run 2.2 m over the gallery's walk. Nothing passes under it to the gate.
- West bridge lands at gallery u 5.75..7.3; both bridges 1.4 m wide. The plank stair has a head platform between
  the landing and the loft and runs along z 15.7 to (−31.4, 15.7).
- Den at (−40.6, 11.2) and shed at (−34.1, 10.8), end to end, no boards between them: as briefed the den closed
  the log stair's foot off from the court. Fire at (−40.4, 15.2), seats at (−38.9, 15.0) and (−40.9, 16.4).
- The log stair is flat split treads on two stringers, not stacked round logs (N5), with no handrail (N1).
- Loft house: no beam ends at floor height yet (N1), no stair from the upper door (N4, as decided).
- The fire has no flame at night (N4): ring, ash and a light.
- Ground 0.44–0.60 (root at 0.5); the bank is not cut.

**Ground:** zones `warren` (x −48.5..−22, z 9..20) and `warren-north` (x −46..−22, z 18..30), packed, overlapping
so the bank north of z 20 stays grass; eight worn lines (`warren-south-lane`, `-stair`, `-loft-door`, `-den`,
`-gallery-foot`, `-east-bridge`, `-back-lane`, `-middle-lane`), a trodden spot at the fire, five wet spots (the
gallery's drip line, under both bridges, the den's casks, the stair's foot); anchors on `CourtFire`, `StrawHeap`
and `Den`; boot prints on the south lane, under the east bridge and on the middle lane. Added: 26 clutter pieces
(1,052 in all) and 20 decals (239). The gate walk west of the loft house (brief) became `warren-gallery-foot`, a
dead end at the back lane. No straw is scattered in the bays (covered ground: the builder's `Clutter_Straw` goods
lie there).
