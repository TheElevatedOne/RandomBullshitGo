using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using R2API;
using RoR2;

namespace RandomBullshitGo
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(ItemAPI.PluginGUID)]
    [BepInDependency(LanguageAPI.PluginGUID)]
    [BepInDependency(RiskOfOptionsCompat.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ProperSaveCompat.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Quality.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LookingGlassCompat.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    public class RandomBullshitGoPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.elevated.RandomBullshitGo";
        public const string PluginName = "RandomBullshitGo";
        public const string PluginVersion = "0.4.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> RewardTiers;

        // Set at the end of Awake, so the in-game test can tell that nothing in it threw.
        internal static bool Started { get; private set; }

        public void Awake()
        {
            Log = Logger;

            RewardTiers = Config.Bind("Rewards", "RewardTiers", RewardTierTable.DefaultText,
                "Host only. Shrine rewards per HalcyonShrineFinishedReincarnation value, separated by ';'. "
                + "Each tier is from:common/uncommon/legendary/boss/shown/pick. "
                + "A tier applies from its 'from' value up to the next tier; the last one has no upper limit. "
                + "Below the first tier the shrine stays vanilla.");

            Run.onRunStartGlobal += ReincarnationState.OnRunStart;
            On.EntityStates.CursedBook.RitualCircle.Kill.KillAllMarked += ShrineReincarnation.Kill_KillAllMarked;
            CharacterBody.onBodyStartGlobal += HalcyoniteElites.OnBodyStart;
            On.RoR2.HalcyoniteShrineInteractable.DropRewards += ShrineRewards.DropRewards;
            On.RoR2.PickupPickerController.GenerateOptionsFromDropTablePlusForcedStorm += ShrineRewards.GenerateOptions;
            On.RoR2.UI.PickupPickerPanel.SetPickupOptions += PickerPanelLayout.SetPickupOptions;

            DuplicatorContent.Init();
            if (!DuplicatorEquipment.Ready)
            {
                Log.LogError("EquipmentSlot targeting fields not found; the Abnormal Duplicator can't aim at items.");
            }
            Run.onRunStartGlobal += DuplicatorRolls.ResetRng;
            Stage.onServerStageBegin += DuplicatorEquipment.OnServerStageBegin;
            On.RoR2.EquipmentCatalog.SetEquipmentDefs += DuplicatorContent.EquipmentCatalog_SetEquipmentDefs;
            On.RoR2.EquipmentSlot.UpdateTargets += DuplicatorEquipment.UpdateTargets;
            On.RoR2.EquipmentSlot.PerformEquipmentAction += DuplicatorEquipment.PerformEquipmentAction;

            ItemContent.Init();
            On.RoR2.ItemCatalog.SetItemDefs += ItemContent.ItemCatalog_SetItemDefs;
            Stage.onServerStageBegin += AtomicClock.OnStageBegin;
            BossGroup.onBossGroupDefeatedServer += AtomicClock.OnBossGroupDefeated;
            TeleporterInteraction.onTeleporterBeginChargingGlobal += AtomicClock.OnTeleporterBeginCharging;
            On.RoR2.CharacterBody.RecalculateStats += TitansBlindfold.RecalculateStats;
            OutlineHighlight.onPreRenderOutlineHighlight += TitansBlindfold.OnPreRenderOutlineHighlight;

            // After the content above exists: Quality makes its variants from these defs.
            Quality.Init();
            if (Chainloader.PluginInfos.ContainsKey(LookingGlassCompat.PluginGUID))
            {
                LookingGlassCompat.Init();
            }
            if (Chainloader.PluginInfos.ContainsKey(RiskOfOptionsCompat.PluginGUID))
            {
                RiskOfOptionsCompat.Init(System.IO.Path.GetDirectoryName(Info.Location), RewardTiers);
            }
            if (Chainloader.PluginInfos.ContainsKey(ProperSaveCompat.PluginGUID))
            {
                ProperSaveCompat.Init();
            }
            Started = true;
        }

        public void OnDestroy()
        {
            Run.onRunStartGlobal -= ReincarnationState.OnRunStart;
            On.EntityStates.CursedBook.RitualCircle.Kill.KillAllMarked -= ShrineReincarnation.Kill_KillAllMarked;
            CharacterBody.onBodyStartGlobal -= HalcyoniteElites.OnBodyStart;
            On.RoR2.HalcyoniteShrineInteractable.DropRewards -= ShrineRewards.DropRewards;
            On.RoR2.PickupPickerController.GenerateOptionsFromDropTablePlusForcedStorm -= ShrineRewards.GenerateOptions;
            On.RoR2.UI.PickupPickerPanel.SetPickupOptions -= PickerPanelLayout.SetPickupOptions;
            Run.onRunStartGlobal -= DuplicatorRolls.ResetRng;
            Stage.onServerStageBegin -= DuplicatorEquipment.OnServerStageBegin;
            On.RoR2.EquipmentCatalog.SetEquipmentDefs -= DuplicatorContent.EquipmentCatalog_SetEquipmentDefs;
            On.RoR2.EquipmentSlot.UpdateTargets -= DuplicatorEquipment.UpdateTargets;
            On.RoR2.EquipmentSlot.PerformEquipmentAction -= DuplicatorEquipment.PerformEquipmentAction;
            On.RoR2.ItemCatalog.SetItemDefs -= ItemContent.ItemCatalog_SetItemDefs;
            Stage.onServerStageBegin -= AtomicClock.OnStageBegin;
            BossGroup.onBossGroupDefeatedServer -= AtomicClock.OnBossGroupDefeated;
            TeleporterInteraction.onTeleporterBeginChargingGlobal -= AtomicClock.OnTeleporterBeginCharging;
            On.RoR2.CharacterBody.RecalculateStats -= TitansBlindfold.RecalculateStats;
            OutlineHighlight.onPreRenderOutlineHighlight -= TitansBlindfold.OnPreRenderOutlineHighlight;
        }
    }
}
