# CLAUDE.md — Assets/_Game/Scripts/UI/Factions

> Factions tab (key O, last tab) and the text of the stats-screen rank lines
> (spec-faction-6-faction-screen-and-stats-line; rules: `_bmad-output/specs/spec-player-faction-system/faction-rules.md`
> → Faction screen). Faction state itself: `Scripts/Factions/CLAUDE.md`. Namespace `Game.UI`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `FactionScreenModel` (static, pure) | Builds a `FactionCardModel` per catalog faction (catalog order) from `PlayerFactionState` only: undiscovered → "? ? ?" and nothing else; discovered → name (`factionName`, else asset name), emblem, effective standing label, rank lines (member only), Shunned blocks, unlocked lore. `DetailsText(card)` = the details pane's rich text; `StatsLines(state)` = "{faction} — {rank title}" per membership. Tested by `FactionScreenTests`. |
| `FactionScreenUI` (`IScreenPanel`) | Root of `Menus/FactionScreenUI` on `UICanvas`: list rows on the left, details on the right (quest-log rects). Reads `WorldStateManager.Instance.Factions` live, never caches state. `Select(faction)` keeps the selection for the next open. |
| `FactionRowUI` | One list row (`Prefabs/UI/Factions/FactionRow.prefab`): emblem well, name, standing; hover / selected tint like `QuestButtonUI`. `Bind(card, onSelect)`: rows are reused across refreshes. |

## Rules

- **Text only from the model.** Shown: name, emblem, named standing, unlocked lore, "Member — {title}" + "Ranks held:
  …" (the `RanksHeld` path), Shunned cause / fix. **Never**: an NPC's membership, a pair relation other than a derived
  cause, a rank title not held, a promotion condition, any number but the fine. A Former member shows no rank (nothing
  stores the ranks once held), Hostile has no cause line.
- **Shunned blocks**: earned first — "Murder witnessed." (unpaid murders > 0) else "You have been cast out.", then
  "Pay the fine ({GetFine}g) to {AuthorityNpc.entityName}." or "No one will take your fine." (no authority, or a dead one:
  `PlayerFactionState.IsAuthorityDead`, spec-faction-7); then one derived block per
  held membership the faction shuns now (`PlayerFactionState.ShunnersOf`): "They shun members of {A}." / "Leaving {A}
  lifts it."
- **Refresh** (while open, coalesced in `LateUpdate`): `OnPlayerFactionChanged`, `OnWorldFactChanged` (reveal, lore and
  relation facts — a relation flip raises no faction event) and `OnLoadFinished` (`Restore` raises nothing); plus on open.
- **Stats lines** live in `CharacterStatsUI` (`Screens/CLAUDE.md`); a click calls `UIScreenManager.OpenFactions(faction)`.
- Emblem slots are a `SlotWell` frame with an `Emblem` Image hidden when the sprite is null (missing emblem or
  undiscovered). No faction-specific art lives here.
