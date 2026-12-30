---
title: 'Hurting or killing Company livestock is a crime'
type: 'feature'
created: '2026-12-29'
status: 'draft'
context:
  - '{project-root}/docs/World/Creatures/Ox.md'
  - '{project-root}/Assets/_Game/Scripts/AI/PERCEPTION.md'
  - '{project-root}/Assets/_Game/Scripts/AI/RELATIONS.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The farm's oxen, cows and calves can be hit, killed and searched in front of the reeve, the field hands and the farm watch, and nobody
reacts. The game says these animals are worth more to the Company than its workers, then shows the opposite.

**Approach:** A blow on an owned animal is an incident, sent through the witness system thefts already use. The first one seen gets the player chased
and told off. Going on after that, or killing an animal in sight, starts a fight with the Company's people. Taking the meat or the hide from the
body is a theft like any other.

## Boundaries & Constraints

**Always:**
- Only what is seen or heard counts, through the existing witness rules. No witness, no consequence, now or later.
- The player's own blows only: a stray arrow of the player counts, a blow by anybody else doesn't.
- One incident per animal and per few seconds: a combo is one crime, not four.
- Lines say plainly what the player did ("You hit the Company's ox"), in the voice of the speaker.
- Animals stay passive: no fighting back, no running.
- New enum values are added at the end (`TheftKind`, `BarkKind` are serialized).

**Ask First:**
- Whether a killed animal must also be paid for in gold (*Design Notes*, open question 1).
- Whether a killing lowers the player's standing with the Company (open question 2).
- Any new voiced line (recording costs ElevenLabs credits).

**Never:**
- No murder: no fine record, no Shunned, no expulsion, no `MurderFight` for an animal.
- No crime for wild creatures, and none for an animal without an owner.
- No new detection system and no second list of witnesses.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Seen blow | First blow on an ox, a field hand looks on | They come and tell the player off; the ox lives | N/A |
| Goes on | A second blow, seen by somebody who already told the player off within the repeat window | Fight, by the rules of a repeated trespass | Witness who can't fight: tells off again |
| Seen killing | The blow kills the animal in sight | Fight at once, no telling-off first | Same |
| Unseen | Blow or killing with no witness | Nothing | N/A |
| Combo | Four blows in two seconds on one ox | One incident | N/A |
| Meat taken in sight | The player searches the body, seen | The usual theft: chase, give it back or fight | N/A |
| Meat taken unseen | Same, nobody looks | The goods are stolen goods, like any unseen theft | N/A |
| Already fighting | A witness is in a fight with the player | No second reaction | N/A |
| Reload | Save after a killing, load | The body and its loot are back, no new incident | N/A |

</frozen-after-approval>

## Code Map

- `Scripts/AI/Livestock.cs` -- the animal's behaviour; knows it is hit, would raise the incident
- `Scripts/AI/EntityHealth.cs` -- `ApplyDamage` has the attacker; `HealthChanged` doesn't carry it, so a `Damaged(attacker, killed)` event is needed
- `ScriptableObjects/Events/GameEventSO_TheftCommitted.cs` -- `TheftKind` and `TheftCommittedData`; ids from `TheftIds.Next()`
- `Scripts/AI/EntityBrain.cs` -- `HandleTheftCommitted`, `TransitionToPursuing`, `TransitionToConfronting` (line by kind), `StartBrawl`
- `ScriptableObjects/Entities/NPC/WitnessProfileSO.cs` -- line sets per kind; `BarkKind` for the voice
- `Scripts/World/Ownership.cs` -- owner of the goods; resolves its kind from a sibling component and doesn't know `EntityPresence` yet
- `Scripts/AI/EntityPresence.cs` -- opens the body as a container; has to report the theft for an owned animal

## Tasks & Acceptance

**Execution:**
- [ ] `EntityHealth.cs` -- raise `Damaged` with the attacker and whether it killed -- the only place that knows both
- [ ] `GameEventSO_TheftCommitted.cs` -- append `TheftKind.Livestock` and a `killed` flag -- the incident's kind
- [ ] `LivestockCrimeRules.cs` (new, pure) -- one incident per animal and window; telling-off or fight -- testable
- [ ] `Livestock.cs` -- owner, event channel, raise the incident on the player's blow -- the source
- [ ] `EntityBrain.cs` -- lines for the new kind; repeat and killing go to `StartBrawl` -- the reaction
- [ ] `StealthConfigSO` -- incident window, repeat window -- no magic numbers
- [ ] `WitnessProfileSO.cs` + `Data/` line sets -- alert and telling-off lines for livestock -- text only, no recording
- [ ] `Ownership.cs`, `EntityPresence.cs` -- the body of an owned animal is an owned container -- meat and hide are stolen goods
- [ ] Prefabs `Monster_Ox / Cow / Calf Variant` -- owner Tellier (`NPC_FarmReeve`) -- who it is stolen from
- [ ] `Tests/EditMode/LivestockCrimeRulesTests.cs` -- the matrix rows that need no scene

**Acceptance Criteria:**
- Given the farm at work, when the player hits an ox in front of a field hand, then they come over and name the ox and the blow.
- Given that telling-off, when the player hits it again within the window, then the Company's people nearby fight, and the player is not Shunned after it.
- Given nobody in sight, when the player kills a calf and takes the hide, then no one reacts, and the hide is marked as stolen.
- Given a wolf or a rat, when the player kills it in front of a guard, then nothing changes from today.

## Spec Change Log

## Design Notes

A witness who sees the theft system's sight geometry sees the *player*, not the animal. That is right here too: the crime is who struck.

`AreaLaw` makes law members defend NPCs in a brawl, and a passive animal starts none. So the reaction has to come from the witnesses, not from mutual
defense.

**Open questions for approval**
1. **Gold.** Proposed: none in this spec. A killed animal could be a debt to Tellier (for example 40 gold an ox, 15 a calf) instead of a fight; that
   needs a dialogue topic.
2. **Standing.** Proposed: no change. The fight is the consequence.
3. **Who may fight.** Proposed: only those with a combat style, as for trespass. Field hands without one shout and stay.

## Verification

**Commands:**
- EditMode `LivestockCrimeRulesTests` and the existing theft, trespass and brawl suites -- expected: all pass

**Manual checks (if no CLI):**
- Play the four acceptance criteria at the farm, by day, with the farm watch on its round.
