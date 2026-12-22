using System;
using System.Runtime.CompilerServices;
using ProperSave;

namespace RandomBullshitGo
{
    // Only touched when ProperSave is installed, so its types are never loaded otherwise.
    internal static class ProperSaveCompat
    {
        internal const string PluginGUID = "com.KingEnderBrine.ProperSave";
        private const string SaveKey = RandomBullshitGoPlugin.PluginGUID + ".HalcyonShrineFinishedReincarnation";

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        internal static void Init()
        {
            SaveFile.OnGatherSaveData += data => data[SaveKey] = ReincarnationState.HalcyonShrineFinishedReincarnation;
            Loading.OnLoadingEnded += save =>
                ReincarnationState.HalcyonShrineFinishedReincarnation = Convert.ToInt32(save.TryGetModdedData<object>(SaveKey));
        }
    }
}
