using RoR2;

namespace RandomBullshitGo
{
    // Run variables. Only the host's values matter.
    internal static class ReincarnationState
    {
        // Not in the game, so the mod keeps it. ProperSaveCompat carries it across save and load.
        internal static int HalcyonShrineFinishedReincarnation;

        // The game already counts loops, so this reads its value instead of keeping a copy.
        internal static int LoopCounter => Run.instance ? Run.instance.loopClearCount : 0;

        internal static void OnRunStart(Run run)
        {
            HalcyonShrineFinishedReincarnation = 0;
            HalcyoniteElites.ResetRng(run);
        }

        internal static void AddFinishedShrine()
        {
            HalcyonShrineFinishedReincarnation += 1 + LoopCounter;
            RandomBullshitGoPlugin.Log.LogInfo($"HalcyonShrineFinishedReincarnation = {HalcyonShrineFinishedReincarnation} (LoopCounter = {LoopCounter})");
        }
    }
}
