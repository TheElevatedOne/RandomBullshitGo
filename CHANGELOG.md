# Changelog

## 0.4.0

Support for Quality and LookingGlass.

- Added: Quality versions (Uncommon, Rare, Epic, Legendary) of the Atomic Clock, Titan's Blindfold and the Abnormal Duplicator, with their own numbers. A quality duplicator can give quality copies.
- Added: LookingGlass tooltip stats for all three.
- Changed: the Abnormal Duplicator's same-item roll keeps a quality item's quality.

## 0.3.0

Two new items.

- Added: Atomic Clock (Uncommon). Once every teleporter boss is dead, the teleporter charges 50% faster, × 1.25 per extra stack across the whole team.
- Added: Titan's Blindfold (Lunar). Enemies within 25 m (+12.5 m per stack) glow yellow through walls for the holder, and vision drops to 150 m, halved per extra stack and combined with Hex of Blindness.

## 0.2.0

New feature: the Abnormal Duplicator.

- Added: the Abnormal Duplicator, an orange equipment. Aim at an item on the ground and use it to drop copies that can be upgraded, downgraded or stay in the same tier. It works once per stage, then turns into a Used version until the next stage.
- Changed: all players now need the mod, because it adds equipment. Before, only the host did.
- Added: R2API Items and R2API Language as dependencies.

## 0.1.0

First feature: Reincarnated Halcyon Shrines.

- Added: using a Page of Reincarnation inside a charging Halcyon Shrine kills the shrine's enemies and charges it to full, without killing anyone.
- Added: `HalcyonShrineFinishedReincarnation` goes up by 1 + the loop count each time. Every Halcyonite gets that many random elite effects.
- Added: reward tiers based on that value, with up to 7 items shown. Configurable with `RewardTiers`.
