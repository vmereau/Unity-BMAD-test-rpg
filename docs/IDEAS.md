# Ideas Inbox

> Quick notes, ideas and suggestions to explore or design **later**, in a fuller session.
> Not a backlog of technical debt (→ `_bmad-output/implementation-artifacts/deferred-work.md`) and not
> finished design (→ `docs/World/`). When the user says "note", "idée", "suggestion", "pour plus tard",
> "à explorer"… the entry goes here.

## How to use

- **Add** an entry under the matching domain section (create the section if missing). Keep it short:
  capture the idea, not the design.
- **Status:** `brut` (just captured) → `à designer` (worth a design session) → `designé` (link the doc /
  spec that picked it up) or `abandonné` (one line saying why).
- When an entry is `designé` or `abandonné`, move it to **Archived** at the bottom.
- `perso:what-next` reads this file and surfaces `à designer` entries.

Entry template:

```markdown
### <Short title>
- **Date:** YYYY-MM-DD · **Status:** brut
- **Idea:** 1–3 sentences.
- **To explore:** open questions (optional).
```

Domains (suggested): Combat · AI / NPCs · Quests / Narrative · World / Areas · Player / Progression ·
Inventory / Crafting · UI / UX · Audio / Art · Tech / Tools

---

<!-- Add domain sections and entries below. -->

## Combat

### Root motion hybride : étendre après l'essai du jab
- **Date:** 2026-11-23 · **Status:** à designer
- **Constat :** l'essai (`spec-action-root-motion-jab-trial`) marche sur le jab à main nue du joueur : `ActionRootMotion`
  (`OnAnimatorMove`) déplace la capsule de 0,40 m par le clip seul, pied planté à ~1 cm, annulation et combo corrects.
  Clip Meshy (squelette SMPL-H) ajusté dans Blender (`Tools/Blender/meshy_motion_fit.py`).
- **Fait (2026-11-24, `spec-action-root-motion-unarmed-combo`) :** Hook et Uppercut (clips Meshy `hook step` /
  `uppercut step`) : tout le combo à main nue avance par ses clips, déplacement continu dans les fondus.
- **Idea:** étendre ensuite : armes,
  « motion warping » en verrouillage (s'arrêter à bonne distance), puis esquive / exécution / relevé / stagger.
- **To explore:** NPC (ils jouent le nouveau clip avec le pas scripté ; `NavMeshAgent.Move` + culling `AlwaysAnimate` en
  combat) ; pied arrière du jab qui traîne 5–7 cm au-dessus du sol ; remplacer `attackSteps` par `rootMotionScale`
  partout ou garder les deux ; Meshy ignore distance et direction (`.claude/rules/meshy-mcp.md`).

---

## Quests / Narrative

### Who leads the gang: the surgeon, not Rocco
- **Date:** 2026-12-25 · **Status:** à designer
- **Settled:** the gang's leader is the old barber-surgeon in the house above the fight pit, whom Florian and Cesare call the Kingpin. Rocco
  is his quartermaster: goods, runs, coin and the ledger. The gang is not "Rocco's".
- **To revise (texts that make Rocco the leader):** the faction's name and lore page "Rocco's Crew" (`Data/Factions/Faction_Gang.asset`,
  read by `GangJoinDataTests` and `UILayoutCapture`) and the glossary heading (`Glossary_StashOwner`, `Glossary_GangDoorman`); Brossard's "Rocco's crew or any other gang" (`Text_Warden_Audience_2`); Rocco's ledger talk, where the men
  are "mine" and he alone lets the player in (`StashOwner/Dialogues/Ledger/`, `Quest_CrewLedger`); his "one of my men" for the blood money
  (`Choice_StashOwner_Fine`); the quests that end with "Rocco is dead"; `docs/World/Quests/CrewLedger.md`, npc-003, npc-022.
- **To explore:** the gang's name; the surgeon's own name, sheet and scene; whether he must approve a new member; what happens to the gang's
  work when Rocco dies but the surgeon lives; who in the camp knows that the surgeon and the Kingpin are the same man.

### Free worker path
- **Date:** 2026-12-23 · **Status:** à designer
- **Idea:** design the workers' / rebel path (`docs/World/Areas/area-001-company-encampment.md` → Worker Path), on top of the
  lore settled on 2026-12-23 (same file → A Thin Hold; `_bmad-output/narrative-design.md` → Rebels).
- **Settled (2026-12-23):** one faction, a base hidden in the wild and a cell in the camp; no link with the gang or the
  bandits; the camp's fate can depend on the player's actions; the fort's elite guards and mages are more than workers can handle.
- **Settled too:** the base outside gathers gear and undermines the camp's strengths (sneak in, assassinate, poison, other
  means) until the full attack.
- **Designed (2026-12-24):** stages 1 to 3, ten quest specs `ready`, up to the player giving his word at the camp in the wild:
  `docs/World/Areas/area-001/free-worker-path.md`. Old Hobb leads the cell, Sandro the camp in the wild.
- **To explore later, when things are clearer:** a second pass on stage 4 (weakening the camp, only an outline) and stage 5 (the attack and the
  camp's fate); the area of the Free Workers' camp (a small plateau in the rocks, by a stream).

### Company path: the spy, and the final choice in the fort
- **Date:** 2026-12-24 · **Status:** à designer
- **Idea:** joining the Company through Brossard doesn't close Hobb's path, so the player can spy for either side. A later choice in the fort is the
  Company's point of no return: it closes the free workers and the spy road. The free workers' own is at their camp in the wild
  (`docs/World/Areas/area-001/free-worker-path.md` → *Two points of no return*).
- **Settled (2026-12-24):** Brossard and the Company know that the Free Workers exist and suspect a ring in the camp. They don't know where their camp is, don't
  think they are a threat, and don't talk about it openly.
- **To explore:** how that suspicion shows in the game; what Brossard asks of the spy and what the player can hide; who in the fort asks for the final choice; how it leads to
  the crackdown (event-003), and maybe to an attack on the Halt; how a runner learns what happens under the keep.
- **Settled (2026-12-29):** the choice is a definitive act: taking part in what is done under the keep, or killing for it (`docs/World/Story/story-spine.md`).

### Under the keep: an early way into the investigation
- **Date:** 2026-12-24 · **Status:** à designer
- **Idea:** a player who slips past the guard at the archway finds a sign that the missing workers were taken further in. It starts the fort
  investigation (`docs/World/Quests/BetterWorkBetterFood.md`) sooner, without waiting for the favours or for Hobb. Not on the Company path,
  which may lead there in its own way later.
- **Settled (2026-12-29):** what is under the keep (`docs/World/Story/story-spine.md`): first the willing men, then the cells of those who said no.
- **To explore:** who stands in the rooms behind the gate (built empty on 2026-12-30, `spec-area-1-fort-dungeon.md`); who they tell, and what Hobb
  says to someone who already knows; whether the favours and What Zoller Took are still needed before the reveal; how the Company path gets there.

### The fort's people: elite guards, the Company's mage, the Expeditional Corps
- **Date:** 2026-12-23 · **Status:** à designer
- **Idea:** give the fort powerful residents: elite guards; a mage, a high-ranking Company member who watches over the camp;
  and a group from a corps of explorers who study the land, the ancient remnants and the artifacts. Secret experiments on
  "disposable" workers go on under the keep; the quarry's cutters "moved up to the fort" (`SealedPassage`) ended there.
  The elite guards mind only the fort and its objectives, step in only in extreme cases, and answer to the mage.
- **Settled (2026-12-29, `docs/World/Story/story-spine.md`):** the Director commands the valley, above the mage and Brossard; the mage runs the experiments, with a few masked
  guards as his escort; the explorers are mostly independent, have their base in the fort, and sell the artifacts to pay for their work. The player may join them.
- **To explore:** the explorers' name, their four or five members, how the player meets them and joins them; the names and sheets of the Director and the mage.

### A camp that looks crowded and badly guarded
- **Date:** 2026-12-23 · **Status:** à designer
- **Idea:** more workers and lazy guards, since the scene has 18 guards for about 30 workers. No new faces arrive: the war has closed
  the pass (2026-12-29).
- **To explore:** cost of more NPCs; which guards sleep, drink or leave their post; what changes in the camp when no
  replacements come.

### Weapon rule for workers
- **Date:** 2026-12-23 · **Status:** partly in the game (2026-12-25, spec-starter-weapons)
- **Idea:** workers may not own or buy weapons; only primitive ones (a club, a butcher's sword) are allowed, as starter weapons.
  The Company store's stock has no weapons until the player joins the Company. Needs its own spec.
- **In the game:** a wooden club (found), a butcher's knife (stolen from Tonio) and a hatchet (given by Ulrich Holtz); Hobb tells the rule;
  the store sells no bow, arrows or sword until the player joins the Company.
- **Settled (2026-12-23), still to do:** Rainer's sword (stock, first lesson and recipe) becomes
  something less lethal, and forging a weapon could be done in secret; the Blacksmith's Apprentice origin does not imply weapons;
  Brossard tells the rule too; the pit lines that mention steel or a blade (Florian,
  Nando, Gregor, Cesare, Jean) speak of clothes only.
- **To explore (deferred):** what a guard does on seeing a weapon (worn, drawn, or carried); whether shields and armour
  count (the store still sells them to a worker); tools (axes, picks) and the hunters' bows; whether the gang or the black market sells weapons.

### Early dialogue rework (Hobb, Brossard)
- **Date:** 2026-12-23 · **Status:** à designer
- **Idea:** rework Hobb's introduction and early topics, and some of Brossard's lines, for the settled lore: a crowded, chaotic camp,
  too few guards, and the weapon rule.
- **Also:** Gaspard's line "With the pass closed there aren't many of those" (`Text_Innkeeper_House_Upstairs`) is right again: the
  war has closed the pass (2026-12-29). Somebody should say why, and since when.
- **To explore:** Hobb's lines are recorded, so changed ones need recording again (credits, ask first).

### Note de journal à la mort d'un NPC de quête (remplace ses autres notes)
- **Date:** 2026-12-01 · **Status:** brut
- **Idea:** quand un NPC lié à une quête meurt, le journal de cette quête affiche une note sur sa mort, qui remplace les
  autres notes qui le concernent (ex. « Ketch n'a plus sa clé du tunnel » devient sans objet : « Ketch est mort. »).
  Règle de Valentin (2026-12-01), en réponse au cas « NPC tué et dépouillé, caché au rechargement » de
  `NpcLacksItemFact` (`spec-pickpocket-npc-lacks-item-fact`).
- **To explore:** « lié à une quête » = donneur / remise (V24), porteur d'une poche nécessaire (V26), ou tout NPC lu
  par une note ? Note auteur (`KilledFact` en note) ou générée ? Comment une note en masque d'autres (par NPC : les
  notes `NpcLacksItemFact` de ce NPC cachées dès que son `KilledFact` est vrai) ? Règle du validateur associée.

### Company audience: a number of quests, not a fixed list
- **Date:** 2026-12-22 · **Status:** à designer
- **Idea:** Brossard's audience (`CompanyAudience`) opens once the player has finished about 10 quests out of about 15,
  scattered across the NPCs of the camp and the work sites, instead of today's four required ones. No single quest is
  necessary. A quest can also be finished in a way that doesn't count: hitting Reeve Tellier in `WolvesAtTheFarm`
  (`docs/World/Quests/WolvesAtTheFarm.md` → Company audience).
- **To explore:** a computed fact that counts quests (list, number needed, a fact per quest that cancels its credit); the number while
  fewer quests exist (e.g. 4 of 5: today's four and the wolves); when the audience fails, since one failed quest no longer closes
  it (the free worker path needs the same counting fact, four favours of eight: `docs/World/Areas/area-001/free-worker-path.md`);
  the lines of Brossard, Tellier and Basile that name the thief and the count as if both were done; how the player sees
  his progress; whether an offer already made can be withdrawn; the same rule for the gang?

### Basile notices the missing blank bills
- **Date:** 2026-12-29 · **Status:** brut
- **Idea:** Basile counts everything, but he never notices that the blank bills of lading are gone from his desk after Company Paper.
  He could bring it up a day later, politely, and trust the player less if they were seen there.
- **To explore:** Does he suspect the player? Does it affect the cellar key or the Company audience?

### Basile pays back what he owes
- **Date:** 2026-12-29 · **Status:** brut
- **Idea:** After the beer, Basile says "I owe you for this, and I write down what I owe", and nothing comes of it. Aldo's "Tell him we're
  square now" can't be passed on either. Basile could repay the favour once.
- **To explore:** What is it worth: a coin, a look at the books, a good word to Brossard?

### Fabien remembers the cooked meal
- **Date:** 2026-12-29 · **Status:** brut
- **Idea:** Fabien says "I won't forget it, I promise you that" when the player brings him a cooked meal instead of bread or an apple
  (`DialogueFact_HiddenStash_FedMeal`), but nothing later tells the two apart. Give the meal a later effect of its own.
- **To explore:** a line, a favour or a warning from Fabien? In which quest or place?

### One of Esteban's stakes, found somewhere
- **Date:** 2026-12-29 · **Status:** brut
- **Idea:** Esteban lost four snares, stakes and all, and says "If you ever find one of my stakes lying about, tell me where." There is
  no stake to find. Put one where the thing that takes them lives, and let the player tell Esteban.
- **To explore:** who or what takes the snares (`docs/World/Quests/SnareLine.md` leaves it open, as a hook for the valley's elite); what
  Esteban does once he knows.

## Player / Progression

### Light spell
- **Date:** 2026-12-04 · **Status:** brut
- **Idea:** a Light spell (Mana) as the alternative to a torch at night and in caves and mines. The GDD's
  *In-Engine Look* (v1.1) now names it as a night light source, but *Game Mechanics* lists no Light spell yet
  (spells today: teleportation).
- **To explore:** how it's learned (trainer / LP / scroll), Mana cost and duration, how it looks while staying
  within `ART_DIRECTION.md` (magic is rare and physical, no glowing particle effects), and whether it frees the
  hand that holds a torch.

## UI / UX

### Hint that new items are waiting in the inventory
- **Date:** 2026-12-14 · **Status:** brut
- **Idea:** the inventory rows show a "new" badge until looked at (spec-inventory-new-item-badge); nothing outside the
  list says so. A torch mark on the "Inventory" tab word (or a small HUD cue) while any item is new.
- **To explore:** HUD cue vs tab word only; does it clear on opening the tab or only once every row is seen.

## Archived

### Vol à la tire (pickpocket) sur les NPC
- **Date:** 2026-11-27 · **Status:** designé (2026-11-30, forge) → `_bmad-output/forge/pickpocket-npcs/forged-idea.md`
- **Idea:** prendre un objet dans l'inventaire d'un NPC éveillé sans l'assommer (ex. la copie de la clé du tunnel
  que portent les gardes complices, quête `SmugglersTunnel`). Aujourd'hui seul le pillage après K.O. ou mort, ou le
  vol dans un coffre, donne accès à ces objets.
- **To explore:** compétence dédiée ou lien avec la discrétion (`StealthDetection`) ; échec = témoin / poursuite
  comme un vol ; NPC endormi plus facile ; quels objets sont « pickpocketables ».

### Mouvement des attaques : root motion hybride au lieu de l'`AttackStep` scripté
- **Date:** 2026-11-22 · **Status:** designé (2026-11-23) → `_bmad-output/implementation-artifacts/spec-action-root-motion-jab-trial.md`
- **Constat :** le projet n'utilise déjà plus la root motion (`applyRootMotion` off partout depuis
  `spec-full-body-attacks-root-motion`). Les clips d'attaque sont sur place ; `PlayerAttackStep` / `EntityAttackStep`
  poussent la capsule à vitesse constante (`AttackStep` en secondes) ; les pieds des clips à main nue ont été retouchés
  dans Blender pour coller à ce déplacement (`spec-unarmed-attack-foot-step`). Problème : double source de vérité
  (chiffres `AttackStep` ↔ pas retouchés à la main), pas synchronisé si la vitesse de l'Animator change (hit-stop, stat
  de vitesse d'attaque — `deferred-work.md`), les NPC glissent encore (point ouvert dans `deferred-work.md`).
- **Idea:** hybride « root motion lue et filtrée par le code », limité aux actions. La locomotion reste pilotée par le
  code. Les clips d'action contiennent le vrai déplacement (on avance la racine dans Blender ou via Meshy, pieds
  plantés). Un composant commun `ActionRootMotion` sur l'objet de l'Animator implémente `OnAnimatorMove` et ne lit
  `animator.deltaPosition` que dans les états tagués choisis : garde l'horizontal seulement, multiplicateur par arme
  (`rootMotionScale` remplace `attackSteps`), détection de rebord reprise de `PlayerAttackStep`, « motion warping »
  léger en verrouillage (s'arrêter à bonne distance de la cible), puis `CharacterController.Move` (joueur) ou
  `NavMeshAgent.Move` (NPC). Étendre ensuite à l'esquive, l'exécution, le relevé, le stagger.
- **Variante :** outil éditeur qui extrait le déplacement de la racine de chaque clip en `AnimationCurve` (dans un SO),
  échantillonnée en temps normalisé : déterministe, testable en EditMode, garde la règle « root motion off ».
- **Première étape :** essai sur une seule attaque (jab ou coup à une main) ; juger la sensation, l'absence de
  glissement des pieds et le comportement en verrouillage. Puis spec via `gds-quick-dev`.
- **To explore:** `OnAnimatorMove` à l'exécution ou courbes extraites ; NPC dans le premier lot ou non (culling de
  l'Animator à mettre sur `AlwaysAnimate` en combat, sinon pas de mouvement hors caméra) ; refaire les clips
  (Meshy) ou retoucher les existants (Blender) ; règles à mettre à jour (« `applyRootMotion` off everywhere », garde
  de `HumanoidAIAnimationDriver`, `.claude/rules/attack-pipeline.md`).

### Witnessed murder starts a fight to the death
- **Date:** 2026-12-17 · **Status:** designé (2026-12-19): `_bmad-output/forge/witnessed-murder-fight/forged-idea.md` (four stories: save in combat, camp brawl response, murder fight, fine records)
- **Idea:** a murder seen by NPCs makes every NPC in sight (or within a set range) attack the player, and this fight is
  lethal. If the player loses, an NPC executes him. If he escapes, he is Shunned by the factions concerned and must pay
  the fine. Today a witnessed murder only gives Shunned and a fine (`spec-player-faction-system` CAP-6).
- **To explore:** range or line of sight; which NPCs join (passive workers?); how "escaped" is decided; is the fine
  higher after a fight. First user: a fighter killed in the arena (`specs/spec-arena-fights/fight-rules.md`).

### Tonio (aide de cuisine) : suite de quêtes tutoriel cuisine
- **Date:** 2026-11-21 · **Status:** designé (2026-11-26) → `docs/World/Quests/WorkersRation.md`,
  `WorkersSandwich.md`, `CooksExperiment.md` ; les trois quêtes sont `implemented` (archivé 2026-12-19). L'étape 4
  (« manger plusieurs plats ») reste reportée : à reprendre quand il y aura plus de plats à bonus (s'appuiera sur
  `MealEatenFact`).
- **Decision (2026-11-21):** deux personnages. Aldo (`Data/NPCs/Cook/`) reste receleur. Tonio (npc-020,
  `Data/NPCs/KitchenHand/`, ~20 ans) enseigne la cuisine et **ne parle jamais des affaires d'Aldo** (ni
  indice, ni renvoi vers lui). Fiche : `Data/NPCs/KitchenHand/CLAUDE.md` ; doc monde : `docs/World/NPCs/npc-020-tob.md`.
- **Idea:** une suite de quêtes donnée par Tonio qui enseigne les systèmes de cuisine existants :
  découverte par expérimentation (onglet Experiment, `spec-cooking-experiment-and-recipes`), objets recette
  (Storekeeper, `spec-recipe-items-and-craft-count`) et bonus du premier repas (`spec-meal-permanent-stat-bonus`),
  expliqué en jeu comme « varier ce qu'on mange, c'est bon pour le corps ».
- **Piste de suite (brouillon, non validé) :**
  1. Premier plat : Tonio demande des ingrédients, fait cuisiner une recette qu'il donne, le joueur mange →
     explication du premier repas.
  2. Expérimenter : Tonio donne seulement un indice / les ingrédients, le joueur trouve la combinaison
     (candidat : Apple Mushroom Sandwich, +5 PV max au premier repas).
  3. Acheter une recette chez Tonio (ex. Apple Trout Sandwich) et la cuisiner.
  4. (Optionnel) Varier : manger plusieurs plats différents pour la première fois → récompense.
- **Prochaine session (Unity ouvert) :**
  - ~~Lancer `quests:design`~~ (fait), puis `quests:implement` et `quests:audit` une fois les prérequis livrés.
  - `NPC_KitchenHand.asset` a été écrit à la main en YAML (copie de `NPC_FieldHand`) : vérifier qu'il
    s'importe sans erreur (`read_console`).
  - Placer Tonio dans StartingTown au cookhouse (Cook à (-6,20), feu à (-7,22)) avec routine, `PersistentID`
    et `KilledFact` (même fact dans `_killedFact`) ; tête / teinte de peau (`characters:portrait-face`).
- **To explore:** qui enseigne le crochetage ; une chaîne de quêtes de voleur / pickpocket pour Aldo ;
  `docs/World/NPCs/npc-011-innkeeper.md` parle encore d'une auberge (à mettre à jour).

### Combat readability: missing sounds and tells
- **Date:** 2026-12-04 · **Status:** designé (2026-12-19) → `_bmad-output/implementation-artifacts/spec-npc-swing-whooshes.md`
  (the swing whooshes only); wind-up tell, hit flash and block sounds wait in `deferred-work.md` → *spec-npc-swing-whooshes*.
- **Idea:** from the combat-feel review (spec-combat-sound-sync): NPC swing whooshes (AI swings are silent, so an
  incoming attack can't be heard), the block / perfect-block clips (`Cue_Block` / `Cue_PerfectBlock` are empty), a short
  hit flash on the victim's body (~80 ms), and a wind-up tell (sound or glint) when an enemy starts a heavy attack.
- **To explore:** which of these after the hit-stop / hit-effects follow-ups (`deferred-work.md`).
