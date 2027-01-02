# PASS_CONCEPTS.md — the mountain pass's sites

> Read when touching the look of a site on the mountain pass (night camp, stone bridge, first corner, rapids, gorge bed). Spec: `spec-area-1-design-mountain-pass`. Rules it follows: `Art/ART_DIRECTION.md`, `../Camp/CLAUDE.md`.
> The ruins are not here: `RUINS_CONCEPTS.md` (built 2027-01-02; their rooms are the user's to design). The old broken bridge that led to them is gone.
> A natural rock arch and a broken ledge replace that bridge: `ROCK_BRIDGE_CONCEPTS.md` (built 2026-12-31).
> The mountains themselves (rock, snow, plants, torrent, sky): `NORDIC_MOUNTAINS_CONCEPTS.md`. The passage mouth went with its tunnel on 2026-12-31.
> The night camp was rebuilt on 2026-12-31 as a rounded hollow with a stream: `NIGHT_CAMP_CONCEPTS.md` replaces K1 below.
> A Company post with two gates is planned round that camp: `OUTPOST_CONCEPTS.md` (concept pack, 2027-01-02).

## The places

A Company road over far older footings. The convoy has slept at the same shelf for years: nothing there is built to stay, everything can
be rolled up in an hour. The gorge below belongs to nobody.

## Artworks

Tripo Studio, Nano Banana 3, 16:9, 20 credits each (120 in all), 2026-12-30, painted over captures of the real sites
(`Art/Artworks/Starting area/Mountain pass/`, captures in `refs/`). The user allowed these sites to be built without a pause, so the
verdicts below are Claude's.

| View | Kept? | Carry | Ignore |
|------|-------|-------|--------|
| K1 night camp (replaced) | yes | patched awning against the cliff over the bedrolls, knee-high dry wall, two old ash rings, picket line with hay, barrel, boulders and scree at the cliff's foot, stones along the drop | — |
| B1 stone bridge | yes | rubble and ferns at the near end, spare stones by the gate, mist under the arch | iron fire basket (the gate has its lantern) |
| G1 gorge bed | yes | boulders, gravel banks, driftwood jammed between them, mist at the far end | pale broken masonry on the right bank: it is the ancients', the user's to design |
| L1 landslide (moved to the north arm 2027-01-01, `north-arm.json`; rapids took its place) | for the new one | half-buried boulders on raw earth, torn-out trees with a root plate across it | the trickle of water above |
| C1 first corner | yes | cairn, crooked post with rag strips, cold fire ring, wind-bent dead pine, rock at the road's inside | rebuilt cliffs and valley in the background |
| P1 passage mouth (removed) | yes | fallen rubble at the portal's feet, wheel-guard stones, broken cart wheel, ferns | ivy, rubble texture on the retaining wall (the model's own stone stays) |

## As built

`docs/World/Areas/area-001/pass-dressing.json` → `Tools/World/Place Pass Dressing` (`PassDresser`) → the hand-owned root
`PassDressing/<Site>/<piece>`: 7 sites, kit rocks and props, cloth and ropes from `CampClothMesh` (`Camp/Generated/Pass_*`).

- **Move, turn or switch off** any piece by hand; then rebake. A rerun only adds what is missing. To lay a site again from the file, delete
  its object first.
- Everything `solid` collides and is Not Walkable; the rest is out of the bake. Nothing invisible.
- A rock stands on the lowest ground under it: on a slope a rock seated by its middle hangs in the air on the downhill side.
- The pass's own camp (`PassCamp`: fire, wagon, bedrolls, lanterns) stays `PassOpeningPlacer`'s. The awnings hang over its bedrolls:
  move both.
- **Kit rocks** here wear the mountains' own stone (`PassDresser` swaps their material): the kit's green-brown clashed with the cliffs.
- **Water, mist, haze:** the `water` block of `pass.json`, placed by `Tools/World/Place Mountain Pass Water`. The fall is a third of the stream's width
  and spreads at its foot. `HazeArea` thins the fog at the vista (0.45) so the camp is seen, and thickens it in the gorge (1.7).

**Checked 2026-12-30:** no new way out of the pass over the rocks (jump search with the dressing on and off); GPU cost in Play:
dressing 0.1 ms, mist 0.1 ms, the cliff shader about 1.1 ms on the stone bridge over URP's terrain shader. The vista itself takes 19.7 ms: the
whole valley is in view, with or without the dressing.
