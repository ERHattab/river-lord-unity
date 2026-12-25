using System;
using UnityEngine;
using RiverLord.Economy;

namespace RiverLord.Research
{
    public enum ResearchBranch
    {
        Economy = 0,
        Combat = 1,
        BuildAndScience = 2
    }

    public enum TechModifierType
    {
        ProductionPct,
        BuildSpeedPct,
        ResearchSpeedPct,
        HeroAttackPct,
        HeroHpPct,
        MarchLootPct
    }

    [CreateAssetMenu(fileName = "TechNode", menuName = "River Lord/Tech Node")]
    public sealed class TechNodeSO : ScriptableObject
    {
        public string techId;
        public string displayNameTr;
        [TextArea(2, 3)] public string descriptionTr;
        public ResearchBranch branch;
        public TechModifierType modifierType;

        [Range(10, 20)] public int maxLevel = 15;
        public float bonusPerLevel = 0.05f; // +5% per level
        public long baseGoldCost = 120;
        public long baseWoodCost = 60;
        public long baseStoneCost = 40;
        public float costGrowth = 1.28f;

        public string prerequisiteTechId;
        public int prerequisiteMinLevel = 3;

        public ResourceBundle GetCost(int targetLevel)
        {
            double mult = Math.Pow(costGrowth, Math.Max(0, targetLevel - 1));
            return new ResourceBundle(
                gold: (long)Math.Round(baseGoldCost * mult),
                wood: (long)Math.Round(baseWoodCost * mult),
                stone: (long)Math.Round(baseStoneCost * mult)
            );
        }

        /// <summary>
        /// Scales cleanly from 60 seconds at Lv.1 up to 48 hours at Lv.20.
        /// </summary>
        public double GetDurationSeconds(int targetLevel, float researchSpeedMult = 1f)
        {
            double t = Mathf.Clamp01((targetLevel - 1f) / Mathf.Max(1f, maxLevel - 1f));
            // Exponential curve from 60s -> 172,800s (48h)
            double seconds = 60.0 * Math.Pow(2880.0, t);
            return Math.Max(15.0, Math.Round(seconds / Mathf.Max(0.25f, researchSpeedMult)));
        }
    }
}
