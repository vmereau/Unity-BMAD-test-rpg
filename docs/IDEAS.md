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
- **Idea:** Voss's audience (`CompanyAudience`) opens once the player has finished about 10 quests out of about 15,
  scattered across the NPCs of the camp and the work sites, instead of today's four required ones. No single quest is
  necessary. A quest can also be finished in a way that doesn't count: hitting Reeve Pell in `WolvesAtTheFarm`
  (`docs/World/Quests/WolvesAtTheFarm.md` → Company audience).
- **To explore:** a computed fact that counts quests (list, number needed, a fact per quest that cancels its credit); the number while
  fewer quests exist (e.g. 4 of 5: today's four and the wolves); when the audience fails, since one failed quest no longer closes
  it; the lines of Voss, Pell and Osgar that name the thief and the count as if both were done; how the player sees
  his progress; whether an offer already made can be withdrawn; the same rule for the gang?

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

### Tob (aide de cuisine) : suite de quêtes tutoriel cuisine
- **Date:** 2026-11-21 · **Status:** designé (2026-11-26) → `docs/World/Quests/WorkersRation.md`,
  `WorkersSandwich.md`, `CooksExperiment.md` ; les trois quêtes sont `implemented` (archivé 2026-12-19). L'étape 4
  (« manger plusieurs plats ») reste reportée : à reprendre quand il y aura plus de plats à bonus (s'appuiera sur
  `MealEatenFact`).
- **Decision (2026-11-21):** deux personnages. Aldric (`Data/NPCs/Cook/`) reste receleur. Tob (npc-020,
  `Data/NPCs/KitchenHand/`, ~20 ans) enseigne la cuisine et **ne parle jamais des affaires d'Aldric** (ni
  indice, ni renvoi vers lui). Fiche : `Data/NPCs/KitchenHand/CLAUDE.md` ; doc monde : `docs/World/NPCs/npc-020-tob.md`.
- **Idea:** une suite de quêtes donnée par Tob qui enseigne les systèmes de cuisine existants :
  découverte par expérimentation (onglet Experiment, `spec-cooking-experiment-and-recipes`), objets recette
  (Storekeeper, `spec-recipe-items-and-craft-count`) et bonus du premier repas (`spec-meal-permanent-stat-bonus`),
  expliqué en jeu comme « varier ce qu'on mange, c'est bon pour le corps ».
- **Piste de suite (brouillon, non validé) :**
  1. Premier plat : Tob demande des ingrédients, fait cuisiner une recette qu'il donne, le joueur mange →
     explication du premier repas.
  2. Expérimenter : Tob donne seulement un indice / les ingrédients, le joueur trouve la combinaison
     (candidat : Apple Mushroom Sandwich, +5 PV max au premier repas).
  3. Acheter une recette chez Tob (ex. Apple Trout Sandwich) et la cuisiner.
  4. (Optionnel) Varier : manger plusieurs plats différents pour la première fois → récompense.
- **Prochaine session (Unity ouvert) :**
  - ~~Lancer `quests:design`~~ (fait), puis `quests:implement` et `quests:audit` une fois les prérequis livrés.
  - `NPC_KitchenHand.asset` a été écrit à la main en YAML (copie de `NPC_FieldHand`) : vérifier qu'il
    s'importe sans erreur (`read_console`).
  - Placer Tob dans StartingTown au cookhouse (Cook à (-6,20), feu à (-7,22)) avec routine, `PersistentID`
    et `KilledFact` (même fact dans `_killedFact`) ; tête / teinte de peau (`characters:portrait-face`).
- **To explore:** qui enseigne le crochetage ; une chaîne de quêtes de voleur / pickpocket pour Aldric ;
  `docs/World/NPCs/npc-011-innkeeper.md` parle encore d'une auberge (à mettre à jour).

### Combat readability: missing sounds and tells
- **Date:** 2026-12-04 · **Status:** designé (2026-12-19) → `_bmad-output/implementation-artifacts/spec-npc-swing-whooshes.md`
  (the swing whooshes only); wind-up tell, hit flash and block sounds wait in `deferred-work.md` → *spec-npc-swing-whooshes*.
- **Idea:** from the combat-feel review (spec-combat-sound-sync): NPC swing whooshes (AI swings are silent, so an
  incoming attack can't be heard), the block / perfect-block clips (`Cue_Block` / `Cue_PerfectBlock` are empty), a short
  hit flash on the victim's body (~80 ms), and a wind-up tell (sound or glint) when an enemy starts a heavy attack.
- **To explore:** which of these after the hit-stop / hit-effects follow-ups (`deferred-work.md`).
