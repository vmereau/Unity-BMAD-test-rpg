# Rock Bridge Concepts — reference captures, prompts and build brief

> Read when generating or judging a rock bridge artwork (R1–R7), or before building the hidden way in, the rock arch or the broken
> ledge that lead to the ruins of the mountain pass. Art rules these prompts follow: `Art/ART_DIRECTION.md`; the pass's other sites:
> `PASS_CONCEPTS.md` (this folder); image route: `.claude/rules/tripo-studio.md`. Spec: `spec-area-1-rock-bridge`.
> The ruins these prompts keep as they were have been rebuilt since: `RUINS_CONCEPTS.md`.

The site is the gorge between the Company road and the ruins' shelf, x −725..−680, z 74..168. Before this pack an ancient broken bridge
crossed it further east (x −664..−669), with a hidden gallery beside its gap, and a side path along the cliff led from the ruins to the
Company's stone bridge. Both go: the arch and the ledge become the only way in and out of the ruins (the user's decision, 2026-12-31).

---

## The place

- **The way in** leaves the road where nobody looks: a narrow cleft between tall fallen rocks, bending so that its end can't be seen.
  The Company's people walk past it. A few people have not: one faint worn line runs down between the stones.
- **The arch** is the mountain's own. Water took the soft rock from under it and left a span of about 60 m, narrow and uneven, with no
  edge to hold on to, 34 m above the fallen rock in the gorge.
- **The ledge** runs from the arch's far end along the cliff to the ruins' shelf. The last storm broke it: its face is fresh and pale
  where pieces fell, and one rock is still wedged in the gap, cracked through and leaning.
- **Theo's fall.** He jumps on the wedged rock, it gives way and falls with him. It does the same under the player. What stays is a wide
  gap and two stones standing out of the cliff: three jumps to the ruins, three back.
- **At night** nothing is lit here. The camp's fire is behind you.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is built.

1. **The span:** one clean arch, or an arch resting on a pillar of fallen rock?
2. **Its top:** how broken, and how much moss and grass?
3. **The clue** that gives the cleft away: the worn line alone, or something small beside it?
4. **The wedged rock:** how it shows the danger (cracks, lean, dust and chips, daylight under it).
5. **The old bridge's place:** a bare rim, or a few cut stones left behind? (R5 and R6 show it bare.)

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Rock bridge/refs/<name> ref.png`, 1920 × 1080).
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder (`Artworks/Starting area/Rock bridge/`) under the name given, as a real PNG.
4. Generate **R1 first** and judge it before the others: it sets the rock's look. Then give each later view the accepted R1 as a second
   image, put "first input image" for "input image" in the template's second line, and add at that line's end:
   `The second image is a material and construction reference only: copy its rock, moss and details, never its camera or layout.`
5. **R7 is the night view**: it replaces the template's light line ("Overcast sky…"), as given under the view.
6. Fill the verdict log at the end.

In every capture the terrain, trees, ferns, grass, the ruins and the Company's stone bridge are real. So are **the rocks of the cleft and of the
ledge**: kit rocks, whose kind the build will follow, not their exact places. The smooth faceted shapes are placeholders, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Pale grey faceted shapes | Natural rock: the arch, the slope that carries the way in |
| (none: a kit rock in the ledge's colour) | The wedged loose rock. It was orange in the captures first and the marker colour came through: recoloured |
| Flat dark brown strip | The faint worn line of the way in |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the light line for R7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the input image: keep exactly the same framing, camera height, perspective and outlines, so that the result could be laid over the input and every edge would match. Keep the shapes of the terrain, the rocks and the trees and repaint their surfaces; ignore the hard cast shadows of the input. Every smooth faceted single-coloured shape is a rough placeholder: replace each one with the rock described below, keeping its position, its size and its height, but never its facets: no triangles, no diamond shapes, no folded-paper surfaces may remain, and no flat single-coloured surface. The rough textured rocks already have their right shapes: keep every outline, crack and broken face of theirs and only finish their surface. Add no object where the input image shows none.
{VIEW}
The place is a deep mountain gorge. All the pale grey faceted shapes and the rough textured rocks are the mountain's own rock, the same brown-grey stone as the cliffs around them: thick uneven beds, split along cracks and joints, broken edges, no two blocks alike, with grey and pale green lichen, dark damp seeps running down the undersides, and thin moss only in the shade and in the cracks. Nothing about them is built: no cut blocks, no rows of stones along an edge, no mortar, no straight edges, no level surface. Where the storm broke the rock, the break is fresh: paler, sharp-edged, clean of lichen, with small chips lying under it.
Ground materials. The tops that can be walked on are bare weathered rock with shallow hollows, grit and small loose stones, a little coarse grass in olive and straw colours in the cracks, never a lawn, never bright green. Where feet have passed the rock is only slightly darker and cleaner of grit, never a laid path. Where rock meets earth it is darker, damper and grassier.
Overcast sky, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, rock browns, mossy greens, earth browns, straw grass; no saturated colors, no light coming from the stone.
No paving, no steps, no stairs, no railings, no ropes, no planks, no signs, no carved rock, no caves, no waterfalls, no banners, no statues, no new ruins, no flowers, no lush green, no snow, no fire, no smoke, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### R1 — The arch and the ruins from the rim (the look-setting view)

Input: `refs/R1 arch and ruins from the rim ref.png`. Save as `R1 arch and ruins from the rim.png`.

```
View from the near rim of the gorge, standing beside the start of a natural rock arch. On the right the arch leaves the rim close to the viewer and crosses the gorge to the far cliff, a single narrow span of living rock, thick at both ends and thin in the middle, its top uneven bare rock, only a few steps wide, with no path on it and nothing along its edges. Under it the gorge drops out of sight; the tops of a few dark firs rise from below. At the far end the arch joins a broken rock ledge that runs to the left along the cliff face; in one gap of the ledge a single cracked loose rock is wedged, leaning slightly, only a little paler than the rock beside it. To its left split stones with flat tops stand side by side, with narrow dark gaps between them, all rising from one broad mass of rock that grows into the cliff. At the left end of the ledge, on a shelf, stands a small dark stone ruin with one broken arch: it is finished, keep it exactly as it is, in the same dark grey stone. Behind everything rise sheer rock walls.
```

### R2 — The hidden way in, from the road

Input: `refs/R2 hidden way in from the road ref.png`. Save as `R2 hidden way in from the road.png`.

```
View along a mountain road of packed earth and gravel, at eye height. A steep rock wall rises on the left of the road. On the right, along the outer edge, stands a group of large brown rocks, some taller than a man, looking like an old rockfall. Between two of them, half hidden, is a dark narrow gap where one person could pass; seen from here it looks like nothing more than a shadow between stones. Rust-coloured ferns and tufts of straw grass grow at the rocks' feet, and in front of the gap the grass is slightly thinner. Across the gorge on the right, far cliffs under a pale sky.
```

### R3 — The ledge before the fall

Input: `refs/R3 ledge before the fall ref.png`. Save as `R3 ledge before the fall.png`.

```
View at eye height along a narrow rock ledge high above a gorge, with nothing along its edge. The ledge in the foreground is weathered rock, broken off sharply a few steps ahead. In the break a single big loose rock, only a little paler than the ledge, is wedged between the two sides: cracked through, tilted a little towards the drop, with daylight showing in the cracks round it and fresh pale chips on its top. Beyond it two flat-topped stones stand out of the cliff one after the other, each with a gap before it, and then the ledge goes on to a grassy shelf on the right, where a small dark stone ruin stands: it is finished, keep it exactly as it is. The drop opens on the left, with the gorge floor and its stream far below; in the distance a dark stone bridge with one arch crosses the gorge: it is finished, keep it exactly as it is.
```

### R4 — The ledge after the fall, seen from over the gorge

Input: `refs/R4 ledge after the fall ref.png`. Save as `R4 ledge after the fall.png`.

```
View from the air over the gorge, looking straight at the cliff that carries a broken rock ledge. From left to right, four masses of rock stand out of the cliff with their flat tops at the same height: the end of the ledge under a grassy shelf, two narrower standing stones, and the thick end of a natural rock arch that leaves the picture on the right. Between them the gaps are open: two narrow ones on the left, above one broad mass of rock from which the stones rise, then a wider one before the arch, open down to the bare cliff, where a rock has just fallen away: both sides of that wide gap are fresh pale broken stone, with loose chips on the edges. On the shelf at the top left stands a small dark stone ruin: it is finished, keep it exactly as it is. The tip of a dark fir rises at the bottom.
```

### R5 — The arch from the night camp

Input: `refs/R5 arch from the night camp ref.png`. Save as `R5 arch from the night camp.png`.

```
View across the gorge from the edge of a camp site, at eye height. In front, along the drop, rust-coloured ferns, straw grass and stones. On the far side a long natural rock arch crosses the gorge from the rim at the right to the cliff at the left, narrow, thin in the middle, clearly the mountain's own rock; from here it looks too narrow to be a way. At its right end it goes behind a group of large brown rocks standing on a steep slope of bare rock. At its left end it meets a broken ledge under a small dark stone ruin on a shelf: the ruin is finished, keep it exactly as it is. Behind, sheer rock walls.
```

### R6 — Overview

Input: `refs/R6 overview ref.png`. Save as `R6 overview.png`.

```
View straight down on a mountain gorge. A pale road runs across the top and bends down on the right to a straight dark stone bridge: road and bridge are finished, keep them exactly as they are. At the upper left a double line of large brown rocks hides a narrow way that leaves the road; the flat dark brown strip in it is only a faint worn line on bare rock and grit. From the last of these rocks a long narrow natural rock arch crosses the gorge downwards, uneven, never straight-edged. At its lower end it joins a broken ledge that runs to the right along the cliff: first a cracked loose rock wedged in it, of the same stone, then two separate stones, then the shelf with a small dark stone ruin, which is finished: keep it exactly as it is. A stream runs along the bottom of the gorge.
```

### R7 — The ledge at night

Input: `refs/R7 ledge at night ref.png`. Save as `R7 ledge at night.png`. Replace the light line with:

```
Clear cold night, weak blue-grey moonlight from above, deep shadows that still show the shape of the rock. The edges of the ledge are only just readable against the darkness of the drop. No lantern, no fire, no lit window anywhere. Muted night palette of blue-greys and near-black browns.
```

```
Night view along a narrow rock ledge high above a gorge, with nothing along its edge. The ledge in the foreground ends in a break. In the break a cracked loose rock is wedged, tilted a little towards the drop, only slightly paler than the rock round it. Beyond it two flat-topped stones stand out of the cliff, then a shelf with a small dark stone ruin: it is finished, keep it exactly as it is. On the left the gorge falls away into darkness; in the distance the outline of a stone bridge with one arch: it is finished, keep it exactly as it is.
```

---

## Build brief (facts the build keeps)

World x, z; heights are the world's. Placeholder places are good to about 1 m, the plan's circles to about 4 m.

| Part | Where | Size |
|---|---|---|
| Way in | road (−701.5, 167) → (−709, 159.5) → rim (−709, 139) | 2–2.5 m wide, bends once; floor 61.3 → 57; about 30 m |
| Slope under it | across the dip at z 146 (ground y 42) | raised rock, or terrain raised in `pass.json`: decided with the build plan |
| Rock arch | (−709, 139) → (−709, 79), bowed 2.4 m to the west | top y 57 → 60, 2.5–4 m wide, about 3.5 m thick in the middle; ground under it y 22–26 |
| Near ledge | (−709.5, 77) → (−698.3, 83.4) | y 60, about 2.6 m wide |
| Loose rock | (−697.3..−694.9, 82..85) | 2.4 × 3 m, 2.3 m thick, tilted 6° |
| Standing stones | (−692.8, 83.4), (−687.7, 82.4) | tops 2.8 × 3 m at y 60, 2.6 × 3 m at y 59.8 |
| Ruins' end | (−684..−679, 75..84) | y 60, joins the ruins' shelf |

- **Jumps.** Player's running reach: 6.1 m on the flat, 5.6 at +0.4 m, 4.9 at +0.8; walking 3.1. With the loose rock gone the first gap is
  about 4 m, then 2–2.5 m twice, both ways. Check them with the real player body.
- **Falls.** From the ledge at z 82–85 the ground is 25–29 m below, which kills a new player (40 health). Keep z ≥ 82 between x −696 and −688.
- **Where Theo ends:** from x −698 and east a body slides to the gorge bed at (−682, −1, 104) (y −5 before the rapids raised the bed, 2027-01-01), which the valley reaches on foot. From x −702 and
  west it stays on the fallen rock, where nobody can reach it.
- **Nothing else leads to the ruins.** The side path to the stone bridge becomes steep cliff; no foothold under 45° within 1.2 m of another.
- **The ledge in the captures** (second set, kit rocks) is a look, not the sizes: its gaps measure about 5.5, 2.5 and 4 m, wider than the jumps
  above allow for. The table's sizes hold. The mass its stones rise from has a shoulder at y 47–51 under the two small gaps, a 9–12 m drop that
  hurts nobody much and could strand the player: the build slopes it over 45° so that a fall goes on to the gorge.
- **Rock kind.** `SM_Rock_02`, turned upside down it has a flat top, tinted (0.70, 0.71, 0.55) to match the cliffs in a copy of its material (kit
  materials are never edited). Its 16 pieces took 97,000 triangles, nearly three times the budget: the build needs lighter rock of its own.
  `SM_Rock_04` and `SM_Rock_06` render near-black; `SM_Rock_09` is hollow from below.
- **Never an invisible wall.** Edges are open and the drop is the danger.
- The Company's stone bridge, its gate and the ruins stay as they are. The old bridge, `CrackedSlab`, `FarSlab`, the gallery, `FallenBlock`, their
  approach path and the lantern at (−664, 157.5) go.
- **Goblins** can't cross the gaps. Nothing is lit on the way.
- Budget: at most 35,000 new triangles (the old bridge's pieces free 25,229).

**Ground brief** (`pass.json`, painted by the pass's own ground tool): bare rock and grit on the way in, a worn line no wider than 1 m down its middle,
stony ground at the turn-off, no grass on the arch or the ledge except in cracks, straw grass and ferns at the rocks' feet.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| R1 arch and ruins from the rim, try 1 | 2026-12-31 | Replaced | Good arch. Yellow loose rock painted twice, a built course of stones along the ruins' shelf, faceted buttresses. |
| R1 arch and ruins from the rim, try 2 | 2026-12-31 | Replaced | Good arch, one loose rock in the ledge's stone; the ledge's rocks still faceted and hanging, copied from the capture's shapes. |
| R1 arch and ruins from the rim | 2026-12-31 | **Kept** (the user) | From the second capture (ledge in kit rocks). Claude's reading. Carry: the arch (split beds, broken edges, lichen, grit and straw tufts on top, no path), the ledge as split stones rising from one mass, dark damp rock round their feet that ties them to the cliff. The loose rock came out orange and was recoloured to the ledge's stone by script. Ignore: the masonry joints painted on the ruins. |
| R2 hidden way in from the road | 2026-12-31 | **Kept** (the user) | Claude's reading. Carry: an old rockfall by the road, purple-brown rocks darker than the cliff, straw grass and rust ferns at their feet. Differs: no gap shows at all from here, only a small flat stone at the foot of the rocks; the build must give the player a clue (question 3). |
| R3 ledge before the fall | 2026-12-31 | **Kept** (the user) | Claude's reading. Carry: lichened slabs, grass in the crack, the loose rock in the ledge's own stone. Differs: hardly changed from the capture; no fresh chips and no daylight round the loose rock, so it doesn't warn. Ignore: the masonry on the ruins. |
| R4 ledge after the fall | 2026-12-31 | **Kept** (the user) | Claude's reading. Best of the set. Carry: the arch from close by (thick beds, broken edge, worn grit and straw tufts on top), pale fresh stone and chips where the rock fell. Differs: the pale break is only on the arch's side; the build puts it on both. Ignore: the masonry on the ruins. |
| R5 arch from the night camp | 2026-12-31 | **Kept** (the user) | Claude's reading. Carry: the arch and its foot read as one natural rock from the camp; the ledge as split pillars hanging over the drop. Ignore: the arch's top, which looks laid with slabs; the ruins and the ledge moved left by a few metres (the brief's places hold). |
| R6 overview | 2026-12-31 | **Kept** (the user) | Claude's reading. Carry: the way in as a cleft between boulders with a thin worn line, stony ground on the slope under it. Ignore: the arch's top, painted as cobbles; the brown strip from the ruins to the stone bridge, which is the old side path still on today's ground (it goes); cart ruts on the road. |
| R7 ledge at night | 2026-12-31 | **Kept** (the user) | Claude's reading. Carry: the light (edges just readable, nothing lit). **Ignore the earth path along the cliff on the right: invented, and it would be a second way to the ruins.** That side is sheer cliff, as in the capture. The loose rock is still a little browner than the ledge: the night capture's colour was only partly corrected. |

**Answers to the five questions** (proposed by Claude, accepted by the user on 2026-12-31 with the artworks):

1. **The span:** one clean arch, no pillar under it (R1, R4, R5).
2. **Its top:** bedded rock with broken edges, a little worn grit down the middle, straw tufts in the cracks, moss only on the shaded side (R4).
   Never slabs or cobbles (R5 and R6 are wrong there).
3. **The clue:** from the road the rocks hide the cleft completely (R2). Thinner grass and a few flat stones trodden into the ground in front of
   it, and the worn line only once inside.
4. **The wedged rock:** the ledge's own stone, a little paler, cracked through and tilted, with fresh pale chips and daylight round it. No artwork
   shows this well: the build follows the text, and both sides are pale and fresh once it has fallen (R4).
5. **The old bridge's place:** a bare rim (R5, R6).

---

## Build plan (2026-12-31, agreed by the user)

**Pipeline:** the pass's own. `build_mountain_pass.py` (Blender, headless) stays the only source of sizes, `MountainPassBuilder` makes the prefab,
`pass.json` the ground, `pass-dressing.json` the boulders, `PassOpeningPlacer` the fall.

**Pieces**

| Piece | Owner | Moved by hand? |
|---|---|---|
| `RockArch` (the span and its two feet) | prefab `MountainPass` | No: it fits both rims |
| `LedgeNear`, `LedgeFar` (each with the rock under it) | prefab | No: they join the arch and the ruins' shelf |
| `LooseRock` | prefab | Yes, a little; rerun `Place Pass Opening`, its trigger follows |
| `LedgeStone_1`, `LedgeStone_2` (each with its own foot down to the cliff) | prefab | Yes, but it changes a jump: rerun the check |
| 10 to 12 boulders of the way in, `HiddenWay/Rock_01`… | hand-owned `PassDressing` | Yes, freely |
| Flat trodden stones in front of the way in, ferns, straw grass | `PassDressing`, terrain details | Yes |

Out: `OldBridge`, `CrackedSlab`, `FarSlab`, `OldBridge_Gallery`, `FallenBlock`, the lantern at (−664.8, 157.5), the low wall of `BridgeApproach` on the
ledge's side.

**Ground** (tested on a scratch copy of `pass.json`, 2026-12-31: road, walks and views all as today)

- The way in is **raised terrain**, not a rock model: a new way (−701.5, 167, 61.3) → (−709, 159.5, 60.2) → (−709, 139, 57), 2.5 m wide. It costs no triangle.
- `pass-ledge` and `pass-old-bridge-end` go; the mark `pass-old-bridge` becomes the arch's. With jumps of 6.1 m and steps of 1.25 m counted, the bare
  ground then leads to the ruins from nowhere: not from the stone bridge, the camp or the gorge.
- **To fix:** raised like that, the way in has a closed hollow on each side (−716, 146, y 50) and (−702, 146, y 47), 5 to 7 m down, with no way out. The
  build fills them, or opens them to the gorge.

**Jumps and falls**

- Gaps 4.1, 2.4 and 2.4 m once the rock has fallen; 1 m on each side of it before.
- **To fix:** a missed jump drops 21–29 m on the outer side of the ledge, but only 9–18 m close to the cliff, which a new player survives. The ledge moves
  1.5 m further out (z about 85) and steep rock closes the inner side of each gap. Measured with the real player body before the pause.
- From the rock under the arch and the ledge a survivor can get down to the gorge bed, so nobody is stuck there. West of the arch the bed is
  closed off, 43 m down.
- Theo falls 27 m to the slope, then slides to (−683, −4.6, 103). The rock takes the same way instead of sinking straight down.
- His walk from the camp grows from about 50 m to about 140 m.

**Triangles:** arch 9,000, ledge and stones 9,000, boulders 15,000 (`SM_Rock_07` / `_08`, about 1,250 each: the ones of R2) = about 33,000 of the 35,000
agreed. The old bridge frees 25,229.

**Material:** two new ones in `Pass/Materials/`, on the texture the cliffs already wear (`T_RockyCliff_A`): `M_Pass_Rock`, and a paler `M_Pass_RockFresh` for the
breaks. Kit materials stay untouched.

**Texts:** Theo's and Hartmann's lines on the old bridge (about 15, none recorded), their `CLAUDE.md`, `naming-rules.md`, `introduction.md`. Hartmann: nobody
goes over the rock arch, the storm cracked the ledge behind it. Theo: the rock has always been there, one jump and we are over.

**Order:** ground → model and its check → prefab, dressing, opening → tests → rebake → captures by day and at 23:00 in Play → **pause**.

---

## As built (2026-12-31)

Captures: `Art/Artworks/Starting area/Rock bridge/built/` (09:00, 13:00, 19:30 and 23:00 in Play). Pieces and contract: `Prefabs/World/MountainPass/CLAUDE.md`.

- **Triangles:** arch and ledge 19,400, way in about 14,500, together about 33,900 of 35,000. With the old bridge gone the pass gains about 11,000.
- **The ledge runs along a rib of rock** that no artwork shows, 3 to 6 m over it, broken into slabs of uneven height (`SLABS` in `pass_rocks.py`). The ground behind the stones is a slope: without the rib a
  player walks round the gaps, and a body that touches a slope slides down unhurt. The stones and the ledge are cut back underneath for the same reason.
- **Falls:** 21 to 28 m in the three gaps, 30 m and more over the ledge's edge. The first 15 m of the arch stand over its own foot: 1 to 17 m there.
- **Small stones:** walk and jump. A running jump (6.1 m) overshoots them.
- **The way in** stands behind eight kit rocks. From the west and from the camp's side no floor shows between them. The first ones were kit `SM_Rock_06`, whose colour texture is plain black: never use that piece. Clue: flat stones trodden into its floor, one gap 2.5 m wide.
- **Theo lands** at (−680.5, −1.1, 105.2) (the bed was raised on 2027-01-01), 3 m from the planned place: a boulder of the gorge bed stood there.
- **Gone from the night camp:** the lantern at (−664.8, 157.5) and four edge stones that stood in the way in.
- **Light:** the gorge's south wall is in shadow most of the day, and nothing is lit at 23:00, so the ledge is much darker than in R7. By day two things lighten it: a paler tint on the pass's own rock materials, and the box `Haze_Ledge` (`pass.json` → `water.haze`, `sky` 1.5), which raises the daytime shade while the camera is near the arch, the ledge or the way in. The cliff behind stays darker and bluer than in the artworks. In the opening Theo goes in the evening, by daylight.
