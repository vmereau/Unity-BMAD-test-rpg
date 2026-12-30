# Fort dungeon: massing captures, artwork prompts and build brief

> Read this before generating artwork for the dungeon under the fort's bailey, or before building it. It follows
> `Art/ART_DIRECTION.md`, `CLAUDE.md` in this folder and `FORT_KEEP_CONCEPTS.md` (the room under the keep, already built:
> its D5 is the approved old stone). Spec: `_bmad-output/implementation-artifacts/spec-area-1-fort-dungeon.md`.

Before this pass the room under the keep ended at a barred opening with a black sheet behind it. Nothing lay under the bailey.

---

## The place

The masons who broke into the old podium found one room and a wall of rubble behind an opening. The Company set bars in it
and forgot it. Then the mage came, and the Company cleared the rubble and found how much more there was.

- **The upper level** was half fallen in. The Company rebuilt the tops of its walls in its own grey masonry, propped the
  gallery with timber, and put it to everyday use: a turnkey's room, a lock-up for thieves, drunks and debtors, a store.
- **The clothes store** holds what the taken men wore, folded and sorted by size. Nobody comes for it.
- **The willing men's hall** is the best room on this level. Its beds are made, and have not been slept in for a long time.
  The benches and the training corner are worn smooth. The men may walk the hall and the fort; they may not leave.
- **The deep level** was intact. The Company only added iron, lanterns and locks. It is larger and taller than anything
  the Company builds.
- **The cells** are eight, facing each other. They hold the people the player's actions sent there, or nobody.
- **The workroom** is a tall hall of four pillars. A worn band of old inscription runs round it above the doors, and the
  mage works under it every day without a word about it. The table stood there before the Company came; the straps are new.
- **The waking room** has four beds for those who survive. **The lime room**, next to the workroom, is for the others.
- **No masks are on show**, and nothing says who the masked guards are: that belongs to a later quest.

Who cut the old stone, and what the inscription says, stays open (`../ANCIENT_CIVILIZATION.md`): the artworks must not answer it.

## What the artworks should settle

1. **Where the two stones meet** (U1, U2): a clean line at 1.45 m as captured, or a broken edge that climbs and falls.
2. **The gallery's props** (U2): how heavy, how close together.
3. **The cell fronts** (U4, U5): flat square bars as on the archway's gate, or thinner; how the open gap is framed.
4. **The deep level's walls** (U3, U4): blocks as in the room under the keep, or clearly larger.
5. **The workroom's pillars and band** (U6): plain square pillars with plain caps, how worn the band is.
6. **The table** (U6): one old slab with new straps, or something the Company built.
7. **Darkness** (U3 to U6): how few lanterns still let the player read the room.
8. **Dressing** (U1, U6): how much is enough before it looks like a store.
9. **The beds** (U1): what shows that nobody sleeps in them.
10. **The shelter** (U8): old foot and masonry as captured, stone or shingle roof, how small it can look.

---

## How to generate

1. Input image: the view's capture in `Artworks/Starting area/Fort dungeon/refs/` (1920 × 1080). Image to image, 16:9.
   Route: Tripo Studio (Claude in Chrome), once the user has agreed the views and the cost. On 2026-12-30 the page no longer
   lists Nano Banana Pro: Nano Banana 3 stands in its place, at 20 credits an image.
2. Prompt: the **template** with the view's paragraph in place of the `{VIEW}` line.
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Fort dungeon/`), as a real PNG.
4. Generate **U1 first**, with `Artworks/Starting area/Fort keep/D5 dungeon room.png` as the second image, and judge it: it
   sets how the two stones meet. Then U2 takes U1 as its second image, and U3 to U6 take D5 again (the old stone alone).
   U7 and U8 take U1.
5. Name the second image's own objects in the sentence *In the second image only, do not copy*. For D5: its bench,
   chains, bucket, ladder, bars and floor lantern.
6. **U7 is a cutaway and U8 the night view**: each replaces the light line, as given under the view.
7. Fill the verdict log.

The captures come from Blender, not from the scene: `Art/Environment/Fort/models/fort dungeon/Source~/dungeon_massing.py`
draws the rooms and renders all eight in about 15 seconds. After a change to the program, change its numbers and rerun it.
Nothing in the captures is finished, except the shape of the fort's walls in U8. Placeholders:

| Placeholder | Stands for |
|-------------|-----------|
| Dark blue | The old cut stone: foot of the upper walls, all floors, the whole deep level, pillars, table |
| Mid-grey | The Company's masonry; the fort's walls and the shelter's roof (U8) |
| Bright orange | Carpentry: props, joists, doors, beds, table, benches, buckets, stools, the clogs (U2) |
| Mid-brown | The plank ceiling (U1) |
| Near-black | Iron: gate, bars, lantern stands, straps' buckles, ladder |
| Bright yellow boxes | Iron lanterns, lit |
| Off-white | Blankets, folded clothes |
| Straw yellow | Pillows, straw, the training post's padding |
| Pale blue band | The worn inscription |
| Teal blocks | Empty stands |
| Pale yellow cones | Jars and bottles |
| White balls | Lime sacks |
| Dark pink figure | The prisoner (U5 only) |

---

## Template (same for all eight views)

Keep every line **verbatim**; only `{VIEW}` changes (and the lines named above).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the first input image: keep exactly the same framing, camera height, perspective and outlines, so that the result could be laid over the input and every edge would match. Every smooth single-coloured box, slab, pole, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain anywhere, including in the foreground and at the edges of the image: every one becomes real weathered stone, wood, cloth or iron. Do not add, move or remove walls, doors, openings or furniture, and add no object where the input shows none. The second image is a material and construction reference only: copy its stone, wood, iron and details, never its camera, its layout or its objects. In the second image only, do not copy: {SECOND}
{VIEW}
The place is a dungeon under a trading company's fort, in the cellars of a much older vanished people. The flat dark blue shapes are that old stone: huge close-fitted blocks, dark grey with only a faint cold tint, with knife-thin joints and flat plain faces, their edges chipped, damp stains running down them, a little moss low on the walls; the floors are very large flat slabs of the same stone. The flat mid-grey shapes are the company's masonry: rough-cut grey local stone in uneven courses with wide washed-out mortar joints, plainly newer and poorer than the stone under it. The bright orange shapes are heavy plain carpentry in weathered wood and pitch-stained dark oak, pegged and bound with iron. The near-black shapes are blackened iron with a little rust. The bright yellow boxes are small iron lanterns with a low warm flame.
Underground interior, dark: the only light comes from the lanterns the input shows, small and warm, falling off quickly into deep shadow, the corners dark but still readable; no daylight. Muted palette: cold grey stone, dark wood browns, black iron, small warm lights; no saturated colors, no light coming from the stone.
No gothic windows, no pointed arches, no vaults, no statues, no carved figures, no faces in the stone, no skulls, no bones, no blood, no gore, no torture devices, no masks, no weapons on the walls, no glowing runes, no magic light, no crystals, no readable lettering, no heraldry, no banners, no plaster, no brick, no polished stone, no candles, no torches, no cobwebs, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

World coordinates (x, y, z), y up. Camera: position → look-at point, horizontal field of view.

### U1 — The willing men's hall (the look-setting view)

Input: `refs/U1 willing men hall ref.png`. Save as `U1 willing men hall.png`. Camera (24.4, 2.05, −38.9) → (29.9, 1.35, −43.9), 88°.

```
Eye-level view across a wide low hall where a few men live but never sleep. The lower part of every wall is the old dark cut stone up to the height of a man's chest; above it the company's rough grey masonry rises to the ceiling, and the two meet in one clear worn line. The ceiling is thick rough-hewn dark joists carrying boards, held by one heavy beam on two square timber posts. On the left four plain plank beds stand side by side, and three more at the far wall: each is made up tight and flat with a coarse grey blanket and a straw pillow, untouched, a thin film of dust on the blankets. In the middle a long plank table with three wooden bowls and two benches, their tops worn smooth and pale. In the far left corner a plain dark doorway. In the far wall on the right a heavy plank door with iron straps stands open. On the right edge a thick wooden training post with a cross bar and a straw-stuffed sack tied round it, beaten and torn, and a few round lifting stones on the floor beside it. Four lit iron lanterns, two on the posts and two on the walls. Floor: bare slabs, swept, with a paler worn path round the table and round the training post.
```

### U2 — The gallery through the gate

Input: `refs/U2 gallery through the gate ref.png`. Save as `U2 gallery through the gate.png`. Camera (5.7, 1.95, −40.55) → (12, 1.6, −39.95), 70°.
This is all that an early visitor sees.

```
Eye-level view from a dark stone chamber through a closed iron gate into a long lit gallery. The chamber's wall, close on both sides, is the old dark cut stone in huge blocks. The gate fills the opening: thick flat square bars, two cross bars, a heavy box lock in the middle of its left side, rust at the rivets. Behind it the gallery runs straight away from the viewer: the old stone up to chest height, the company's rough grey masonry above, and four square timber frames of posts and a cross beam, one behind the other, propping the ceiling. On the left wall two small lit iron lanterns, one behind the other. On the floor just behind the gate, on the left, a loose heap of worn wooden clogs, dozens of them, thrown there and left, dusty. On the right side of the gallery the edge of a barred cell front. At the far end, small, an open doorway and the foot of a made bed in a dim hall. Floor: old slabs, dusty, with a darker trodden path down the middle.
```

### U3 — The stair down

Input: `refs/U3 stair down ref.png`. Save as `U3 stair down.png`. Camera (36.45, 1.85, −44.3) → (36.75, −1.75, −50), 78°.

```
Eye-level view down a long straight stone stair between two sheer walls, from its top. Everything is the old dark cut stone alone, with no newer masonry and no timber. The steps are broad single slabs, their edges rounded and dished in the middle by very old wear. The walls are huge smooth close-fitted blocks, taller than a man, with damp running down them. The ceiling goes down with the stair in the same large steps, each a single thick slab. Three small lit iron lanterns hang on the walls, one close on the left, one further down on the right, one at the bottom; between them it is almost black. At the bottom a small landing and a blank stone wall. Nothing else.
```

### U4 — The cell row

Input: `refs/U4 cell row ref.png`. Save as `U4 cell row.png`. Camera (26, −5.25, −57.05) → (18, −5.4, −57.55), 78°.

```
Eye-level view along a wide tall aisle of the old dark cut stone with barred cells facing each other on both sides. Between the cells stand thick plain stone piers in huge blocks; the ceiling is very large flat slabs. Every cell front is a heavy iron grid set in the stone opening: flat square bars from floor to lintel, with one long open slot at the height of a man's face between two cross bars, and beside it a barred door with a box lock. The cells behind are dark and empty; a corner of straw bedding shows in one. Small lit iron lanterns hang on the piers, one close on the left, one further on the right, one at the end. At the far end a plain stone wall and an opening turning to the right. Floor: old slabs, damp in the joints, with a worn path down the middle.
```

### U5 — A talk at the bars

Input: `refs/U5 talk at the bars ref.png`. Save as `U5 talk at the bars.png`. Camera (17.05, −5.32, −58) → (16.85, −5.58, −55), 72°.
In the template's last line replace `no people` with `no people other than the one prisoner`.

```
Eye-level view of one cell from the aisle, as close as in a conversation. The opening in the old dark cut stone is closed by an iron grid of flat square bars with a little rust. On the left the bars stop below and above one long open slot at face height, between two strong cross bars; on the right is a narrow barred door with a wide flat frame and a heavy box lock. The dark pink figure is a prisoner standing behind the bars, looking out through the open slot at the viewer: an adult labourer of about forty, tired and unshaven, unhurt, in a plain patched grey-brown linen shirt and trousers, barefoot, arms hanging down; his whole face is clear of the bars. Behind him, on the left, a low bed of straw with a folded coarse blanket; on the right a plain wooden bucket. The walls are huge damp blocks. The light comes from a lantern behind the viewer and falls on the bars and on the man's face; the back of the cell is dark.
```

### U6 — The workroom

Input: `refs/U6 workroom ref.png`. Save as `U6 workroom.png`. Camera (8.35, −5.15, −46.9) → (14.6, −5.25, −45.7), 90°.

```
Eye-level view into a tall square hall of the old dark cut stone, more than three times a man's height, larger and better built than anything above it. Four thick plain square pillars with plain block bases and plain block caps carry a ceiling of enormous flat slabs; two of them stand close on the left and right edges. High on the walls, above the doors, runs one continuous flat band of the same grey stone, carved with a close pattern of shallow worn marks that nobody could read, half rubbed away, the same colour as the wall and not lit. In the middle, on one low step, stands a table made of a single thick old slab on a stone block, its edges worn round, with three broad new leather straps with iron buckles lying across it. Two plain iron lantern stands with small flames stand by it, with a wooden bucket and a round stool. The two flat teal blocks are plain chest-high stands of dark timber with a flat top, both empty and dusty. On the right, behind a pillar, a plain work table with a few clay jars and glass bottles and a small lantern. In the far wall a plain dark doorway. Everything is orderly and clean, like a workshop. Floor: very large slabs, scrubbed paler round the table.
```

### U7 — Cutaway from above

Input: `refs/U7 cutaway from above ref.png`. Save as `U7 cutaway from above.png`. Camera above the south, looking north; the
upper level is drawn beyond the deep one (moved 23 m north and set at the same height), so the two don't stand one above the other as in the game.
Replace the light line with:
`Even soft neutral light from above, so that every room can be read, over a plain pale grey background with nothing on it. Muted palette: cold grey stone, dark wood browns, black iron; no saturated colors.`

```
High view from above of two separate roofless models of dungeon floors on a plain pale background, like two cut-open stone models on a table. The far one is a row of rooms: on its left bare chambers of the old dark cut stone; then a gallery propped with timber frames, with two rooms behind it, one with a table and one with shelves of folded clothes, and three small barred cells in front of it; on its right a hall with made beds, a table with benches and two timber posts. Its walls are the old dark stone at the foot and the company's rough grey masonry on top. The near one is larger and entirely of the old dark cut stone: in the middle a square hall with four pillars, a stone table and five empty wooden stands; on its left a small study with a desk and shelves; behind it a small room with white sacks and an iron ladder; on its right a room with four beds; in front an aisle between two rows of barred cells with straw beds and buckets; at the right a bare room and a long straight stair. The cut tops of the walls show plain broken stone. Nothing stands outside the models.
```

### U8 — The bailey shelter at night

Input: `refs/U8 bailey shelter at night ref.png`. Save as `U8 bailey shelter at night.png`. Camera (20.3, 11.75, −37.6) → (25.6, 11.55, −47.4), 66°.
Replace the light line with:
`Night outdoors, overcast and moonless, very dark: a faint cold blue ambient light just separates the shapes, and the only warm light is the one lantern beside the door, lighting the stone round it and a small patch of ground, falling off quickly. Muted palette: near-black blues, cold stone grays, one small warm light; no saturated colors.`

```
Eye-level night view across the grassy yard inside a fort. In the middle stands one small low stone shelter, no taller than a shed, over the head of a stair that cannot be seen: its foot is a course of the old dark cut stone in big blocks, the rest the company's rough grey masonry, under a low pitched roof of heavy split stone slabs. In its end wall, facing the viewer, one narrow heavy plank door with iron straps and a box lock, closed, under a single thick lintel of the old stone. One small lit iron lantern hangs on the wall left of the door. Behind it, dark against the sky, the fort's stone wall with square merlons and two low square towers, unlit; they keep their outlines exactly. Ground: short coarse grass in muted olive and straw colours, uneven, darker and taller at the shelter's foot; one trodden line of packed dark earth with boot prints comes from the viewer to the door.
```

---

## Build brief (facts the build keeps)

World coordinates, metres; inside faces. The spec's table is the agreed program; these are the numbers the captures were drawn from.

| Upper level, floor y 0.3 | x | z | Ceiling y |
|---|---|---|---|
| Gate, in the old barred opening | 8.2..8.9 | −41..−39 | 2.7 |
| Gallery, four timber frames at x 11.6, 14.9, 18, 21.2 | 8.9..23.3 | −41.2..−38.8 | 3.1 |
| Turnkey's room; plank closet over the ladder's hatch at x 10..11.7 | 10..16 | −38.2..−34.2 | 2.9 |
| Clothes store | 17..22 | −38.2..−34.2 | 2.9 |
| Lock-up, three cells of 2.8 × 3 m, fronts on the gallery | 10..19 | −44.8..−41.8 | 2.9 |
| Willing men's hall, seven beds, two posts | 24..35 | −47..−38 | 4.6 |
| Stair to the bailey: two flights of 17 steps, 0.285 × 0.40 | 24..28.5 | −56.4..−47.6 | 2.6–2.7 over the steps |

| Deep level, floor y −7 | x | z | Ceiling y |
|---|---|---|---|
| Stair down: 28 steps, 0.26 × 0.48, a landing at each end | 35.6..37.8 | −59.5..−42.5 | 2.9 over the steps |
| Deep post | 27..35 | −61..−54 | −2.4 |
| Aisle | 11..26.3 | −59..−56 | −3.2 |
| Eight cells, each 3.2 × 2.5 m, fronts 0.5 m thick | 11.4..25.8 | −55.5..−53 and −62..−59.5 | −4.1 |
| Turning | 7..11 | −59..−52.7 | −3.2 |
| Workroom: pillars 1.1 m at x 11.4 / 16.6, z −49 / −43 | 8..20 | −52..−40 | −1.4 |
| Study | 2.5..7 | −49..−43 | −3.6 |
| Waking room | 21..27 | −51..−44 | −3.6 |
| Lime room, ladder at (10.95, −36.1) | 8..12 | −39..−36 | −3.8 |

| Shelter in the bailey | |
|---|---|
| Outside | x 23.35..26.75, z −53.5..−45.8; walls 0.6 m, eaves y 12, ridge y 13.05 |
| Door | In the north wall, 1.2 × 2 m; lantern beside it, a `ClockNightLight` |
| Ground's hole | About x 24..26.1, z −52.9..−46.4, on whole hole cells |

**Constraints**

- **The open slot in the cell bars is 1.38–1.88 m above the floor.** At 1.35–1.72 m, the first try, a bar crossed the eyes of a
  1.8 m man. The slot is open in the collider too, or the talk is blocked (`InteractionSystem._occlusionMask`), and nobody
  gets through it: 0.5 m high, over a barred front 1.38 m high.
- **The deep door** stands at the foot of the stair (x 35..35.6, z −59.3..−57.7), so the deep post is behind it. Key only.
- **The view into the workroom:** from the turning's doorway a pillar half hides the table. It opens after a few steps, and
  is best from the study's door (U6). Don't move the pillars without looking at both.
- **Two levels overlap** (workroom under the lock-up and the gallery): 1.7 m of stone between them. Lamps light only their own level.
- **The shelter stays under the walls:** ridge y 13.05, wall-walk y 14.5, merlons y 16.3.
- **Depends on the explorers' group, still being designed:** where their base stands in the bailey (keep clear of the
  shelter and its door), and what the mage's artifacts look like (the five stands stay empty).
- `Keep` and `Underkeep` don't move. In `Underkeep` only the barred opening changes, and its black sheet goes.

**Pieces the user can move:** each bed, table, bench, stand, shelf, lantern and bucket, the training post, the clogs, the stools and jars, the
lime sacks. **Fixed:** both shells, stairs, pillars, the workroom's table, cell fronts, gate, doors, ladder, shelter.

**Ground brief:** only the shelter touches the ground: one worn line from its door across the bailey, grass at its feet. No
clutter and no decals (both caps are reached).

---

## Verdict log

**Decided by the user on 2026-12-30:** the rows, the ten answers and the build plan below, agreed as proposed.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| U1 willing men's hall | 2026-12-30 | yes | **Carry:** two courses of big old blocks, then small rough masonry in uneven courses, one clear line between them; dark joists on one heavy beam and two square posts; blankets pulled flat; benches worn pale; a worn ring round the table; the stuffed sack on its post, stones beside it. **Ignore:** the dirt lying on the worn ring (it is worn stone); the moss at the middle post's foot. |
| U2 gallery through the gate | 2026-12-30 | yes | **Carry:** riveted flat bars, a big box lock, the clogs half in the light, two lanterns then the dim hall with one bed's foot; props in warm timber. **Ignore:** the Company's masonry on the near wall: the room under the keep is old blocks up to its ceiling and stays as built. |
| U3 stair down | 2026-12-30 | yes | **Carry:** walls of single huge blocks, the ceiling coming down in thick slabs, water stains, three lanterns with black between them. **Ignore:** steps of two or three stones (single slabs, dished in the middle). |
| U4 cell row | 2026-12-30 | yes | **Carry:** piers of four courses, about 0.9 m each; the open slot running across every front; cells left dark; a worn path down the middle. **Ignore:** the bench in the cell at the right edge. |
| U5 talk at the bars | 2026-12-30 | yes | **Carry:** the whole face clear in the slot; the wide flat door frame and its box lock; straw, a folded blanket, a bucket, nothing else. The man is a stand-in, not a character. |
| U6 workroom | 2026-12-30 | yes | **Carry:** four plain pillars with block bases and caps, the old slab table with new straps on its step, the floor scrubbed pale round it, the lit work table half hidden on the right. **Ignore:** the band's marks, which came out as rows of near-Latin letters; the pale light on the ceiling (it was the capture's); the stands painted as closed crates (open timber stands with a flat top). |
| U7 cutaway from above | 2026-12-30 | yes, for the layout and the two stones | **Carry:** how the two levels tell apart: grey masonry on top above, old stone alone below. **Ignore:** the broken wall tops, the stands painted as chairs, the short ladder. |
| U8 bailey shelter at night | 2026-12-30 | yes | **Carry:** its size against the wall, the lintel, one lantern lighting the left of the door and a patch of ground, tall grass at its foot, the trodden line. **Ignore:** the door's latch (a box lock); the clear view of the fort's walls (they stay near black). |

**Generated on 2026-12-30** by Claude through Tripo Studio's web page, driven in Chrome, at the user's request. Nano Banana 3, 16:9,
eight images at the first try, 160 credits (2,015 → 1,855), no retry. The composition held in all of them. This model's downloads are
**JPEG files of 1344 × 756**, saved here as real PNGs.

### Answers to the ten questions

1. **Where the stones meet:** a clean worn line at 1.45 m, as captured.
2. **Gallery's props:** four heavy square frames, as captured.
3. **Cell fronts:** flat square bars with riveted cross bars, as on the archway's gate; a strong cross bar under and over the slot.
4. **Deep walls:** clearly larger blocks than above, courses of about 0.9 m, one block often as long as a man.
5. **Pillars and band:** plain. The band takes `M_Fort_AncientBand`, already made from the spider cave's inscription
   (`T_Cave_Inscription`): the same marks as the ancients' other site, and no letters.
6. **Table:** the old slab with new straps.
7. **Darkness:** the lanterns of the captures and no more. Judged again in Play, where the capture's ambient light is gone.
8. **Dressing:** as painted, nothing added.
9. **Beds:** blankets pulled flat and tight, a little dust, no dent in the pillow, nothing personal beside them.
10. **Shelter:** old foot, Company masonry, a roof of heavy split stone slabs with a little moss.

### Build plan

- **Pipeline:** a generated prefab of its own with a place command. `build_fort_dungeon.py` (its library is `fort_keep.py`'s stone
  helpers) → FBX and parts file → `FortDungeonBuilder` → `FortDungeon.prefab` → `Tools/World/Place Area 1 Fort Dungeon`. It stands under a
  hand-owned root, so no Sites run is needed.
- **Order, so that no other session is disturbed:**
  1. In Blender: the model and its parts file, checked by renders from the eight cameras. New files only.
  2. In Unity: builder, prefab and tests. New files, but each compile reloads the shared editor.
  3. In the scene, only when the user says it is free: the gate in place of the bars (`fort_keep.py`, `FortWalls.prefab`), the stair's hole,
     doors and locks, restricted areas, look volumes, named spots, the dry pocket, the bake.
- **Fixed parts:** both shells with their floors, ceilings and pillars, the two stairs, the workroom's table, cell fronts, gate, doors, ladder, shelter.
- **Pieces the user can move:**

| Room | Pieces |
|------|--------|
| Gallery | clogs, three lanterns (two show in U2) |
| Turnkey's room | table with its bench and lantern (the plank closet round the ladder is fixed) |
| Clothes store | shelves with the folded clothes, lantern |
| Willing men's hall | seven beds, table, two benches, training post, lifting stones, wall lanterns (those on the posts are fixed) |
| Stair, deep post, aisle | lanterns |
| Cells | straw with its blanket (eight), bucket (as captured) |
| Workroom | two lantern stands, bucket, stool, work table with its jars and lantern, wall lanterns, five empty stands |
| Study | desk with its lantern, shelves |
| Waking room | four beds, lantern |
| Lime room | sacks, lantern |
| Shelter | door lantern |

- **Triangles:** 60,000 at most, counted before anything goes into the scene.
- **Ground:** one worn line from the shelter's door in `camp-ground.json`, grass at its foot. No clutter, no decals.

### The model (step 1, 2026-12-30)

`Fort/models/fort dungeon/Source~/build_fort_dungeon.py` writes `FortDungeon.fbx`, `FortDungeon.json` and `FortDungeon.blend`: 113 pieces,
59,564 triangles, 18 doors, 27 lanterns (10 above, 16 below, one outside), 33 named spots. A room is one row of its `ROOMS` table; a wall
opens wherever another room touches it. `dungeon_views.py` renders the eight cameras and eight more, and `… check` tests the model:
rays from every room (sealed), lanes, spots, bar slots, door swings, the fort's own stone. It has stood in the scene since the same day (*As built*).

What differs from the brief:
- The turnkey's table, bench and lantern stand 0.75 m further east, so that the ladder closet's door is free.
- The lock-ups' doors are on their west side: the gallery's props stood in front of them on the east.
- The doorway from the hall to the stair down is at z -44.0..-42.6, on the stair's landing.
- The band has a slot of its own (`Fd_Band`): in `M_Fort_AncientBand`'s dark blue it read as a painted stripe. Same marks, in the tone of the
  blocks round it. It needs a new material.
- A black box, seen from inside only, stands round each level (`Hood`): the hairlines between stones show black, not the sky.
- The mage's side table and a waiting bench were in the captures and are kept as pieces.
- The shelter is a little higher and its hole wider: eaves y 12.2, ridge 13.25 (still under the wall-walk's 14.5), leaf 1.14 × 2.1 m, terrain hole
  x 23.44..26.37, z −52.73..−45.90.

## As built (2026-12-30)

In Unity and in `StartingTown`; captures in Play in `Artworks/Starting area/Fort dungeon/built/`. Contract: `Prefabs/World/FortDungeon/CLAUDE.md`.

- **Light (answer 7 revised).** With the lanterns alone and the keep's look, the cells were pitch black and the workroom unreadable. The dungeon
  has its own look, a stop brighter and colder, and a weak shadowless light per room. The dark between two lamps is kept.
- **Band:** a material of its own, `M_Fort_WornBand` (the cave's marks in the tone of the blocks), not `M_Fort_AncientBand`.
- **Reworked the same day**, on the user's word at pause 2 ("bring it closer"): the first build's stone was flat and in large slabs, its cell straw a pale
  sheet, its stand lamps nearly dark. Now every old block and flagstone is drawn as one hewn stone with chipped edges, the Company's masonry is small
  rubble, the straw is loose stalks under a coarse blanket, and the stand lamps light the table and the pillars.
- **Still different:** blankets are smoother than painted; the joints are straighter and darker; the workroom is a little warmer and brighter than U6;
  no worn ring on the hall's floor (U1).
- **From the underkeep (U2)** the gate is seen in the keep's own, darker look.
- **No worn line at the shelter:** the cobbled road from the cart gate already passes its door. Grass at its foot was not painted either.
- **Stair down (U3):** the undersides of the ceiling's steps near the camera are almost black.
