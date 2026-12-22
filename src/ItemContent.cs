using System.Reflection;
using R2API;
using RoR2;
using UnityEngine;

namespace RandomBullshitGo
{
    // Atomic Clock and Titan's Blindfold. Their pickup models are borrowed from vanilla items.
    internal static class ItemContent
    {
        internal static ItemDef AtomicClock;
        internal static ItemDef TitansBlindfold;

        private static readonly FieldInfo DeprecatedTierField = typeof(ItemDef).GetField("deprecatedTier", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void Init()
        {
            AtomicClock = Create("AtomicClock", "ATOMIC_CLOCK", ItemTier.Tier2, "AtomicClock.png",
                ItemTag.Utility, ItemTag.HoldoutZoneRelated, ItemTag.AIBlacklist);
            LanguageAPI.Add(AtomicClock.nameToken, "Atomic Clock");
            LanguageAPI.Add(AtomicClock.pickupToken, "The teleporter charges faster once its boss is dead.");
            LanguageAPI.Add(AtomicClock.descriptionToken, AtomicClockDescription(0));
            LanguageAPI.Add(AtomicClock.loreToken,
                "Accurate to one second every hundred million years. Somebody tuned it to be wrong on purpose, but only after the big one dies.");

            TitansBlindfold = Create("TitansBlindfold", "TITANS_BLINDFOLD", ItemTier.Lunar, "TitansBlindfold.png",
                ItemTag.Utility, ItemTag.AIBlacklist);
            LanguageAPI.Add(TitansBlindfold.nameToken, "Titan's Blindfold");
            LanguageAPI.Add(TitansBlindfold.pickupToken,
                "See enemies through walls. <color=#FF7F7F>BUT your vision is reduced.</color>");
            LanguageAPI.Add(TitansBlindfold.descriptionToken, TitansBlindfoldDescription(0));
            LanguageAPI.Add(TitansBlindfold.loreToken,
                "It does not block the light. It decides which light is worth seeing.");

            // Text for the Quality mod's variants. Harmless without it: nothing reads these tokens then.
            for (int tier = 1; tier < Quality.TierCount; tier++)
            {
                LanguageAPI.Add(Quality.ItemToken(AtomicClock, tier, "PICKUP"),
                    $"The teleporter charges {Quality.Mark} faster once its boss is dead.");
                LanguageAPI.Add(Quality.ItemToken(AtomicClock, tier, "DESC"), AtomicClockDescription(tier));
                LanguageAPI.Add(Quality.ItemToken(TitansBlindfold, tier, "PICKUP"),
                    $"See enemies through walls {Quality.Mark} from further away. <color=#FF7F7F>BUT your vision is reduced.</color>");
                LanguageAPI.Add(Quality.ItemToken(TitansBlindfold, tier, "DESC"), TitansBlindfoldDescription(tier));
            }
        }

        private static string Percent(float value)
        {
            return (value * 100f).ToString("0.##") + "%";
        }

        private static string Meters(float value)
        {
            return value.ToString("0.##") + "m";
        }

        // Tier 0 is the normal item; the others mark the numbers Quality changes, like Quality's own items do.
        private static string AtomicClockDescription(int tier)
        {
            string mark = tier > 0 ? Quality.Mark + " " : "";
            return "Once every teleporter boss is dead, the teleporter charges "
                + $"{mark}<style=cIsUtility>{Percent(RandomBullshitGo.AtomicClock.FirstBonus[tier])}</style> faster "
                + $"<style=cStack>(×{1f + RandomBullshitGo.AtomicClock.ExtraBonus[tier]:0.##} per stack)</style>. Counts the stacks of the whole team.";
        }

        private static string TitansBlindfoldDescription(int tier)
        {
            string mark = tier > 0 ? Quality.Mark + " " : "";
            float radius = RandomBullshitGo.TitansBlindfold.BaseRadius[tier];
            return $"Enemies within {mark}<style=cIsUtility>{Meters(radius)}</style> <style=cStack>(+{Meters(radius * 0.5f)} per stack)</style> glow "
                + "<style=cIsUtility>yellow</style>, even through walls. "
                + $"Your vision is reduced to {mark}<style=cIsUtility>{Meters(RandomBullshitGo.TitansBlindfold.VisionCap[tier])}</style> "
                + "<style=cStack>(-50% per stack)</style>. With Hex of Blindness, vision starts at 100m and halves for every stack of either.";
        }

        private static ItemDef Create(string name, string token, ItemTier tier, string icon, params ItemTag[] tags)
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.name = "RandomBullshitGo" + name;
            def.nameToken = $"RANDOMBULLSHITGO_{token}_NAME";
            def.pickupToken = $"RANDOMBULLSHITGO_{token}_PICKUP";
            def.descriptionToken = $"RANDOMBULLSHITGO_{token}_DESC";
            def.loreToken = $"RANDOMBULLSHITGO_{token}_LORE";
            def.tags = tags;
            // The tier setter looks the tier up in a catalog that isn't built yet, so set the fallback field too.
            DeprecatedTierField?.SetValue(def, tier);
#pragma warning disable CS0618 // A sprite made at runtime has no addressable reference.
            def.pickupIconSprite = EmbeddedAssets.LoadSprite(icon);
#pragma warning restore CS0618
            ItemAPI.Add(new CustomItem(def, new ItemDisplayRuleDict()));
            return def;
        }

        // Runs once the vanilla defs are loaded: borrow pickup models and set the tier through the tier catalog.
        internal static void ItemCatalog_SetItemDefs(On.RoR2.ItemCatalog.orig_SetItemDefs orig, ItemDef[] defs)
        {
            ItemDef watch = null;
            ItemDef heresy = null;
            foreach (ItemDef def in defs)
            {
                if (!def)
                {
                    continue;
                }
                if (def.name == "FragileDamageBonus")
                {
                    watch = def;
                }
                else if (def.name == "LunarPrimaryReplacement")
                {
                    heresy = def;
                }
            }
            // Quality's variants are named after the base item, so the prefix catches them too.
            foreach (ItemDef def in defs)
            {
                if (!def)
                {
                    continue;
                }
                if (def.name.StartsWith(AtomicClock.name))
                {
                    CopyModel(watch, def);
                    SetTier(def, ItemTier.Tier2);
                }
                else if (def.name.StartsWith(TitansBlindfold.name))
                {
                    CopyModel(heresy, def);
                    SetTier(def, ItemTier.Lunar);
                }
            }
            orig(defs);
        }

        private static void SetTier(ItemDef def, ItemTier tier)
        {
            if (ItemTierCatalog.GetItemTierDef(tier))
            {
                def.tier = tier;
            }
        }

        private static void CopyModel(ItemDef from, ItemDef to)
        {
            if (!from || !to || to.pickupModelReference != null && to.pickupModelReference.RuntimeKeyIsValid())
            {
                return;
            }
#pragma warning disable CS0618 // The prefab field is still read when set; vanilla defs use the reference.
            to.pickupModelPrefab = from.pickupModelPrefab;
#pragma warning restore CS0618
            to.pickupModelReference = from.pickupModelReference;
        }
    }
}
