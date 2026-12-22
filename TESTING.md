# Testing checklist

`make test` runs a scripted singleplayer run (see `tests/run_ingame_test.sh`) and ticks the boxes marked *(scripted)* below. It checks the base game only: when the game is started directly through Proton (`LAUNCHER=proton`), it can't see DLC ownership, so every DLC is off in that run.

## Reincarnated Halcyon Shrines

So far the mod has only been compiled and packaged. None of this has been run in-game.

### Single player

- [ ] Reincarnation inside a charging shrine: nobody dies, no stage transition, the shrine's enemies die, the shrine fills, the Halcyonite spawns.
- [ ] The crystal looks full afterwards (`FullGoldMaterialModifier` in `src/ShrineReincarnation.cs`).
- [ ] The Halcyonite has N elite effects at value N. The log prints each one.
- [ ] Dormant shrine, rising shrine, full shrine, and outside the radius: the ritual kills as in vanilla.
- [ ] Inside a sacrifice zone: the ritual travels as in vanilla.
- [ ] Reward panel at each tier: options shown, items you can take, chances.
- [ ] 7 items: the icons fit in one row and can all be clicked, with mouse and with a controller.
- [ ] Artifact of Command: the number of drops equals the items you can take.
- [ ] After a loop, the value goes up by 2.
- [ ] A new run resets the value. A ProperSave load restores it.
- [ ] Changing `RewardTiers` in-game applies to the next reward. Invalid text logs an error and uses the default.

### Multiplayer

Can't be tested on one machine.

- [ ] A modded client sees the shrine fill, the deaths and the elite effects.
- [ ] A client casting the ritual triggers the shrine the same way as the host.
- [ ] A client can pick several items from the panel, with and without the mod.

## Abnormal Duplicator

Base-game parts tested in-game by the script on 2026-11-08. DLC parts and multiplayer are untested.

### Single player

- [ ] The equipment drops from chests, equipment barrels and multishops, with the Recycler's model and its own icon. Registered, in the drop list, model and icon set *(scripted)*; not seen dropping yet.
- [ ] Aiming at an item shows the Recycler marker. A hidden item, coin or other non-item shows the red marker.
- [x] *(scripted, no target)* Pressing Q with no target, or on an item that can't be duplicated, does nothing and doesn't spend it.
- [x] *(scripted, Common and Legendary rows)* Each base row rolls the table's tiers and amounts. The log prints `Abnormal Duplicator: ... rolled ...`.
- [x] *(scripted)* Same tier: the same item comes back about 20% of the time.
- [ ] Void base: Common/Uncommon/Legendary/Boss results are items Void items corrupt. Void results are any Void rarity.
- [ ] Hallowed base: Void results are Void Uncommon or Legendary.
- [ ] Hex, page and food items use the Common/Uncommon rows and never give hexes or pages.
- [x] *(scripted, white scrap)* Scrap only gives scrap. Regenerating Scrap acts like an Uncommon item.
- [x] *(scripted)* Equipment gives another equipment.
- [ ] Rolling Lunar from a non-Lunar pickup prints "The one on the Moon laughs" in bold blue.
- [x] *(scripted)* After use it turns into Abnormal Duplicator (Used) with a notification, and back at the next stage.
- [x] *(scripted: the test run has no DLC; Boss came out at about 8%)* Without Survivors of the Void, Void results never appear and their chance moves to the smallest non-Lunar value.
- [ ] Artifact of Command: each copy drops as a Command essence of the rolled tier.
- [ ] MUL-T with two equipment slots, and Gesture of the Drowned.

### Multiplayer

- [ ] A client aiming at an item duplicates the item they see marked.
- [ ] A client's Used duplicator recharges at the next stage.
- [ ] A vanilla client is refused when joining a modded host.

## Atomic Clock

- [ ] It drops as an Uncommon item with the Delicate Watch model and its own icon. Registered with model and icon *(scripted)*; not seen dropping yet.
- [x] *(scripted)* Before the teleporter boss dies, the charge speed is vanilla.
- [x] *(scripted, one boss)* After every boss is dead, 1 stack charges 1.5× faster, 2 stacks 1.875×. Not tried with a Shrine of the Mountain.
- [ ] Void Fields, Void Seeds, Moon pillars and Halcyon Shrines aren't affected.
- [ ] Multiplayer: stacks of all living players add up.

## Titan's Blindfold

- [ ] It drops as a Lunar item with the Visions of Heresy model and its own icon. Registered with model and icon *(scripted)*.
- [x] *(scripted)* Enemies within the radius get the yellow outline and enemies outside don't (40 m: no at 1 stack, yes at 3).
- [ ] The outline shows behind walls. Bosses too.
- [x] *(scripted)* Vision is 150 m, then 75 m at 2 stacks, and back to normal when removed.
- [ ] With Hex of Blindness: 1 Hex + 1 Blindfold = 50 m.
- [ ] Multiplayer: other players don't see the holder's outlines, and the vision limit only applies to the holder.


## Quality

Scripted with Quality 0.8.5 on 2026-11-08, base game only.

- [x] Uncommon, Rare, Epic and Legendary versions of all three exist, with names, descriptions, icons and models.
- [x] Atomic Clock: 1 Epic = × 2.5, Epic + normal = × 3.125.
- [x] Titan's Blindfold: Legendary = 300 m vision and 60 m radius, Legendary + normal = 150 m and 72.5 m.
- [x] Abnormal Duplicator: a Legendary one gives Legendary copies about 60% of the time. Copying an Epic item can give an exact Epic copy.
- [x] A quality Duplicator turns into the used one of the same quality and recharges into it, and its copies can come out with its quality.
- [ ] Quality versions drop from Quality chests.

## LookingGlass

- [x] *(scripted)* The tooltips show the stats for all three, quality versions included.
