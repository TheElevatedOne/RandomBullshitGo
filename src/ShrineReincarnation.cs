using System.Linq;
using EntityStates.CursedBook.RitualCircle;
using EntityStates.ShrineHalcyonite;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace RandomBullshitGo
{
    // Every Reincarnation ritual ends in Kill.OnEnter, which calls KillAllMarked. Returning false from it
    // kills nobody and starts no stage transition; the page is already spent and the visuals still play.
    internal static class ShrineReincarnation
    {
        // Same value the crystal reaches when it is filled with gold (-2.2 + 4.1 + 3.5 + 4 from ModifyVisuals, rounded up).
        private const float FullGoldMaterialModifier = 10f;

        internal static bool Kill_KillAllMarked(On.EntityStates.CursedBook.RitualCircle.Kill.orig_KillAllMarked orig, Kill self)
        {
            if (!NetworkServer.active)
            {
                return orig(self);
            }

            Vector3 position = self.outer.transform.position;

            // A real sacrifice zone keeps its vanilla behaviour: that ritual is how players travel.
            if (CursedBookSacrificeZone.FindSacrificeZone(position, out _))
            {
                return orig(self);
            }

            HalcyoniteShrineInteractable shrine = FindChargingShrine(position);
            if (!shrine)
            {
                return orig(self);
            }

            FinishShrine(shrine);
            return false;
        }

        private static HalcyoniteShrineInteractable FindChargingShrine(Vector3 position)
        {
            return Object.FindObjectsOfType<HalcyoniteShrineInteractable>()
                .Where(shrine => IsCharging(shrine) && Vector3.Distance(shrine.transform.position, position) <= shrine.radius)
                .OrderBy(shrine => Vector3.Distance(shrine.transform.position, position))
                .FirstOrDefault();
        }

        // The states where gold drains. Before them the shrine is dormant or still rising out of the ground, after
        // them the Halcyonite is already out. The gold check catches a second ritual firing on the same frame,
        // before the state machine has switched to max quality.
        private static bool IsCharging(HalcyoniteShrineInteractable shrine)
        {
            var state = shrine.stateMachine ? shrine.stateMachine.state : null;
            return (state is ShrineHalcyoniteNoQuality || state is ShrineHalcyoniteLowQuality || state is ShrineHalcyoniteMidQuality)
                && shrine.goldDrained < shrine.maxGoldCost;
        }

        private static void FinishShrine(HalcyoniteShrineInteractable shrine)
        {
            KillActivationWave(shrine);

            // Count first: the Halcyonite spawned by the charged shrine reads the new value.
            ReincarnationState.AddFinishedShrine();

            shrine.goldDrained = shrine.maxGoldCost;
            shrine.NetworkgoldMaterialModifier = FullGoldMaterialModifier;
            shrine.stateMachine.SetNextState(new ShrineHalcyoniteMaxQuality());
        }

        private static void KillActivationWave(HalcyoniteShrineInteractable shrine)
        {
            CombatDirector director = shrine.activationDirector;
            if (!director)
            {
                return;
            }

            director.monsterCredit = 0f;
            director.enabled = false;

            if (!director.combatSquad)
            {
                return;
            }

            // Copied because each death removes the member from the squad.
            foreach (CharacterMaster master in director.combatSquad.readOnlyMembersList.ToArray())
            {
                CharacterBody body = master ? master.GetBody() : null;
                if (body && body.healthComponent)
                {
                    body.healthComponent.Suicide();
                }
            }
        }
    }
}
