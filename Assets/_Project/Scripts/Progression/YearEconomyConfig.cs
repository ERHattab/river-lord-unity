using System;
using UnityEngine;
using RiverLord.Economy;

namespace RiverLord.Progression
{
    /// <summary>
    /// Data-driven 365-day / 5h-per-day economy curve. Early timers stay in the 3–15s
    /// band so minute 1 never stalls; late HQ tiers stretch to 24h and 48h.
    /// </summary>
    [CreateAssetMenu(fileName = "YearEconomyConfig", menuName = "River Lord/Year Economy Config")]
    public sealed class YearEconomyConfig : ScriptableObject
    {
        public const int DesignDays = 365;
        public const float DesignHoursPerDay = 5f;
        public const int HeadquartersMaxLevel = 30;

        [Header("Timer curve (seconds)")]
        public double earlyMinSeconds = 3.0;
        public double earlyMaxSeconds = 15.0;
        public double midHourSeconds = 3600.0;
        public double lateDaySeconds = 86400.0;
        public double lateTwoDaySeconds = 172800.0;

        [Header("Daily sinks for a 5h session")]
        public int earlyDailyUpgrades = 18;
        public int midDailyUpgrades = 8;
        public int lateDailyUpgrades = 3;

        public static YearEconomyConfig RuntimeFallback { get; private set; }

        public static YearEconomyConfig LoadOrFallback()
        {
            var loaded = Resources.Load<YearEconomyConfig>("RiverLord/YearEconomyConfig");
            if (loaded != null) return loaded;
            if (RuntimeFallback == null)
            {
                RuntimeFallback = CreateInstance<YearEconomyConfig>();
                RuntimeFallback.name = "YearEconomyConfig_Runtime";
            }
            return RuntimeFallback;
        }

        public double BuildingUpgradeSeconds(int targetLevel, float speedMultiplier = 1f)
        {
            return Scale(BuildingUpgradeSecondsUnscaled(targetLevel), speedMultiplier);
        }

        public double ResearchSeconds(int targetLevel, int maxLevel, float speedMultiplier = 1f)
        {
            float t = Mathf.Clamp01((targetLevel - 1f) / Mathf.Max(1f, maxLevel - 1f));
            double seconds = LerpCurve(8.0, 12.0, 240.0, 7200.0, 86400.0, 129600.0, t);
            return Scale(seconds, speedMultiplier);
        }

        public double HeroTrainingSeconds(int heroLevel, float speedMultiplier = 1f)
        {
            return Scale(BuildingUpgradeSecondsUnscaled(Mathf.Max(1, heroLevel)) * 0.65, speedMultiplier);
        }

        public double HospitalSeconds(int woundSeverity, float speedMultiplier = 1f)
        {
            double seconds = woundSeverity <= 1 ? 8.0 : woundSeverity <= 3 ? 25.0 : 90.0 + woundSeverity * 40.0;
            if (woundSeverity >= 8) seconds = 3600.0 + (woundSeverity - 8) * 1800.0;
            if (woundSeverity >= 16) seconds = 86400.0;
            return Scale(seconds, speedMultiplier);
        }

        public double ExpeditionSeconds(int stageNumber, float speedMultiplier = 1f)
        {
            double seconds = stageNumber <= 3 ? 6.0 : stageNumber <= 10 ? 18.0 : 45.0 + stageNumber * 8.0;
            if (stageNumber >= 30) seconds = 1800.0 + (stageNumber - 30) * 90.0;
            if (stageNumber >= 60) seconds = 14400.0 + (stageNumber - 60) * 600.0;
            if (stageNumber >= 90) seconds = Math.Min(lateDaySeconds, 43200.0 + (stageNumber - 90) * 400.0);
            return Scale(seconds, speedMultiplier);
        }

        public int RecommendedLordshipDayForHq(int hqLevel)
        {
            if (hqLevel <= 5) return 1;
            if (hqLevel <= 10) return 7;
            if (hqLevel <= 15) return 30;
            if (hqLevel <= 20) return 90;
            if (hqLevel <= 25) return 180;
            return 365;
        }

        public ResourceBundle DailyDecreeReward(int lordshipDay)
        {
            int day = Math.Max(1, lordshipDay);
            return new ResourceBundle(
                gold: 180 + day * 12,
                wood: 80 + day * 5,
                stone: 50 + day * 4,
                food: 90 + day * 6,
                diamonds: day % 7 == 0 ? 40 : 8,
                forgeStones: day % 5 == 0 ? 6 : 1,
                heroShards: day % 10 == 0 ? 4 : 0
            );
        }

        private double BuildingUpgradeSecondsUnscaled(int targetLevel)
        {
            int lv = Math.Max(1, targetLevel);
            if (lv <= 1) return 3.0;
            if (lv == 2) return 6.0;
            if (lv == 3) return 9.0;
            if (lv == 4) return 12.0;
            if (lv == 5) return 15.0;
            if (lv <= 10) return 30.0 + (lv - 6) * 35.0;
            if (lv <= 16) return 240.0 + (lv - 11) * 180.0;
            if (lv <= 22) return 1800.0 + (lv - 17) * 900.0;
            if (lv <= 26) return 10800.0 + (lv - 23) * 3600.0;
            if (lv <= 29) return 43200.0 + (lv - 27) * 14400.0;
            if (lv == 30) return lateDaySeconds;
            double t = Mathf.Clamp01((lv - 30) / 20f);
            return lateDaySeconds + t * lateDaySeconds;
        }

        private static double LerpCurve(double a, double b, double c, double d, double e, double f, float t)
        {
            if (t < 0.2f) return Mathf.Lerp((float)a, (float)b, t / 0.2f);
            if (t < 0.4f) return Mathf.Lerp((float)b, (float)c, (t - 0.2f) / 0.2f);
            if (t < 0.6f) return Mathf.Lerp((float)c, (float)d, (t - 0.4f) / 0.2f);
            if (t < 0.8f) return Mathf.Lerp((float)d, (float)e, (t - 0.6f) / 0.2f);
            return Mathf.Lerp((float)e, (float)f, (t - 0.8f) / 0.2f);
        }

        private static double Scale(double seconds, float speedMultiplier)
        {
            float safe = Mathf.Max(0.25f, speedMultiplier);
            return Math.Max(3.0, Math.Round(seconds / safe));
        }
    }
}
