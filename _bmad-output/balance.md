# Balance Reference — Stats, Damage & Difficulty Scaling

> Source of truth for combat numbers (spec `implementation-artifacts/spec-stat-scaling-balance.md`).
> Gothic-style: the player starts weaker than almost everything, levels slowly, and steers the build with
> learning points; a completionist ends overpowered against everything except late-game challenges.
> **Authoring rule:** pick a creature / item's tier first, then keep every value inside that tier's band.
> Creatures also follow `docs/World/Creatures/bestiary-rules.md`; their XP per area is counted in `creature-index.md` there.

---

## Formulas

| What | Formula | Where |
|------|---------|-------|
| Player raw melee | `weapon damage + scaling stat` (1:1), × 1.5 on the combo's last blow | `DamageMath.WeaponBlow`, `CombatConfigSO.weaponFinisherDamageMultiplier`, `PlayerCombat` |
| Unarmed (fists) | `(unarmedDamage 10 + STR) × combo-step damageMultiplier × tier` (untrained 0.75, Beginner 1.15, Expert 1.3) | `CombatConfigSO.unarmedDamage`, `FistfightingRules`, `PlayerCombat` |
| Player raw arrow | `bow damage + DEX` | `PlayerCombat.ComputeRangedDamage` |
| Sneak attack | raw × 2 on an unaware target | `CombatConfigSO.sneakAttackDamageMultiplier` |
| AI raw | `Entity.AttackDamage + wielded weapon damage` | `EntityBrain` |
| Damage taken | `max(raw − armor[type], raw × 10 %)`, min 1 | `DamageMath.Mitigate` / `DefenseAgainst`, `CombatConfigSO.minDamageFraction` |
| Player armor | sum of worn `defense` (slash / blunt / pierce) | `PlayerStats.Defense` |
| Creature armor | `Entity._defense` (slash / blunt / pierce) | `EntityHealth` |
| Kill XP | `level × 10` (`_xpOnKill` −1); an explicit value ≥ 0 overrides | `Entity.XpOnKill` |
| Level curve | cumulative `100·n(n+1)/2` → 100, 300, 600, 1000, 1500 … 46 500 (30 levels) | `ProgressionConfig.xpPerLevel` |
| Per level-up | +10 max HP, +10 LP | `ProgressionConfig` |
| Training a base stat | each point priced by its band (*Stat training cost* below) | `StatTraining.Quote`, `StatTrainingCurve_Default` |

The last-blow multiplier is the player's only, on melee weapons (spec-starter-weapons): fists have their own per blow, and the kick,
bows and NPCs don't use it.
Weapons choose their stat with `WeaponSO.scalingStat` (swords / axes / two-handed: Strength, bows: Dexterity).
The armor floor (10 %) is what keeps late trash harmless but not zero, and bosses killable even with low damage.
Armor is per damage type (spec-damage-type-defense): a hit meets the value for its type (sword / axe Slash, fists Blunt,
arrows Pierce). Every value below is the same for all three types; the Armor and Defense columns give that one number.

## Player baseline

| | Start | Notes |
|---|---|---|
| Health | 40 | +10 per level → ~330 at level 30 |
| STR / DEX / END / INT | 10 | Trained at 1 LP per point and up (*Stat training cost*); Blacksmith STR and Cook DEX cap 30, Jean STR 40 (after the first arena win) |
| LP | 10 per level | Skills cost 10–15 LP |
| Origins | Blacksmith STR+5 END+5 · Joiner DEX+10 | ≈ one level of LP |

## Stat training cost

Default curve for every trainer (`Data/Config/StatTrainingCurve_Default`, spec-tiered-stat-training-costs; it replaces the
flat 1 LP per point of spec-stat-scaling-balance). The band is read from the base stat **before** the point is bought:
equipment is excluded, origin, meal and reward points count. A +5 sums five single points.

| Base stat | LP per point | Gold per point | Total from 10, at the end of the band |
|---|---|---|---|
| 10 → 15 | 1 | 0 | 5 LP, 0 g |
| 15 → 25 | 1 | 15 | 15 LP, 150 g |
| 25 → 40 | 2 | 25 | 45 LP, 525 g |
| 40 → 60 | 3 | 40 | 105 LP, 1,325 g |
| 60 and up | 4 | 60 | 185 LP, 2,525 g at 80 |

Reaching the usual trainer cap (30) costs 25 LP + 275 g; Jean's Strength cap (40) costs 45 LP + 525 g from 10. Training always costs at least 1 LP per point; a special
trainer may ask no gold, through a curve override on its teach choice (`Data/NPCs/TEACHING.md`).

## Tier bands

| Tier | Creature level | HP | Damage | Armor | XP | Weapon dmg | Worn armor total |
|------|----------------|----|--------|-------|----|-----------|------------------|
| T0 vermin | 1–2 | 15–30 | 6–10 | 0 | 10–20 | 5–10 | 0–5 |
| T1 early | 3–6 | 40–90 | 12–25 | 5–15 | 30–60 | 10–20 | 10–20 |
| T2 mid | 7–14 | 100–200 | 25–55 | 20–40 | 70–140 | 25–40 | 30–45 |
| T3 late | 15–24 | 250–450 | 60–100 | 50–80 | 150–240 | 45–65 | 55–75 |
| T4 challenge | 25+ | 600–1500 | 120–200 | 90–150 | 250+ | 70–90 | 80–100 |

\* Band exception: Fabien's HP is sized for the scripted arrival beating (3 Warden blows of 30), not for the player.

Humanoid damage bands include the wielded weapon. Worn-armor bands are the total of all pieces; a single piece
(e.g. Company Grunt armor 8) sits below its tier until the set is completed. Civilians sit at T1, guards at T2: picking a fight with the
town guard early should be a mistake, as in Gothic.

## Current content

| Entity | Tier | Lvl | HP | Dmg | Armor | XP |
|--------|------|-----|----|-----|-------|----|
| Giant Rat | T0 | 1 | 20 | 6 | 0 | 10 |
| Calf (passive) | T0 | 1 | 25 | 0 | 0 | 0 |
| Ox / Cow (passive) | T1 | 3 | 90 / 70 | 0 | 0 | 0 |
| Beaten Worker (Fabien) | T0* | 2 | 75 | 8 | 0 | 20 |
| Darkness Spider / Grunt | T1 | 3 | 45 / 50 | 15 | 5 | 30 |
| Goblin (not placed) | T1 | 3 | 40 | 12 | 5 | 30 |
| Giant Viper | T1 | 4 | 50 | 20 | 5 | 40 |
| Wolf | T1 | 5 | 70 | 18 | 10 | 50 |
| Civilians (Cook, Storekeeper, TentMate, FarmReeve, StashOwner, TimberBoss, QuarryOverseer, HumanoidNPC template) | T1 | 5 | 80 | 12 + weapon | 10 | 50 |
| Bandit | T1 | 6 | 90 | 15 + weapon | 15 | 60 |
| Blacksmith | T2 | 7 | 110 | 20 + weapon | 20 | 70 |
| Lead Hunter | T2 | 8 | 120 | 20 + weapon | 20 | 80 |
| Guards (Company ×2, Dock, Racket, Warehouse) | T2 | 10 | 150 | 25 + weapon | 25 | 100 |
| Warden | T2 | 12 | 180 | 30 + weapon | 30 | 120 |

**Arena ladder** (spec-arena-fights-6-full-ladder; fist fights, knockout wins, no kill XP involved):

| Rung | Fighter | HP | Dmg | Stance dmg | Tier | Fee | Purse | Quest XP |
|------|---------|----|-----|------------|------|-----|-------|----------|
| 1 | Nando | 100 | 7 | 15 | Untrained | 10 | 25 | 50 |
| 2 | Gregor | 150 | 13 | 35 | Untrained | 20 | 50 | 100 |
| 3 | Jean | 180 | 10 | 15 | Trained | 30 | 80 | 150 |
| Champion | Cesare (2 healing potions) | 220 | 12 | 20 | Expert | 50 | 150 | 250 |

Nando has 5 Blunt armor instead of 10, so an untrained newcomer needs 9 punches (8 before untrained fists were lowered). From Gregor (15) on, training
or a lot of patience is expected: untrained at STR 15, about 22 punches.

| Item | Damage / Defense | Scales with |
|------|------------------|-------------|
| Test Sword | 8 | STR |
| Wooden Club (2 blows, blunt, stance 35, knocks down) | 8 | STR |
| Butcher's Knife (3 blows, stance 15, no knockdown) | 9 | STR |
| Hatchet (2 blows, stance 35, knocks down) | 10 | STR |
| Axe, Short Iron Sword | 12 | STR |
| Short Iron Sword (forged) | 16 | STR |
| Big Sword | 30 | STR |
| Flamberge | 40 | STR |
| Hunting Bow | 12 | DEX |
| Company Work Clothes (player at new game; laborers wear it for looks only, NPC damage ignores worn armor) | 3 | — |
| Company Grunt armor | 8 | — |
| Test Helmet / Test Armor | 5 / 15 | — |

| Skill | LP | Requirements |
|-------|----|--------------|
| Beginner / Expert Lockpicking | 10 / 15 | DEX 15 / 30 |
| Smithing | 10 | — |
| Kick | 10 | — (Jean, 50 g) |
| Beginner / Expert Fistfighting | 10 / 20 | STR 15 / 30, Expert needs Beginner (Jean, 50 / 120 g) |

## Worked examples

- **Starter weapons at STR 10** (spec-starter-weapons), raw per blow: club 18 / 27, knife 19 / 19 / 28.5, hatchet 20 / 30, against
  15 / 15 / 22.5 for untrained fists and 22 / 22 / 33 for the short iron sword. Average per blow: 22.5, 22.2, 25, 17.5, 25.7. **Untrained fists
  always hit softer than any weapon**, blow for blow (playtest, 2026-12-27); trained ones may not. The club and the hatchet also stagger and knock down.
- **Fresh start vs Wolf:** STR 10 + short iron sword 12 = 22 / 22 / 33 raw − 10 armor = **12 / 12 / 23 per hit → 5 hits**. The wolf's 18 vs
  the Company Grunt armor (8) = 10 per bite → **4 bites** kill the 40 HP player. The player is underpowered.
- **Fresh start vs Guard:** 22 / 22 / 33 − 25 armor → 2.2 / 2.2 / 8 per hit, ~37 hits. Don't.
- **Fresh start fistfight vs a civilian (80 HP, armor 10):** fists (10 + STR 10) × 0.75 × 1 / 1 / 1.5 = 15 / 15 / 22.5 raw →
  5 / 5 / 12.5 per punch → 11 punches (4 combos). Hard but winnable; a guard (armor 25) stays out of reach.
- **Level 10, STR 30, Flamberge (40), 30 armor:** 70 raw (105 on the last blow) vs Guard → 45, or 80 on the last blow (3 hits); the guard's ~37 raw → 7.
- **Level 25, STR 80 (185 of ~240 LP when trained from 10), 60-dmg weapon, 70 armor, ~290 HP:** a wolf dies in 1 hit and bites for 1.8. Overpowered.
  A T4 boss (armor 110, raw 150): 140 raw → 30 per hit, but 210 on the last blow → 100; 80 per bite → still a real fight.
- **The last blow counts for more against heavy armor:** armor is taken off after the × 1.5, so the bonus is not reduced by it. Set a
  boss's HP from the average of a whole combo (above, 53 a hit over three blows), not from the plain hit.

## Out of scope (future)

Damage types (edge / blunt / missile), NPC armor from worn `ArmorSO`, Endurance → max
health, knockout XP (`NPCEntity.XpOnKnockout`, still a flat 25).
