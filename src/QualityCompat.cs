using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using ItemQualities;
using ItemQualities.ContentManagement;
using ItemQualities.Utilities.Extensions;
using RoR2;
using UnityEngine;

namespace RandomBullshitGo
{
    // Only touched through Quality when the Quality mod is installed, so its types are never loaded otherwise.
    // Quality makes the Uncommon/Rare/Epic/Legendary variants itself from the groups made here.
    internal static class QualityCompat
    {
        // Fields only use the game's own types: the class is loaded (and its fields resolved) even when Quality
        // isn't installed, while the methods below are only compiled when they're called.
        private static readonly Dictionary<ItemDef, ScriptableObject> ItemGroups = new Dictionary<ItemDef, ScriptableObject>();
        private static readonly Dictionary<EquipmentDef, ScriptableObject> EquipmentGroups = new Dictionary<EquipmentDef, ScriptableObject>();
        private static MethodInfo currentActionMethod;
        private static bool currentActionLooked;

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        internal static void Init()
        {
            QualityContentManager.LoadContentAsync += LoadContent;
        }

        private static IEnumerator LoadContent(QualityContentLoadArgs args)
        {
            foreach (ItemDef item in new[] { ItemContent.AtomicClock, ItemContent.TitansBlindfold })
            {
                if (item)
                {
                    ItemGroups[item] = args.CreateItemQualityGroup(item);
                }
            }
            foreach (EquipmentDef equipment in new[] { DuplicatorContent.Duplicator, DuplicatorContent.DuplicatorUsed })
            {
                if (equipment)
                {
                    EquipmentGroups[equipment] = args.CreateEquipmentQualityGroup(equipment);
                }
            }
            yield break;
        }

        // Quality hands PerformEquipmentAction the normal EquipmentDef and keeps the tier of the equipment being used
        // on a stack of its own. The stack's type is internal, so it's read through reflection.

        // The tier of the equipment the slot is using right now, or -1 when Quality isn't in the middle of a use.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int CurrentActionTier(EquipmentSlot slot)
        {
            if (!currentActionLooked)
            {
                currentActionLooked = true;
                currentActionMethod = typeof(QualityCatalog).Assembly.GetType("ItemQualities.Equipments.EquipmentHooks")
                    ?.GetMethod("TryGetCurrentEquipmentAction", BindingFlags.Public | BindingFlags.Static);
            }
            if (currentActionMethod == null)
            {
                return -1;
            }
            object[] args = { slot, null };
            if (!(bool)currentActionMethod.Invoke(null, args) || args[1] == null)
            {
                return -1;
            }
            object tier = args[1].GetType().GetProperty("QualityTier")?.GetValue(args[1]);
            return tier is QualityTier qualityTier ? (int)qualityTier + 1 : -1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void CallWhenAvailable(Action action)
        {
            QualityCatalog.Availability.CallWhenAvailable(action);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool ItemCounts(Inventory inventory, ItemDef item, int[] counts)
        {
            if (!ItemGroups.TryGetValue(item, out ScriptableObject stored) || !(stored is ItemQualityGroup group) || group.GroupIndex == ItemQualityGroupIndex.Invalid)
            {
                return false;
            }
            ItemQualityCounts quality = inventory.GetItemCountsEffective(group);
            counts[0] = quality.BaseItemCount;
            counts[1] = quality.UncommonCount;
            counts[2] = quality.RareCount;
            counts[3] = quality.EpicCount;
            counts[4] = quality.LegendaryCount;
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex BaseEquipment(EquipmentIndex index)
        {
            return QualityCatalog.GetEquipmentIndexOfQuality(index, QualityTier.None);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int EquipmentTier(EquipmentIndex index)
        {
            return (int)QualityCatalog.GetQualityTier(index) + 1;
        }

        // Returns EquipmentIndex.None when the equipment has no variant of that tier.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex EquipmentOfTier(EquipmentIndex index, int tier)
        {
            if (QualityCatalog.FindEquipmentQualityGroupIndex(index) == EquipmentQualityGroupIndex.Invalid && tier > 0)
            {
                return EquipmentIndex.None;
            }
            return QualityCatalog.GetEquipmentIndexOfQuality(index, (QualityTier)(tier - 1));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int PickupTier(PickupIndex index)
        {
            return (int)QualityCatalog.GetQualityTier(index) + 1;
        }

        // Returns PickupIndex.none when the pickup has no variant of that tier.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static PickupIndex PickupOfTier(PickupIndex index, int tier)
        {
            PickupIndex result = QualityCatalog.GetPickupIndexOfQuality(index, (QualityTier)(tier - 1));
            return result != PickupIndex.none && QualityCatalog.GetQualityTier(result) == (QualityTier)(tier - 1) ? result : PickupIndex.none;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static ItemIndex ItemVariant(ItemDef item, int tier)
        {
            return ItemGroups.TryGetValue(item, out ScriptableObject stored) && stored is ItemQualityGroup group ? group.GetItemIndex((QualityTier)(tier - 1)) : ItemIndex.None;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex EquipmentVariant(EquipmentDef equipment, int tier)
        {
            return EquipmentGroups.TryGetValue(equipment, out ScriptableObject stored) && stored is EquipmentQualityGroup group ? group.GetEquipmentIndex((QualityTier)(tier - 1)) : EquipmentIndex.None;
        }
    }
}
