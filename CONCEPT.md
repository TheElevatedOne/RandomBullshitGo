# Concepts

Ideas for Random Bullshit Go. One section per idea; copy the template at the bottom for a new one.

Status: `idea` → `planned` → `in progress` → `done` (or `dropped`).

## Reincarnated Halcyon Shrines

- **Status:** done (0.1.0)
- **Needs:** Hallowed Concepts, Seekers of the Storm

On start of a run, these variables are allocated. If a variable already exists in the game, use that one instead.

- `HalcyonShrineFinishedReincarnation = 0`
- `LoopCounter = 0` (the game's own loop count)

When a player uses a Page of Reincarnation (without dying) in the radius of a Halcyon Shrine, all enemies spawned by the shrine die, the shrine charges to full, and `HalcyonShrineFinishedReincarnation` goes up by `1 + LoopCounter`.

When a Halcyonite spawns, it gets `HalcyonShrineFinishedReincarnation` random elite effects.

Shrine rewards by `HalcyonShrineFinishedReincarnation`:

| Value | Common | Uncommon | Legendary | Boss | Items shown | Items you can take |
| --- | --- | --- | --- | --- | --- | --- |
| 1–3 | 50% | 40% | 10% | 0% | 5 | 3 |
| 4–7 | 40% | 45% | 10% | 5% | 5 | 3 |
| 8–11 | 25% | 55% | 12% | 8% | 5 | 4 |
| 12–15 | 0% | 65% | 20% | 15% | 7 | 5 |
| 16–19 | 0% | 55% | 25% | 20% | 7 | 5 |
| 20–23 | 0% | 45% | 30% | 25% | 7 | 6 |
| 24+ | 0% | 30% | 35% | 35% | 7 | 6 |

From 16 on, the tiers are a guess at "etc.". Change them here and in the `RewardTiers` default.


## Abnormal Duplicator

- **Status:** done (0.2.0)
- **Needs:** nothing. Supports items from every DLC and from other mods.
- **Multiplayer:** everyone needs the mod, because it adds a new equipment.

An equipment item with once per stage usage, duplicates an item you choose and upgrades it/downgrades it/keeps it (the copy) based on percentages.

The equipment will work like "Trophy Hunter's Tricorn", such as after use it will stop working, but will refresh/renew on a new stage.

In game visual will function similarly to recycler.

### Decisions

- **Using it:** aim at an item lying on the ground and press Q, like the Recycler. If you aren't aiming at an item, nothing happens and it isn't used up.
- **Used state:** after use, the equipment turns into a "Used" version (not discarded). It recharges when you teleport to a new stage and can be used again.
- **Rarity:** a normal orange equipment. It has no downside, so it isn't Lunar.
- **Original item:** kept. Only the copy is upgraded, downgraded or kept as is.
- **Result:** the duplicated item or items drop on the ground.
- **Table cells:** `70 x 2` means a 70% chance to get 2 items.
- **Hallowed** is the game's `Cursed` item tier.
- **Where it drops:** from every vanilla source of equipment except printers.
- **Multiplayer:** everyone needs the mod, the Halcyon shrine feature included.

Rolling rules:

- **Same tier (20:80):** 20% the same item, 80% split across the rest of the tier. Only for Common, Uncommon, Legendary, Boss and Hallowed.
- **Landing on Void:** no 20:80. Which Void items it picks from:
  - Common, Uncommon, Legendary, Boss: the matching Void rarity (Common → Void common, Uncommon → Void uncommon, Legendary → Void legendary, Boss → Void boss).
  - Hexes and pages: Void common. Food items: Void uncommon.
  - Hallowed: Void uncommon and Void legendary together.
  - Void: any Void item, rarity doesn't matter.
- **Landing on Lunar:** a random Lunar item. No 20:80, also when a Lunar item lands on Lunar. The chat message only shows when the base item isn't Lunar.
- **Duplicating a Void item:** the result is a random item from the tier it lands on, chosen from the items in that tier that can be corrupted into a Void item. If it lands on Hallowed or Lunar, which have no corruptible items, the result is a random Hallowed or random Lunar item instead.
- **Hexes and pages:** use the Common row and can give other items. Other items never give hexes or pages.
- **Food items:** use the Uncommon row, the same way as hexes.
- **Equipment:** aiming at an equipment gives only another random equipment. No 20:80. Lunar equipment 0.1%, elite aspects 0.01%, normal equipment the rest (99.89%). Normal equipment includes the Abnormal Duplicator.
- **Scrap:** gives only scrap (Common → white scrap, Uncommon → green, Legendary → red, Boss → yellow). The Void, Hallowed and Lunar columns are removed, and their chance goes to the smallest value in the row, the same as for a missing DLC. Regenerating Scrap isn't scrap: it's a normal Uncommon item.
- **Hidden items and modded tiers:** excluded. Aiming at them does nothing.
- **Missing DLC:** that DLC's items are removed from the pools. If a whole column is gone (Void without Survivors of the Void, Hallowed without Hallowed Concepts), its chance is added to the smallest value in the row, not counting Lunar. For example, Common without Survivors of the Void moves the Void 5 to Hallowed (0.9 → 5.9).
- **Modded items:** supported when they're in one of the tiers above.

Change table:

Percentages will work as "Percentage x Amount", where amount is the amount of items to be converted to, so example: a red item duplicated into 4 white items.

| Base Item Tier | Common | Uncommon | Legendary | Boss | Void | Hallowed | Lunar |
| -------------- | ------ | -------- | --------- | ---- | ---- | -------- | ----- |
| Common         | 72 x 1 | 15 x 1   | 5 x 1     | 2x1  | 5x1  | 0.9x1    | 0.1x1 |
| Uncommon       | 20 x 3 | 60 x 1   | 8 x 1     | 4x1  | 6x2  | 1.9x1    | 0.1x1 |
| Legendary      | 5  x 5 | 15 x 3   | 60 x 1    | 8x1  | 8x2  | 3.9x1    | 0.1x1 |
| Boss           | 1 x 10 | 8 x 6    | 12 x 3    | 64x1 | 8x3  | 6.9x2    | 0.1x1 |
| Void           | 30 x 2 | 20 x 1   | 10 x 1    | 5x1  | 30x1 | 4.9x1    | 0.1x1 |
| Hallowed       | 3 x 6  | 11 x 4   | 17 x 2    | 9x1  | 5x3  | 54.9x1   | 0.1x1 |
| Lunar          | 0x0    | 0x0      | 0x0       | 0x0  | 0x0  | 0x0      | 100x1 |

If an item is duplicated and goes through the converter and results in the:
- same item tier - give the item being duplicated 20% and divide the 80% across all the rest of the items in the same tier, roll that chance
- void item - randomly give void item, if 3 are supposed to drop, it should be 3 random rolls
- lunar item - (only from other item tiers, not lunar to lunar) displays a message in chat in bright bold  blue "The one on the Moon laughs"

If a player uses the equipment on a void item, it should roll and only give items in the tier that it fell on, that can corrupt to void items, so ex. Tri-tip needle from common tier, ATG-Missile from Uncommon, etc.

## Atomic Clock

- **Status:** done (0.3.0)
- **Tier:** Uncommon
- **Needs:** nothing

After killing the boss, charge the teleporter 50% faster (+25% per stack)

### Decisions

- **When:** once every teleporter boss is dead. With several teleporter bosses (Shrine of the Mountain), once all of them are dead.
- **Where:** only the teleporter. Other charge zones have no boss to kill.
- **Charge rate:** × 1.5 for the first stack, then × 1.25 for each further stack: rate = 1.5 × 1.25^(stacks − 1). For example, 2 stacks make a 90 s teleporter take 90 / (1.5 × 1.25) = 48 s.
- **Multiplayer:** the whole team's stacks are added together, like Focused Convergence.

## Titan's Blindfold

- **Status:** done (0.3.0)
- **Tier:** Lunar
- **Needs:** nothing, except Hallowed Concepts for the Hex of Blindness interaction

Creates a yellow blooming highlight around enemies and shows it even behind walls in radius of 25m (+50% per stack)
Reduces your vision to 150m (-50% per stack) (Also stacks with Hex of Blindness)

### Decisions

- **Highlight:** a glowing yellow outline on every enemy in the radius, bosses included, visible through walls.
- **Who sees it:** only the player holding the item.
- **Radius:** 25 m, +50% of the base per further stack (25, 37.5, 50 m).
- **Vision:** 150 m, halved per further stack (150, 75, 37.5 m).
- **With Hex of Blindness:** take the smaller cap (100 m from the hex) and halve it once per stack of either: vision = cap / 2^(hex stacks + blindfold stacks − 1). For example, 1 Hex + 1 Blindfold = 50 m.
- **Highlight beyond vision:** yes, on purpose. At high stacks you see highlights but not the surroundings.
