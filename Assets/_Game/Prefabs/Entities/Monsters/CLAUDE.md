# CLAUDE.md — Assets/_Game/Prefabs/Entities/Monsters

> Loaded when Claude accesses files in this folder. Covers monster prefab structure requirements for hit detection.

---

## Monster Prefab Structure

### Current Monster: Monster_DarknessSpider

```
Monster_DarknessSpider Variant.prefab  (variant of Assets/_Game/Prefabs/Entities/Entity_base.prefab)
├── NavMeshAgent, EntityBrain, EntityHealth, PersistentID, EntityPresence, InventorySystem,
│   EntityMeleeAttacker (_hitboxes: Bite)  ← ROOT (Layer 6 Characters)
├── CreatureVisual        ← model + Animator + EntityAnimationEventReceiver (ragdoll bone colliders on Layer 6)
│   ├── …/cephalothorax/Hitbox_Bite  ← disabled trigger SphereCollider + WeaponHitbox (attacker side)
│   └── HitBox            ← trigger BoxCollider, Layer 7 CharacterHitbox — the hurtbox
├── InteractionCollider   ← trigger, Layer 8 Interactable (inherited from Entity_base)
└── EntityUICanvas        ← name / HP world-space UI (inherited from Entity_base)
```

### Monster_FantasyWolf Variant (spec-wolf-pair-meadow)

Built as a copy of the spider variant (still an `Entity_base` variant), spider model swapped for the pack's
`SK_FantasyWolf` (FBX children straight under `CreatureVisual`, so the clip paths match), `CreatureVisual` scale
**0.75** (the pack wolf is 2.9 m long), material `M_FantasyWolf` (URP Lit, pack), avatar `SK_FantasyWolfAvatar`.
- **No ragdoll.** `BodyBlocker` (root child, Layer 6, non-trigger `CapsuleCollider` along Z, r 0.3, h 1.7) keeps the
  player from walking through it — the spider gets that from its ragdoll bone colliders. Dead pose: the `Dead` state plays
  the death clip at its last frame (`DeadTime` motion time), so the body lies down even if it died culled out of view.
- `HitBox` (hurtbox) center `(0.02, 0.72, 0.02)`, size `(0.89, 1.20, 2.43)` in `CreatureVisual` space. NavMeshAgent r 0.45, h 1.2.
- `Hitbox_Bite` under `FantasyWolf_ Head` (no jaw bone) at the snout, `SphereCollider` r 0.24 (local, ≈ 0.18 m world),
  Pierce. Clip `Art/Characters/Monsters/FantasyWolf/Animations/fantasyWolf_bite.anim` (**Bite wind-ups** below, from
  `FantasyWolf@Bite`): head back, jaws open f6–f14, hitbox f16 (0.53 s) to f21 (0.7 s): the head snaps forward f16–f19 (snout
  1.14 m from the root at f17–f18), then dips low. `EnemyType_FantasyWolf`: `AttackRange` 1.6, `EngageStoppingDistance` 1.4
  (reach 1.14 + 0.24 + 0.1 + 0.3 = 1.78), `EyeHeight` 0.8.
- `MonsterRest` on the root: lies at its scene spot while Idle (`Scripts/AI/CLAUDE.md` → Monster rest).
- Loot (spec-wolf-loot): `InventorySystem._startingItems` = `Item_WolfPelt` ×1 + `Item_RawWolfMeat` ×2 (fixed, no skinning
  gate; data in `Data/Items/monsters/fantasy_wolf/`). The variant also carries the spider's old item overrides — write the
  list through `SerializedObject`, never by YAML. `EntityHealth._blood` = `Blood_Human`.

### Monster_GiantRat Variant (spec-giant-rat-monster)

Copy of the wolf variant with the pack's giant rat, `CreatureVisual` scale **0.9** (dog-sized, back at a man's knee: `spec-giant-rat-size`), agent r 0.42, h 0.9.
- `BodyBlocker` = `BoxCollider` (0.5, 0.95, 1.5) + `LivingBodyBlocker`: see the checklist below.
- Clip `Art/Characters/Monsters/GiantRat/Animations/giantRat_bite.anim` (**Bite wind-ups** below, 0.93 s), reared up f5–f8, hitbox on f11–f17 (0.37–0.57 s), Pierce; the snout reaches 0.82 m, so `AttackRange` 1.32, `EngageStoppingDistance` 1.15, `EyeHeight` 0.52. Change the scale: change these too.
- `EnemyType_GiantRat`: level 1, 20 HP, 6 damage (`_bmad-output/balance.md`): about 3 HP a bite on a new player.
- Loot: `Item_RawRatMeat` ×1 (`Data/Items/monsters/giant_rat/`), roasted with `Recipe_RoastedRatMeat`.
- Placed: `/Enemies/ShoreRats` (five), each with its own `KilledFact`.

### Monster_Goblin Variant (sheet: `docs/World/Creatures/Goblin.md`; first pass, not placed, not played)

Copy of the rat variant with the pack's goblin (two daggers), `CreatureVisual` scale **0.86** (1.29 m), agent r 0.35, h 1.3.
- **Own controller** `Art/Characters/Monsters/Goblin/Goblin.controller`, a copy of `EntityBase.controller` with the same clip slots: a change to `EntityBase` must be made there too.
  It adds `BackStep` (Speed 1.9–3.2) and `Plunge` (attack triggered with Speed > 2.6; slower = the `Attack` state, the double cut). Walk, run and back step play at `Speed` / the clip's
  own pace at scale 0.86 (1.04, 3.51, 1.46 m/s): change the scale, change these.
- Clips in `Art/Characters/Monsters/Goblin/Animations/`, written once by script from the pack's (not in `MonsterBiteBuilder`): windows `DaggerR` 0.47–0.63 s and `DaggerL` 0.80–0.95 s
  (double cut), `DaggerR` 0.54–0.69 s (plunge). Blade tips reach 1.04–1.17 m, so `AttackRange` 1.35, `EngageStoppingDistance` 1.05.
- `EntityCombatTactics` + `CombatStyle_Goblin`: the only monster that circles and backs off. `MonsterRest` is there but **off**: enable it on the instance that must sleep.

### Livestock: Monster_Ox, OxStalled, Cow, Calf Variant (spec-ox-livestock)

Passive farm animals. `Livestock` (`Scripts/AI`) replaces the brain: **removed** from the variants are `EntityBrain`, `NavMeshAgent`,
`FactionMember` (it logs an error without a faction), `EntityPerception` and `EntityStance`. `EntityHealth`, presence, loot and `SaveableObject` stay.
- Cow and OxStalled are variants of Ox. OxStalled eats from a manger (`OxStalled.overrideController`), doesn't roam, and carries a `NotWalkable` volume.
- Clips come from the driver's `_animatorOverride` (one `EnemyType_Ox` for two sets of clips). Slots: rest = head down / eat / head up, warning = look round.
- `Livestock_<Animal>.asset` `walkSpeed` must match the clip's stride (printed by `make_ox.py`; ox 0.62, cow 0.55, calf 0.534), or the hooves slide.
- `_roamRadius` is set on the scene instance. The model's script: `Tools/Blender/make_ox.py`; the fbx files are its output, never edited by hand.
- Loot: ox 4 `Item_RawBeef` + `Item_OxHide`, cow 3 + 1, calf 1 beef.

### Monster_Hare Variant (sheet: `docs/World/Creatures/MountainHare.md`)

Built like the livestock, with `SkittishAnimal` in place of `Livestock`; both it and `EntityHealth` are in `_componentsToDisableOnDeath`. Slots: rest = head down / nibble / head up,
warning = sitting up. Model and clips: `Tools/Blender/make_hare.py`. `_roamRadius` is set on the scene instance. The death squeal is the config's `deathCue`: `EntityHealth`'s hurt cue
doesn't play on a killing blow, and one arrow kills it.

**Spider `HitBox` values** (sized to the skinned-mesh bounds, legs included): `BoxCollider`,
`isTrigger = true`, center `(0, 0.293, -0.064)`, size `(1.73, 0.498, 1.43)`.

---

## Hit Detection Contract (WeaponHitbox sweeps)

Hurtbox contract (trigger on Layer 7, no Rigidbody, explicit-mask sweep, size to the real body — never inflate it,
`IDamageable` on an ancestor): `Scripts/Combat/CLAUDE.md` → WeaponHitbox (*Target side*). Monster checklist below.

---

## Adding New Monster Types

Design first: `/creatures:design` → a sheet in `docs/World/Creatures/` (rules: `bestiary-rules.md` there).

Checklist when creating a new monster prefab (as a variant of `Entity_base`):

- [ ] Hurtbox collider on a child GO sized to the visible body (Box for wide/flat bodies, Capsule for upright ones) — never inflated
- [ ] Hurtbox is a **trigger**, on **CharacterHitbox (Layer 7)**; root stays on **Characters (Layer 6)**
- [ ] `EntityHealth` component is on the root GO or any ancestor of the hurtbox GO
- [ ] No `Rigidbody` needed for hit detection
- [ ] Something physical blocks the player: ragdoll bone colliders (spider) or a `BodyBlocker` (wolf, rat). It must stand
      well over the player's 0.3 m step: a lower one slides under the player on a slope and lifts them out of the bite's reach. If it is taller than
      the body, add `LivingBodyBlocker` (off at zero health), or the corpse is an unseen wall
- [ ] Every rest slot (`Resting`, `GoToRest`, `GoBackUp`) mapped in its override to one of its own clips — the
      `EntityBase.controller` originals are the **wolf's** clips (`GiantViper` override is unused and unmapped)
- [ ] Warning (spec-monster-visible-warning): the `Warning` slot (original `FantasyWolf@IdleAggressive`) mapped in its override to a pose used for
      nothing else (no such clip: `bestiary-rules.md` R5, meanwhile its own idle), and `Entity._warningCue` set to a cue of its own. The brain plays it once
      when the warning starts, with no emitter: creatures of one species warning within the cue's 0.4 s cooldown are heard once. Add it to `MonsterWarningTests`
- [ ] Attack tell (`bestiary-rules.md` R6): a row in `MonsterBiteBuilder.Bites` (**Bite wind-ups** below), and `Entity._attackCue` set to a cue of its own,
      never the warning's. Add it to `MonsterBiteTests`
- [ ] Noticed in time: `_closeWarningTime` 1 (0 = attacks at once inside `WarningRange`) and `_awarenessFillTime` low enough (0.3 at `DetectionRange` 10). Check in
      Play with a player **walking straight up**, not standing in the band: with 1 s of fill, a rat noticed at 1.5 m and never warned
- [ ] Copied from another monster? Reset what was that one's: NavMesh area mask (the wolf may walk `Burrow`), loot, rest
- [ ] Attack recipe below applied (attacker, receiver, `Hitbox_<id>`, clip events)
- [ ] Hit effects (spec-combat-hit-effects): `EntityHealth._blood` overrides `Blood_Human` from `Entity_base` when the creature
      bleeds another colour (spider: `Blood_SpiderIchor`, `Data/VFX/`); each `Hitbox_<id>`'s `WeaponHitbox._damageType` set
      (bite / sting: Pierce, claw: Slash, ram: Blunt — default Blunt); `EntityMeleeAttacker._onHitEffectRequested` →
      `OnHitEffectRequested`

---

## Monster Attacks (animation-driven hit windows)

Recipe for any monster that attacks (see `Scripts/AI/COMBAT.md` → EntityMeleeAttacker):

1. `EntityMeleeAttacker` on the root (it resolves the root `FactionMember` itself); assign it to `EntityBrain._meleeAttacker`.
2. `EntityAnimationEventReceiver` on the **Animator GO** (`CreatureVisual`), `_attacker` assigned.
3. `Hitbox_<id>` child under the biting/striking bone: disabled trigger Sphere/Box/Capsule + `WeaponHitbox`,
   Layer Default, **no Rigidbody** (the ragdoll scan grabs every child Rigidbody). Register `<id>` in `_hitboxes`.
4. Author `HitboxEnable(<id>)` / `HitboxDisable(<id>)` on the attack clip with the **Hitbox Tuner**
   (`Tools/Combat/Hitbox Tuner`, Prefab Mode). Check reach: root → hitbox centre at the lunge frame +
   radius + padding + 0.3 (player hurtbox radius) must cover `Entity.AttackRange`, and
   `EngageStoppingDistance` ≤ `AttackRange`.

**Never author events on vendor FBX clips.** The HEROIC FANTASY pack folder is **gitignored**
(`/Assets/HEROIC FANTASY CREATURES FULL PACK VOL 1`) and a pack re-import wipes `.meta` edits — events
written there are unversioned and fragile. Instead **copy the attack clip into the project** as a `.anim`
(`Object.Instantiate(fbxClip)` + `AssetDatabase.CreateAsset` keeps curves and clip settings) under
`Art/Characters/Monsters/<Monster>/Animations/<monster>_<action>.anim`, point the monster's
`AnimatorOverrideController` slot at it, and author events on the copy (the tuner writes `.anim` events in
seconds). The vendor pack stays untouched.

### Bite wind-ups (spec-monster-bite-tells, bestiary rule R6)

- `Editor/Characters/MonsterBiteBuilder` (`Tools/Combat/Rebuild Monster Bites`) writes the three `<monster>_bite.anim` from the pack clips:
  rise to the tell pose by ~0.2 s, hold it past the controller's 0.25 s blend, then the strike at the pack's speed with its hit window.
  **Retune a bite in its `Bites` table and rebuild**: a rebuild overwrites hand edits and the `Bite` window of these clips (any other event stays at
  its old time). It needs the pack and writes nothing without it. The expected frames are also in `MonsterBiteTests`.
- Loop stays off: a looping bite opens its window again while it blends out.
- The attack sound is `Entity._attackCue`, played by `EntityMeleeAttacker` on the first frame (`Scripts/Audio/CLAUDE.md`).
- The cooldown runs from the start of the attack, so a longer wind-up does not change the bite rate; it gives more time to interrupt the bite
  or to step out of reach (monsters have no forward step).
- A hit taken before the window opens stops the bite (`EntityMeleeAttacker.CancelWindUp`); once it is open, the bite goes on under the hit reaction.

### DarknessSpider Bite

- **Fangs are the chelicerae** (`cephalothorax/Dummy025/chelicere_[LR]_[ab]`), front = +Z.
  `hook_L/R` are under `Abdomen_3` — the abdomen tip, **not** the fangs.
- `Hitbox_Bite` under `cephalothorax`, local position `(-0.27, 0, 0.01)` (chelicere_b midpoint at the
  lunge; drifts ≤ 0.04 in cephalothorax space over the clip), `SphereCollider` r 0.15,
  `_reachPadding` 0.1, `_verticalReach` 0.3.
- Attack clip = `Art/Characters/Monsters/DarknessSpider/Animations/darknessSpider_bite.anim` — built from
  the pack's `DarknessSpider@CrawlBiteThreat` (**Bite wind-ups** above), assigned to the `Bite` slot of
  `DarknessSpider.overrideController`. Body lifted f5–f10 (a pose of `DarknessSpider@JumpBiteThreat`: the bite itself starts in
  the chase pose), hitbox f14 (0.47 s) to f20 (0.67 s), fangs fully forward f17–19 (z ≈ 0.37 m from root), then the recoil.
- `EnemyType_DarknessSpider`: `AttackRange` **0.8**, `EngageStoppingDistance` **0.65**
  (reach ≈ 0.37 + 0.15 + 0.1 + 0.3 = 0.92).
