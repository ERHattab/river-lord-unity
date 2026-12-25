using System;
using UnityEngine;
using RiverLord.Economy;

namespace RiverLord.Buildings
{
    [CreateAssetMenu(fileName = "BuildingData", menuName = "River Lord/Building Data")]
    public sealed class BuildingDataSO : ScriptableObject
    {
        public const int MaxLevel = 100;

        [Header("Identity")]
        public string buildingId;
        public string displayNameTr;
        [TextArea(2, 4)] public string descriptionTr;
        public Sprite icon;

        [Header("Economy & Production (Lv.1 Baseline)")]
        public ResourceType producedResource = ResourceType.Gold;
        public float baseProductionPerMin = 12f;
        public float productionGrowthPerLevel = 1.12f;
        public long baseGoldCost = 40;
        public long baseWoodCost = 20;
        public long baseStoneCost = 10;
        public float costGrowthFactor = 1.18f;

        [Header("Workers & Territory")]
        public int maxWorkerSlots = 4;
        public int requiredTerritoryStage = 0;

        [Header("Visual Tier Prefabs (0: Base, 1: Lv.10, 2: Lv.25, 3: Lv.50, 4: Lv.80/100)")]
        public GameObject[] tierPrefabs = new GameObject[5];

        public ResourceBundle GetUpgradeCost(int targetLevel)
        {
            double mult = Math.Pow(costGrowthFactor, Math.Max(0, targetLevel - 1));
            return new ResourceBundle(
                gold: (long)Math.Round(baseGoldCost * mult),
                wood: (long)Math.Round(baseWoodCost * mult),
                stone: targetLevel >= 3 ? (long)Math.Round(baseStoneCost * mult) : 0
            );
        }

        public float GetProductionPerMin(int level, int workers)
        {
            if (level <= 0) return 0f;
            float levelProd = baseProductionPerMin * Mathf.Pow(productionGrowthPerLevel, level - 1);
            float workerBonus = 1f + Mathf.Clamp(workers, 0, maxWorkerSlots) * 0.25f;
            return levelProd * workerBonus;
        }

        public static int GetVisualTierForLevel(int level)
        {
            if (level >= 80) return 4;
            if (level >= 50) return 3;
            if (level >= 25) return 2;
            if (level >= 10) return 1;
            return 0;
        }

        public static bool IsMilestoneLevel(int level) => level > 0 && level % 10 == 0;

        public ResourceBundle GetMilestoneReward(int level)
        {
            int tier = Math.Max(1, level / 10);
            return new ResourceBundle(
                gold: 150L * tier,
                diamonds: 15L * tier,
                forgeStones: 5L * tier,
                heroShards: 2L * tier
            );
        }
    }
}
