using System;
using UnityEngine;

namespace RiverLord.Heroes
{
    public enum HeroRarity
    {
        R = 0,
        SR = 1,
        SSR = 2,
        UR = 3,
        N = 4
    }

    public enum HeroRole
    {
        Vanguard,
        Healer,
        Ranger,
        Guardian,
        Commander,
        Arcanist
    }

    [CreateAssetMenu(fileName = "HeroData", menuName = "River Lord/Hero Data")]
    public sealed class HeroDataSO : ScriptableObject
    {
        public const int MaxLevel = 120;
        public const int MaxStars = 10; // 1★..10★ Efsanevi Uyanış
        public const int MaxGearEnhance = 20;

        [Header("Identity")]
        public string heroId;
        public string displayNameTr;
        public string titleTr;
        public HeroRarity rarity = HeroRarity.R;
        public HeroRole role = HeroRole.Vanguard;
        public Sprite portrait;
        public Sprite cardArt;
        public Color rarityAuraColor = new Color(0.95f, 0.78f, 0.28f, 1f);

        [Header("Unlock & Stats")]
        public bool unlockedByDefault;
        public int unlockShardCost = 20;
        public int basePower = 24;
        public int powerPerLevel = 6;
        public int powerPerStar = 22;
        public long baseUpgradeGold = 30;

        [Header("Passive Village Bonus")]
        public string villageBonusLabelTr;
        public float baseVillageBonusPct = 0.15f;

        public int CalculatePower(int level, int stars, int weaponEnh, int armorEnh, int relicEnh)
        {
            float rarityMult = rarity switch
            {
                HeroRarity.UR => 1.70f,
                HeroRarity.SSR => 1.45f,
                HeroRarity.SR => 1.20f,
                HeroRarity.R => 1.0f,
                _ => 0.92f
            };

            int raw = basePower
                + (Math.Max(1, level) - 1) * powerPerLevel
                + (Math.Max(1, stars) - 1) * powerPerStar
                + (weaponEnh + armorEnh + relicEnh) * 12;

            // Efsanevi Uyanış bonus at 6★..10★
            float awakeningMult = stars >= 6 ? 1f + (stars - 5) * 0.12f : 1f;
            return Mathf.RoundToInt(raw * rarityMult * awakeningMult);
        }

        public long GetLevelUpGoldCost(int targetLevel)
        {
            return (long)Math.Round(baseUpgradeGold * Math.Pow(1.14, Math.Max(0, targetLevel - 1)));
        }

        public int GetStarUpShardCost(int targetStar)
        {
            return 10 + Math.Max(0, targetStar - 2) * 15;
        }
    }
}
