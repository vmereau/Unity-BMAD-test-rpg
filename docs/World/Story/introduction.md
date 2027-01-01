# The introduction: the road to the camp

> **Status: in design** (started 2026-12-30). Replaces event-001 as built (`ArrivalSequence`: escort from the gate, Brossard's speech, the beating
> of Fabien, Hobb's briefing), which stays in the game until this is built. Only what Valentin has decided is under *Settled*.
> Story rules: [story-rules.md](story-rules.md). Main story: [story-spine.md](story-spine.md) (event V1).

## Settled

*All Valentin, 2026-12-30.*

**Start**

- The game starts on the road, before the camp. The player travels with the escort that brings men and material to the camp.
- They come from the mountain pass, at the valley's west end.

**The road**

- It climbs along a gorge, with the water far below.
- It turns like a mountain road, but carts can use it: never too steep.
- The first corner is a vista point over the camp and the valley.
- The terrain is extended to the west by a second one. That work has its own session.
- **Why the road and not the river:** people and goods normally take the river. The river leaves the valley to the north, through a gap in
  the mountains. A recent storm brought down a landslide that closes the gap and has to be cleared, so this convoy takes the road. The player sees the bare rock of the
  slide from the corner with the view. (Until 2027-01-01 it lay in the pass's gorge, whose stream no boat could ever climb.)
- **Until the slide is cleared, the docks are on hold** and goods go by the road, which stays the camp's supply route after the introduction.
- **A cinematic before the gameplay** explains the storm, the blocked river and why the convoy takes the road (the user, 2026-12-31). Sergeant Hartmann no longer
  does. Not made yet: until then only Lorenz and one bark on the road say it.
- **The workers' belongings travel with them** on the convoy's wagon (the user, 2026-12-31). At the camp it goes to the docks to be unloaded, and the belongings
  quest starts there, not on the pass.
- **The plan of the pass is agreed** (map: `../Areas/area-001/mountain-pass-plan.png`, drawn while the landslide still lay in the gorge, spec: `spec-area-1-design-mountain-pass.md`, approved, nothing built).
  In the convoy's order: a mountain road that comes round a bend out of the snow (the tunnel first planned was dropped by the user, 2026-12-31), the night camp, one stone bridge built by the Company on far older footings,
  the corner with the view, a hairpin above the rapids, the valley, the camp's gate. 1,136 m, about 6 min at a walk.
- The ruins stand across the gorge. **One way there and back** (the user, 2026-12-31): a way in hidden behind rocks by the road, a natural rock arch over the
  gorge, then a ledge the storm broke, crossed by jumping from stone to stone. It replaces the old broken bridge, its gallery and the ledge from the stone
  bridge (`spec-area-1-rock-bridge.md`).

**The evening**

- The escort stops for the night somewhere in the mountain. The player learns most of the controls there.
- The tutorial is interactive and invisible: the player learns by doing things that belong to the evening.
- A few activities follow one another. Some are optional.
- They also teach how unforgiving the game is, and that talks have several choices which lead to different paths and outcomes.

| Activity | What it teaches |
|---|---|
| A small, organized, friendly fist brawl | Fighting |
| A fellow worker wants to look into some strange ruins near the night camp. It leads to some loot, and to his death | Exploring, danger |
| A chance to steal | Sneaking, crime |
| A chance to eat and to heal | Food, health |

**The worker and the ruins**

- **He dies in every case.** If the player refuses to come, he goes alone and doesn't answer the roll call in the morning.
- What varies: what the player saw, what they took, and what they tell the sergeant.
- **The sergeant doesn't care.** It is the first sign that workers are expendable.
- **If the player comes, he falls.** He jumps first, over the drop, the stone gives way, and he falls into the gorge.
- **The goblins are left for the player.** The player can turn back, or jump the gap the rock has left and go on to the loot, which two or three goblins guard. They can be
  avoided or fought.
- **His body can be found after the introduction,** in every case: below the broken ledge, reached on foot from the valley, up the rapids and
  the bed of the gorge. He carries some basic loot and maybe a note with a touching story about him. Nobody sends the player there.
- To keep it fair: the stone shows cracks before he jumps, and a player who jumps at the same place runs the same risk.

**What the camp is** (decided earlier the same day)

- Nothing holds the workers there but the wild and their lack of skill to live in it.
- A man who doesn't work isn't paid, is moved to the Wretches' Corner, or is sent to the fort. Nobody is beaten for poor work.

## Measured

*From the terrain asset with `Tools/World/area_views.py`, 2026-12-30. Buildings and rocks are not modelled.*

- The valley's terrain ends at x = −500. The road leaves it at (−500, 92), 5.7 m high, and is nearly flat from there to the camp. The pass's stream comes in at
  (−500, 135), water at −2 m. The arrival gate is about 460 m from the edge.
- **The vista doesn't exist yet.** Tested at the edge and up to 70 m inside it, 15 to 80 m high: the forest hides the camp square and the arrival
  gate from every point. Above about 45 to 60 m only trees are in the way, so the view needs that height and a cut through the forest.
- Day fog leaves about 22 to 25 % of the contrast at that distance: shapes and lights, no detail.
- Climbing 45 m at a 10 % slope takes 450 m of road. The pass is too short for that in a straight line: the road needs hairpins, or a longer way.
- The road ends south of the river (z 92 against z 135). With one bridge it comes from the north bank, with two it starts and ends on the south bank.
- **Falls:** nothing up to 11 m, then 4 damage per metre. A new player (40 HP) dies from 21 m. A man who dies of a lower fall in front of the player
  would break the game's own rule.
- **Goblins** (chosen): the lore already has them ("creature tribes, goblins and others", displaced by the Company, `narrative-design.md`). The creature pack in
  the project has a goblin and a kobold with their clips. None is in the game: it needs a sheet first (`/creatures:design`).
- **Ruins:** their look isn't decided. Pack pieces may stand in until then (`Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md`).

## Constraints

- `WorldFact_Arrival_Done` opens Fabien, *The Warden's Errand*, two topics each of Brossard, Tellier and Stefan, Esteban's snares, and Brossard's
  glossary entry. It has to be set at the end of the new introduction, whatever the player did.
- The five origins must work. The belongings are on the convoy's wagon (`../player-origins.md`).
- The war closes the pass just after the player's batch (`story-spine.md`).
- Skippable on a second game. Saving must work during the evening (`ArrivalSequence` blocks it today). No invisible walls.
- What later parts remember of it: three facts at most (S3).

## Open

- About 20 game texts still say that barges come and go (proposed as their own task by the pass's session). Rocco's night run needs another way out for its goods.
- The cinematic before the gameplay: its pictures, its text, its length.
- What the ruins say about the ancients (`story-spine.md`, Mystery 2 and D5).
- What each activity changes later, and which facts are kept.
- The worker's name, his loot, and his note.
- How far a player who slips past the sentry at night may go: the road to the camp is open from there.
- The order of the evening, the cast, and who of them stays in the camp.
- How the keys are shown without looking like a tutorial.
- The arrival at the camp: whether anybody is still punished on the stage, who welcomes the player, Hobb's part.
- How the introduction is skipped.
