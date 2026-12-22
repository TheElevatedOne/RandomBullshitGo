using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using RoR2;
using RoR2.DirectionalSearch;
using UnityEngine;
using UnityEngine.Networking;

namespace RandomBullshitGo
{
    // Aiming, using and recharging the Abnormal Duplicator. Aiming works like the Recycler's, but any pickup can be
    // targeted, because the Recycler's search skips pickups it can't reroll (food items, for example).
    internal static class DuplicatorEquipment
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float MaxAngle = 10f;
        internal const float MaxDistance = 30f;

        private static readonly FieldInfo CurrentTargetField = typeof(EquipmentSlot).GetField("currentTarget", Private);
        private static readonly FieldInfo TargetOverrideField = typeof(EquipmentSlot).GetField("remoteClientTargetOverride", Private);
        private static readonly FieldInfo IndicatorField = typeof(EquipmentSlot).GetField("targetIndicator", Private);
        private static readonly FieldInfo InputBankField = typeof(EquipmentSlot).GetField("inputBank", Private);
        private static readonly Type TargetInfoType = typeof(EquipmentSlot).GetNestedType("UserTargetInfo", BindingFlags.NonPublic);
        private static readonly FieldInfo TargetPickupField = TargetInfoType?.GetField("pickupController");
        private static readonly ConstructorInfo TargetFromPickup = TargetInfoType?.GetConstructor(new[] { typeof(GenericPickupController) });

        private static readonly ConditionalWeakTable<EquipmentSlot, PickupSearch> Searches = new ConditionalWeakTable<EquipmentSlot, PickupSearch>();
        private static GameObject goodIndicator;
        private static GameObject badIndicator;
        private static GameObject duplicateEffect;

        internal static bool Ready
        {
            get
            {
                return CurrentTargetField != null && TargetOverrideField != null && IndicatorField != null
                    && InputBankField != null && TargetPickupField != null && TargetFromPickup != null;
            }
        }

        internal static void UpdateTargets(On.RoR2.EquipmentSlot.orig_UpdateTargets orig, EquipmentSlot self,
            EquipmentIndex targetingEquipmentIndex, bool userShouldAnticipateTarget)
        {
            if (!DuplicatorContent.IsDuplicator(targetingEquipmentIndex))
            {
                orig(self, targetingEquipmentIndex, userShouldAnticipateTarget);
                return;
            }

            GenericPickupController target = FindTarget(self);
            SetTarget(self, target);

            var indicator = (Indicator)IndicatorField.GetValue(self);
            if (indicator == null)
            {
                return;
            }
            bool show = target && target.pickupDisplay;
            if (show)
            {
                goodIndicator ??= LegacyResourcesAPI.Load<GameObject>("Prefabs/RecyclerIndicator");
                badIndicator ??= LegacyResourcesAPI.Load<GameObject>("Prefabs/RecyclerBadIndicator");
                indicator.visualizerPrefab = !DuplicatorRolls.CanDuplicate(target.pickup.pickupIndex) ? badIndicator
                    : self.stock > 0 ? goodIndicator
                    : CharacterBody.CommonAssets.recyclerCooldownIndicatorPrefab;
            }
            indicator.active = show;
            indicator.targetTransform = show ? target.pickupDisplay.transform : null;
        }

        internal static bool PerformEquipmentAction(On.RoR2.EquipmentSlot.orig_PerformEquipmentAction orig, EquipmentSlot self, EquipmentDef equipmentDef)
        {
            if (equipmentDef && DuplicatorContent.IsDuplicator(equipmentDef.equipmentIndex))
            {
                return NetworkServer.active && !EquipmentDisabled(self) && Fire(self, equipmentDef.equipmentIndex);
            }
            if (equipmentDef && DuplicatorContent.IsUsed(equipmentDef.equipmentIndex))
            {
                return false;
            }
            return orig(self, equipmentDef);
        }

        // Returning false leaves the charge unspent, so missing or aiming at nothing doesn't use it up.
        private static bool Fire(EquipmentSlot self, EquipmentIndex duplicator)
        {
            int tier = Quality.UsingTier(self, duplicator);
            duplicator = Quality.EquipmentOfTier(DuplicatorContent.Duplicator.equipmentIndex, tier);
            EquipmentIndex used = Quality.EquipmentOfTier(DuplicatorContent.DuplicatorUsed.equipmentIndex, tier);
            GenericPickupController target = FindTarget(self);
            if (!target || !DuplicatorRolls.CanDuplicate(target.pickup.pickupIndex))
            {
                return false;
            }

            var results = new List<PickupIndex>();
            if (!DuplicatorRolls.TryRoll(target.pickup.pickupIndex, tier, results, out bool moonLaughs) || results.Count == 0)
            {
                return false;
            }

            DropResults(target.transform.position, results);

            Vector3 effectPosition = target.pickupDisplay ? target.pickupDisplay.transform.position : target.transform.position;
            duplicateEffect ??= LegacyResourcesAPI.Load<GameObject>("Prefabs/Effects/OmniEffect/OmniRecycleEffect");
            if (duplicateEffect)
            {
                EffectManager.SimpleEffect(duplicateEffect, effectPosition, Quaternion.identity, transmit: true);
            }
            if (moonLaughs)
            {
                Chat.SendBroadcastChat(new Chat.SimpleChatMessage { baseToken = DuplicatorContent.MoonLaughsToken });
            }

            CharacterMaster master = self.characterBody ? self.characterBody.master : null;
            if (master)
            {
                CharacterMasterNotificationQueue.SendTransformNotification(master, duplicator, used,
                    CharacterMasterNotificationQueue.TransformationType.ConsumedItem);
            }
            self.SetFireEquipmentResult(new EquipmentSlot.FireEquipmentResult
            {
                equipmentIndexToTransformInto = used,
            });
            SetTarget(self, null);
            return true;
        }

        // Copies fly out in a ring around the original, like items from a chest.
        private static void DropResults(Vector3 position, List<PickupIndex> results)
        {
            Vector3 origin = position + Vector3.up * 1.5f;
            float step = 360f / results.Count;
            float spread = results.Count == 1 ? 4f : 7f;
            for (int i = 0; i < results.Count; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(step * i, Vector3.up) * Vector3.forward;
                PickupDropletController.CreatePickupDroplet(new UniquePickup(results[i]), origin,
                    Vector3.up * 15f + direction * spread, isDuplicated: false);
            }
        }

        // On the server the target sent by a client wins; otherwise search along the aim like the Recycler does.
        private static GenericPickupController FindTarget(EquipmentSlot self)
        {
            object clientTarget = TargetOverrideField.GetValue(self);
            if (clientTarget != null)
            {
                return (GenericPickupController)TargetPickupField.GetValue(clientTarget);
            }

            var inputBank = (InputBankTest)InputBankField.GetValue(self);
            if (!inputBank)
            {
                return null;
            }
            var aimRay = new Ray(inputBank.aimOrigin, inputBank.aimDirection);
            aimRay = CameraRigController.ModifyAimRayIfApplicable(aimRay, self.gameObject, out float extraDistance);

            PickupSearch search = Searches.GetValue(self, _ => new PickupSearch());
            search.searchOrigin = aimRay.origin;
            search.searchDirection = aimRay.direction;
            search.minAngleFilter = 0f;
            search.maxAngleFilter = MaxAngle;
            search.minDistanceFilter = 0f;
            search.maxDistanceFilter = MaxDistance + extraDistance;
            search.filterByDistinctEntity = false;
            search.filterByLoS = true;
            search.sortMode = SortMode.DistanceAndAngle;
            search.requireTransmutable = false;
            return search.SearchCandidatesForSingleTarget(InstanceTracker.GetInstancesList<GenericPickupController>());
        }

        // The client sends currentTarget to the server when it presses the equipment key, so it has to hold the pickup.
        private static void SetTarget(EquipmentSlot self, GenericPickupController target)
        {
            object info = target ? TargetFromPickup.Invoke(new object[] { target }) : Activator.CreateInstance(TargetInfoType);
            CurrentTargetField.SetValue(self, info);
        }

        private static bool EquipmentDisabled(EquipmentSlot self)
        {
            Inventory inventory = self.characterBody ? self.characterBody.inventory : null;
            return inventory && inventory.GetEquipmentDisabled();
        }

        // Every used duplicator, in any slot or set of any master, recharges when a new stage starts.
        internal static void OnServerStageBegin(Stage stage)
        {
            if (!NetworkServer.active || !DuplicatorContent.DuplicatorUsed)
            {
                return;
            }
            foreach (CharacterMaster master in CharacterMaster.readOnlyInstancesList)
            {
                Inventory inventory = master ? master.inventory : null;
                if (!inventory)
                {
                    continue;
                }
                for (uint slot = 0; slot < inventory.GetEquipmentSlotCount(); slot++)
                {
                    for (uint set = 0; set < inventory.GetEquipmentSetCount(); set++)
                    {
                        var location = new EquipmentLocation { slot = slot, set = set };
                        EquipmentState state = inventory.GetEquipment(in location);
                        if (!DuplicatorContent.IsUsed(state.equipmentIndex))
                        {
                            continue;
                        }
                        // A used duplicator of some quality recharges into the duplicator of the same quality.
                        EquipmentIndex recharged = Quality.EquipmentOfTier(DuplicatorContent.Duplicator.equipmentIndex,
                            Quality.EquipmentTier(state.equipmentIndex));
                        byte charges = (byte)Math.Max(1, (int)state.charges);
                        inventory.SetEquipment(new EquipmentState(recharged, state.chargeFinishTime, charges), in location);
                        CharacterMasterNotificationQueue.SendTransformNotification(master, state.equipmentIndex,
                            recharged, CharacterMasterNotificationQueue.TransformationType.Default);
                    }
                }
            }
        }
    }
}
