using System.Collections.Generic;
using System.Reflection;
using RoR2;
using UnityEngine;

namespace RandomBullshitGo
{
    // Vanilla DropRewards still runs, so the droplet spawning, portal and Artifact of Command handling stay its own.
    // It shows and lets you pick (rewardOptionCount - 2) from a table, so the tier's values are fed in through those
    // fields, and the option generation it calls is replaced while it runs.
    internal static class ShrineRewards
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo RewardDropTable = typeof(HalcyoniteShrineInteractable).GetField("rewardDropTable", Private);
        private static readonly FieldInfo RewardOptionCount = typeof(HalcyoniteShrineInteractable).GetField("rewardOptionCount", Private);
        private static readonly FieldInfo ShrineRng = typeof(HalcyoniteShrineInteractable).GetField("rng", Private);

        private static BasicPickupDropTable table;
        private static RewardTier activeTier;

        internal static void DropRewards(On.RoR2.HalcyoniteShrineInteractable.orig_DropRewards orig, HalcyoniteShrineInteractable self)
        {
            RewardTier tier = RewardTierTable.Find(ReincarnationState.HalcyonShrineFinishedReincarnation);
            if (tier == null || !Run.instance)
            {
                orig(self);
                return;
            }

            ApplyTier(tier, Run.instance);
            RewardDropTable.SetValue(self, table);
            RewardOptionCount.SetValue(self, tier.Pick + 2);
            // Vanilla leaves this null when the drained gold lands exactly on a tier cost.
            if (ShrineRng.GetValue(self) == null)
            {
                ShrineRng.SetValue(self, new Xoroshiro128Plus(Run.instance.treasureRng.nextUlong));
            }

            activeTier = tier;
            try
            {
                orig(self);
            }
            finally
            {
                activeTier = null;
            }
        }

        internal static PickupPickerController.Option[] GenerateOptions(
            On.RoR2.PickupPickerController.orig_GenerateOptionsFromDropTablePlusForcedStorm orig,
            int numOptions, PickupDropTable dropTable, PickupDropTable stormDropTable, Xoroshiro128Plus rng)
        {
            return activeTier == null
                ? orig(numOptions, dropTable, stormDropTable, rng)
                : PickupPickerController.GenerateOptionsFromDropTable(activeTier.Shown, table, rng);
        }

        // BasicPickupDropTable weighs each item, not each tier, so a tier's chance is split across its items.
        private static void ApplyTier(RewardTier tier, Run run)
        {
            if (!table)
            {
                table = ScriptableObject.CreateInstance<BasicPickupDropTable>();
                table.hideFlags = HideFlags.HideAndDontSave;
            }

            table.tier1Weight = PerItem(tier.Common, run.availableTier1DropList);
            table.tier2Weight = PerItem(tier.Uncommon, run.availableTier2DropList);
            table.tier3Weight = PerItem(tier.Legendary, run.availableTier3DropList);
            table.bossWeight = PerItem(tier.Boss, run.availableBossDropList);
            table.RegenerateDropTable(run);
        }

        private static float PerItem(float chance, List<PickupIndex> items)
        {
            return items.Count > 0 ? chance / items.Count : 0f;
        }
    }
}
