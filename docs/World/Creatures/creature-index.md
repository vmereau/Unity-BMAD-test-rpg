# Creature index

One row per creature. Rules: [bestiary-rules.md](bestiary-rules.md).

## What each creature asks (R2)

No two rows may give the same answer.

| Creature | Tier | What the player must do | Best tools | What doesn't work |
|---|---|---|---|---|
| [Giant rat](GiantRat.md) | T0 | Keep your back covered: five come at once | a slope or a rock behind you | standing in the open |
| [Wolf](Wolf.md) | T1 | Never take a bite unready: it knocks you down, and the second one is behind you | block, coming from above | crossing the straw in the open |
| [Goblin](Goblin.md) | T1 | Leave when it warns you, or draw one away from the other | sneaking, following it when it steps back | fighting both at once |
| [Darkness spider](DarknessSpider.md) | T1 | *Nothing of its own yet* | any | |
| [Mountain hare](MountainHare.md) | T0 | Get within bowshot unheard: it only runs | sneaking, one arrow | walking up to it, chasing it |
| [Ox, cow, calf](Ox.md) | T1 / T0 | Nothing: it is not an opponent. It never fights and never runs | | |

*Best tools* and *What doesn't work* are read from the data and from Esteban's advice, not played.

Data without a creature: `EnemyType_GiantViper` (T1, level 4) has stats and an old override controller, but no prefab and no place in the game. The
brood mother is a marker in the spider cave (`Enemies/WildsMarkers`). Each needs a sheet before it is built.

Planned group, not placed: three `Marker_Rats` in `Enemies/WildsMarkers` stand for giant rats near the hollow. They are not in the XP below.
Nor are the two goblins (60 XP) of the ruins across the gorge (`PassGoblins`): they stand on the mountain pass, outside Area 1's valley.

## Creatures and XP per area (R17)

Kill XP = level × 10. Update this when a group is added, moved or removed.

### Area 1 (`StartingTown`)

| Group | Creature | Count | Why there | XP |
|---|---|---|---|---|
| `Enemies/ShoreRats` | Giant rat | 5 | eat what Esteban's snares catch (*Rats on the Shore*) | 50 |
| `Enemies/MeadowWolves` | Wolf | 2 | guard the den and the farmhand's body (*One Calf Short*) | 100 |
| `Enemies/CaveSpiders` | Darkness spider | 3 | guard the cave, the way to its ancient side | 90 |
| `Quests/SealedPassage/GoatTrack` | Darkness spider | 3 | guard the other way into the ring | 90 |
| `Farm/Herd` | Ox, cow, calf | 9 (5, 2, 2) | the Company's teams and milk; not opponents | 0 |
| `MountainLife/Hares` | Mountain hare | 14 | game for the bow, on the pass, in the woods and by the fields; not opponents | 0 |
| **Total** | | **36** | | **330** |

Ravens and eagles (`MountainLife/Birds`) are scenery: no health, no sheet (`Scripts/World/FACT_OBJECTS.md` → BirdFlock).

Without quests, that is two level-ups (100, then 300 XP in total).
