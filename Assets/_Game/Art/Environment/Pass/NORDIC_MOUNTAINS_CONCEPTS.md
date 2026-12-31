# NORDIC_MOUNTAINS_CONCEPTS.md — the look of Area 1's mountains

> Read when touching the look of the pass's cliffs, gorge, plants, snow or sky, or the crests round the valley. Spec: `spec-area-1-nordic-mountains`.
> Rules it follows: `Art/ART_DIRECTION.md` (snow is allowed here, on the user's request). Tools and run order: `Editor/World/CLAUDE.md` → Mountain pass → Mountains.
> Sites on the pass: `PASS_CONCEPTS.md`, `NIGHT_CAMP_CONCEPTS.md`, `ROCK_BRIDGE_CONCEPTS.md`. **The ruins shelf (−673, 60) is the user's to design: nothing was changed there.**

## The place (decided by the user, 2026-12-31)

A high Nordic pass in late autumn, after the reference game *Blood of Dawnwalker*: weathered grey rock, old snow on ledges, moss, young firs, layered white peaks in haze under a
broken sky. The tunnel is gone: road and ravine both climb on west, then bend north out of sight. Snow goes from white peaks down to a dusting by the road; the camp valley stays
autumn. The valley's own walls belong to the same mountains. One stone everywhere: cliffs, arch, ledge, camp slabs and boulders.

The way back up the road is open and leads nowhere: the user will design what stops the player.

## Artworks

Tripo Studio, Nano Banana, 16:9, 20 credits each, painted over massing captures (`Art/Artworks/Starting area/Nordic mountains/`, captures in `refs/`). The user waived the pauses:
the verdicts are Claude's.

| View | Kept? | Carry | Ignore |
|---|---|---|---|
| N1 bridge west (look-setting) | yes | weathered grey blocks with snow on their tops only, moss low down, young firs and gold larches on ledges, white torrent between boulders, peaks paling with distance | the arch's changed outline |
| N3 valley from the corner | yes | jagged snowy crests all round the valley, haze between the layers, the valley's floor still brown and green | buildings it invented |
| N10 road before the bend | yes | cliffs closing on both sides, boulders and heather at the road's edge, a peak over the bend | snow right across the road |

Cliff texture: one Tripo image (30 credits, `Source~/nordic_cliff_tripo.jpg`), made to tile and given its normal, mask and roughness by `Source~/make_cliff_texture.py`.

## As built

| What | From |
|---|---|
| Shapes: crests, high ground, far peaks | `docs/World/Areas/area-001/mountains.json` → `Tools/World/mountains.py`, through `pass_plan.py --export` |
| Cliffs and snow on the terrain | `Game/CliffTerrain`, layer `TL_Camp_Rock`, `T_Nordic_Cliff_*` |
| Same rock on meshes | `M_Pass_Rock`, `M_Pass_RockFresh`, `M_Pass_Slab`, `M_Pass_Boulder` |
| 2,585 crags and boulders (21 of them steps out of the gullies between the road's bends, 7 along the corner shelf's brink) | `models/crags/Source~/build_crags.py` → `Crags.fbx`; poses `Tools/World/pass_crags.py` → `pass-crags.json` → scene root `MountainCrags` |
| Young firs, larches, heather, dwarf shrub, moss, dry grass | `MountainPlantBuilder` (`Pass/Plants/`), planted by height and slope by `Build Mountain Pass Ground` |
| Torrent with rapids, falls and boulders | `Area1PassWater`, `M_Pass_Torrent` |
| Broken cloud | `Art/Terrain/M_NordicSky.mat` (skybox set in `Core.unity`), `DayNightConfig` |
| Hares, ravens, eagles, wind, water, calls | `MountainLifePlacer`, root `MountainLife` |

**Views.** `MountainCapture.Views` holds every pose (N1–N10 and more). Judge only in Play: the open scene has no sun and no sky.

## Differences from the artworks

- The cliffs are heightmap terrain with rocks laid on it: from afar they read as fluted walls more than as the stacked blocks of N1.
- Snow lies by height and slope, not by wind or shade.
