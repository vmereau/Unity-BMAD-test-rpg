# CLAUDE.md — Assets/_Game/Scripts/UI/Factions

> Factions tab (key O, last tab) and the text of the stats-screen rank lines
> (spec-faction-6-faction-screen-and-stats-line; rules: `_bmad-output/specs/spec-player-faction-system/faction-rules.md`
> → Faction screen). Faction state itself: `Scripts/Factions/CLAUDE.md`. Namespace `Game.UI`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `FactionScreenModel` (static, pure) | Builds a `FactionCardModel` per catalog faction (catalog order) from `PlayerFactionState` only: undiscovered → "? ? ?" and nothing else; discovered → name (`factionName`, else asset name), emblem, effective standing label, rank lines (member only), Shunned blocks, unlocked lore. `PageBlocks(card, into)` = the page's paragraphs (Shunned blocks "cause\nfix" → rank lines → lore under its title); `IsDanger(standing)` = Hostile / Shunned; `StatsLines(state)` = "{faction} — {rank title}" per membership. Tested by `FactionScreenTests`. |
| `FactionScreenUI` (`IScreenPanel`) | Root of `Menus/FactionScreenUI` on `UICanvas` (Slate & Bone pick 20B, `HubTabsSlateLayoutBuilder`): `HubListRowUI` rows in the slate column (`Prefabs/UI/Factions/FactionRow.prefab`: emblem well, name, standing word), the `FactionPageUI` on the right. Reads `WorldStateManager.Instance.Factions` live, never caches state. `Select(faction)` keeps the selection for the next open; public `Paint(cards)` for the edit-mode preview. |
| `FactionPageUI` | The 880 px page: title (greyed when undiscovered), then the blocks cloned in heading / paragraph pairs from two inactive templates under `Blocks`. Fits its content up to 960, then scrolls; `FitHeight` is public for the preview. |

## Rules

- **Text only from the model.** Shown: name, emblem, named standing, unlocked lore, "Rank: {title}" + "Ranks held:
  …" (the `RanksHeld` path), Shunned cause / fix. **Never**: an NPC's membership, a pair relation other than a derived
  cause, a rank title not held, a promotion condition, any number but the fine. A Former member shows no rank (nothing
  stores the ranks once held), Hostile has no cause line.
- **The standing word is written once, in the list row** (danger for Hostile / Shunned, always a word): never on the page, as a
  line or a heading (spec-faction-tab-standing-once). A member without a titled rank has no rank paragraph.
- **Shunned blocks**: earned first — "Murder witnessed: Tonio, Worker." (the faction's own fine records, named dead in
  recording order, repeats kept, unnamed ones left out; none named → "Murder witnessed."; `MurderCause`, spec-fine-records)
  else "You have been cast out.", then
  "Pay the fine ({GetFine}g) to {AuthorityNpc.entityName}." or "No one will take your fine." (no authority, or a dead one:
  `PlayerFactionState.IsAuthorityDead`, spec-faction-7); then one derived block per
  held membership the faction shuns now (`PlayerFactionState.ShunnersOf`): "They shun members of {A}." / "Leaving {A}
  lifts it."
- **Refresh** (while open, coalesced in `LateUpdate`): `OnPlayerFactionChanged`, `OnWorldFactChanged` (reveal, lore and
  relation facts — a relation flip raises no faction event) and `OnLoadFinished` (`Restore` raises nothing); plus on open.
- **Stats lines** live in `CharacterStatsUI` (`Screens/CLAUDE.md`); a click calls `UIScreenManager.OpenFactions(faction)`.
- Emblem wells are a 42 px `SlateWell`; the `Icon` Image is hidden when the sprite is null (no faction has an emblem
  yet; undiscovered rows never show one). Undiscovered rows show a greyed "? ? ?" and no word. No faction-specific art
  lives here.
