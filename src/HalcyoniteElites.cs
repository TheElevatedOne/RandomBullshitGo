using System.Collections.Generic;
using RoR2;
using UnityEngine.Networking;

namespace RandomBullshitGo
{
    internal static class HalcyoniteElites
    {
        private static Xoroshiro128Plus rng;

        internal static void ResetRng(Run run)
        {
            rng = new Xoroshiro128Plus(run.seed);
        }

        // Elite effects come from buffs, so one body can hold several at once. A body has only one equipment slot,
        // so the extra elites show no colour overlay; their effects and particles still apply.
        internal static void OnBodyStart(CharacterBody body)
        {
            int count = ReincarnationState.HalcyonShrineFinishedReincarnation;
            if (!NetworkServer.active || count <= 0 || body.bodyIndex != BodyCatalog.FindBodyIndex("HalcyoniteBody"))
            {
                return;
            }

            List<BuffDef> pool = BuildPool(body);
            rng ??= new Xoroshiro128Plus(Run.instance.seed);

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int index = rng.RangeInt(0, pool.Count);
                body.AddBuff(pool[index]);
                RandomBullshitGoPlugin.Log.LogInfo($"Halcyonite elite effect {i + 1}/{count}: {pool[index].name}");
                pool.RemoveAt(index);
            }
        }

        // Several elite defs share a buff (a tier's Honor variants), so the pool holds each buff once.
        private static List<BuffDef> BuildPool(CharacterBody body)
        {
            var pool = new List<BuffDef>();
            foreach (EliteIndex eliteIndex in EliteCatalog.eliteList)
            {
                EliteDef elite = EliteCatalog.GetEliteDef(eliteIndex);
                BuffDef buff = elite && elite.eliteEquipmentDef ? elite.eliteEquipmentDef.passiveBuffDef : null;
                if (buff && elite.IsAvailable() && !body.HasBuff(buff) && !pool.Contains(buff))
                {
                    pool.Add(buff);
                }
            }
            return pool;
        }
    }
}
