# Area 1 — Spatial Design (landmarks, vistas, verticality, paths)

> status: draft (2026-12-07) · area: area-001 · data: `spatial.json` · tool: `Tools/World/area_views.py`
> Read with `../area-001-company-encampment.md` (what the places are) and `Assets/_Game/Scenes/STARTING_TOWN.md`
> (where things stand). This doc decides **how the area reads as a space**: what the player sees, from where, what
> pulls them on, and what height means. `/world:build-site` reads it before any site pass.

![Area 1 spatial map](spatial-map.png)

*Map: `python3 Tools/World/area_views.py map docs/World/Areas/area-001/spatial-map.png` (heights from the committed
terrain, trees as dots, roads brown, palisades black). Regenerate after a terrain or `spatial.json` change.*

---

## Why this matters here

The GDD rules out map markers, objective arrows and waypoints (*Quest Log*), and its principles are "danger is
communicated, not blocked" and "reward exploration visibly". So **the land itself is the map**. The player finds their
way by landmarks they can name, learns the valley from high places, and wants to reach what they have seen. That is how
Gothic's colony worked: a small, dense valley, read from a few heights, with the Old Camp's castle always in view.

---

> **Scope: most of the valley is still blockout.** The camp and a few sites are past graybox; the highlands, the
> wilderness, the remote sites and the forest are not designed yet. So the measurements below describe the blockout,
> not a final layout: they show what the first terrain gives and lacks. The landmarks, vistas and sightlines are
> **design targets**. When the valley is designed (an area-scale design pass), shape the terrain and the forest around
> them (raise a crest, cut a scarp, open a clearing) instead of placing them on the heights that happen to exist. The
> camp's sightlines (S1–S6, S9) are already fixed by built work and stay binding.

## What the terrain is today (measured 2026-12-07)

Measured from `StartingTownTerrain.asset` with `area_views.py`: heights exact, trees modelled as 10 m cylinders, no
palisades or buildings (limits: see the script's header). Confirm every vista with a camera capture in Unity.

| Ground | Height (y) | Notes |
|--------|-----------|-------|
| Lake / river bed | −7 / −6 | Water at −2 |
| Valley floor, camp | 0 – 8 | Camp at ≈ 0.5, hunting grounds ≈ 7 |
| Fort plateau | 10 | 50 × 37 m, tower top eye at 26.6 |
| NW plateau (over the hunting grounds) | 35 – 41 | (−340..−150, 170..260), forested |
| NE ruins ridge | 35 (lip) – 55 (back) | The ruins at (127, 146); rises east towards the wall |
| SW highland (over the wood camp) | 25 – 49 | (−370..−100, −170..−60), forested |
| SE quarry massif | 25 (floor) – 56 (rim) | Joined to the mountains since 2026-12-26; terraces y 11 – 40 south and east of the pit, goat-track notch at 50 |
| The Halt | 22 (plateau), 48 (lookout) | Hidden shelf in the southern wall, behind its own ridge |
| Mountain wall | 100 – 220 | Cliff. Seals the valley |

**Reshaped 2026-12-26** (`spec-area-1-reshape-valley`, `valley.json`): a wall with spurs and side valleys, a floor that climbs to it, nine ridges, folds,
and terraces round the quarry. Two spots 50–250 m apart see each other 29 % of the time without trees (50 % before); ground under 5° outside the camp
is 21 % (56 % before). Every target a viewpoint saw is still seen. Findings 2 and 3 below describe the ground before it.

**Findings**

1. **Two landmarks carry the valley, and they work.** The fort tower (L1) is seen from the camp square, the player's
   hut, the docks, the arrival gate, the pit, the lake and the farm. The ruins on their ridge (L2) are seen from
   10 of 13 test spots, the west pass included. Keep both silhouettes clear in every site pass.
2. **Height cost nothing before the reshape.** Now the quarry's top takes the goat track and the Halt its door; the rest is still a walk. Every highland is in the same walkable region as the camp (surface slope under the
   player's 45° limit): the ruins ridge, the plateaus and the quarry are reached by walking up a long rise. No view
   is earned yet.
3. **The forest hides the far highlands.** The NW plateau and the SW highland are 35–49 m high but 300–400 m away:
   seen from them, the view over the camp sits 5–6° below the horizon, under the treetops. From inside their forest
   they see nothing. Even with a 30 m clearing they see only the fort tower and the ruins. Only the **ruins lip** and
   the **quarry's north rim** look over the forest, because they are near and steep.
4. **Some places have no landmark.** The hunting camp sees nothing (forest all round). The quarry road and the farm see
   only the fort, the wood camp only the ruins. Players get lost where nothing is in view.
5. **The arrival works.** Along the whole road the east end of the valley stays in line (the waterfall L3, if built,
   holds that axis). The ruins come and go between the trees. The **fort tower appears at (−70, 56), 35 m before the
   gate**, and then the camp opens. Protect that moment: nothing tall in the forest edge west of the gate.
6. **The night line is narrower than the design note says.** The hunter's fire (L4) shows through the broken stretch
   from (3, 50), but **not from the player's hut door** at (−0.5, 46): the line crosses the palisade bank at
   x −2.8, just west of the gap (x −1..7). The docks and the gang house see it. Decide whether the hut's back opening
   must frame it (turn the hut, or widen the gap westward).
7. **Fog sets the reading distance.** Day fog 0.003 leaves 66 % contrast at 140 m, 40 % at 300 m, 22 % at 500 m. Vistas
   within 300 m read as places; beyond, as silhouettes. That works as layering: near sites in detail, the far wall as
   shapes. At night (0.006) only lights carry: fires, lanterns, the fort's windows.
8. **Camp verticality already follows status** (keep it): lake −7 → gang deck −0.5 → tents 0.5 → sunken pit → mafia
   decks and boss overlook ≈ 4.65 → fort 10 → tower 26.6. The poor live low and wet, the Company looks down.

---

## Principles for Area 1

How the general level-design ideas apply to this valley. Each pass checks its site against these.

1. **Landmarks orient.** Two primaries (fort tower, ruins) must be visible from the camp and most work routes. Each
   remote site gets one secondary of its own (a tower, a smoke plume, a crane) that is seen from its approach.
   Landmarks are unique shapes: no second tower may rival the fort's silhouette from the camp.
2. **Seen before reached.** The player sees each vista and each major site before they can get there: the ruins from
   their hut, the fort from the square, the hoists from the Stoneworks, the waterfall from the docks.
3. **Vistas are earned and staged.** A vista is a high spot that reveals much of the valley at once. It comes at the
   end of an effort (a climb, a hidden path, a trust earned), through a narrow, closed approach (compression), then
   opens (release). It is marked by something that says "stop and look": a bench, a cairn, a post, a ruined seat. It
   rewards: the view shows where to go next, and the spot holds something (a cache, a note, an LP shrine).
4. **Height means status.** The Company builds high, workers low. A worker who gets up high is somewhere they should
   not be, which ties height to stealth and trespass.
5. **Up is hard, down is fast.** Climbs take effort (winding path, ladder, guarded ramp); descents are quick (a drop
   into water, a slide, a one-way ledge). Each descent is a shortcut back.
6. **Every closed place has a second way.** Each gate and guarded route has at least one hidden route around it
   (swim, tunnel, climb, night), which the player finds by looking. Many already exist: the tunnel, the swim round the
   gang fence, the goat track, the hoists kept for a later route.
7. **Paths make loops.** No long dead ends: a route out connects back by another way. Breadcrumbs (worn ground, ruts,
   litter, torches) show where people go; the ground tools draw them.
8. **Keep sightlines.** The sightlines in `spatial.json` are as binding as doorways and NavMesh lanes: a build that
   blocks one changes this doc first.
9. **Light draws the night map.** At night, fires and lanterns mark who is where and which ground is watched. A
   vista's night view is designed too (camp fires, the hunter's fire, the fort's windows).

---

## Landmarks

| Id | Landmark | Where | Status | Role |
|----|----------|-------|--------|------|
| L1 | Fort tower | (0.8, −31), top 26.6 | built (stone keep, `spec-area-1-fort-walls`, 2026-12-15; three wall towers stay under y 18.5) | Primary. The Company's eye; seen from the camp, the farm, the arrival |
| L2 | Ruins arch and tower | (127, 148), lip 35 | exists | Primary. The old world; seen from the tents, the west pass, the wood camp, the quarry floor |
| L3 | East waterfall | river source at the east wall (≈ 410, 74), 30 m | candidate | Primary. The valley's east end; seen from the square, the docks, the ford, the arrival road |
| L4 | Hunter's fire | (−24, 109) | exists | Night. Freedom across the river (docks, gang house, broken stretch) |
| L5 | Warehouse | (15, 52) | exists | Secondary, inside the camp |
| L6 | Gang house chimney | (43.5, 53.5) | exists | Secondary. Smoke over the lake side |
| L7 | Old watchtower, NW plateau | (−334, 218), ≈ 20 m | exists (placeholder tower) | The hunting grounds' landmark, and vista V4; seen from the hunting camp and 6 of 19 points of the arrival road |
| L8 | Quarry rim lookout | (210, −70), ≈ 12 m | candidate | The quarry's landmark from the road, and vista V2 |
| L9 | The Tooth | (140, −85), top 32 | exists (graybox) | Secondary. The quarry road wilds' crag on the scarp top; seen from the quarry opening, the ford and, far off, the camp square; vista V6 |
| L10 | Stele row | (118.6, 16.2) → (120.4, 44.1), tallest top 3.6 | exists (placeholder stone) | Secondary. Five cut standing stones stepping from the stele point into the lake on the bearing of the ruins arch; seen from the gang house, the lake and the player's hut; overlook O7 |
| L11 | Old beech | (73, −134), top ≈ 24 | exists | Secondary. One huge bare beech over the pale straw of the wolf meadow; seen from the quarry road's side (80, −98) and the farm; it marks the wolves' ground |
| L12 | Charcoal smoke | (−135, −85), to y 40 | exists (placeholder clamp) | Secondary. A thin pale smoke over the Black Firs: the wood road's landmark from x −120 to −180, and the wood camp's; a red glow at night |
| L13 | Split beech | (−120, 262), top 27 (its open wood aimed at, 14) | exists | Local. A giant split by lightning, both halves standing: the first thing the high loop comes to |
| L14 | The Halt's fall | (−42, −356.5), y 12 → 22 | exists (massing) | Local. White water in the rock at the head of the firs' stream: seen from its last bend, it says the way goes on |
| L17 | Landslide scar | (−96, 384), y 46 → 146 | exists (massing, 2027-01-01) | Secondary. Pale fresh rock beside the gap in the north wall: why no barge leaves. Hartmann points at it from the corner of the arrival road |

**L3 waterfall:** the layout already says the river "rises as a spring or waterfall in the eastern mountains". A fall
about 30 m high on the wall face is in line with the arrival road all the way, visible from the square, the docks and
every vista. It gives the valley an east pole as the fort gives it a south one. Cost: a rock face, a water strip and
spray; no gameplay.

**Gaps:** the wood road is led by L12 since 2026-12-22. The hunting camp needs L7 plus a sight corridor (S8).

---

## Vista points

Ranked in the order the player should meet them. `reveals` and measurements come from `area_views.py check`.

### V1 — Ruins lip (first vista) · candidate

- **Where:** the camp side of the ruins at (106, 136), y 32, beside the arch.
- **Sees (measured):** the camp square, the player's hut, the fort, the pit, the docks, the gang house, the warehouse,
  the waterfall, the arrival gate, the wood camp in the distance. The whole prologue in one look, within 100–200 m, so
  it reads clearly through the fog.
- **Why first:** it is the "freedom across the river" view turned round. The player has looked at the ruins from their
  hut since the first night (S1, S9); getting there is the first escape, and the view shows the camp as small.
- **Make it earned:** today the ridge's camp face is a walkable rise (21° low down, up to 41° under the lip, all under the 45° limit). Steepen the camp face into a scarp
  (rock and ruin wall), and keep one way up round the back: a ruined stair from the hunting trail side. The player
  climbs out of sight of the camp, passes under the arch (compression), then turns to the camp (release).
- **Marker / reward:** a broken stone seat of the ancient civilization facing the camp; a small find on it (a note,
  a ruin fragment that hints at Ruins 2). At night: every camp fire, the fort's windows, the hunter's fire below.
- **Fast way down:** a slide or ledge drops down the scarp towards the river bank, so the way back is quick.

### V2 — Quarry rim lookout (work-day vista) · candidate

- **Where:** the quarry plateau's north edge at (210, −70), y 25, with the eye raised ≈ 10 m: a rock crag or the
  overseer's timber lookout on the edge.
- **Sees (measured, with a 30 m clearing):** the camp, the fort from behind and above its back wall, the lake, the
  hunter's fire, the tithe barn, the ruins, the waterfall, the NW plateau. Without the raise it sees only the quarry.
- **Why:** it is the Company's lookout over the work road (Krantz watches the workers and the road from here), so
  climbing it is trespass by day and free at night. It shows the fort's back and the farm, which plants later theft
  routes (tithe barn, ramp, hoists).
- **Make it earned:** a ladder, or a scramble up the crag's back; guarded by day.
- **Link:** it overlooks the start of the goat track (quest-002). The goat-track notch (298, −148) is a weaker vista
  (camp and ruins only with a 22 m crag); leave it as the quest's private place.

### V3 — Fort tower top (last vista) · exists (built 2026-12-22, `spec-area-1-fort-keep-interior`)

- **Where:** the keep's roof at (0.8, −31), floor y 24.8, eye 26.5, with a bench; one barred window per side in the watch room under it.
- **Sees:** everything the Company owns: the square (56 m below, in detail), the docks, the lake, the hunter's fire,
  the tithe barn, the ruins, the waterfall.
- **Why last:** the fort comes last in the theft order. Reaching it means the player stands where Brossard stands; it
  fits the prologue's end (a confrontation, an escape, a declaration). The view should make the camp look like a
  thing that can be held.
- **Ways up:** six ladders from the dungeon under the keep (the guarded archway in the west bank, (−3.2, −40)), or from
  the wall-walk through the guardroom's two unlocked doors, which nobody watches: the last vista can be reached early,
  by trespass. Inside and roof are the Company's restricted ground at all hours.
- **Still to design:** its reward and its **fast way down**: a rope, the hoist on the outcrop (the "later route"
  already kept clear), or a drop into the drill yard's straw butts.

### V4 — Old watchtower, NW plateau (wilderness vista) · exists (placeholder)

- **Where:** the NW plateau's crest at (−334, 218), y 40.6. Needs a structure: a ruined watchtower of the ancient
  civilization (`Art/Environment/ANCIENT_CIVILIZATION.md`), eye ≈ 12 m up.
- **Sees (measured, with a 30 m clearing):** the fort, the ruins, the lake, the docks, the gang house, the quarry
  floor, the waterfall and the **west pass**. It is the only vista that shows the way out of the valley, so it sets
  up the prologue's ending.
- **Why:** it gives the hunting grounds a landmark (L7, today they have none) and a reason to climb above the work
  site. Esteban and the independent hunter would know it.
- **Needs:** a sight corridor ≈ 60 m long cut through the forest from the hunting camp clearing towards it (S8), or the
  tower stays hidden from the camp it should orient. The view runs 370–470 m to the camp, so it reads as silhouettes
  and lights: build it for a dusk or night view.

### V6 — Tooth top (quarry road wilds) · exists (graybox)

(140, −85), eye y 33.7. Earned by leaving the quarry road: up the quarry road top and along the scarp, or through the spider
cave (up the stream into the chamber, the ancient slot and its chimney ramp), then nine 1 m ledges that need jumping. Reveals the camp square (177 m), the fort tower, the
tithe barn and the arrival gate; the lake is hidden by the forest north of the road and the cave mouth lies under the
scarp's crest. Marker: a cairn and a cache on top. Built by `spec-area-1-design-quarry-road-wilds`.

### V7 — The Halt's lookout · exists (massing)

(−107, −360), y 48. Earned by joining the Free Workers: through the barred door, up a stepped way and an 11.5 m ladder. Reveals the fort tower, the ruins, the
old watchtower, the Tooth and the charcoal smoke. Marker: a stone seat with a small find. **Never a light there: the fort tower sees it.**

### Rejected — SW highland (V5)

Measured at its best spot (−362, −122), y 49: it sees only the fort tower and the ruins over the forest, even raised
by 20 m. It stays a forested highland: a hidden glade, a grove, a cache. Not a vista.

### Overlooks inside the camp (status, not exploration)

Small high places that show who has rank. They already exist; keep their views clear when sites around them change.

| Id | Overlook | Who stands there | Looks at |
|----|----------|------------------|----------|
| O1 | Gang house balcony | the gang | the lake, the hunter's fire, the docks |
| O2 | Boss overlook over the pit | the boss | the fight pit |
| O3 | Fort north rim | the Company | the camp square, the tents |
| O4 | Mafia viewing decks | the gang's bettors | the fight pit |
| O7 | Stele point (120.5, 10.2), top 3.4, outside the camp | whoever walks out along the stream | the stone row, the lake, the camp's lake side, the ruins ridge |
| O8 | Lake path lookout (70.2, 18.2) | the gang's watchman | the lake, the stele row, the gang house, the docks |
| O9 | Warren lookout (−42.3, 27.4), deck y 4.3 (built: `WARREN_CONCEPTS.md`) | the gangs' own watch | the arrival gate, the lane to the square, the Wretches' Shelves, the flags |
| O10 | Meadow hilltop (103, −138), y ≈ 17, outside the camp | whoever comes over the hill from the cave | the den's shelf and the straw bowl below, the farm, the cave mouth, the Tooth, the ruins (not the fort: valley trees) |
| O11 | Garrison gate tower (−12.4, −31.6), deck y 5.5 (built: `GARRISON_CONCEPTS.md`) · candidate | the guards' watchman (`CompanyGuard_Watchman`, 20–06; he sees far, but the breastwork hides the ground within his 8 m sight range) | the fort road, the fields gate, the garrison's yard |
| O12 | Saw stage (−49.2, −2.2), deck y 2.6 (built: `TIMBER_YARD_CONCEPTS.md`) | nobody yet | the timber yard, the sick house's porch |
| O14 | Night camp lookout (−694.5, 180.5), y 65, on the mountain pass (built: `NIGHT_CAMP_CONCEPTS.md`) | nobody; a log and stacked stones say somebody did | the convoy's fire and tents, the ruins across the gorge, the stone bridge, a little of the rock arch. The start of the hidden way to the arch is not seen from it |

---

## Sightlines to protect

Full list with coordinates in `spatial.json` (`sightlines`). Checked by `area_views.py check`.

| Id | From → to | Status | Why |
|----|-----------|--------|-----|
| S1 | Tents (15, 28) → ruins | clear | The ruins ridge must read from the tents |
| S2 | Camp square → arrival gate | clear | Square sight lane (also to the wilderness opening and inner gate) |
| S3 | Player's hut door → hunter's fire | **blocked** (palisade bank) | See finding 6: decide |
| S3b | Broken stretch (3, 50) → hunter's fire | clear | The fire through the gap |
| S4 | Docks → hunter's fire | clear | Night freedom from the docks |
| S5 | Arrival gate → fort tower | clear | The arrival reveal |
| S6 | Camp square → fort tower | clear (over the Company yard, built 2026-12-29: nothing there passes y 5.7) | The Company watches the square |
| S7 | Docks → east waterfall | clear | If L3 is built |
| S8 | Hunting camp → NW watchtower | clear (lane in `wilds.json`, 22 m cleared at the camp) | The high loop's goal, between the trunks |
| S9 | Player's hut → ruins | clear | The first vista is seen from home |
| S10 | Quarry opening (58, −6) → the Tooth | clear (25 m verge) | The wilds' landmark from the camp's east gate |
| S11 | Ford (95, −24) → the Tooth | clear (corridor in `wilds.json`) | The landmark from the road, where the hollow's track leaves it |
| S12 | Tooth top → fort tower | clear | The Company is seen from the vista |
| S13 | Ford (95, −24) → cave stream falls (111, −86) | clear (stream's tree-free band) | White water under the scarp draws the walk up the stream to the cave |
| S14 | Gang house balcony (45, 56) → stele row | clear (checked by eye in the B4 capture: the stele and row stones 2–4; stone 1 stands behind the stele from there) | The row reads from the camp as made things in a line |
| S15 | Stele point (120.5, 10.2) → ruins arch | clear | The row points at the ruins: the old world's two places answer each other across the lake |
| S16 | Off the quarry road (80, −98) → the old beech | clear (lane in `wilds.json` → `wood`, checked by eye) | A bare giant over pale straw in a dark wood: the invitation, and the warning, of the wolf meadow |
| S17 | Meadow hilltop (103, −138) → fort tower | clear (lane in `wilds.json` → `wood`) | The Company watches the wolves' ground too |
| S18 | Wood road (−140, 5) → charcoal smoke | clear (three `low` lanes: only standing trees felled) | The wood road had no landmark at all |
| S19 | Wood camp (−224, −8) → charcoal smoke | clear | The camp sees who works beyond the line |
| S20, S21 | Arrival road (−300, 92) and (−160, 85.5) → old watchtower | clear | The arrival road had no landmark by day before the fort is revealed |
| S22 | Last bend of the Halt's stream (−59, −328) → the Halt's fall | clear (lane in `wilds.json` → `hollow`) | The way up shows before the door does |
| S29, S31, S34 | Corner of the arrival road (−330, 37), outside the arrival gate (−42, 38), fort tower's top → landslide scar | clear (S31 is measured outside the gateway: in it, the palisade hides the scar) | The blocked way out can be pointed at |
| S30, S32, S33 | The same corner, the camp square, the arrival road's last stretch (−100, 70) → the gap in the north wall | clear | The notch in the skyline: the river's way out |
| S35 | Log bridge (−73, 246) → the landslide | clear | The rubble's first close sight |

---

## Verticality and layers

The camp is a stack. Each layer has its owners and its ways between layers.

| Layer | y | Places | Ways up / down |
|-------|---|--------|----------------|
| Underground | below 0 (tunnel floor −1.7) | warehouse cellar and side room, smuggling tunnel, gang basement | hatch, dock door, hidden door |
| Under the fort | 0.3 – 5.2 | dungeon room and corridor, undercroft | the guarded archway in the west bank, ladders up into the keep |
| Fort dungeon (built 2026-12-30) | 0.3, and −7 under it | gallery, lock-ups, the willing men's hall; below: cells, workroom, study | the gate from the dungeon room, a stair from the shelter in the bailey; a stair and a ladder between the two levels |
| Water and decks | −2 … 0 | lake, docks, gang deck and pier, barge | swim, walkway, pier |
| Camp ground | 0 – 1 | tents, square, pit floor, compound | — |
| Raised camp | 1.2 – 6 | punishment stage, mafia decks, boss overlook, gang house floor, warehouse ramp | stairs, ramps |
| Fort | 10 | fort, outcrop, hoist rim frames | fort ramp + cart gate, ruin-pillar foot entrance, the dungeon and the keep's ladders, hoists (later) |
| Tower | 14.5 – 24.8 (top 26.6) | the keep's guardroom, upper room, watch room, roof | ladders from the undercroft; two doors onto the wall-walks |
| Under the scarp | 7.6 – 20 | spider cave: stream tunnel, chamber, pool gallery and alcove (floor 9), ancient side room (12), ancient slot (13), chimney ramp to the scarp top (20) | the stream bed in, the 4 m drop from the slot (one-way), the jump from the slot to the door stub (one-way, 1 m down), the room's floor breach into the pool gallery (one-way), the chimney ramp out |
| The Halt | 12 – 48 | pool, plateau, lookout | the barred door, a ladder; down off the rim |
| Highlands | 11 – 56 | ruins lip, quarry terraces and top, NW plateau, SW highland | trails; the quarry's top by the goat track only |

Rules for later passes:
- **One hard way up, one fast way down** per highland and per Company height (fort, quarry lookout, ruins).
- **Ways up are where the Company is not looking**, or through it (the ramp, under the fort's west wall, is exposed on
  purpose).
- **Water is the soft landing**: drops into the lake or the river are the fast ways down by the camp (gang balcony,
  ruins scarp towards the river).
- **Roofs stay out of reach** where they would short-cut a wall (hut ridges under y 3.6, barracks props under 1.2 m:
  `STARTING_TOWN.md`). A climbable route over a wall is designed, never accidental. Known exception: between the Company yard and the side entrance,
  rocks old and new and the bare slope beside them give jump routes up the fort's cliff to the foot path (`Prefabs/World/CompanyYard/CLAUDE.md`).

---

## Paths and loops

- **North arm (terrain and massing 2027-01-01, `spec-area-1-design-north-arm`, numbers in `north-arm.json`):** the river leaves the valley through the old beeches and a gap in the north wall, where a
  landslide closes it to boats. The hunters' high loop crosses it on a fallen beech (30 m, 8 m over the water). Second dry way: the rough way round the head of the water, under the landslide
  (rough way end to end: 24 s at a run). In the south the loop goes down one landing, swims 24 m and comes up the other. Two landings on each bank let out whoever falls in.
- **Camp loops (exist):** daily path (hut, canteen, latrine), morning commute (hut, square, inner gate), night path (pit,
  wilderness opening, bank, docks). Each skirts the square; keep it so.
- **Company yard (built 2026-12-29):** the crossroads of the Company half, outside the inner gate: store, tavern lane, fort road, quarry road and the fort's foot
  path meet on the muster ground. The well and the tailor's window are its two stops.
- **Quarry road wilds loop (built 2026-12-09):** quarry road → ford → up the stream bed (no jump, no swim) → cave
  mouth → chamber; out by the ancient slot and the chimney ramp to the scarp top by the Tooth, back down the quarry road.
  The slot drops into the chamber one way (4 m), so the cave is also a fast way down from the Tooth.
  Inside (built 2026-12-10): the ancient side room is entered only from above (chimney → slot → jump to the stub →
  corridor) and left through its floor breach into the pool gallery: a find for whoever came in the back way.
- **Second ways round the gates:** tunnel (warehouse cellar ↔ gang basement), swim round the gang fence, the
  rocky way behind the gang house up to its balcony, the goat track into Ruins 2. The fort's second way in is the dungeon
  archway (built 2026-12-22, guarded day and night). Still to design: the hoists, and a way past the arrival gate.
- **Valley loop (proposed):** today each work site is a dead-end spoke from the camp. Link the highlands into a
  ring the player discovers: hunting grounds → NW plateau (V4) → back along the river; ruins ridge (V1) → ridge path
  east → river source (L3) → across to the quarry plateau (V2) → down the quarry road. Each link is a ridge path or a
  crossing found by looking from a vista.
- **Quarry terraces (built 2026-12-26):** fir path → woods path up the shelves south of the pit → lookout over it → quarry floor; quarry road → heights path round the
  north side → east shelves and their lookout; a third trail in the goat gully. Eleven clearings on the way, empty today: places for finds.
- **The Halt (massing 2026-12-26):** dark glade → five stone piles → stream → barred door → plateau → lookout. A dead end on purpose, with a fast way down: off the rim beside the fall, 10 m into the pool's gully.
- **Fir loop (built 2026-12-22):** wood camp → charcoal clamp → dark glade → wolf meadow, 446 m, 111 s walking, no jump. It
  joins the wood road's dead end to the quarry road wilds through the darkest place of the valley.

---

## Priorities (what to do next, ranked)

Items 1, 2, 4, 5 and 7 change terrain or forest that is still blockout: settle them in the valley design pass first,
then build them site by site.

1. **V1 ruins lip:** steepen the camp face, the back stair, the arch approach, the seat. It turns an existing landmark
   into the first earned view (terrain sculpt + the ruins dressing; a `/world:build-site ruins` pass).
2. **Vista clearings:** teach the terrain tool to keep trees out of each vista's cone and each sightline corridor
   (it already keeps trees off the goat track and roads); drive it from `spatial.json`.
3. **L3 waterfall:** the east pole; cheap and seen from everywhere.
4. **V2 quarry lookout:** with the quarry art pass; gives the quarry road a landmark.
5. **L7 / V4 watchtower + S8 corridor:** done as massing 2026-12-22 (`spec-area-1-design-old-beeches`).
6. **Decide S3:** whether the player's hut frames the hunter's fire.
7. **V3 fort tower:** done 2026-12-22 (`spec-area-1-fort-keep-interior`); its reward and fast way down are still open.

**Quarry road wilds sites queue** (graybox built 2026-12-09, `spec-area-1-design-quarry-road-wilds`; footprints and
levels in `wilds.json` and `layout.json`), each ready for `/world:build-site <site>`:

- `cave` (remade 2026-12-09, `spec-area-1-design-cave-stream`): natural lower part from the Blender shell
  (`Art/Environment/Cave/Source~/build_cave_shell.py`: stream tunnel from the mouth (120, −112), chamber floor 9 with
  the spring pool), ancient upper part from Sites (block and slot, floor 13, one-way 4 m drop; chimney ramp with rope
  and timber steps; cut-block exit at the Tooth's foot). Must hide everything but the mouth and the chimney exit. Needs
  its own light and look volume, pack rocks and stalactites over the shell, a mouth that hides the stepped fill
  columns, and the brood mother. Pack pieces may stand in for the ancient parts (direction open).
  **Built 2026-12-10** (`spec-area-1-spider-cave`, `Art/Environment/Cave/CAVE_CONCEPTS.md` → As built): larger shell
  with two passages, modelled cut stone, side room and collapse field, pack rock, slot light and look volume. Left:
  the brood mother, loot in the room, sound, a clock-driven slot light.
- `cave-stream` (built 2026-12-10, `spec-area-1-wilds-stream`): flow water, pebble bed, rocks and ferns, the white
  cascade under the scarp (S13's target). Left: sound, wading splashes. Keep the bed walkable and no deeper than the knee.
- `ford-and-footbridge` (built 2026-12-10, same spec): open shallow ford on the quarry road at (95, −24), trestle
  footbridge bank to bank at (94.5, −16.3). Left: wheel ruts and gravel on the road's approaches.
- `tooth`: 12 m crag, ledges, cairn and cache; vista V6. Must stay under the fort tower's read from the camp.
- `runaways-hollow` (110.5, −68), `gibbet-and-road-dressing` (gibbet (75, −20), broken cart (125, −41)).
- `wolf-meadow` (built 2026-12-22, `spec-area-1-wolf-meadow`, `Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md` → As
  built): the straw bowl round (63, −126), the old beech L11, the den at (87, −132), the drag trail from the farm, the
  hilltop overlook O10, and the first patch of designed forest (x 45..115, z −160..−95). The dead calf on
  the den's shelf followed the same day. Left: sounds,
  the same forest over the rest of the valley (region by region, `region-looks.md`).
- **Felling and Black Firs queue** (massing 2026-12-22, `spec-area-1-design-felling-black-firs`; trees, ground and path are
  final): `wood-camp`; `charcoal-clamp` (−135, −85), cleared 11 m round, smoke to y 40 must stay in S18 and S19, the path
  goes round it; `dark-glade` (−20, −222), cleared 14 m round, slope under 5°.
- **Old Beeches queue** (massing 2026-12-22, `spec-area-1-design-old-beeches`; trees, ground, brook, split beech, fallen giants
  and snares are final): ~~`hunting-camp` (32, 222)~~ built 2026-12-26 (`spec-company-hunting-camp`); `old-watchtower` (−334, 218), cleared 24 m round, top
  20 m, platform 12 m, must stay in S8, S20 and S21; `back-valley` (−296, 304), cleared 15 m round and left empty, after the
  elite's spec; `hunters-fire` (−24, 109).
- **North arm queue** (massing 2027-01-01, `spec-area-1-design-north-arm`; terrain, water and trees are final): `landslide-and-scar` ((−150, 396) and (−96, 384); the rubble fills the gap wall to wall, its
  crest and both flanks were searched for climbs: nothing may be added that helps up, search again after the build); `log-bridge` ((−58.5, 243.5) → (−88, 249), top y 7.6, a barge 2.6 m high passes under it);
  `rapids` ((−478, 133), at the pass's foot).
- **The Halt queue** (massing 2026-12-26, `spec-area-1-design-the-halt`; terrain, stream and paths are final): `the-halt`. Must stay hidden from every vista, its fire below the rim. The plateau lies
  in the wall's shade all day and reads very dark: its look needs light of its own that no vista sees. The 75 m back wall is stretched texture until rock covers it.
- `lake-shore` (built 2026-12-10, `spec-area-1-wilds-lake-shore`, `Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md` →
  As built): the stream's inlet, the fishing cove on a gravel shelf at (109.6, 11.4), the stele point (headland to
  3.4 m at (120.5, 10.2)) with the stone row L10, broken banks with two beaches and a knoll. The cove's middle shows
  from the fort tower's top; fishing there is legal for now (decided 2026-12-23), so it needs no hiding.
  Left: who fishes there and when, fishing gameplay, sound.
- Follow-up specs: rat prefab, brood mother (today `Enemies/WildsMarkers` capsules); harvestables. **Wolf pair done**
  (2026-12-21, `spec-wolf-pair-meadow`): `Enemies/MeadowWolves`, two `Monster_FantasyWolf Variant` resting on the
  den's shelf since 2026-12-22. Left: sounds.

---

## Use in `/world:build-site`

- **Step 0:** read this doc and `spatial.json`.
- **Step 1 (survey):** run `python3 Tools/World/area_views.py check` and note every landmark, vista, overlook or
  sightline whose line crosses or ends at the plot.
- **Step 2 (program):** say what the place adds to the space: its silhouette from the camp and from the nearest vista,
  its high point and who uses it, its second way in, what it adds to a loop. Add any new landmark, vista or sightline
  to `spatial.json`.
- **Step 4 (views):** one capture from the nearest vista or landmark line looking at the plot.
- **Step 7 (docs):** update this doc's tables and rerun `check` and `map`.

---

## Method

`Tools/World/area_views.py` (Python: `UnityPy`, `numpy`, `matplotlib`) reads the committed terrain asset: heights,
tree instances. `check` tests every entry of `spatial.json`, `eye X Z [EYE] [CLEAR]` reports what one spot sees, `scan`
finds the best viewpoints in a box, `map` draws the map above. The tree size is a guess (10 m × heightScale, radius
2.5 m), and palisades and buildings are not modelled: treat a "clear" line as a candidate, and confirm it with a
camera capture from the eye in Unity before building on it.
