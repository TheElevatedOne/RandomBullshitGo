# Random Bullshit Go

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

![Icon](https://raw.githubusercontent.com/TheElevatedOne/RandomBullshitGo/refs/heads/main/icon.png)

A mod that \[ **all players need** \], because it adds new items and equipment.

A collection of random ideas added to the game because they seemed fun. It isn't focused on any one thing; each idea has its own section below.

## Features

| Feature | Needs |
| --- | --- |
| [Reincarnated Halcyon Shrines](#reincarnated-halcyon-shrines) | Hallowed Concepts, Seekers of the Storm |
| [Abnormal Duplicator](#abnormal-duplicator) | Nothing. Works with items from every DLC and from other mods |
| [Items](#items): Atomic Clock, Titan's Blindfold | Nothing |

## Reincarnated Halcyon Shrines

Use a Page of Reincarnation inside a Halcyon Shrine to finish the shrine without dying. Each shrine you finish this way makes Halcyonites stronger and shrine rewards better for the rest of the run.

### How to use it

1. Activate a Halcyon Shrine and wait for its bubble to appear. Gold starts draining.
2. Cast **Reincarnation** from the N'tormat within the shrine's 30 m radius. Only the circle's position counts, so you can walk away while it charges.
3. When the ritual fires, nobody dies and no stage transition starts. The shrine's enemies die, the shrine charges to full and the Halcyonite spawns.

The page is spent as usual. The ritual keeps its vanilla effect, including killing you, if:

- the shrine is still dormant, rising out of the ground, or already full
- you are inside a real sacrifice zone, which takes priority because that ritual is how you travel

### What it changes

`HalcyonShrineFinishedReincarnation` starts at 0 each run and goes up by **1 + the number of loops completed** for each shrine finished this way. `LoopCounter` is the game's own loop count. While the value is 1 or more:

- **Every Halcyonite**, including ones not spawned by a shrine, gets that many different random elite effects. They add no extra health or damage, and only one elite colour can show on the body.
- **Every Halcyon Shrine's** reward uses the table below, whatever the gold drained and however the shrine was finished.

| Value | Common | Uncommon | Legendary | Boss | Items shown | Items you can take |
| --- | --- | --- | --- | --- | --- | --- |
| 1–3 | 50% | 40% | 10% | 0% | 5 | 3 |
| 4–7 | 40% | 45% | 10% | 5% | 5 | 3 |
| 8–11 | 25% | 55% | 12% | 8% | 5 | 4 |
| 12–15 | 0% | 65% | 20% | 15% | 7 | 5 |
| 16–19 | 0% | 55% | 25% | 20% | 7 | 5 |
| 20–23 | 0% | 45% | 30% | 25% | 7 | 6 |
| 24+ | 0% | 30% | 35% | 35% | 7 | 6 |

With the Artifact of Command, you get one Command drop for each item you can take, rolled from the same chances.

## Abnormal Duplicator

| Icon | Name | Description |
| --- | --- | --- |
| <img src="https://raw.githubusercontent.com/TheElevatedOne/RandomBullshitGo/refs/heads/main/assets/AbnormalDuplicator.png" alt="Abnormal Duplicator icon" width="64"> | Abnormal Duplicator | Aim at an item on the ground to **duplicate** it. The original stays, and the copy is **upgraded, downgraded or kept** in its tier, sometimes as several items. Works **once per stage**. |

### How to use it

1. Aim at an item lying on the ground, like with the Recycler. The Recycler's marker shows on it, or its red marker if the item can't be duplicated.
2. Press <kbd>Q</kbd>. The copies fly out of the item, which stays where it was.
3. The equipment turns into **Abnormal Duplicator (Used)** and turns back when you reach the next stage.

If you aren't aiming at an item that can be duplicated, pressing <kbd>Q</kbd> does nothing and the charge isn't spent.

It is a normal orange equipment. It drops from chests, equipment barrels, multishops and the other places equipment drops from.

### What the copy becomes

Each cell is the chance, then how many items you get. For example, a Legendary item has a 5% chance to turn into 5 copies of one Common item. The item is rolled once and you get that many of it, except for Void, where every copy is rolled on its own.

| Base item | Common | Uncommon | Legendary | Boss | Void | Hallowed | Lunar |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Common | 72% × 1 | 15% × 1 | 5% × 1 | 2% × 1 | 5% × 1 | 0.9% × 1 | 0.1% × 1 |
| Uncommon | 20% × 3 | 60% × 1 | 8% × 1 | 4% × 1 | 6% × 2 | 1.9% × 1 | 0.1% × 1 |
| Legendary | 5% × 5 | 15% × 3 | 60% × 1 | 8% × 1 | 8% × 2 | 3.9% × 1 | 0.1% × 1 |
| Boss | 1% × 10 | 8% × 6 | 12% × 3 | 64% × 1 | 8% × 3 | 6.9% × 2 | 0.1% × 1 |
| Void | 30% × 2 | 20% × 1 | 10% × 1 | 5% × 1 | 30% × 1 | 4.9% × 1 | 0.1% × 1 |
| Hallowed | 3% × 6 | 11% × 4 | 17% × 2 | 9% × 1 | 5% × 3 | 54.9% × 1 | 0.1% × 1 |
| Lunar | – | – | – | – | – | – | 100% × 1 |

- **Same tier:** 20% for the same item, 80% for another item of that tier.
- **Void:** a Void item of the matching rarity. Hallowed gives a Void Uncommon or Legendary, and a Void item gives any Void item.
- **Lunar:** a random Lunar item. When anything but a Lunar item rolls Lunar, the chat says **The one on the Moon laughs**.
- **Copying a Void item:** a Common, Uncommon, Legendary or Boss result is an item that Void items corrupt, like Tri-Tip Dagger or AtG Missile Mk. 1.
- **Hexes and pages** use the Common row, **food items** the Uncommon row. No item copies into a hex or page.
- **Scrap** only copies into scrap of the rolled tier. Regenerating Scrap counts as a normal Uncommon item.
- **Equipment** copies into another equipment: 0.1% Lunar equipment, 0.01% elite aspect, otherwise a normal equipment, including the Abnormal Duplicator.
- **Missing DLC:** a column with nothing to give is removed, and its chance goes to the smallest value left in the row, not counting Lunar.
- **Can't be duplicated:** hidden items, items from modded tiers, and anything that isn't an item or equipment.

With the Artifact of Command, each copy drops as a Command essence of the rolled tier.

## Items

| Icon | Name | Tier | Description |
| --- | --- | --- | --- |
| <img src="https://raw.githubusercontent.com/TheElevatedOne/RandomBullshitGo/refs/heads/main/assets/AtomicClock.png" alt="Atomic Clock icon" width="64"> | Atomic Clock | Uncommon | Once every teleporter boss is dead, the teleporter charges **50% faster** *(× 1.25 per stack)*. The whole team's stacks count. |
| <img src="https://raw.githubusercontent.com/TheElevatedOne/RandomBullshitGo/refs/heads/main/assets/TitansBlindfold.png" alt="Titan's Blindfold icon" width="64"> | Titan's Blindfold | Lunar | Enemies within **25 m** *(+12.5 m per stack)* glow **yellow through walls**. Your vision drops to **150 m** *(halved per stack)*. |

### Atomic Clock

- The speed-up starts once every boss of the teleporter event is dead, including the extra ones from Shrines of the Mountain. Other charge zones (Void Fields, Void Seeds, Moon pillars, Halcyon Shrines) aren't affected.
- The charge rate is multiplied by 1.5 × 1.25^(stacks − 1). With 2 stacks, a 90 s teleporter takes 48 s.
- Stacks from every living player on the team are added together, the same way as Focused Convergence. It multiplies with Focused Convergence.

### Titan's Blindfold

- Only the player holding it sees the outlines, bosses included. Enemies outside your vision are still outlined, so at high stacks you see the outlines but not the level around them.
- Vision is 150, 75, 37.5 m for 1, 2, 3 stacks.
- With Hex of Blindness, vision starts at the hex's 100 m and halves once for every stack of either: vision = 100 m / 2^(hexes + blindfolds − 1). For example, 1 Hex and 1 Blindfold give 50 m.

## Quality

With [Quality](https://thunderstore.io/c/riskofrain2/p/Goorakh/Quality/) installed, every item and the Abnormal Duplicator get Uncommon, Rare, Epic and Legendary versions. Quality copies count as normal copies too, like Quality's own items. The best copy you hold sets the first-stack value, and every other copy adds its own tier's per-stack value.

| Thing | Normal | Uncommon | Rare | Epic | Legendary |
| --- | --- | --- | --- | --- | --- |
| Atomic Clock: first stack | +50% | +70% | +100% | +150% | +200% |
| Atomic Clock: each further stack | × 1.25 | × 1.35 | × 1.5 | × 1.75 | × 2 |
| Titan's Blindfold: radius | 25 m | 30 m | 37.5 m | 45 m | 60 m |
| Titan's Blindfold: each further stack | +12.5 m | +15 m | +18.75 m | +22.5 m | +30 m |
| Titan's Blindfold: vision cap | 150 m | 175 m | 200 m | 250 m | 300 m |
| Abnormal Duplicator: same item chance | 20% | 25% | 30% | 40% | 50% |
| Abnormal Duplicator: copy gets its quality | – | 15% | 25% | 40% | 60% |

- **Titan's Blindfold** still halves vision for every extra stack, and Hex of Blindness still caps it at 100 m.
- **Abnormal Duplicator:** each copy rolls on its own for the duplicator's quality, and a copy already at that quality or above keeps its own. When you copy a quality item, the copy rolls as the normal item, except that "same item" gives an exact copy, quality included. A used quality duplicator recharges into the same quality.
- Titan's Blindfold is Lunar, and Quality doesn't roll quality for Lunar drops, so quality blindfolds come from the Duplicator or other Quality sources only.

## LookingGlass

With [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/), the item tooltips show the numbers for your stack count, quality versions included:

| Item | Shows |
| --- | --- |
| Atomic Clock | Charge speed after the boss |
| Titan's Blindfold | Highlight radius and vision, counting your Hex of Blindness |
| Abnormal Duplicator | Same item chance, quality copy chance and aim range |

## Multiplayer

| Who | Needs the mod? | Without it |
| --- | --- | --- |
| Host | Yes | Nothing in the mod runs |
| Other players | Yes | Their game doesn't know the new items and equipment, so they shouldn't join a host that has the mod |

Only the host's config applies.

## Config

`BepInEx/config/com.elevated.RandomBullshitGo.cfg` appears after the first launch. With Risk Of Options, you can also edit it in-game. Only the host's value applies.

| Key | Default | Description |
| --- | --- | --- |
| `RewardTiers` | The table above | Tiers separated by `;`, each written `from:common/uncommon/legendary/boss/shown/pick`. Example: `1:50/40/10/0/5/3`. If it can't be read, the default is used and an error is logged. |

## Compatibility

- Each feature lists the DLC it needs in the table above. Without that DLC, the feature does nothing.
- ProperSave keeps `HalcyonShrineFinishedReincarnation` in the save file.
- Items and equipment from other mods work with the Abnormal Duplicator when they use one of the tiers in its table.
- [Quality](#quality) and [LookingGlass](#lookingglass) are supported but not needed.

## Installation

Use r2modman, or copy the files to `BepInEx/plugins/ELEVATED-RandomBullshitGo/`.

## Building

Requires the .NET SDK, the game, and an r2modman profile that has been launched since the last game update, with R2API (Items, Language), Risk Of Options, ProperSave, Quality and LookingGlass installed. Quality and LookingGlass are only needed to build. The default profile is `Hallowed Ready`.

```sh
make build                              # bin/Release/RandomBullshitGo.dll
make install PROFILE_DIR=/path/to/profile
make package                            # dist/ELEVATED-RandomBullshitGo-<version>.zip
```

The item and equipment icons in `assets/` are built into the DLL. They are renders of Blender models made by the scripts in `tools/blender/`. To change a model, edit its script and run:

```sh
make icons                              # needs blender; rewrites assets/*.png and art/icons.blend
```

The scripted in-game test plays a singleplayer run in a throwaway profile, checks each item, and quits the game. Don't click in the game window while it runs.

```sh
make test                               # with Quality, LookingGlass, Risk Of Options and ProperSave
make test-minimal                       # only the hard dependencies
LAUNCHER=proton make test               # skip Steam's Proton setting and use the newest Proton in compatibilitytools.d
```

Results and screenshots land in `tests/.profile-<mode>/BepInEx/rbgtest/`.

See [TESTING.md](TESTING.md) for what has not been tested yet, and [CONCEPT.md](CONCEPT.md) for planned features.

## License

MIT, see [LICENSE](LICENSE).
