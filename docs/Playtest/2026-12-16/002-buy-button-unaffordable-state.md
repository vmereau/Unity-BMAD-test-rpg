---
note: 2
session: 2026-12-16
recorded: 2026-12-16T18:43:13
type: improvement
system: ui
status: done
spec: spec-unavailable-button-look.md
title: Buy button should show clearly that the player can't afford the item
---

# Buy button should show clearly that the player can't afford the item

![screenshot](002.jpg)

**Summary:** When the player lacks the gold for an item, the Buy button may be greyed, but not enough to read as "you
can't pay". Make the lack of money obvious, for example with a red underline / accent, or a toast such as "You don't
have enough gold to buy this item".

**Transcript (fr):**
> le bouton baille pour acheter quelque chose à un marchand lorsqu'on n'a pas assez d'argent et peut-être griser mais il n'est pas assez bien grisé pour montrer que le joueur manque d'argent il devrait avoir quelque chose comme être souligné en rouge ou y avoir un toast comme vous n'avez pas assez d'argent pour acheter cet objet il faut améliorer la lisibilité de de cette fonctionnalité du fait du manque d'argent

"le bouton baille" is read as "le bouton Buy".

**Context:** Day 1, 08:44 · StartingTown · player (-12.2, 0.0, 19.1) facing 288° · Tob's trade screen, Salt Pork selected
(price 6g, player has 0g) · menu closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 32.5 s

**Warnings / errors since the previous note:**
- 18:42:57, 18:43:00 · Warning ×2 · `[Economy] TrySpend failed: requested 6, have 0` (purchases tried without the gold)

**Where to look:** `Scripts/UI/Inventory/TradeDetailActions.cs` (`ShowBuy` already turns the button non-interactable) and
`Prefabs/UI/Trade/TradeDetailActions.prefab`: in the screenshot the "Buy" label stays at full brightness. The price line
stays bone too, where the cooking card paints short ingredients in the danger colour. `CONTAINER_TRADE.md` lists "a
clearer disabled state for the detail buttons" as deferred. A refusal toast channel exists (`OnTradeRefused`). Same
theme as [note 3](003-grey-out-cook-button-without-ingredients.md).
