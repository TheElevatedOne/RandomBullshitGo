using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace RandomBullshitGo
{
    // Once the teleporter's boss group is defeated, its charge rate is multiplied by 1.5 × 1.25^(stacks − 1),
    // counting the stacks of every living member of the charging team, like Focused Convergence does.
    // With Quality, the best stack counts as the first one and every quality has its own numbers.
    internal static class AtomicClock
    {
        // Bonus of the first stack and of every further stack, per quality tier (normal, Uncommon .. Legendary).
        internal static readonly float[] FirstBonus = { 0.5f, 0.7f, 1f, 1.5f, 2f };
        internal static readonly float[] ExtraBonus = { 0.25f, 0.35f, 0.5f, 0.75f, 1f };

        private static readonly HashSet<BossGroup> DefeatedBossGroups = new HashSet<BossGroup>();
        private static readonly int[] Counts = new int[Quality.TierCount];
        private static readonly ConditionalWeakTable<HoldoutZoneController, object> Hooked = new ConditionalWeakTable<HoldoutZoneController, object>();

        internal static float Multiplier(int[] counts)
        {
            int best = Quality.HighestTier(counts);
            if (best < 0)
            {
                return 1f;
            }
            float multiplier = 1f + FirstBonus[best];
            for (int t = 0; t < counts.Length; t++)
            {
                int extra = t == best ? counts[t] - 1 : counts[t];
                multiplier *= Mathf.Pow(1f + ExtraBonus[t], extra);
            }
            return multiplier;
        }

        // `stacks` copies of one tier.
        internal static float Multiplier(int stacks, int tier)
        {
            var counts = new int[Quality.TierCount];
            counts[tier] = stacks;
            return Multiplier(counts);
        }

        internal static void OnStageBegin(Stage stage)
        {
            DefeatedBossGroups.Clear();
        }

        internal static void OnBossGroupDefeated(BossGroup bossGroup)
        {
            DefeatedBossGroups.Add(bossGroup);
        }

        internal static void OnTeleporterBeginCharging(TeleporterInteraction teleporter)
        {
            HoldoutZoneController zone = teleporter ? teleporter.holdoutZoneController : null;
            if (!NetworkServer.active || !zone || Hooked.TryGetValue(zone, out _))
            {
                return;
            }
            Hooked.Add(zone, null);
            zone.calcChargeRate += (ref float rate) => ApplyRate(teleporter, ref rate);
        }

        private static void ApplyRate(TeleporterInteraction teleporter, ref float rate)
        {
            if (rate <= 0f || !teleporter || !teleporter.bossGroup || !DefeatedBossGroups.Contains(teleporter.bossGroup))
            {
                return;
            }
            Quality.TeamItemCounts(ItemContent.AtomicClock, teleporter.holdoutZoneController.chargingTeam, Counts);
            rate *= Multiplier(Counts);
        }
    }
}
