using System.Collections.Generic;
using RoR2;

namespace RandomBullshitGo
{
    // Works out what the Abnormal Duplicator turns a pickup into. See the Abnormal Duplicator section in CONCEPT.md.
    internal static class DuplicatorRolls
    {
        private enum Column { Common, Uncommon, Legendary, Boss, Void, Hallowed, Lunar }

        private enum Row { Common, Uncommon, Legendary, Boss, Void, Hallowed, Lunar }

        // Hexes and pages use the Common row, food the Uncommon row. Neither gets the 20:80 same-item rule.
        private enum Kind { Normal, Hex, Food, Scrap }

        private const int ColumnCount = 7;
        // Per Duplicator quality tier (normal, Uncommon .. Legendary, from the Quality mod).
        internal static readonly float[] SameItemChance = { 0.2f, 0.25f, 0.3f, 0.4f, 0.5f };
        internal static readonly float[] QualityCopyChance = { 0f, 0.15f, 0.25f, 0.4f, 0.6f };
        private const double AspectChance = 0.01;
        private const double LunarEquipmentChance = 0.1;

        // Percent chance and amount per base row, in Column order.
        private static readonly (double chance, int count)[][] Table =
        {
            new[] { (72.0, 1), (15.0, 1), (5.0, 1), (2.0, 1), (5.0, 1), (0.9, 1), (0.1, 1) },
            new[] { (20.0, 3), (60.0, 1), (8.0, 1), (4.0, 1), (6.0, 2), (1.9, 1), (0.1, 1) },
            new[] { (5.0, 5), (15.0, 3), (60.0, 1), (8.0, 1), (8.0, 2), (3.9, 1), (0.1, 1) },
            new[] { (1.0, 10), (8.0, 6), (12.0, 3), (64.0, 1), (8.0, 3), (6.9, 2), (0.1, 1) },
            new[] { (30.0, 2), (20.0, 1), (10.0, 1), (5.0, 1), (30.0, 1), (4.9, 1), (0.1, 1) },
            new[] { (3.0, 6), (11.0, 4), (17.0, 2), (9.0, 1), (5.0, 3), (54.9, 1), (0.1, 1) },
            new[] { (0.0, 0), (0.0, 0), (0.0, 0), (0.0, 0), (0.0, 0), (0.0, 0), (100.0, 1) },
        };

        private static HashSet<ItemIndex> corruptibleItems;
        private static Xoroshiro128Plus rng;

        internal static void ResetRng(Run run)
        {
            rng = new Xoroshiro128Plus(run.seed ^ 0xD0B1E5UL);
        }

        // Whether aiming at this pickup does anything. Hidden items, modded tiers, coins and other pickups don't.
        internal static bool CanDuplicate(PickupIndex pickupIndex)
        {
            PickupDef pickup = PickupCatalog.GetPickupDef(pickupIndex);
            if (pickup == null)
            {
                return false;
            }
            if (pickup.equipmentIndex != EquipmentIndex.None)
            {
                return true;
            }
            return pickup.itemIndex != ItemIndex.None && TryGetRow(ItemCatalog.GetItemDef(pickup.itemIndex), out _, out _);
        }

        // Fills results with the copies. moonLaughs is set when a non-Lunar pickup rolled into a Lunar one.
        // duplicatorTier is the Duplicator's quality tier (0 without the Quality mod).
        internal static bool TryRoll(PickupIndex original, int duplicatorTier, List<PickupIndex> results, out bool moonLaughs)
        {
            // A quality item rolls like its normal version; only an exact copy keeps the original's quality.
            PickupIndex basePickup = Quality.PickupOfTier(original, 0);
            if (!TryRollBase(basePickup, original, duplicatorTier, results, out moonLaughs))
            {
                return false;
            }
            float qualityChance = QualityCopyChance[duplicatorTier];
            for (int i = 0; i < results.Count; i++)
            {
                if (qualityChance > 0f && Quality.PickupTier(results[i]) < duplicatorTier && rng.nextNormalizedFloat < qualityChance)
                {
                    results[i] = Quality.PickupOfTier(results[i], duplicatorTier);
                }
            }
            return true;
        }

        private static bool TryRollBase(PickupIndex basePickup, PickupIndex original, int duplicatorTier, List<PickupIndex> results, out bool moonLaughs)
        {
            moonLaughs = false;
            Run run = Run.instance;
            PickupDef pickup = PickupCatalog.GetPickupDef(basePickup);
            if (!run || pickup == null)
            {
                return false;
            }
            rng ??= new Xoroshiro128Plus(run.seed ^ 0xD0B1E5UL);

            if (pickup.equipmentIndex != EquipmentIndex.None)
            {
                return RollEquipment(run, pickup.equipmentIndex, results, out moonLaughs);
            }
            if (pickup.itemIndex == ItemIndex.None || !TryGetRow(ItemCatalog.GetItemDef(pickup.itemIndex), out Row row, out Kind kind))
            {
                return false;
            }

            var pools = new List<PickupIndex>[ColumnCount];
            var chances = new double[ColumnCount];
            for (int c = 0; c < ColumnCount; c++)
            {
                pools[c] = GetPool(run, (Column)c, row, kind);
                chances[c] = Table[(int)row][c].chance;
            }
            if (!RemoveEmptyColumns(chances, pools))
            {
                return false;
            }

            var column = (Column)PickWeighted(chances);
            int count = Table[(int)row][(int)column].count;
            List<PickupIndex> pool = pools[(int)column];
            bool sameTier = kind == Kind.Normal && (int)column == (int)row && column != Column.Void && column != Column.Lunar;

            // One roll gives `count` copies of the same item. Void is the exception: every Void copy is its own roll.
            PickupIndex rolled = sameTier ? RollSameTier(basePickup, original, pool, SameItemChance[duplicatorTier]) : rng.NextElementUniform(pool);
            for (int i = 0; i < count; i++)
            {
                results.Add(rolled);
                if (column == Column.Void && i + 1 < count)
                {
                    rolled = rng.NextElementUniform(pool);
                }
            }
            moonLaughs = column == Column.Lunar && row != Row.Lunar;
            RandomBullshitGoPlugin.Log.LogInfo($"Abnormal Duplicator: {basePickup} ({row} row) rolled {column} x{count}");
            return true;
        }

        private static bool TryGetRow(ItemDef item, out Row row, out Kind kind)
        {
            row = Row.Common;
            kind = Kind.Normal;
            if (!item || item.hidden)
            {
                return false;
            }

            // Regenerating Scrap counts as a normal Uncommon item.
            if (item.ContainsTag(ItemTag.Scrap) && item != DLC1Content.Items.RegeneratingScrap)
            {
                kind = Kind.Scrap;
                switch (item.tier)
                {
                    case ItemTier.Tier1: row = Row.Common; return true;
                    case ItemTier.Tier2: row = Row.Uncommon; return true;
                    case ItemTier.Tier3: row = Row.Legendary; return true;
                    case ItemTier.Boss: row = Row.Boss; return true;
                    default: return false;
                }
            }

            switch (item.tier)
            {
                case ItemTier.Tier1: row = Row.Common; return true;
                case ItemTier.Tier2: row = Row.Uncommon; return true;
                case ItemTier.Tier3: row = Row.Legendary; return true;
                case ItemTier.Boss: row = Row.Boss; return true;
                case ItemTier.VoidTier1:
                case ItemTier.VoidTier2:
                case ItemTier.VoidTier3:
                case ItemTier.VoidBoss: row = Row.Void; return true;
                case ItemTier.Cursed: row = Row.Hallowed; return true;
                case ItemTier.Lunar: row = Row.Lunar; return true;
                case ItemTier.Hex:
                case ItemTier.Page: row = Row.Common; kind = Kind.Hex; return true;
                case ItemTier.FoodTier: row = Row.Uncommon; kind = Kind.Food; return true;
                default: return false;
            }
        }

        private static List<PickupIndex> GetPool(Run run, Column column, Row row, Kind kind)
        {
            var pool = new List<PickupIndex>();
            switch (column)
            {
                case Column.Common:
                case Column.Uncommon:
                case Column.Legendary:
                case Column.Boss:
                    if (kind == Kind.Scrap)
                    {
                        AddScrap(pool, column);
                    }
                    else if (row == Row.Void)
                    {
                        AddCorruptible(pool, TierList(run, column));
                    }
                    else
                    {
                        pool.AddRange(TierList(run, column));
                    }
                    break;

                case Column.Void:
                    if (kind == Kind.Scrap)
                    {
                        break;
                    }
                    switch (row)
                    {
                        case Row.Common: pool.AddRange(run.availableVoidTier1DropList); break;
                        case Row.Uncommon: pool.AddRange(run.availableVoidTier2DropList); break;
                        case Row.Legendary: pool.AddRange(run.availableVoidTier3DropList); break;
                        case Row.Boss: pool.AddRange(run.availableVoidBossDropList); break;
                        case Row.Hallowed:
                            pool.AddRange(run.availableVoidTier2DropList);
                            pool.AddRange(run.availableVoidTier3DropList);
                            break;
                        case Row.Void:
                            pool.AddRange(run.availableVoidTier1DropList);
                            pool.AddRange(run.availableVoidTier2DropList);
                            pool.AddRange(run.availableVoidTier3DropList);
                            pool.AddRange(run.availableVoidBossDropList);
                            break;
                    }
                    break;

                case Column.Hallowed:
                    if (kind != Kind.Scrap)
                    {
                        pool.AddRange(run.availableCursedTierDropList);
                    }
                    break;

                case Column.Lunar:
                    if (kind != Kind.Scrap)
                    {
                        pool.AddRange(run.availableLunarItemDropList);
                    }
                    break;
            }
            return pool;
        }

        private static List<PickupIndex> TierList(Run run, Column column)
        {
            switch (column)
            {
                case Column.Common: return run.availableTier1DropList;
                case Column.Uncommon: return run.availableTier2DropList;
                case Column.Legendary: return run.availableTier3DropList;
                default: return run.availableBossDropList;
            }
        }

        private static void AddScrap(List<PickupIndex> pool, Column column)
        {
            ItemDef scrap = column switch
            {
                Column.Common => RoR2Content.Items.ScrapWhite,
                Column.Uncommon => RoR2Content.Items.ScrapGreen,
                Column.Legendary => RoR2Content.Items.ScrapRed,
                _ => RoR2Content.Items.ScrapYellow,
            };
            PickupIndex index = scrap ? PickupCatalog.FindPickupIndex(scrap.itemIndex) : PickupIndex.none;
            if (index != PickupIndex.none)
            {
                pool.Add(index);
            }
        }

        // Items a Void item can corrupt, from the game's own corruption pairs, so modded pairs count too.
        private static void AddCorruptible(List<PickupIndex> pool, List<PickupIndex> tierList)
        {
            if (corruptibleItems == null)
            {
                corruptibleItems = new HashSet<ItemIndex>();
                foreach (ItemDef.Pair pair in ItemCatalog.GetItemPairsForRelationship(DLC1Content.ItemRelationshipTypes.ContagiousItem))
                {
                    if (pair.itemDef1)
                    {
                        corruptibleItems.Add(pair.itemDef1.itemIndex);
                    }
                }
            }
            foreach (PickupIndex index in tierList)
            {
                PickupDef def = PickupCatalog.GetPickupDef(index);
                if (def != null && corruptibleItems.Contains(def.itemIndex))
                {
                    pool.Add(index);
                }
            }
        }

        // A column with nothing to give (a disabled DLC, or Void/Hallowed/Lunar for scrap) is removed, and its chance
        // goes to the smallest remaining value in the row, not counting Lunar.
        private static bool RemoveEmptyColumns(double[] chances, List<PickupIndex>[] pools)
        {
            double moved = 0;
            for (int c = 0; c < ColumnCount; c++)
            {
                if (chances[c] > 0 && pools[c].Count == 0)
                {
                    moved += chances[c];
                    chances[c] = 0;
                }
            }

            int smallest = -1;
            for (int c = 0; c < ColumnCount; c++)
            {
                if (c != (int)Column.Lunar && chances[c] > 0 && (smallest < 0 || chances[c] < chances[smallest]))
                {
                    smallest = c;
                }
            }
            if (smallest < 0 && chances[(int)Column.Lunar] > 0)
            {
                smallest = (int)Column.Lunar;
            }
            if (smallest < 0)
            {
                return false;
            }
            chances[smallest] += moved;
            return true;
        }

        private static int PickWeighted(double[] weights)
        {
            double total = 0;
            foreach (double weight in weights)
            {
                total += weight;
            }
            double roll = rng.nextNormalizedFloat * total;
            int last = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0)
                {
                    continue;
                }
                last = i;
                if (roll < weights[i])
                {
                    return i;
                }
                roll -= weights[i];
            }
            return last;
        }

        // 20% the same item (more with a quality Duplicator), the rest spread over the rest of the tier.
        // The same item is an exact copy, quality included.
        private static PickupIndex RollSameTier(PickupIndex basePickup, PickupIndex original, List<PickupIndex> pool, float sameItemChance)
        {
            if (rng.nextNormalizedFloat < sameItemChance)
            {
                return original;
            }
            var others = new List<PickupIndex>(pool);
            others.Remove(basePickup);
            return others.Count > 0 ? rng.NextElementUniform(others) : basePickup;
        }

        // Equipment only copies into equipment: 0.1% Lunar, 0.01% elite aspect, the rest normal (this equipment included).
        private static bool RollEquipment(Run run, EquipmentIndex baseEquipment, List<PickupIndex> results, out bool moonLaughs)
        {
            moonLaughs = false;
            List<PickupIndex> normal = run.availableEquipmentDropList;
            List<PickupIndex> lunar = run.availableLunarEquipmentDropList;
            List<PickupIndex> aspects = AspectPool(run);

            double[] chances =
            {
                aspects.Count > 0 ? AspectChance : 0,
                lunar.Count > 0 ? LunarEquipmentChance : 0,
                normal.Count > 0 ? 100 - AspectChance - LunarEquipmentChance : 0,
            };
            if (chances[0] + chances[1] + chances[2] <= 0)
            {
                return false;
            }

            switch (PickWeighted(chances))
            {
                case 0:
                    results.Add(rng.NextElementUniform(aspects));
                    break;
                case 1:
                    results.Add(rng.NextElementUniform(lunar));
                    EquipmentDef baseDef = EquipmentCatalog.GetEquipmentDef(baseEquipment);
                    moonLaughs = !(baseDef && baseDef.isLunar);
                    break;
                default:
                    results.Add(rng.NextElementUniform(normal));
                    break;
            }
            RandomBullshitGoPlugin.Log.LogInfo($"Abnormal Duplicator: equipment {baseEquipment} rolled {results[results.Count - 1]}");
            return true;
        }

        private static List<PickupIndex> AspectPool(Run run)
        {
            var pool = new List<PickupIndex>();
            foreach (EliteIndex eliteIndex in EliteCatalog.eliteList)
            {
                EliteDef elite = EliteCatalog.GetEliteDef(eliteIndex);
                EquipmentDef aspect = elite ? elite.eliteEquipmentDef : null;
                if (!aspect || !elite.IsAvailable() || !run.IsEquipmentAvailable(aspect.equipmentIndex))
                {
                    continue;
                }
                PickupIndex index = PickupCatalog.FindPickupIndex(aspect.equipmentIndex);
                if (index != PickupIndex.none && !pool.Contains(index))
                {
                    pool.Add(index);
                }
            }
            return pool;
        }
    }
}
