using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RandomBullshitGo
{
    internal sealed class RewardTier
    {
        internal int From;
        internal float Common, Uncommon, Legendary, Boss;
        internal int Shown, Pick;
    }

    internal static class RewardTierTable
    {
        internal const string DefaultText =
            "1:50/40/10/0/5/3; 4:40/45/10/5/5/3; 8:25/55/12/8/5/4; 12:0/65/20/15/7/5; "
            + "16:0/55/25/20/7/5; 20:0/45/30/25/7/6; 24:0/30/35/35/7/6";

        private static string parsedText;
        private static List<RewardTier> parsedTiers;

        // The tier for this value, or null below the first tier (vanilla rewards).
        internal static RewardTier Find(int value)
        {
            return Current().LastOrDefault(tier => value >= tier.From);
        }

        private static List<RewardTier> Current()
        {
            string text = RandomBullshitGoPlugin.RewardTiers.Value;
            if (text != parsedText)
            {
                parsedText = text;
                if (!TryParse(text, out parsedTiers))
                {
                    RandomBullshitGoPlugin.Log.LogError($"RewardTiers could not be read, using the default table: {text}");
                    TryParse(DefaultText, out parsedTiers);
                }
            }
            return parsedTiers;
        }

        internal static bool TryParse(string text, out List<RewardTier> tiers)
        {
            tiers = new List<RewardTier>();
            try
            {
                foreach (string entry in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] sides = entry.Split(':');
                    string[] values = sides[1].Split('/');
                    if (sides.Length != 2 || values.Length != 6)
                    {
                        return false;
                    }

                    var tier = new RewardTier
                    {
                        From = int.Parse(sides[0], CultureInfo.InvariantCulture),
                        Common = float.Parse(values[0], CultureInfo.InvariantCulture),
                        Uncommon = float.Parse(values[1], CultureInfo.InvariantCulture),
                        Legendary = float.Parse(values[2], CultureInfo.InvariantCulture),
                        Boss = float.Parse(values[3], CultureInfo.InvariantCulture),
                        Shown = int.Parse(values[4], CultureInfo.InvariantCulture),
                        Pick = int.Parse(values[5], CultureInfo.InvariantCulture)
                    };
                    if (tier.From < 1 || tier.Shown < 1 || tier.Pick < 1 || tier.Pick > tier.Shown
                        || tier.Common < 0f || tier.Uncommon < 0f || tier.Legendary < 0f || tier.Boss < 0f
                        || tier.Common + tier.Uncommon + tier.Legendary + tier.Boss <= 0f)
                    {
                        return false;
                    }
                    tiers.Add(tier);
                }
            }
            catch (Exception e) when (e is FormatException || e is OverflowException || e is IndexOutOfRangeException)
            {
                return false;
            }

            tiers.Sort((a, b) => a.From.CompareTo(b.From));
            return tiers.Count > 0;
        }
    }
}
