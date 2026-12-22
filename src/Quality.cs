using System;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using RoR2;

namespace RandomBullshitGo
{
    // Safe front for the Quality mod (ItemQualities). Everything here works without it: tiers are 0 (normal) to 4
    // (Legendary) and fall back to "normal" when Quality isn't installed. Only QualityCompat touches Quality's types.
    internal static class Quality
    {
        internal const string PluginGUID = "com.Gorakh.ItemQualities";

        // Index 0 is the normal item, 1..4 the Uncommon, Rare, Epic and Legendary qualities.
        internal const int TierCount = 5;
        internal static readonly string[] TierNames = { "Normal", "Uncommon", "Rare", "Epic", "Legendary" };

        internal static bool Loaded { get; private set; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Init()
        {
            if (!Chainloader.PluginInfos.ContainsKey(PluginGUID))
            {
                return;
            }
            try
            {
                QualityCompat.Init();
                Loaded = true;
            }
            catch (Exception e)
            {
                RandomBullshitGoPlugin.Log.LogError($"Quality support failed to load: {e}");
            }
        }

        // Runs once Quality's catalog is built, or right away without Quality.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void CallWhenAvailable(Action action)
        {
            if (Loaded)
            {
                QualityCompat.CallWhenAvailable(action);
            }
            else
            {
                action();
            }
        }

        // counts[0] is the number of normal copies, counts[1..4] the copies of each quality.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void ItemCounts(Inventory inventory, ItemDef item, int[] counts)
        {
            Array.Clear(counts, 0, counts.Length);
            if (!inventory || !item)
            {
                return;
            }
            if (!Loaded || !QualityCompat.ItemCounts(inventory, item, counts))
            {
                counts[0] = inventory.GetItemCountEffective(item);
            }
        }

        // Adds up ItemCounts over every living member of a team, like Util.GetTotalItemCountFromTeam.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void TeamItemCounts(ItemDef item, TeamIndex team, int[] counts)
        {
            Array.Clear(counts, 0, counts.Length);
            var masterCounts = new int[TierCount];
            foreach (CharacterMaster master in CharacterMaster.readOnlyInstancesList)
            {
                if (!master || master.teamIndex != team)
                {
                    continue;
                }
                CharacterBody body = master.GetBody();
                if (!body || !body.healthComponent || !body.healthComponent.alive)
                {
                    continue;
                }
                ItemCounts(master.inventory, item, masterCounts);
                for (int t = 0; t < TierCount; t++)
                {
                    counts[t] += masterCounts[t];
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int Total(int[] counts)
        {
            int total = 0;
            foreach (int count in counts)
            {
                total += count;
            }
            return total;
        }

        // The best tier present, or -1 with no stacks at all.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int HighestTier(int[] counts)
        {
            for (int t = counts.Length - 1; t >= 0; t--)
            {
                if (counts[t] > 0)
                {
                    return t;
                }
            }
            return -1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex BaseEquipment(EquipmentIndex index)
        {
            return Loaded && index != EquipmentIndex.None ? QualityCompat.BaseEquipment(index) : index;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int EquipmentTier(EquipmentIndex index)
        {
            return Loaded && index != EquipmentIndex.None ? QualityCompat.EquipmentTier(index) : 0;
        }

        // The tier of the equipment a slot is using. Quality makes EquipmentSlot report the normal equipment, so the
        // tier comes from Quality's own record of the use, or else from the raw equipment in the active slot.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int UsingTier(EquipmentSlot slot, EquipmentIndex given)
        {
            int tier = EquipmentTier(given);
            if (!Loaded || tier > 0 || !slot)
            {
                return tier;
            }
            int current = QualityCompat.CurrentActionTier(slot);
            if (current >= 0)
            {
                return current;
            }
            Inventory inventory = slot.characterBody ? slot.characterBody.inventory : null;
            if (!inventory)
            {
                return 0;
            }
            EquipmentLocation location = slot.activeEquipmentLocation;
            return EquipmentTier(inventory.GetEquipment(in location).equipmentIndex);
        }

        // The same equipment at another tier, or the given one when that tier doesn't exist.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex EquipmentOfTier(EquipmentIndex index, int tier)
        {
            if (!Loaded || index == EquipmentIndex.None)
            {
                return index;
            }
            EquipmentIndex result = QualityCompat.EquipmentOfTier(index, tier);
            return result != EquipmentIndex.None ? result : index;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int PickupTier(PickupIndex index)
        {
            return Loaded && index != PickupIndex.none ? QualityCompat.PickupTier(index) : 0;
        }

        // The same pickup at another tier, or the given one when that tier doesn't exist.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static PickupIndex PickupOfTier(PickupIndex index, int tier)
        {
            if (!Loaded || index == PickupIndex.none)
            {
                return index;
            }
            PickupIndex result = QualityCompat.PickupOfTier(index, tier);
            return result != PickupIndex.none ? result : index;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static ItemIndex ItemVariant(ItemDef item, int tier)
        {
            return Loaded && item ? QualityCompat.ItemVariant(item, tier) : ItemIndex.None;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static EquipmentIndex EquipmentVariant(EquipmentDef equipment, int tier)
        {
            return Loaded && equipment ? QualityCompat.EquipmentVariant(equipment, tier) : EquipmentIndex.None;
        }

        // Quality builds its variant tokens from the base def's name: ITEM_<NAME>_<TIER>_DESC and so on.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string ItemToken(ItemDef item, int tier, string kind)
        {
            return $"ITEM_{item.name.ToUpperInvariant()}_{TierNames[tier].ToUpperInvariant()}_{kind}";
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string EquipmentToken(EquipmentDef equipment, int tier, string kind)
        {
            return $"EQUIPMENT_{equipment.name.ToUpperInvariant()}_{TierNames[tier].ToUpperInvariant()}_{kind}";
        }

        // The icon Quality puts in front of changed numbers.
        internal const string Mark = "<sprite name=\"Quality\">";

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string TierMark(int tier)
        {
            return $"<sprite name=\"Quality{TierNames[tier]}\">";
        }
    }
}
