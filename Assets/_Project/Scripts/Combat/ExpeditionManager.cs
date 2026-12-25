using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Combat
{
    [Serializable]
    public struct HeroDamageEntry
    {
        public string HeroId;
        public string HeroName;
        public int DamageDealt;
        public float ShareNormalized;
    }

    [Serializable]
    public sealed class ExpeditionResult
    {
        public int StageNumber;
        public string ValleyNameTr;
        public bool IsEndlessValley;
        public bool IsGiantBossStage;
        public bool Victory;
        public int PlayerPower;
        public int RecommendedPower;
        public ResourceBundle Rewards;
        public List<HeroDamageEntry> DamageChart = new List<HeroDamageEntry>();
    }

    /// <summary>
    /// 70 handcrafted valley stages across 4 river valleys + Endless Valley (71+) infinite scaling
    /// with a Giant Boss every 10 stages, hero damage bar chart data, and daily replay reward cap.
    /// </summary>
    public sealed class ExpeditionManager : MonoBehaviour
    {
        public const int HandcraftedStageCount = 70;
        public const int DailyReplayRewardCap = 5;

        public ExpeditionResult LastResult { get; private set; }

        public int HighestClearedStage => SaveManager.Instance?.Data?.HighestExpeditionStage ?? 0;

        public static bool IsGiantBossStage(int stageNumber) => stageNumber > 0 && stageNumber % 10 == 0;
        public static bool IsEndlessStage(int stageNumber) => stageNumber > HandcraftedStageCount;

        public static string GetValleyNameTr(int stageNumber)
        {
            if (stageNumber <= 15) return "1. Vadi — Kurak Kıyı";
            if (stageNumber <= 35) return "2. Vadi — Taş Baraj Geçidi";
            if (stageNumber <= 55) return "3. Vadi — Gümüş Kanyon";
            if (stageNumber <= HandcraftedStageCount) return "4. Vadi — Kara Baraj Kalesi";
            int endlessTier = ((stageNumber - HandcraftedStageCount - 1) / 10) + 1;
            return $"Sonsuz Vadi — Kademe {endlessTier}";
        }

        public static int GetRecommendedPower(int stageNumber)
        {
            long power = GetRecommendedPowerLong(stageNumber);
            if (power > int.MaxValue) return int.MaxValue;
            if (power < 1) return 1;
            return (int)power;
        }

        public static long GetRecommendedPowerLong(int stageNumber)
        {
            if (stageNumber <= 1) return 35L;
            double basePower = 35.0 * Math.Pow(1.115, stageNumber - 1);
            if (IsGiantBossStage(stageNumber)) basePower *= 1.25;
            if (double.IsNaN(basePower) || double.IsInfinity(basePower) || basePower >= long.MaxValue)
            {
                return long.MaxValue;
            }
            long rounded = (long)Math.Round(basePower);
            return rounded < 1L ? 1L : rounded;
        }

        public void RunExpeditionOrEncounter(int stageNumber)
        {
            if (IsGiantBossStage(stageNumber))
            {
                var director = BossEncounterDirector.Instance ?? UnityEngine.Object.FindFirstObjectByType<BossEncounterDirector>();
                if (director != null)
                {
                    director.StartEncounter(stageNumber);
                    return;
                }
            }

            var result = RunExpeditionSimulation(stageNumber);
            string outcome = result.Victory ? "ZAFER!" : "GÜÇ YETERSİZ — Kahramanları geliştir!";
            GameEvents.RaiseToast($"Aşama {result.StageNumber} ({result.ValleyNameTr}): {outcome}");
        }

        public ExpeditionResult RunExpeditionSimulation(int stageNumber)
        {
            var save = SaveManager.Instance.Data;
            int playerPower = GameManager.Instance.Heroes.GetTotalSquadPower();
            long enemyPowerLong = GetRecommendedPowerLong(stageNumber);
            int enemyPower = GetRecommendedPower(stageNumber);
            bool bossStage = IsGiantBossStage(stageNumber);
            long victoryThreshold = (long)Math.Round(enemyPowerLong * 0.88);
            bool victory = playerPower >= victoryThreshold;

            var result = new ExpeditionResult
            {
                StageNumber = stageNumber,
                ValleyNameTr = GetValleyNameTr(stageNumber),
                IsEndlessValley = IsEndlessStage(stageNumber),
                IsGiantBossStage = bossStage,
                Victory = victory,
                PlayerPower = playerPower,
                RecommendedPower = enemyPower
            };

            // Build per-hero damage chart
            int totalDamage = 0;
            var unlockedEntries = new List<(string id, string name, int dmg)>();
            foreach (var h in save.Heroes)
            {
                if (!h.Unlocked) continue;
                var def = GameManager.Instance.Heroes.GetDefinition(h.Id);
                int p = GameManager.Instance.Heroes.GetHeroPower(h.Id);
                int dmg = Mathf.RoundToInt(p * UnityEngine.Random.Range(3.4f, 4.8f));
                totalDamage += dmg;
                unlockedEntries.Add((h.Id, def != null ? def.displayNameTr : h.Id, dmg));
            }

            foreach (var item in unlockedEntries)
            {
                result.DamageChart.Add(new HeroDamageEntry
                {
                    HeroId = item.id,
                    HeroName = item.name,
                    DamageDealt = item.dmg,
                    ShareNormalized = totalDamage > 0 ? (float)item.dmg / totalDamage : 0f
                });
            }

            if (victory)
            {
                bool firstClear = stageNumber > save.HighestExpeditionStage;
                bool canGrantReplay = firstClear || save.DailyReplayRewardsUsed < DailyReplayRewardCap;

                if (firstClear)
                {
                    save.HighestExpeditionStage = stageNumber;
                }
                else if (canGrantReplay)
                {
                    save.DailyReplayRewardsUsed++;
                }

                if (canGrantReplay)
                {
                    float lootMult = GameManager.Instance.Research != null
                        ? GameManager.Instance.Research.GetLootMultiplier()
                        : 1f;
                    float replayFactor = firstClear ? 1f : 0.45f;
                    float bossBonus = bossStage ? 2.0f : 1.0f;

                    result.Rewards = new ResourceBundle(
                        gold: (long)Math.Round((60 + stageNumber * 28) * lootMult * replayFactor * bossBonus),
                        wood: (long)Math.Round((20 + stageNumber * 9) * lootMult * replayFactor),
                        stone: (long)Math.Round((15 + stageNumber * 7) * lootMult * replayFactor),
                        diamonds: firstClear ? (bossStage ? 35 : 10) : 0,
                        forgeStones: bossStage ? 6 : 2,
                        heroShards: bossStage && firstClear ? 5 : 1
                    );

                    GameManager.Instance.Resources.AddBundle(result.Rewards);
                    GameManager.Instance.Pass?.AddPoints(bossStage ? 35 : 15);
                }

                GameManager.Instance.Audio?.PlaySfx("victory");
            }
            else
            {
                GameManager.Instance.Audio?.PlaySfx("hit");
            }

            LastResult = result;
            GameEvents.RaiseExpeditionFinished(stageNumber, victory);
            GameManager.Instance?.Features?.Recalculate();
            GameManager.Instance?.Quests?.Refresh();
            return result;
        }
    }
}
