using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using RoR2;
using RoR2.ExpansionManagement;
using UnityEngine;
using Path = System.IO.Path;

namespace RandomBullshitGo.TestDriver
{
    // Not shipped. Plays a singleplayer run through the Atomic Clock, Titan's Blindfold and Abnormal Duplicator
    // scenarios (plus Quality and LookingGlass when they're installed), checks the results, takes screenshots into
    // BepInEx/rbgtest/ and quits the game. Results: BepInEx/rbgtest/results.txt
    [BepInDependency(RandomBullshitGoPlugin.PluginGUID)]
    [BepInPlugin("com.elevated.RandomBullshitGo.TestDriver", "RandomBullshitGoTestDriver", "0.0.1")]
    public class TestDriver : BaseUnityPlugin
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        private string outDir;
        private readonly StringBuilder results = new StringBuilder();
        private int passed, failed;
        private bool finished;
        private float deadline = 1200f;

        public void Awake()
        {
            outDir = Path.Combine(Paths.BepInExRootPath, "rbgtest");
            Directory.CreateDirectory(outDir);
            File.Delete(Path.Combine(outDir, "results.txt"));
            Application.logMessageReceived += OnLog;
            StartCoroutine(RunAll());
        }

        // A crash inside the coroutine stops it silently; report it and quit instead of hanging.
        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (!finished && type == LogType.Exception && (stackTrace.Contains("RandomBullshitGo") || condition.Contains("RandomBullshitGo")))
            {
                Check("no exception", false, condition + " @ " + stackTrace.Split('\n')[0]);
                if (stackTrace.Contains("TestDriver"))
                {
                    StartCoroutine(Finish());
                }
            }
        }

        public void Update()
        {
            if (!finished && Time.realtimeSinceStartup > deadline)
            {
                Check("finished within time limit", false);
                StartCoroutine(Finish());
            }
        }

        #region Helpers

        private void Note(string text)
        {
            Logger.LogInfo("[RBGTEST] " + text);
            results.AppendLine("      " + text);
            Flush();
        }

        private void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            string line = $"[{(ok ? "PASS" : "FAIL")}] {name}{(detail.Length > 0 ? " -- " + detail : "")}";
            Logger.LogInfo("[RBGTEST] " + line);
            results.AppendLine(line);
            Flush();
        }

        private static bool Near(float a, float b, float tolerance = 0.01f)
        {
            return Mathf.Abs(a - b) <= tolerance * Mathf.Max(1f, Mathf.Abs(b));
        }

        private void Flush()
        {
            File.WriteAllText(Path.Combine(outDir, "results.txt"), results + $"\n(passed {passed}, failed {failed})\n");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            yield return new WaitForSecondsRealtime(0.5f);
            Note("screenshot " + name + ".png");
        }

        private IEnumerator WaitFor(Func<bool> condition, float timeout, string what)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end)
            {
                bool ok = false;
                try { ok = condition(); } catch { }
                if (ok) { Note("ready: " + what); yield break; }
                yield return null;
            }
            Check("wait for " + what, false, $"timed out after {timeout}s");
        }

        private static LocalUser FirstUser => LocalUserManager.GetFirstLocalUser();
        private static CharacterBody Body => FirstUser?.cachedBody;
        private static Inventory Inv => Body ? Body.inventory : null;

        private static bool HasLookingGlass => Chainloader.PluginInfos.ContainsKey(LookingGlassCompat.PluginGUID);

        private static void SetCount(ItemIndex item, int count)
        {
            int current = Inv.GetItemCountPermanent(item);
            if (count > current) Inv.GiveItemPermanent(item, count - current);
            else if (count < current) Inv.RemoveItemPermanent(item, current - count);
        }

        private static void ClearVariants(ItemDef item)
        {
            SetCount(item.itemIndex, 0);
            for (int t = 1; t < Quality.TierCount; t++)
            {
                ItemIndex variant = Quality.ItemVariant(item, t);
                if (variant != ItemIndex.None) SetCount(variant, 0);
            }
        }

        // The one-argument SetEquipmentIndex picks a free equipment set, so it doesn't replace what's equipped.
        private static void Equip(EquipmentIndex index)
        {
            EquipmentLocation location = Inv.activeEquipmentLocation;
            Inv.SetEquipmentIndex(index, in location);
        }

        // With Quality, EquipmentSlot.equipmentIndex reports the normal equipment; this is what's really there.
        private static EquipmentIndex Raw
        {
            get
            {
                EquipmentLocation location = Inv.activeEquipmentLocation;
                return Inv.GetEquipment(in location).equipmentIndex;
            }
        }

        private static readonly WaitForSecondsRealtime Settle = new WaitForSecondsRealtime(0.4f);

        #endregion

        private IEnumerator RunAll()
        {
            yield return WaitFor(() => RoR2Application.loadFinished && SceneCatalog.mostRecentSceneDef && SceneCatalog.mostRecentSceneDef.baseSceneName == "title", 300, "title screen");
            yield return new WaitForSecondsRealtime(2f);
            Note($"Quality loaded: {Quality.Loaded}, LookingGlass loaded: {HasLookingGlass}");
            Check("plugin Awake ran to the end", RandomBullshitGoPlugin.Started);

            CatalogChecks();

            RoR2.Console.instance.SubmitCmd(null, "transition_command \"gamemode ClassicRun; host 0;\"");
            yield return WaitFor(() => PreGameController.instance && FirstUser?.currentNetworkUser && PreGameRuleVoteController.FindForUser(FirstUser.currentNetworkUser), 90, "lobby");
            yield return new WaitForSecondsRealtime(3f);
            // Vote every expansion on (the saved ballot may have some off). Ones this account can't use stay off.
            var votes = PreGameRuleVoteController.FindForUser(FirstUser.currentNetworkUser);
            foreach (ExpansionDef expansion in ExpansionCatalog.expansionDefs)
            {
                RuleDef rule = RuleCatalog.FindRuleDef("Expansions." + expansion.name);
                RuleChoiceDef on = expansion.enabledChoice;
                if (rule != null && on != null)
                {
                    votes.SetVote(rule.globalIndex, on.localIndex);
                    Note($"expansion {expansion.name}: available={PreGameController.instance.resolvedRuleChoiceMask[on.globalIndex]}");
                }
            }
            yield return new WaitForSecondsRealtime(1f);
            RoR2.Console.instance.SubmitCmd(null, "pregame_start_run");
            yield return WaitFor(() => Run.instance && Stage.instance && Body, 120, "run + body");
            yield return new WaitForSecondsRealtime(4f);
            Body.healthComponent.godMode = true;
            if (Body.currentVehicle)
            {
                Body.currentVehicle.EjectPassenger(Body.gameObject);
                yield return WaitFor(() => !Body.currentVehicle, 10, "out of the drop pod");
                yield return new WaitForSecondsRealtime(1f);
            }
            Note($"stage: {SceneCatalog.mostRecentSceneDef.baseSceneName}, body: {Body.name}");
            Note("expansions: " + string.Join(", ", ExpansionCatalog.expansionDefs.Select(e => $"{e.name}={(Run.instance.IsExpansionEnabled(e) ? "on" : "off")}")));

            yield return RunScenario(TestBlindfold(), "blindfold");
            yield return RunScenario(TestDuplicator(), "duplicator");
            yield return RunScenario(TestRollStatistics(), "roll statistics");
            if (HasLookingGlass)
            {
                yield return RunScenario(TestLookingGlass(), "LookingGlass");
            }
            yield return RunScenario(TestAtomicClock(), "atomic clock");
            yield return RunScenario(InventoryScreenshot(), "inventory screenshot");

            yield return Finish();
        }

        // Runs one scenario; an exception fails it without stopping the others.
        private IEnumerator RunScenario(IEnumerator scenario, string name)
        {
            Note("--- " + name);
            while (true)
            {
                object current;
                try
                {
                    if (!scenario.MoveNext()) yield break;
                    current = scenario.Current;
                }
                catch (Exception e)
                {
                    Check(name + ": no exception", false, e.GetType().Name + ": " + e.Message + " @ " + e.StackTrace?.Split('\n').FirstOrDefault());
                    yield break;
                }
                yield return current;
            }
        }

        private void CatalogChecks()
        {
            ItemDef clock = ItemContent.AtomicClock;
            ItemDef blindfold = ItemContent.TitansBlindfold;
            EquipmentDef duplicator = DuplicatorContent.Duplicator;
            EquipmentDef used = DuplicatorContent.DuplicatorUsed;

            Check("Atomic Clock registered as Uncommon", clock.itemIndex != ItemIndex.None && clock.tier == ItemTier.Tier2, $"index={clock.itemIndex} tier={clock.tier}");
            Check("Titan's Blindfold registered as Lunar", blindfold.itemIndex != ItemIndex.None && blindfold.tier == ItemTier.Lunar, $"index={blindfold.itemIndex} tier={blindfold.tier}");
            Check("Abnormal Duplicator registered", duplicator.equipmentIndex != EquipmentIndex.None && used.equipmentIndex != EquipmentIndex.None);
            Check("Duplicator can drop, used one can't", duplicator.canDrop && !used.canDrop);
            Check("Duplicator in the equipment drop list", EquipmentCatalog.equipmentList.Contains(duplicator.equipmentIndex));
            foreach (ItemDef item in new[] { clock, blindfold })
            {
                Check($"{item.name}: icon, model and name", item.pickupIconSprite && HasModel(item.pickupModelReference) && Resolves(item.nameToken),
                    $"icon={(bool)item.pickupIconSprite} model={HasModel(item.pickupModelReference)} name='{Language.GetString(item.nameToken)}'");
            }
            foreach (EquipmentDef equipment in new[] { duplicator, used })
            {
                Check($"{equipment.name}: icon, model and name", equipment.pickupIconSprite && HasModel(equipment.pickupModelReference) && Resolves(equipment.nameToken),
                    $"name='{Language.GetString(equipment.nameToken)}'");
            }
            Note("Atomic Clock: " + Language.GetString(clock.descriptionToken));
            Note("Titan's Blindfold: " + Language.GetString(blindfold.descriptionToken));

            if (!Quality.Loaded)
            {
                Check("Quality: no variants without the mod", Quality.ItemVariant(clock, 1) == ItemIndex.None);
                return;
            }
            for (int t = 1; t < Quality.TierCount; t++)
            {
                string tier = Quality.TierNames[t];
                foreach (ItemDef item in new[] { clock, blindfold })
                {
                    ItemDef variant = ItemCatalog.GetItemDef(Quality.ItemVariant(item, t));
                    bool ok = variant && variant.tier == item.tier && HasModel(variant.pickupModelReference) && variant.pickupIconSprite
                        && Resolves(variant.nameToken) && Resolves(variant.descriptionToken) && Language.GetString(variant.descriptionToken).Contains("sprite");
                    Check($"Quality {tier} {item.name}: variant complete", ok,
                        variant ? $"name='{Language.GetString(variant.nameToken)}' tier={variant.tier} model={HasModel(variant.pickupModelReference)}" : "missing");
                    if (variant && t == 4) Note($"{variant.name}: {Language.GetString(variant.descriptionToken)}");
                }
                foreach (EquipmentDef equipment in new[] { duplicator, used })
                {
                    EquipmentDef variant = EquipmentCatalog.GetEquipmentDef(Quality.EquipmentVariant(equipment, t));
                    bool ok = variant && HasModel(variant.pickupModelReference) && variant.pickupIconSprite
                        && Resolves(variant.nameToken) && Resolves(variant.descriptionToken)
                        && Quality.BaseEquipment(variant.equipmentIndex) == equipment.equipmentIndex && Quality.EquipmentTier(variant.equipmentIndex) == t;
                    Check($"Quality {tier} {equipment.name}: variant complete", ok,
                        variant ? $"name='{Language.GetString(variant.nameToken)}' consumed={variant.isConsumed}" : "missing");
                    if (variant && t == 4 && equipment == duplicator) Note($"{variant.name}: {Language.GetString(variant.descriptionToken)}");
                }
            }
        }

        private static bool HasModel(UnityEngine.AddressableAssets.AssetReference reference)
        {
            return reference != null && reference.RuntimeKeyIsValid();
        }

        private static bool Resolves(string token)
        {
            return !string.IsNullOrEmpty(token) && !Language.IsTokenInvalid(token) && Language.GetString(token) != token;
        }

        // ---------------------------------------------------------------- Titan's Blindfold

        private IEnumerator TestBlindfold()
        {
            ItemDef blindfold = ItemContent.TitansBlindfold;
            float extra = Body.bestFitRadius * 0.75f;
            ClearVariants(blindfold);
            yield return Settle;
            Note($"vision without the blindfold: {Body.visionDistance}");

            SetCount(blindfold.itemIndex, 1);
            yield return Settle;
            Check("1 blindfold: vision 150m", Near(Body.visionDistance, 150f + extra), $"vision={Body.visionDistance:0.##}");
            SetCount(blindfold.itemIndex, 2);
            yield return Settle;
            Check("2 blindfolds: vision 75m", Near(Body.visionDistance, 75f + extra), $"vision={Body.visionDistance:0.##}");

            ItemDef hex = DLC4Content.Items.Blindness;
            if (hex && hex.itemIndex != ItemIndex.None && !Run.instance.IsItemExpansionLocked(hex.itemIndex))
            {
                SetCount(blindfold.itemIndex, 1);
                SetCount(hex.itemIndex, 1);
                yield return Settle;
                Check("1 blindfold + 1 Hex of Blindness: vision 50m", Near(Body.visionDistance, 50f + extra), $"vision={Body.visionDistance:0.##}");
                SetCount(hex.itemIndex, 0);
            }
            else
            {
                Note("Hex of Blindness not available in this run (Hallowed Concepts off), skipped");
            }

            // The outline: an enemy 12 m away gets highlighted on our camera, in the blindfold's colour.
            SetCount(blindfold.itemIndex, 1);
            CharacterMaster enemy = Spawn("LemurianMaster", Body.footPosition + Body.transform.forward * 12f + Vector3.up);
            Check("spawned a test enemy", enemy);
            yield return WaitFor(() => enemy && enemy.GetBody(), 10, "enemy body");
            CharacterBody enemyBody = enemy ? enemy.GetBody() : null;
            if (enemyBody)
            {
                enemyBody.healthComponent.godMode = true;
                // Without its AI it stays where it's put, so the distance checks hold.
                foreach (var ai in enemy.GetComponents<MonoBehaviour>()) if (ai && ai.GetType().Name.EndsWith("AI")) ai.enabled = false;
                Note($"enemy at {Vector3.Distance(enemyBody.corePosition, Body.corePosition):0.#}m");
                yield return CountHighlights(enemyBody);
                Check("blindfold: enemy within 25m is outlined", lastHighlights > 0, $"renderers={lastHighlights}");
                yield return Shot("01_blindfold_outline");

                SetCount(blindfold.itemIndex, 0);
                yield return CountHighlights(enemyBody);
                Check("no blindfold: no outline", lastHighlights == 0, $"renderers={lastHighlights}");

                SetCount(blindfold.itemIndex, 1);
                TeleportHelper.TeleportBody(enemyBody, Body.footPosition + Body.transform.forward * 40f + Vector3.up * 2f, false);
                yield return new WaitForSecondsRealtime(0.5f);
                Note($"enemy moved to {Vector3.Distance(enemyBody.corePosition, Body.corePosition):0.#}m");
                yield return CountHighlights(enemyBody);
                Check("1 blindfold: enemy at 40m is not outlined", lastHighlights == 0, $"renderers={lastHighlights} distance={Vector3.Distance(enemyBody.corePosition, Body.corePosition):0.#}m");
                SetCount(blindfold.itemIndex, 3); // 25 + 12.5 * 2 = 50m
                yield return PlaceAt(enemyBody, 40f);
                yield return CountHighlights(enemyBody);
                Check("3 blindfolds (50m): enemy at 40m is outlined", lastHighlights > 0, $"renderers={lastHighlights} distance={Vector3.Distance(enemyBody.corePosition, Body.corePosition):0.#}m");
            }

            if (Quality.Loaded)
            {
                ClearVariants(blindfold);
                ItemIndex legendary = Quality.ItemVariant(blindfold, 4);
                SetCount(legendary, 1);
                yield return Settle;
                Check("Quality: 1 Legendary blindfold: vision 300m", Near(Body.visionDistance, 300f + extra), $"vision={Body.visionDistance:0.##}");
                SetCount(blindfold.itemIndex, 1);
                yield return Settle;
                Check("Quality: Legendary + normal: vision 150m", Near(Body.visionDistance, 150f + extra), $"vision={Body.visionDistance:0.##}");
                var counts = new int[Quality.TierCount];
                Quality.ItemCounts(Inv, blindfold, counts);
                Check("Quality: counts split by tier", counts[0] == 1 && counts[4] == 1, string.Join(",", counts));
                Check("Quality: Legendary + normal: radius 72.5m", Near(TitansBlindfold.Radius(counts), 72.5f), $"radius={TitansBlindfold.Radius(counts)}");
                if (enemyBody)
                {
                    SetCount(blindfold.itemIndex, 0); // Legendary alone: 60m
                    yield return PlaceAt(enemyBody, 40f);
                    yield return CountHighlights(enemyBody);
                    Check("Quality: Legendary blindfold (60m): enemy at 40m is outlined", lastHighlights > 0, $"renderers={lastHighlights} distance={Vector3.Distance(enemyBody.corePosition, Body.corePosition):0.#}m");
                }
            }

            ClearVariants(blindfold);
            if (enemyBody)
            {
                enemyBody.healthComponent.godMode = false;
                enemyBody.healthComponent.Suicide();
            }
            yield return Settle;
            Check("blindfold removed: vision back", Near(Body.visionDistance, Body.baseVisionDistance) || float.IsInfinity(Body.visionDistance),
                $"vision={Body.visionDistance}");
        }

        // Puts the enemy straight in front of the player at about this distance, wherever it wandered or fell to.
        private IEnumerator PlaceAt(CharacterBody enemy, float distance)
        {
            Vector3 flat = Body.transform.forward;
            flat.y = 0f;
            TeleportHelper.TeleportBody(enemy, Body.corePosition + flat.normalized * distance, false);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static CharacterMaster Spawn(string masterName, Vector3 position)
        {
            GameObject prefab = MasterCatalog.FindMasterPrefab(masterName);
            if (!prefab) return null;
            return new MasterSummon
            {
                masterPrefab = prefab,
                position = position,
                rotation = Quaternion.identity,
                teamIndexOverride = TeamIndex.Monster,
                ignoreTeamMemberLimit = true,
            }.Perform();
        }

        private int lastHighlights;
        private CharacterBody watchedBody;
        private int watchedCount = -1;
        private static readonly FieldInfo UniqueHighlights = typeof(OutlineHighlight).GetField("uniqueHighlights", AnyStatic);
        private static readonly Color BlindfoldColor = new Color(1f, 0.85f, 0.1f, 1f);

        // Subscribed after the mod's own handler, so it sees what the mod added this frame.
        private void AfterModHighlights(OutlineHighlight outline)
        {
            if (!watchedBody || watchedCount >= 0 || outline.sceneCamera?.cameraRigController?.targetBody != Body) return;
            var dict = (IDictionary)UniqueHighlights.GetValue(null);
            var renderers = new HashSet<Renderer>(watchedBody.modelLocator.modelTransform.GetComponentsInChildren<Renderer>(true));
            int count = 0;
            foreach (DictionaryEntry entry in dict)
            {
                var info = (OutlineHighlight.HighlightInfo)entry.Value;
                if (renderers.Contains((Renderer)entry.Key) && info.color == BlindfoldColor) count++;
            }
            watchedCount = count;
        }

        private IEnumerator CountHighlights(CharacterBody target)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            watchedBody = target;
            watchedCount = -1;
            OutlineHighlight.onPreRenderOutlineHighlight += AfterModHighlights;
            float end = Time.realtimeSinceStartup + 3f;
            while (watchedCount < 0 && Time.realtimeSinceStartup < end) yield return null;
            OutlineHighlight.onPreRenderOutlineHighlight -= AfterModHighlights;
            lastHighlights = Math.Max(0, watchedCount);
            watchedBody = null;
        }

        // ---------------------------------------------------------------- Abnormal Duplicator

        private static readonly Type TargetInfoType = typeof(EquipmentSlot).GetNestedType("UserTargetInfo", BindingFlags.NonPublic);
        private static readonly FieldInfo TargetOverride = typeof(EquipmentSlot).GetField("remoteClientTargetOverride", AnyInstance);

        private IEnumerator TestDuplicator()
        {
            EquipmentSlot slot = Body.equipmentSlot;
            EquipmentIndex duplicator = DuplicatorContent.Duplicator.equipmentIndex;
            EquipmentIndex used = DuplicatorContent.DuplicatorUsed.equipmentIndex;

            Equip(duplicator);
            yield return WaitFor(() => Raw == duplicator && slot.stock > 0, 5, "duplicator equipped");
            ClearPickups();

            // Nothing to aim at: nothing happens and the charge stays.
            TargetOverride.SetValue(slot, null);
            slot.ExecuteIfReady();
            yield return new WaitForSecondsRealtime(1f);
            Check("no target: duplicator not used", Raw == duplicator, $"equipment={EquipmentName(Raw)}");

            PickupIndex syringe = PickupCatalog.FindPickupIndex(RoR2Content.Items.Syringe.itemIndex);
            yield return Fire(slot, syringe, "Soldier's Syringe");
            Check("after use: turns into the used duplicator", Raw == used, $"equipment={EquipmentName(Raw)}");
            Check("after use: the original is still there", PickupsOf(syringe).Count >= 1);
            yield return Shot("02_duplicator_results");

            // The used one does nothing.
            int before = PickupCount();
            TargetOverride.SetValue(slot, null);
            slot.ExecuteIfReady();
            yield return new WaitForSecondsRealtime(1f);
            Check("used duplicator does nothing", Raw == used && PickupCount() == before);

            DuplicatorEquipment.OnServerStageBegin(Stage.instance);
            yield return Settle;
            Check("new stage: recharged", Raw == duplicator, $"equipment={EquipmentName(Raw)}");

            // Equipment copies into equipment.
            ClearPickups();
            yield return WaitFor(() => slot.stock > 0, 5, "duplicator charge");
            PickupIndex fuelCell = PickupCatalog.FindPickupIndex(RoR2Content.Equipment.Fruit.equipmentIndex);
            yield return Fire(slot, fuelCell, "Foreign Fruit");
            List<PickupIndex> copies = lastNewPickups;
            Check("equipment: copies into equipment", copies.Count == 1 && PickupCatalog.GetPickupDef(copies[0])?.equipmentIndex != EquipmentIndex.None,
                string.Join(", ", copies.Select(PickupName)));
            DuplicatorEquipment.OnServerStageBegin(Stage.instance);
            yield return Settle;

            if (Quality.Loaded)
            {
                EquipmentIndex rare = Quality.EquipmentVariant(DuplicatorContent.Duplicator, 2);
                Equip(rare);
                ClearPickups();
                yield return WaitFor(() => Raw == rare && slot.stock > 0, 5, "Rare duplicator equipped");
                yield return Fire(slot, syringe, "Soldier's Syringe (Rare duplicator)");
                Check("Quality: Rare duplicator turns into the Rare used one",
                    DuplicatorContent.IsUsed(Raw) && Quality.EquipmentTier(Raw) == 2, $"equipment={EquipmentName(Raw)}");
                DuplicatorEquipment.OnServerStageBegin(Stage.instance);
                yield return Settle;
                Check("Quality: recharges into the Rare duplicator", Raw == rare, $"equipment={EquipmentName(Raw)}");

                // An exact copy of a quality item keeps its quality.
                PickupIndex epicSyringe = Quality.PickupOfTier(syringe, 3);
                Check("Quality: Epic syringe pickup exists", epicSyringe != syringe && Quality.PickupTier(epicSyringe) == 3);
            }

            ClearPickups();
            Equip(EquipmentIndex.None);
        }

        private List<PickupIndex> lastNewPickups = new List<PickupIndex>();

        private IEnumerator Fire(EquipmentSlot slot, PickupIndex pickup, string what)
        {
            Vector3 position = Body.footPosition + Body.transform.forward * 5f + Vector3.up * 1f;
            PickupDropletController.CreatePickupDroplet(new UniquePickup(pickup), position, Vector3.up * 5f, false);
            GenericPickupController target = null;
            yield return WaitFor(() => (target = PickupsOf(pickup).FirstOrDefault()) != null, 10, what + " on the ground");
            if (!target) yield break;
            yield return new WaitForSecondsRealtime(1f);

            var existing = new HashSet<GenericPickupController>(InstanceTracker.GetInstancesList<GenericPickupController>());
            object info = Activator.CreateInstance(TargetInfoType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { target }, null);
            TargetOverride.SetValue(slot, info);
            bool fired = slot.ExecuteIfReady();
            TargetOverride.SetValue(slot, null);
            Check($"fire at {what}", fired);
            yield return new WaitForSecondsRealtime(4f);
            lastNewPickups = InstanceTracker.GetInstancesList<GenericPickupController>().Where(p => p && !existing.Contains(p)).Select(p => p.pickup.pickupIndex).ToList();
            Note($"{what} copied into: {string.Join(", ", lastNewPickups.Select(PickupName))}");
            Check($"{what}: at least one copy dropped", lastNewPickups.Count >= 1, $"copies={lastNewPickups.Count}");
        }

        private static List<GenericPickupController> PickupsOf(PickupIndex pickup)
        {
            return InstanceTracker.GetInstancesList<GenericPickupController>().Where(p => p && p.pickup.pickupIndex == pickup).ToList();
        }

        private static int PickupCount() => InstanceTracker.GetInstancesList<GenericPickupController>().Count;

        private static void ClearPickups()
        {
            foreach (GenericPickupController p in InstanceTracker.GetInstancesList<GenericPickupController>().ToList())
            {
                if (p) Destroy(p.gameObject);
            }
        }

        private static string EquipmentName(EquipmentIndex index)
        {
            EquipmentDef def = EquipmentCatalog.GetEquipmentDef(index);
            return def ? def.name : "none";
        }

        private static string PickupName(PickupIndex index)
        {
            PickupDef def = PickupCatalog.GetPickupDef(index);
            return def != null ? def.internalName : "none";
        }

        // ---------------------------------------------------------------- Roll statistics

        private IEnumerator TestRollStatistics()
        {
            PickupIndex syringe = PickupCatalog.FindPickupIndex(RoR2Content.Items.Syringe.itemIndex);
            var tiers = new Dictionary<string, int>();
            int rolls = 4000, same = 0, commons = 0;
            var buffer = new List<PickupIndex>();
            for (int i = 0; i < rolls; i++)
            {
                buffer.Clear();
                DuplicatorRolls.TryRoll(syringe, 0, buffer, out _);
                string tier = TierName(buffer[0]);
                tiers[tier] = tiers.TryGetValue(tier, out int n) ? n + 1 : 1;
                if (tier == "Tier1")
                {
                    commons++;
                    if (buffer[0] == syringe) same++;
                }
            }
            Note("Common row over " + rolls + " rolls: " + string.Join(", ", tiers.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {100f * p.Value / rolls:0.0}%")));
            float commonShare = (float)commons / rolls;
            Check("Common row: about 72% Common", commonShare > 0.68f && commonShare < 0.77f, $"{commonShare:P1}");
            float expectedSame = 0.2f; // the other 80% goes to the other items of the tier only
            float sameShare = commons > 0 ? (float)same / commons : 0f;
            Check("Common row: same item about 20% of Common results", Mathf.Abs(sameShare - expectedSame) < 0.04f, $"{sameShare:P1} (expected {expectedSame:P1})");
            float uncommonShare = tiers.TryGetValue("Tier2", out int u) ? (float)u / rolls : 0f;
            Check("Common row: about 15% Uncommon", uncommonShare > 0.12f && uncommonShare < 0.18f, $"{uncommonShare:P1}");

            // A red copies into 5 commons when it lands on Common.
            PickupIndex red = Run.instance.availableTier3DropList.FirstOrDefault();
            bool sawFiveCommons = false, allCountsRight = true;
            for (int i = 0; i < 400; i++)
            {
                buffer.Clear();
                DuplicatorRolls.TryRoll(red, 0, buffer, out _);
                string tier = TierName(buffer[0]);
                int expected = tier == "Tier1" ? 5 : tier == "Tier2" ? 3 : tier.StartsWith("Void") ? 2 : 1;
                if (buffer.Count != expected) allCountsRight = false;
                if (tier == "Tier1" && buffer.Count == 5 && buffer.Distinct().Count() == 1) sawFiveCommons = true;
            }
            Check("Legendary row: 5 copies of one Common, 3 Uncommons, 2 Voids", allCountsRight && sawFiveCommons);

            // Scrap only gives scrap.
            PickupIndex whiteScrap = PickupCatalog.FindPickupIndex(RoR2Content.Items.ScrapWhite.itemIndex);
            bool onlyScrap = true;
            for (int i = 0; i < 300; i++)
            {
                buffer.Clear();
                DuplicatorRolls.TryRoll(whiteScrap, 0, buffer, out _);
                onlyScrap &= buffer.All(p => ItemCatalog.GetItemDef(PickupCatalog.GetPickupDef(p).itemIndex)?.ContainsTag(ItemTag.Scrap) == true);
            }
            Check("scrap: only copies into scrap", onlyScrap);

            // Lunar only gives Lunar, without the moon message.
            PickupIndex lunar = Run.instance.availableLunarItemDropList.FirstOrDefault();
            bool onlyLunar = true, laughed = false;
            for (int i = 0; i < 100; i++)
            {
                buffer.Clear();
                DuplicatorRolls.TryRoll(lunar, 0, buffer, out bool moon);
                laughed |= moon;
                onlyLunar &= buffer.All(p => TierName(p) == "Lunar");
            }
            Check("Lunar: only copies into Lunar, no moon message", onlyLunar && !laughed);

            // A Void item copies into corruptible items of the tier it lands on.
            ItemDef needle = DLC1Content.Items.BleedOnHitVoid;
            if (needle && Run.instance.IsItemAvailable(needle.itemIndex))
            {
                var corruptible = new HashSet<ItemIndex>(ItemCatalog.GetItemPairsForRelationship(DLC1Content.ItemRelationshipTypes.ContagiousItem).Select(p => p.itemDef1.itemIndex));
                bool ok = true;
                for (int i = 0; i < 300; i++)
                {
                    buffer.Clear();
                    DuplicatorRolls.TryRoll(PickupCatalog.FindPickupIndex(needle.itemIndex), 0, buffer, out _);
                    foreach (PickupIndex p in buffer)
                    {
                        string tier = TierName(p);
                        ItemIndex item = PickupCatalog.GetPickupDef(p).itemIndex;
                        if ((tier == "Tier1" || tier == "Tier2" || tier == "Tier3" || tier == "Boss") && !corruptible.Contains(item)) ok = false;
                    }
                }
                Check("Void item: normal-tier copies are all corruptible items", ok);
            }

            if (Quality.Loaded)
            {
                int total = 0, legendary = 0;
                for (int i = 0; i < 1500; i++)
                {
                    buffer.Clear();
                    DuplicatorRolls.TryRoll(syringe, 4, buffer, out _);
                    foreach (PickupIndex p in buffer)
                    {
                        total++;
                        if (Quality.PickupTier(p) == 4) legendary++;
                    }
                }
                float share = (float)legendary / total;
                Note($"Legendary duplicator: {share:P1} of {total} copies came out Legendary (pickups without variants stay normal)");
                Check("Quality: Legendary duplicator gives Legendary copies about 60% of the time", share > 0.5f && share < 0.66f, $"{share:P1}");

                PickupIndex epicSyringe = Quality.PickupOfTier(syringe, 3);
                int exact = 0;
                for (int i = 0; i < 1500; i++)
                {
                    buffer.Clear();
                    DuplicatorRolls.TryRoll(epicSyringe, 0, buffer, out _);
                    if (buffer[0] == epicSyringe) exact++;
                }
                Check("Quality: copying an Epic syringe can give an exact Epic copy", exact > 0, $"{exact} of 1500");
            }
            yield break;
        }

        private static string TierName(PickupIndex index)
        {
            PickupDef def = PickupCatalog.GetPickupDef(index);
            if (def == null) return "none";
            if (def.equipmentIndex != EquipmentIndex.None) return "Equipment";
            ItemDef item = ItemCatalog.GetItemDef(def.itemIndex);
            return item ? item.tier.ToString() : "none";
        }

        // ---------------------------------------------------------------- LookingGlass

        private IEnumerator TestLookingGlass()
        {
            LookingGlassChecks(Body.master);
            yield break;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void LookingGlassChecks(CharacterMaster master)
        {
            Check("LookingGlass: stats registered", LookingGlass.ItemStatsNameSpace.ItemDefinitions.allItemDefinitions.ContainsKey((int)ItemContent.AtomicClock.itemIndex)
                && LookingGlass.ItemStatsNameSpace.ItemDefinitions.allEquipmentDefinitions.ContainsKey((int)DuplicatorContent.Duplicator.equipmentIndex));
            string clock = LgItemDescription(ItemContent.AtomicClock, 2, master, false);
            Note("LookingGlass Atomic Clock x2: " + clock.Replace("\n", " | "));
            Check("LookingGlass: Atomic Clock x2 shows 87.5%", clock.Contains("Charge Speed After Boss") && clock.Contains("87.5%"));
            string blindfold = LgItemDescription(ItemContent.TitansBlindfold, 2, master, false);
            Note("LookingGlass Titan's Blindfold x2: " + blindfold.Replace("\n", " | "));
            Check("LookingGlass: Titan's Blindfold x2 shows 37.5m radius, 75m vision", blindfold.Contains("37.5m") && blindfold.Contains("75m"));
            string duplicator = LgEquipmentExtras(master, DuplicatorContent.Duplicator.equipmentIndex);
            Note("LookingGlass Abnormal Duplicator: " + duplicator.Replace("\n", " | "));
            Check("LookingGlass: Duplicator shows the same item chance", duplicator.Contains("Same Item Chance") && duplicator.Contains("20%"));

            if (Quality.Loaded)
            {
                ItemDef legendaryClock = ItemCatalog.GetItemDef(Quality.ItemVariant(ItemContent.AtomicClock, 4));
                string text = LgItemDescription(legendaryClock, 1, master, false);
                Note("LookingGlass Legendary Atomic Clock x1: " + text.Replace("\n", " | "));
                Check("LookingGlass: Legendary Atomic Clock shows 200%", text.Contains("200%"));
                EquipmentIndex epic = Quality.EquipmentVariant(DuplicatorContent.Duplicator, 3);
                string dup = LgEquipmentExtras(master, epic);
                Note("LookingGlass Epic Duplicator: " + dup.Replace("\n", " | "));
                Check("LookingGlass: Epic Duplicator shows 40% / 40%", dup.Contains("Quality Copy Chance") && dup.Contains("40%"));
            }
        }

        // ItemStats is internal to LookingGlass.
        private static Type LgItemStats => typeof(LookingGlass.ItemStatsNameSpace.ItemDefinitions).Assembly.GetType("LookingGlass.ItemStatsNameSpace.ItemStats");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string LgItemDescription(ItemDef item, int count, CharacterMaster master, bool withOneMore)
        {
            MethodInfo method = LgItemStats.GetMethod("GetItemDescription", AnyStatic);
            object[] args = method.GetParameters().Length == 5 ? new object[] { item, count, master, withOneMore, false } : new object[] { item, count, master, withOneMore };
            return (string)method.Invoke(null, args);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string LgEquipmentExtras(CharacterMaster master, EquipmentIndex equipment)
        {
            return (string)LgItemStats.GetMethod("GetEquipmentExtras", AnyStatic).Invoke(null, new object[] { master, equipment });
        }

        // ---------------------------------------------------------------- Atomic Clock

        private IEnumerator TestAtomicClock()
        {
            ItemDef clock = ItemContent.AtomicClock;
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            Check("stage has a teleporter", teleporter);
            if (!teleporter) yield break;
            HoldoutZoneController zone = teleporter.holdoutZoneController;

            TeleportHelper.TeleportBody(Body, teleporter.transform.position + Vector3.up * 2f + Vector3.forward * 3f, false);
            yield return new WaitForSecondsRealtime(1f);
            teleporter.OnInteractionBegin(Body.GetComponent<Interactor>());
            yield return WaitFor(() => teleporter.isCharging && zone.isAnyoneCharging && zone.currentChargeRateServer > 0f, 30, "teleporter charging");

            float baseRate = zone.currentChargeRateServer;
            if (baseRate <= 0f)
            {
                Check("teleporter charges", false, $"rate={baseRate}");
                yield break;
            }
            SetCount(clock.itemIndex, 1);
            yield return Settle;
            Check("before the boss dies: no speed-up", Near(zone.currentChargeRateServer, baseRate), $"rate={zone.currentChargeRateServer:0.#####} base={baseRate:0.#####}");

            BossGroup boss = teleporter.bossGroup;
            yield return WaitFor(() => boss.combatSquad && boss.combatSquad.memberCount > 0, 30, "teleporter boss");
            yield return Shot("03_teleporter_boss");
            foreach (CharacterMaster member in boss.combatSquad ? boss.combatSquad.readOnlyMembersList.ToList() : new List<CharacterMaster>())
            {
                CharacterBody bossBody = member ? member.GetBody() : null;
                if (bossBody) bossBody.healthComponent.Suicide();
            }
            SetCount(clock.itemIndex, 0);
            yield return WaitFor(() => !boss.combatSquad || boss.combatSquad.memberCount == 0, 20, "boss dead");
            yield return new WaitForSecondsRealtime(1f);
            baseRate = zone.currentChargeRateServer;
            Note($"base charge rate after the boss: {baseRate:0.#####}/s");
            if (baseRate <= 0f)
            {
                Check("teleporter still charging after the boss", false, $"rate={baseRate}");
                yield break;
            }

            yield return ClockRate(clock.itemIndex, 1, baseRate, 1.5f, "1 clock: ×1.5");
            yield return ClockRate(clock.itemIndex, 2, baseRate, 1.875f, "2 clocks: ×1.875");
            SetCount(clock.itemIndex, 0);

            if (Quality.Loaded)
            {
                yield return ClockRate(Quality.ItemVariant(clock, 3), 1, baseRate, 2.5f, "Quality: 1 Epic clock: ×2.5");
                SetCount(clock.itemIndex, 1);
                yield return ClockRate(Quality.ItemVariant(clock, 3), 1, baseRate, 2.5f * 1.25f, "Quality: Epic + normal clock: ×3.125");
                ClearVariants(clock);
            }
            yield return Shot("04_teleporter_after_boss");
        }

        private IEnumerator ClockRate(ItemIndex item, int count, float baseRate, float expected, string what)
        {
            SetCount(item, count);
            yield return new WaitForSecondsRealtime(0.5f);
            float ratio = zone(TeleporterInteraction.instance).currentChargeRateServer / baseRate;
            Check(what, Near(ratio, expected), $"ratio={ratio:0.###}");
            SetCount(item, 0);
        }

        private static HoldoutZoneController zone(TeleporterInteraction t) => t.holdoutZoneController;

        private IEnumerator InventoryScreenshot()
        {
            SetCount(ItemContent.AtomicClock.itemIndex, 2);
            SetCount(ItemContent.TitansBlindfold.itemIndex, 1);
            if (Quality.Loaded)
            {
                SetCount(Quality.ItemVariant(ItemContent.AtomicClock, 2), 1);
                SetCount(Quality.ItemVariant(ItemContent.TitansBlindfold, 4), 1);
                Equip(Quality.EquipmentVariant(DuplicatorContent.Duplicator, 3));
            }
            else
            {
                Equip(DuplicatorContent.Duplicator.equipmentIndex);
            }
            Vector3 origin = Body.footPosition + Body.transform.forward * 6f + Vector3.up;
            PickupDropletController.CreatePickupDroplet(new UniquePickup(PickupCatalog.FindPickupIndex(ItemContent.AtomicClock.itemIndex)), origin, Vector3.up * 8f + Body.transform.right * 3f, false);
            PickupDropletController.CreatePickupDroplet(new UniquePickup(PickupCatalog.FindPickupIndex(ItemContent.TitansBlindfold.itemIndex)), origin, Vector3.up * 8f, false);
            PickupDropletController.CreatePickupDroplet(new UniquePickup(PickupCatalog.FindPickupIndex(DuplicatorContent.Duplicator.equipmentIndex)), origin, Vector3.up * 8f - Body.transform.right * 3f, false);
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("05_inventory_and_pickups");
        }

        private IEnumerator Finish()
        {
            if (finished) yield break;
            finished = true;
            Note($"DONE passed={passed} failed={failed}");
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit();
        }
    }
}
