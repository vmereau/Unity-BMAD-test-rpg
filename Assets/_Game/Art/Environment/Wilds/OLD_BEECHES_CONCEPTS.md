# Old Beeches Concepts — reference captures, prompts and build brief

> Read when generating or judging an artwork of the Old Beeches (O1–O4), or before building this region's trees, ground,
> paint and massing. Art rules: `Art/ART_DIRECTION.md`; how to generate and what goes wrong: `WOLF_MEADOW_CONCEPTS.md` →
> *How to generate*; the region among the others: `docs/World/Areas/area-001/region-looks.md` → 2. Spec:
> `spec-area-1-design-old-beeches`. Region numbers: `docs/World/Areas/area-001/wilds.json`, region `old-beeches`.

The north bank of the river, west of the ruins ridge, up to the plateau. Before this pass: the same green beech wood as
everywhere.

---

## The place

- **A hall nobody built.** The camp never cut wood north of the river. The beeches are so old that only the tallest are
  left, far apart, and nothing grows under them but fern.
- **You see far, and you are seen.** No wall of trees: pillars, one behind the other, until they turn pale.
- **Where one fell.** A giant's trunk lies in a patch of sky, higher than a person's waist, its roots standing in the air.
- **The climb.** Going west the ground rises, stones come out of the leaves, the ferns turn brown, and dark firs stand
  between the beeches, then in place of them.
- **The watchtower.** Old, older than the camp, on the edge of the plateau. Whose it was is left open.
- **Something takes the snares.** Set near the camp, empty farther on, then only the holes where the stakes stood.

## What the artworks should settle

1. **The trunks:** how thick, how grey, how high the first branch is.
2. **The crown:** how many leaves are left, and how much sky shows.
3. **The floor:** colour of the leaves, how much fern, how much moss.
4. **The depth:** how far one sees, and how fast the trunks go pale.

---

## How to generate

As in `WOLF_MEADOW_CONCEPTS.md` → *How to generate*: Tripo Studio's image page in Chrome, image to image, 16:9, the capture
as input, saved as a real PNG. Check the credit cost first: free is agreed with the spec, anything else needs a yes.

- **O1 first and only** in phase 1: it sets the look.
- Input: `Artworks/Starting area/Old beeches/refs/<name> ref.png`, 1920 × 1080, taken in Unity with the region planted from
  the draft and never saved. Results beside the `refs` folder.
- **Style reference:** none for O1. The wolf meadow's wood is golden and close, the firs are dark: both would pull this place
  the wrong way.

There are no placeholder shapes in O1's capture; in the others, orange long shapes are fallen trunks and the grey tower is
the watchtower's placeholder.

---

## Template (same for all views)

Keep every line **verbatim**; only `{VIEW}` changes, and the lines a view says to replace.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every shape exactly as they are. The terrain's shape, the trees, the rocks and the far hills are finished: keep them where they are and repaint their surfaces. Every smooth single-coloured shape is a placeholder: replace each one with what is described below, keeping its position, its size and its direction. Add no object where the input image shows none. Do not add, move or remove trees, rocks, paths or buildings.
{VIEW}
The place is a cold mountain valley, late in the year. The trees are very old, very tall beeches standing wide apart: smooth pale grey trunks, thick as two people, straight and without a single branch up to twice the height of a house, then a high thin crown with a few pale dry brown leaves left on it. The ground is bare: a soft floor of fallen brown beech leaves, with low drifts of dull green fern in a few places, thick grey roots at the feet of the trunks and moss on their shaded side. There is no grass. Rocks are rounded, grey, half covered in dull moss. On the high ground dark dull green firs, never blue, stand between the beeches.
Overcast sky, cold diffuse daylight from high above, cool and quiet, damp air, no direct sun. The view runs deep between the trunks, which grow paler with distance. Muted earthy palette: ash grays, leaf browns, dull greens; no saturated colors, no glow.
No bright green, no flowers, no mushrooms, no mist, no light rays, no snow, no path of laid stones, no walls, no new buildings, no standing stones, no carved stones, no runes, no totems, no skulls, no fire, no smoke, no blood, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### O1 — Inside the hall (the look-setting view)

Input: `refs/O1 inside the hall ref.png`. Save as `O1 inside the hall.png`. Camera (−59, 241), eye height, looking north-north-east (30°).
Leave out the template's sentence about the firs and the one about single-coloured placeholder shapes: this view has neither.

```
Eye-level view inside a very old beech wood on nearly level ground. Tall pale grey trunks stand wide apart like pillars, the nearest ones thick and close, the farther ones smaller and paler, until they fade; between them one sees deep into the wood. Their crowns are high above, thin, with a few dry pale brown leaves, and grey sky shows through. The floor is fallen brown leaves, bare and soft, with a few low drifts of dull green fern and roots at the feet of the trunks. It is empty and silent.
```

### O2 — The split beech

Camera (−104, 254), eye height, toward (−120, 262). Save as `O2 split beech.png`.

```
Eye-level view into a small clearing in a very old beech wood. In the middle stands one giant beech, thicker than all the others, split by lightning from its fork almost to the ground; both halves still stand, leaning apart, and the wood inside is dark, old and dry. Around it wide-spaced pale grey trunks and a floor of brown leaves.
```

### O3 — From the watchtower

Camera on the platform at (−334, 218), 13.7 m up, toward (0, 40). Save as `O3 from the watchtower.png`.

```
View from high up over the tops of old beeches with thin, pale brown crowns and dark firs among them, looking down a long valley. A river runs through its middle; beyond it lie open ground, a log fence and a camp of low roofs under smoke, and a dark stone and timber fort on a rise at its far side. High steep mountains close the valley.
```

In the template's last line remove `no smoke, `, `no walls, ` and `no new buildings, `.

### O4 — The back valley

Camera (−282, 296), eye height, toward (−310, 312). Save as `O4 back valley.png`.

```
Eye-level view into a small level clearing at the bottom of a hidden valley, bare brown leaves with nothing in it. Old beeches and a few dark firs stand round it. On the left a steep slope of earth and mossy boulders rises, on the right a very high wall of grey-brown rock closes the valley and shuts out most of the sky.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north).

| Piece | Where | Size / levels |
|-------|-------|---------------|
| O1 camera | (−59, 241), yaw 30°, 6° down, field of view 55° | eye height 1.7 m |
| Old watchtower (L7, V4) | (−334, 218), y 40.6 | Trees cleared 24 m round; platform about 12 m up, top 20 m |
| Split beech (L13) | (−120, 262), y 6.7 | Trees cleared 13 m round |
| Back valley | (−296, 304), y 6.7 | Trees cleared 15 m round, left empty |
| Fallen giants | (−44, 226), (−78, 296), (−22, 306), (−196, 304), (−22, 172); the one at (−56, 196) became the log bridge (north arm) | Gaps of 11 m; trunks 18 to 20 m |
| Brook | (−92, 214) → (−50, 101) | 1.2 m wide, 8 cm of water |
| High loop | hunting camp → split beech → tower → scarp → hunter's fire → trail | 764 m, 1.8 m wide, 27° at most |

**Own trees** (`models/old beeches/`, Blender, from the pack's beeches; every branch under the crown taken off, trunk thickened):

| Prefab | From | Height | Trunk across | First branch at | Triangles, near to far |
|--------|------|--------|--------------|-----------------|------------------------|
| `Wood_OldBeech_A` | XL_01 | 27.8 m | 1.1 m | 12.9 m | 10,512 → 518 |
| `Wood_OldBeech_B` | XL_03 | 27.5 m | 1.0 m | 11.1 m | 12,868 → 767 |
| `Wood_OldBeech_C` | L_03 | 26.3 m | 0.9 m | 13.7 m | 9,350 → 646 |

**Finds** (`BeechFinds.fbx`, same folder; prefabs in `Trees/`): `Wood_FallenGiant` (19.5 m trunk, root plate 3.6 m, solid),
`Wood_SplitBeech` (27 m, opened from the top to a metre over the ground, solid), `Wood_Boulder_Mossy`, `Wood_Snare_Set` / `_Empty` / `_Gone`.

The region scales them by 0.8 to 1.2. Leaves: `M_Wilds_BeechOld`, a quarter of them left, pale dry brown.

Before / after captures: `Art/Artworks/Starting area/Old beeches/views/` (the arrival road's are zoomed in after).

---

## Verdict log

| View | Date | Verdict |
|------|------|---------|
| O1 | 2026-12-22 | Made (Nano Banana Pro, 0 credits, 49 of 100 free images used). **Accepted 2026-12-22**, with its moss and long roots added to the trees. Composition kept; close to the capture, it adds dull green moss climbing the lower trunks and long roots spreading over the leaves, and one more boulder in the middle |
