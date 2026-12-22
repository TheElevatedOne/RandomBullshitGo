using System.IO;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using RiskOfOptions;
using RiskOfOptions.Options;
using UnityEngine;

namespace RandomBullshitGo
{
    // Only touched when RiskOfOptions is installed, so its types are never loaded otherwise.
    internal static class RiskOfOptionsCompat
    {
        internal const string PluginGUID = "com.rune580.riskofoptions";

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        internal static void Init(string pluginDirectory, ConfigEntry<string> rewardTiers)
        {
            const string guid = RandomBullshitGoPlugin.PluginGUID;
            const string name = RandomBullshitGoPlugin.PluginName;

            ModSettingsManager.SetModDescription(
                "A collection of random ideas added to the game for fun. Only the host's settings apply.",
                guid, name);

            var icon = LoadIcon(Path.Combine(pluginDirectory, "icon.png"));
            if (icon)
            {
                ModSettingsManager.SetModIcon(icon, guid, name);
            }

            ModSettingsManager.AddOption(new StringInputFieldOption(rewardTiers), guid, name);
        }

        private static Sprite LoadIcon(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                return null;
            }
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
