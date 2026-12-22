using System.Reflection;
using RoR2;
using UnityEngine;

namespace RandomBullshitGo
{
    // Lowers the holder's vision and outlines nearby enemies through walls. The outline is drawn only on the camera
    // that follows the holder, so only they see it. With Quality, the best stack sets the radius and the vision cap,
    // and every further stack adds half of its own tier's radius.
    internal static class TitansBlindfold
    {
        // Per quality tier (normal, Uncommon .. Legendary).
        internal static readonly float[] BaseRadius = { 25f, 30f, 37.5f, 45f, 60f };
        internal static readonly float[] VisionCap = { 150f, 175f, 200f, 250f, 300f };
        internal const float HexVision = 100f;
        private const float BlindedVision = 15f;

        private static readonly Color OutlineColor = new Color(1f, 0.85f, 0.1f, 1f);
        private static readonly MethodInfo VisionSetter = typeof(CharacterBody).GetProperty("visionDistance")?.GetSetMethod(true);

        private static readonly int[] Counts = new int[Quality.TierCount];

        internal static float Radius(int[] counts)
        {
            int best = Quality.HighestTier(counts);
            if (best < 0)
            {
                return 0f;
            }
            float radius = BaseRadius[best];
            for (int t = 0; t < counts.Length; t++)
            {
                int extra = t == best ? counts[t] - 1 : counts[t];
                radius += BaseRadius[t] * 0.5f * extra;
            }
            return radius;
        }

        // Same formula as the game's Hex of Blindness, with the blindfold's own cap when the hex isn't there:
        // vision = cap / 2^(hex stacks + blindfold stacks − 1), and the cap is 100 m with any hex.
        internal static float Vision(int[] counts, int hexes, float baseVision = float.PositiveInfinity)
        {
            int best = Quality.HighestTier(counts);
            if (best < 0)
            {
                return baseVision;
            }
            float cap = hexes > 0 ? HexVision : VisionCap[best];
            int halvings = Mathf.Min(hexes + Quality.Total(counts) - 1, 60);
            return Mathf.Min(baseVision, cap) / Mathf.Pow(2f, halvings);
        }

        internal static int HexCount(Inventory inventory)
        {
            return inventory && DLC4Content.Items.Blindness ? inventory.GetItemCountEffective(DLC4Content.Items.Blindness) : 0;
        }

        internal static void RecalculateStats(On.RoR2.CharacterBody.orig_RecalculateStats orig, CharacterBody self)
        {
            orig(self);
            Inventory inventory = self.inventory;
            if (!inventory || VisionSetter == null || inventory.GetItemCountEffective(ItemContent.TitansBlindfold) <= 0)
            {
                return;
            }
            Quality.ItemCounts(inventory, ItemContent.TitansBlindfold, Counts);
            float vision = Vision(Counts, HexCount(inventory), self.baseVisionDistance);
            if (self.HasBuff(DLC1Content.Buffs.Blinded))
            {
                vision = Mathf.Min(vision, BlindedVision);
            }
            vision += self.bestFitRadius * 0.75f;
            VisionSetter.Invoke(self, new object[] { vision });
        }

        internal static void OnPreRenderOutlineHighlight(OutlineHighlight outline)
        {
            CameraRigController rig = outline && outline.sceneCamera ? outline.sceneCamera.cameraRigController : null;
            CharacterBody viewer = rig ? rig.targetBody : null;
            Inventory inventory = viewer ? viewer.inventory : null;
            if (!inventory || inventory.GetItemCountEffective(ItemContent.TitansBlindfold) <= 0)
            {
                return;
            }

            Quality.ItemCounts(inventory, ItemContent.TitansBlindfold, Counts);
            float radius = Radius(Counts);
            float radiusSqr = radius * radius;
            Vector3 center = viewer.corePosition;
            TeamIndex viewerTeam = viewer.teamComponent ? viewer.teamComponent.teamIndex : TeamIndex.Player;

            for (TeamIndex team = 0; team < TeamIndex.Count; team++)
            {
                if (!TeamManager.IsTeamEnemy(viewerTeam, team))
                {
                    continue;
                }
                foreach (TeamComponent member in TeamComponent.GetTeamMembers(team))
                {
                    CharacterBody body = member ? member.body : null;
                    if (!body || body == viewer || !body.healthComponent || !body.healthComponent.alive
                        || (body.corePosition - center).sqrMagnitude > radiusSqr)
                    {
                        continue;
                    }
                    AddOutline(outline, body);
                }
            }
        }

        private static void AddOutline(OutlineHighlight outline, CharacterBody body)
        {
            Transform model = body.modelLocator ? body.modelLocator.modelTransform : null;
            CharacterModel characterModel = model ? model.GetComponent<CharacterModel>() : null;
            if (!characterModel || characterModel.baseRendererInfos == null)
            {
                return;
            }
            foreach (CharacterModel.RendererInfo info in characterModel.baseRendererInfos)
            {
                if (info.renderer && !info.ignoreOverlays)
                {
                    outline.AddHighlight(info.renderer, OutlineColor);
                }
            }
        }
    }
}
