using UnityEngine;
using RiverLord.Art;
using RiverLord.Heroes;

namespace RiverLord.UI
{
    /// <summary>
    /// Maps hero rarity onto the studio frames. The art pack currently ships SR, SSR, and UR
    /// frames; N/R stay extensible and fall back to a muted iron/parchment plate.
    /// </summary>
    public static class HeroRarityFrames
    {
        public static Sprite LoadFrame(HeroRarity rarity)
        {
            string id = FrameId(rarity);
            if (string.IsNullOrEmpty(id)) return null;
            return AssetOverrideRegistry.LoadFrame(id);
        }

        public static string FrameId(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.UR: return "frame_ur_gold";
                case HeroRarity.SSR: return "frame_ssr_crimson";
                case HeroRarity.SR: return "frame_sr_turquoise";
                case HeroRarity.R: return "frame_sr_turquoise";
                default: return null;
            }
        }

        public static Color FallbackPlate(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.UR: return new Color(0.62f, 0.50f, 0.26f, 0.95f);
                case HeroRarity.SSR: return new Color(0.42f, 0.28f, 0.48f, 0.95f);
                case HeroRarity.SR: return new Color(0.28f, 0.40f, 0.52f, 0.95f);
                case HeroRarity.R: return new Color(0.40f, 0.34f, 0.26f, 0.95f);
                default: return new Color(0.32f, 0.30f, 0.26f, 0.95f);
            }
        }

        public static string LabelTr(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.UR: return "UR";
                case HeroRarity.SSR: return "SSR";
                case HeroRarity.SR: return "SR";
                case HeroRarity.R: return "R";
                default: return "N";
            }
        }
    }
}
