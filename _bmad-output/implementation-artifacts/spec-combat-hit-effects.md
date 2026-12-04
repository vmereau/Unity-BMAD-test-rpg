---
title: 'Combat hit effects — blood by victim, sparks on blocks, shaped by damage type'
type: 'feature'
created: '2026-12-04'
status: 'done'
baseline_commit: '9f23109c'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A landed hit, a block and a parry show nothing at the contact point; only the sound tells them apart.

**Approach:** On every melee or arrow contact (player and NPCs), raise a pooled particle effect at the hit point on the
same frame as the hit sound. The effect = outcome × attacker damage type (Blunt / Slash / Pierce, new, on the weapon
archetype) × victim blood colour (new `BloodSO` on the body). Flesh: Slash = droplet fan along the blade's travel,
Blunt = dull puff + few drops, Pierce = small jet back toward the attacker. Block = sparks (perfect block brighter /
bigger) when the blocker holds a weapon or shield, else a dull thud puff.

## Boundaries & Constraints

**Always:** Gameplay raises a typed `GameEventSO` channel (`OnHitEffectRequested`) — never instantiates. One pooled
player in `Core.unity` (pool per effect, oldest stolen when full, beyond a config distance from the camera dropped).
URP particle shaders only; colours muted (palette: dried blood, fire / torch for sparks), short lifetimes, no glow
bloom, no decals. Damage types: fists Blunt, one-handed sword / axe / two-handed Slash, bow + arrows Pierce, spider
bite Pierce. Blood: humanoids (player included) dark red, Darkness Spider dark blue-black ichor; no `BloodSO` →
config default red. All tunables in data (SO), no magic numbers.

**Ask First:** Any paid texture / image generation (procedural textures only otherwise). Changing hit-stop values.

**Never:** Damage-type effects on damage, armour or defence (next spec). Per-damage-type hit-stop. Blood on the blade.
Effects on Dodged. Ground blood decals. `Time.timeScale` changes.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Sword hits bandit | Player, Slash, `NotBlocked` | SlashFlesh at point, red, fan along sweep motion | Zero motion → attacker→victim |
| Fist hits guard | Player unarmed | BluntFlesh, red | N/A |
| Arrow hits spider | Player or NPC arrow | PierceFlesh, blue-black, jet toward shooter | N/A |
| Spider bites player | NPC melee, Bite hitbox | PierceFlesh, red | N/A |
| Block with sword / shield | `Blocked`, blocker has gear | Sparks | N/A |
| Perfect block with gear | `PerfectBlock` | PerfectSparks (more, brighter, larger) | N/A |
| Unarmed / spider block | Blocker without weapon or shield | Thud puff, no sparks | N/A |
| Dodged | `Dodged` | Nothing | N/A |
| Victim without blood data | No `IBloodSource` / null SO | Default red | N/A |
| Pool full | All instances playing | Oldest restarted at the new point | N/A |
| Far hit | Farther than config cull distance from camera | Dropped | No camera → play |
| Channel / set missing | Null refs | Nothing, one warn per missing effect | No exception |

</frozen-after-approval>

## Code Map

- `Scripts/Combat/WeaponHitbox.cs` -- sweep; `OnHit` (now `HitboxContact`; subscribers: `PlayerCombat`, `EntityMeleeAttacker` only)
- `Scripts/Combat/PlayerCombat.cs` -- `OnWeaponHit` → `ResolveHit` (melee + arrows, `PlayHitSound`), `IsUnarmed`, `EquippedWeapon`, `HeldShield`
- `Scripts/AI/EntityMeleeAttacker.cs` -- `HandleHit`, `NamedHitbox`, `RegisterHitbox`, `PlayHitSound`
- `Scripts/AI/EntityArcher.cs` -- `ResolveArrowHit` (calls `_attacker.PlayHitSound`)
- `Scripts/AI/NpcArmament.cs` -- registers Weapon / Unarmed hitboxes, `WieldedWeapon`, `ShieldInHand`
- `ScriptableObjects/Items/Weapons/WeaponArchetypeSO.cs` + `Data/Items/Weapons/Archetypes/*.asset`
- `Scripts/AI/EntityHealth.cs`, `Scripts/Player/PlayerHealth.cs` -- victim bodies (`IDamageable`)
- `ScriptableObjects/Events/GameEventSO_SfxRequest.cs`, `Scripts/Audio/SfxPlayer.cs` -- channel + pooled player pattern
- `Scenes/Core.unity` (`AudioManager` precedent), `Prefabs/Player/Player.prefab`, `Prefabs/Entities/Entity_base.prefab`, `Monster_DarknessSpider Variant.prefab` (`Hitbox_Bite`), `NPC_base Variant.prefab`

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Combat/DamageType.cs` -- enum Blunt, Slash, Pierce
- [x] `WeaponArchetypeSO.cs` + archetype assets -- `damageType` field (sword / axe / two-handed Slash, bow Pierce)
- [x] `WeaponHitbox.cs` -- serialized `DamageType` (default Blunt, settable at runtime) + `OnHit` passes a `HitboxContact` (point, frame motion of the shape centre, damage type); update both subscribers
- [x] `NpcArmament.cs` -- set the weapon hitbox's damage type from the archetype on register; spider `Hitbox_Bite` = Pierce in the prefab
- [x] `ScriptableObjects/Combat/BloodSO.cs` + `Data/VFX/Blood_Human.asset`, `Blood_SpiderIchor.asset` -- colour; `IBloodSource` on `EntityHealth` / `PlayerHealth` (serialized SO); Entity_base + Player = Human, spider = Ichor
- [x] `Scripts/Combat/IBlockGear.cs` -- `HasBlockGear`; `PlayerCombat` (shield or melee weapon), `NpcArmament` (shield in hand or melee weapon wielded)
- [x] `Scripts/Combat/HitEffects/HitEffectRules.cs` -- pure: `(HitResult, DamageType, blockerHasGear) → HitEffectKind?`, spray direction (motion / fallback / jet toward attacker), tint pick
- [x] `HitEffectRequest` struct + `ScriptableObjects/Events/GameEventSO_HitEffectRequest.cs` (own file) + `Data/Events/OnHitEffectRequested.asset`; a shared builder (victim lookups) used by all three raise sites
- [x] `ScriptableObjects/Combat/HitEffectSetSO.cs` + `Data/VFX/HitEffectSet.asset` -- prefab per kind, pool size, cull distance, default blood colour
- [x] `Scripts/Combat/HitEffects/HitEffectPlayer.cs` + `HitEffectInstance.cs` -- Core.unity `VfxManager` GO; pools, orient, tint the marked systems; reuse an idle instance, else the oldest
- [x] `PlayerCombat`, `EntityMeleeAttacker`, `EntityArcher` -- raise next to the hit sound (melee + arrows)
- [x] `Editor/VFX/HitEffectPrefabBuilder.cs` -- `Tools/VFX/Build Hit Effects`: procedural soft-dot texture, URP `Particles/Unlit` materials (alpha blood / dust, additive sparks), the 6 prefabs in `Prefabs/VFX/`
- [x] `Assets/Tests/EditMode/HitEffectRulesTests.cs` -- every pure matrix row
- [x] Docs -- `Scripts/Combat/CLAUDE.md` (hit effects), `Scenes/CLAUDE.md` (VfxManager), `Monsters/CLAUDE.md` checklist (blood + hitbox damage type), deferred-work (blade blood, armour / damage types, fist hit-stop, spears)

**Acceptance Criteria:**
- Given a sword combo on a bandit, when steps land, then a dark-red fan sprays along each swing, on the hit frame.
- Given an arrow or sword on the Darkness Spider, when it lands, then the spray is blue-black.
- Given the player blocks / parries with a sword, when hit, then sparks appear (parry clearly bigger); blocking unarmed shows a puff.
- Given a long fight, when profiled, then no `Instantiate` per hit after warm-up and no console errors.
- Given the EditMode suite, when run, then all tests pass.

## Spec Change Log

- **Review loop 1 (2026-12-04)** — patches only, no spec loopback. Contact carries the hitbox **velocity** (m/s), slash
  threshold `MIN_SLASH_SPEED` (was per-frame travel: frame-rate dependent); pierce sprays back along the strike (arrows pass
  launch → hit velocity, `PlayerCombat.ArrowFlightVelocity`) instead of toward the shooter's current spot; null channel at a
  hit site warns once; pool size clamped ≥ 1; builder keeps a slot on a failed save and always destroys its temp root;
  human blood moved to the palette's dried blood `#7A2A22`; `HitEffectRules.HasBlockGear` (bow excluded) shared by both
  gear owners; tests for block gear, pierce / slash velocity, arrow velocity and the asset wiring (`HitEffectAssetsTests`).
  Deferred: block sparks on the defender's hurtbox, player's long bow hits culled at 40 m.

## Design Notes

Kinds: `BluntFlesh, SlashFlesh, PierceFlesh, Sparks, PerfectSparks, Thud`. Flesh prefabs have a tinted droplet system
(blood colour) plus an untinted dust/mist layer; `HitEffectInstance` lists which systems take the tint. Prefab +Z =
spray direction. Particles run on scaled time (hit-stop freezes Animators only, so sprays keep moving).

## Verification

**Commands:**
- Unity MCP `read_console` after compile -- expected: no errors
- Unity MCP `run_tests` (EditMode) -- expected: all pass

**Manual checks (if no CLI):**
- Play test: sword / fists / bow on a bandit and the spider, block and parry with sword, shield and unarmed, an NPC fight nearby.

## Suggested Review Order

**Raising an effect (entry point)**

- One shared builder: victim gear / blood lookups, kind, spray direction, then the channel.
  [`HitEffectRaiser.cs:24`](../../Assets/_Game/Scripts/Combat/HitEffects/HitEffectRaiser.cs#L24)

- Player melee and arrows raise right after the hit sound.
  [`PlayerCombat.cs:791`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L791)

- NPC melee and NPC arrows go through the attacker's `PlayHitEffect`.
  [`EntityMeleeAttacker.cs:330`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L330)
  [`EntityArcher.cs:271`](../../Assets/_Game/Scripts/AI/EntityArcher.cs#L271)

**Rules (pure)**

- Outcome × damage type × block gear → effect kind.
  [`HitEffectRules.cs:18`](../../Assets/_Game/Scripts/Combat/HitEffects/HitEffectRules.cs#L18)

- Spray: slash along blade velocity, pierce back along the strike, sparks toward attacker.
  [`HitEffectRules.cs:45`](../../Assets/_Game/Scripts/Combat/HitEffects/HitEffectRules.cs#L45)

**Damage type and blade velocity at the source**

- Hitbox reports point, shape-centre velocity and its damage type.
  [`WeaponHitbox.cs:121`](../../Assets/_Game/Scripts/Combat/WeaponHitbox.cs#L121)

- Binders stamp the weapon hitbox from the archetype (player, NPC).
  [`PlayerCombat.cs:674`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L674)
  [`NpcArmament.cs:586`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L586)

- Archetype field; fists stay Blunt by hitbox default.
  [`WeaponArchetypeSO.cs:65`](../../Assets/_Game/ScriptableObjects/Items/Weapons/WeaponArchetypeSO.cs#L65)

**Victim data**

- Blood tint per body; block gear decides sparks vs thud.
  [`EntityHealth.cs:45`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L45)
  [`PlayerCombat.cs:1215`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1215)
  [`NpcArmament.cs:142`](../../Assets/_Game/Scripts/AI/NpcArmament.cs#L142)

**Pooled playback (Core.unity VfxManager)**

- Cull, pick idle-or-oldest, tint, play — no Instantiate after Awake.
  [`HitEffectPlayer.cs:66`](../../Assets/_Game/Scripts/Combat/HitEffects/HitEffectPlayer.cs#L66)

- Instance orients +Z to the spray and multiplies tinted start colours.
  [`HitEffectInstance.cs:42`](../../Assets/_Game/Scripts/Combat/HitEffects/HitEffectInstance.cs#L42)

**Look (tune here, re-run the menu)**

- All particle layers built from code: droplets, mist, dust, sparks, flash.
  [`HitEffectPrefabBuilder.cs:62`](../../Assets/_Game/Editor/VFX/HitEffectPrefabBuilder.cs#L62)

- Pool size, cull distance, default blood.
  [`HitEffectSetSO.cs:11`](../../Assets/_Game/ScriptableObjects/Combat/HitEffectSetSO.cs#L11)

**Tests**

- Pure rules matrix and asset wiring.
  [`HitEffectRulesTests.cs:1`](../../Assets/Tests/EditMode/HitEffectRulesTests.cs#L1)
  [`HitEffectAssetsTests.cs:1`](../../Assets/Tests/EditMode/HitEffectAssetsTests.cs#L1)
