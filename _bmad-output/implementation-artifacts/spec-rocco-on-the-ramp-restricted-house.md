---
title: 'Rocco guards his door from the ramp, and the gang house is off limits'
type: 'feature'
created: '2026-12-30'
status: 'done'
baseline_commit: '50a61084de4a8349c74d5768ffccc9e6b9d3fd3f'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md', '{project-root}/Assets/_Game/Prefabs/World/GangHouse/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Rocco spends the day inside the gang house and gives his work there, so anybody may walk in. For the robbery the house must be a place one sneaks into.

**Approach:** By day Rocco stands at the top of the ramp, before his camp door, facing the camp, and gives his work there. The room and the balcony become a restricted area, for everybody and at any hour.

## Boundaries & Constraints

**Always:**
- Rocco's day spot (06:00–18:00) moves to the top of the ramp. This replaces, in `spec-rocco-two-chests-gang-house.md`, "Rocco keeps his spot and turns to the lake wall, both chests in his view". His evening at the gang fire does not change.
- One restricted area over the room and the balcony; owners Rocco and Ketch; no hours, never legal, also for a member of the gang. The usual rule applies: one warning, then a fight if caught again within 24 hours.
- The ramp, the place where the player stands to talk to Rocco, the deck, the walkway, the basement and the rocky way stay outside this area.
- An owner hears a trespasser who walks or runs, not one who sneaks. Ketch, on the deck, hears steps on the balcony above him.
- Every text that sends the player to Rocco "in the gang house" by day says he is in front of it.

**Ask First:** moving Rocco off the ramp if Ketch can't get past him; changing Ketch's post; changing any recorded line.

**Never:** build the robbery, its scene or its facts; rewrite Fabien's lines (another session does); move the chests; change the house's model; commit, stash, reset or switch branches.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First talk by day | A stranger walks up the ramp | Talks to Rocco, no warning | N/A |
| Hand-in by day | Any gang quest, on the ramp | Done as before, no warning | N/A |
| Walks on the balcony, by day | Ketch is on the deck | He hears, comes and warns | Second time within 24 h: fight |
| Sneaks on the balcony | Same | He does not react | N/A |
| Walks in the room, by day | Rocco is on the ramp | He hears within 4 m (9 m when the player runs), turns and warns | N/A |
| Goes in at night | Rocco and Ketch are at the gang fire | Nobody reacts | N/A |
| Rocco or Ketch walk to their posts | Any hour | They do not react to the area | N/A |

</frozen-after-approval>

## Code Map

House frame: +z = camp. Room x −4.5..4.5, z −3..3; balcony z −4.5..−3; ramp x −2.8..−1.2, z 3..7; camp door x −2.55..−1.45.
- `Quests/HiddenStashQuest/Brann_DaySpot` (scene) -- now at local (−1.3, 0, 0.2)
- `RestrictedAreas/RA_GangBasement` (scene) -- the model for the new area; `RestrictedArea._ownerEntities`
- `Tests/EditMode/RoccoChestsDataTests.Rocco_HasAThiefAtEitherChest_InHisView`, `GangHousePrefabTests.BrannSpot` -- check the old spot
- `Data/Quests/{CompanyPaper,CrewLedger,GangNightRun,GatePayment,SmugglersTunnel}`, their specs, `quest-directions.md` -- "By day he's in the gang house on the lake shore"
- `Text_GangDoorman_Greeting` -- "Rocco's inside if you want him."; no recording points at it

## Tasks & Acceptance

**Execution:**
- [x] `StartingTown.unity` -- move the spot; add `RestrictedAreas/RA_GangHouse` (two boxes: room, balcony; floor to eaves) -- the house is off limits, its door guarded
- [x] The five quest assets, their specs, `quest-directions.md` -- "By day he stands in front of the gang house on the lake shore"
- [x] `Text_GangDoorman_Greeting`, his sheet and folder file -- "Rocco's out front if you want him."
- [x] The two test files -- the spot is on the ramp, outside the area, facing the camp; the chests, the room and the balcony are inside; the deck, the ramp and the rocky way are outside; both owners
- [x] `HiddenStash.md`, `GangHouse/CLAUDE.md`, `STARTING_TOWN.md`, `StashOwner/CLAUDE.md` -- Rocco's day and the area

**Acceptance Criteria:**
- Given a day in Play, when a stranger talks to Rocco and each gang quest is handed in, then no warning is given.
- Given Rocco at his spot, when Ketch chases a trespasser into the house, then he gets past Rocco on the ramp.
- Given Rocco on the ramp or on the grass beside it, when the player takes the rocky way, then he does not see them.

## Design Notes

**Measured on 2026-12-30:**
- The ramp is 1.6 m wide and an agent 1 m: nobody walks past Rocco in the middle of it without pushing. No routine but his own uses it by day; Ketch would, in a chase.
- From the ramp's top the rocky way is hidden, but for a standing head at the pocket's mouth, 8.5 m away, behind his back or side; his sight range is 8 m.
- For the robbery's scene: the grass on the chimney side of the ramp sees neither the way nor the room. On the other side, the camp door and the balcony door line up: Rocco would see straight through the house.
- Rocco at the ramp's top hears a walker only 4 m away. That covers the locked chest by the door, not the two others (about 5 m); Ketch below hears the balcony's middle and the food chest, not the whole room.
- Two figures of the matrix are corrected by the code: a runner is heard at 8 m, not 9 (hearing never passes the sight range), and every radius is halved through a wall or a floor. The table in `GangHouse/CLAUDE.md` (Off limits) has who hears what, and when.

## Spec Change Log

- 2026-12-30, review: the matrix row "Goes in at night, nobody reacts" is true from 21:00 to 02:00 and from 03:00 to 06:00 only. Ketch never goes to the gang fire: he stays on the deck until 21:00 and is in the basement from 02:00 to 03:00. Seen in Play: a walker on the balcony's middle at 19:00, and in the room at 02:30, brings him up. Built as approved (his post is "Ask First"); put to Valentin.
- 2026-12-30, review: Rocco's unrecorded line after the night run promised "My door's open to you, newcomer, and the tunnel with it", which the area denies: now "The tunnel's open to you, newcomer."

## Suggested Review Order

1. `StartingTown.unity`: `HiddenStashQuest/Brann_DaySpot`, `RestrictedAreas/RA_GangHouse` (select it: two orange boxes).
2. `Assets/Tests/EditMode/RoccoChestsDataTests.cs`: the spot, the area's shape and owners.
3. `Prefabs/World/GangHouse/CLAUDE.md`, "Off limits": who hears what, hour by hour.
4. The five quest texts, Ketch's greeting, `Text_StashOwner_RunReport`.

## Verification

**Commands:**
- EditMode tests, `Tools/Save/Validate Save IDs`, quest validator -- expected: no new failure. Result: 5,302 of 5,302 passed, save IDs valid, no quest error

**Manual checks:**
- Play: the seven rows above, Rocco's morning and evening walks, Ketch's chase

**Play results (2026-12-30):** talk on the ramp at 11:00, no warning; walking on the balcony, Ketch warned after 15 s; a second time, Rocco then Ketch fought; sneaking on the balcony and in the room, nothing; walking in the room, Rocco warned in 3 s; running, in 7 s; 22:00, nobody. Ketch passes Rocco on the ramp both ways (Rocco is pushed aside and steps back). Rocco's walks at 18:03 and 06:16 reach their spots. All along the rocky way he has his back to the player and rock between them. The six gang quests' hand-ins were not replayed one by one: they are the same talk at the same place, and no step of theirs needs the room.
