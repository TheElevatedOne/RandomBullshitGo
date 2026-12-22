using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LookingGlass.ItemStatsNameSpace;
using RoR2;

namespace RandomBullshitGo
{
    // Stat lines in LookingGlass's item and equipment tooltips. Only touched when LookingGlass is installed, so its
    // types are never loaded otherwise. Quality variants get their own lines, worked out for that quality.
    internal static class LookingGlassCompat
    {
        internal const string PluginGUID = "droppod.lookingglass";

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        internal static void Init()
        {
            ItemCatalog.availability.CallWhenAvailable(() => Quality.CallWhenAvailable(RegisterItems));
            EquipmentCatalog.availability.CallWhenAvailable(() => Quality.CallWhenAvailable(RegisterEquipment));
        }

        private static void RegisterItems()
        {
            for (int tier = 0; tier < Quality.TierCount; tier++)
            {
                Register(ItemIndexOf(ItemContent.AtomicClock, tier), AtomicClockStats(tier));
                Register(ItemIndexOf(ItemContent.TitansBlindfold, tier), TitansBlindfoldStats(tier));
            }
        }

        private static void RegisterEquipment()
        {
            for (int tier = 0; tier < Quality.TierCount; tier++)
            {
                EquipmentIndex index = tier == 0 ? DuplicatorContent.Duplicator.equipmentIndex : Quality.EquipmentVariant(DuplicatorContent.Duplicator, tier);
                if (index != EquipmentIndex.None)
                {
                    ItemDefinitions.allEquipmentDefinitions[(int)index] = DuplicatorStats(tier);
                }
            }
        }

        private static ItemIndex ItemIndexOf(ItemDef item, int tier)
        {
            return tier == 0 ? item.itemIndex : Quality.ItemVariant(item, tier);
        }

        private static void Register(ItemIndex index, ItemStatsDef stats)
        {
            if (index != ItemIndex.None)
            {
                ItemDefinitions.allItemDefinitions[(int)index] = stats;
            }
        }

        // LookingGlass passes the stack count of the one item the tooltip is for.
        private static int[] CountsOf(int stacks, int tier)
        {
            var counts = new int[Quality.TierCount];
            counts[tier] = stacks;
            return counts;
        }

        private static ItemStatsDef AtomicClockStats(int tier)
        {
            var stats = new ItemStatsDef();
            stats.descriptions.Add("Charge Speed After Boss: ");
            stats.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Percentage);
            stats.calculateValuesFlat = stacks => new List<float> { AtomicClock.Multiplier(stacks, tier) - 1f };
            return stats;
        }

        private static ItemStatsDef TitansBlindfoldStats(int tier)
        {
            var stats = new ItemStatsDef();
            stats.descriptions.Add("Highlight Radius: ");
            stats.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Meters);
            stats.descriptions.Add("Vision: ");
            stats.valueTypes.Add(ItemStatsDef.ValueType.Death);
            stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Meters);
            stats.calculateValuesBody = (body, stacks) =>
            {
                int[] counts = CountsOf(stacks, tier);
                int hexes = TitansBlindfold.HexCount(body ? body.inventory : null);
                return new List<float> { TitansBlindfold.Radius(counts), TitansBlindfold.Vision(counts, hexes) };
            };
            return stats;
        }

        private static ItemStatsDef DuplicatorStats(int tier)
        {
            var stats = new ItemStatsDef();
            stats.descriptions.Add("Same Item Chance: ");
            stats.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Percentage);
            if (tier > 0)
            {
                stats.descriptions.Add("Quality Copy Chance: ");
                stats.valueTypes.Add(ItemStatsDef.ValueType.Utility);
                stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Percentage);
            }
            stats.descriptions.Add("Aim Range: ");
            stats.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            stats.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Meters);
            stats.calculateValuesFlat = _ =>
            {
                var values = new List<float> { DuplicatorRolls.SameItemChance[tier] };
                if (tier > 0)
                {
                    values.Add(DuplicatorRolls.QualityCopyChance[tier]);
                }
                values.Add(DuplicatorEquipment.MaxDistance);
                return values;
            };
            return stats;
        }
    }
}
