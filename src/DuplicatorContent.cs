using R2API;
using RoR2;
using UnityEngine;

namespace RandomBullshitGo
{
    // The Abnormal Duplicator and its "Used" version. The used one swaps back when the next stage starts.
    internal static class DuplicatorContent
    {
        internal const string MoonLaughsToken = "RANDOMBULLSHITGO_MOON_LAUGHS";

        internal static EquipmentDef Duplicator;
        internal static EquipmentDef DuplicatorUsed;

        internal static void Init()
        {
            Duplicator = ScriptableObject.CreateInstance<EquipmentDef>();
            Duplicator.name = "RandomBullshitGoAbnormalDuplicator";
            Duplicator.nameToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_NAME";
            Duplicator.pickupToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_PICKUP";
            Duplicator.descriptionToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_DESC";
            Duplicator.loreToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_LORE";
#pragma warning disable CS0618 // A sprite made at runtime has no addressable reference.
            Duplicator.pickupIconSprite = EmbeddedAssets.LoadSprite("AbnormalDuplicator.png");
            Duplicator.cooldown = 1f;
            Duplicator.canDrop = true;
            Duplicator.appearsInSinglePlayer = true;
            Duplicator.appearsInMultiPlayer = true;
            Duplicator.canBeRandomlyTriggered = false;
            Duplicator.enigmaCompatible = false;

            DuplicatorUsed = ScriptableObject.CreateInstance<EquipmentDef>();
            DuplicatorUsed.name = "RandomBullshitGoAbnormalDuplicatorUsed";
            DuplicatorUsed.nameToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_USED_NAME";
            DuplicatorUsed.pickupToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_USED_PICKUP";
            DuplicatorUsed.descriptionToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_USED_DESC";
            DuplicatorUsed.loreToken = "RANDOMBULLSHITGO_ABNORMAL_DUPLICATOR_LORE";
            DuplicatorUsed.pickupIconSprite = EmbeddedAssets.LoadSprite("AbnormalDuplicatorUsed.png");
#pragma warning restore CS0618
            DuplicatorUsed.cooldown = 1f;
            DuplicatorUsed.canDrop = false;
            DuplicatorUsed.isConsumed = true;
            DuplicatorUsed.canBeRandomlyTriggered = false;
            DuplicatorUsed.enigmaCompatible = false;

            ItemAPI.Add(new CustomEquipment(Duplicator, new ItemDisplayRuleDict()));
            ItemAPI.Add(new CustomEquipment(DuplicatorUsed, new ItemDisplayRuleDict()));

            LanguageAPI.Add(Duplicator.nameToken, "Abnormal Duplicator");
            LanguageAPI.Add(Duplicator.pickupToken, "Duplicate an item on the ground. The copy might not stay the same. Recharges every stage.");
            LanguageAPI.Add(Duplicator.descriptionToken,
                "Aim at an item on the ground to <style=cIsUtility>duplicate</style> it. The original stays, and the copy is "
                + "<style=cIsHealing>upgraded</style>, <style=cDeath>downgraded</style> or kept in its tier, sometimes as several items. "
                + "Equipment only copies into other equipment, and scrap only into scrap. "
                + "Works <style=cIsUtility>once per stage</style>.");
            LanguageAPI.Add(Duplicator.loreToken,
                "It was supposed to make exact copies. It never has. Nobody has asked for a refund, because nobody has figured out what they would be refunding.");
            LanguageAPI.Add(DuplicatorUsed.nameToken, "Abnormal Duplicator (Used)");
            LanguageAPI.Add(DuplicatorUsed.pickupToken, "Spent for this stage. Recharges on the next one.");
            LanguageAPI.Add(DuplicatorUsed.descriptionToken,
                "Spent for this stage. Turns back into an <style=cIsUtility>Abnormal Duplicator</style> when the next stage starts.");
            LanguageAPI.Add(MoonLaughsToken, "<color=#2E8BFF><b>The one on the Moon laughs</b></color>");

            // Text for the Quality mod's variants. Harmless without it: nothing reads these tokens then.
            for (int tier = 1; tier < Quality.TierCount; tier++)
            {
                string mark = Quality.TierMark(tier);
                string name = Quality.TierNames[tier].ToLowerInvariant();
                LanguageAPI.Add(Quality.EquipmentToken(Duplicator, tier, "PICKUP"),
                    $"Duplicate an item on the ground. The copy might not stay the same, {Quality.Mark} but it might gain quality. Recharges every stage.");
                LanguageAPI.Add(Quality.EquipmentToken(Duplicator, tier, "DESC"),
                    "Aim at an item on the ground to <style=cIsUtility>duplicate</style> it. The original stays, and the copy is "
                    + "<style=cIsHealing>upgraded</style>, <style=cDeath>downgraded</style> or kept in its tier, sometimes as several items. "
                    + $"A copy kept in its tier is the same item {Quality.Mark} <style=cIsUtility>{DuplicatorRolls.SameItemChance[tier] * 100f:0.##}%</style> of the time. "
                    + $"Every copy has a {Quality.Mark} <style=cIsUtility>{DuplicatorRolls.QualityCopyChance[tier] * 100f:0.##}%</style> chance "
                    + $"to come out with {mark} {name} quality. "
                    + "Equipment only copies into other equipment, and scrap only into scrap. "
                    + "Works <style=cIsUtility>once per stage</style>.");
                LanguageAPI.Add(Quality.EquipmentToken(DuplicatorUsed, tier, "PICKUP"), "Spent for this stage. Recharges on the next one.");
                LanguageAPI.Add(Quality.EquipmentToken(DuplicatorUsed, tier, "DESC"),
                    $"Spent for this stage. Turns back into a {mark} {name} <style=cIsUtility>Abnormal Duplicator</style> when the next stage starts.");
            }
        }

        // The equipment borrows the Recycler's pickup model. The vanilla defs are only loaded once the content
        // packs are, so the model is copied when the equipment catalog is built, before the pickup catalog reads it.
        internal static void EquipmentCatalog_SetEquipmentDefs(On.RoR2.EquipmentCatalog.orig_SetEquipmentDefs orig, EquipmentDef[] defs)
        {
            EquipmentDef recycler = null;
            foreach (EquipmentDef def in defs)
            {
                if (def && def.name == "Recycle")
                {
                    recycler = def;
                    break;
                }
            }
            // Quality's variants are named after the base equipment, so the prefix catches them too.
            foreach (EquipmentDef def in defs)
            {
                if (recycler && def && def.name.StartsWith(Duplicator.name)
                    && (def.pickupModelReference == null || !def.pickupModelReference.RuntimeKeyIsValid()))
                {
#pragma warning disable CS0618 // The prefab field is still read when set; vanilla defs use the reference.
                    def.pickupModelPrefab = recycler.pickupModelPrefab;
#pragma warning restore CS0618
                    def.pickupModelReference = recycler.pickupModelReference;
                }
            }
            orig(defs);
        }

        // Both also match the Quality mod's variants.
        internal static bool IsDuplicator(EquipmentIndex index)
        {
            return Duplicator && index != EquipmentIndex.None && Quality.BaseEquipment(index) == Duplicator.equipmentIndex;
        }

        internal static bool IsUsed(EquipmentIndex index)
        {
            return DuplicatorUsed && index != EquipmentIndex.None && Quality.BaseEquipment(index) == DuplicatorUsed.equipmentIndex;
        }
    }
}
