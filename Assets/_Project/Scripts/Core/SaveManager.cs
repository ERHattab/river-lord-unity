using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using RiverLord.Economy;

namespace RiverLord.Core
{
    public interface ICloudSaveProvider
    {
        bool IsAuthenticated { get; }
        Task<bool> UploadSaveAsync(string playerId, string jsonPayload);
        Task<string> DownloadSaveAsync(string playerId);
    }

    /// <summary>
    /// Default no-op local cloud provider. Swap with FirebaseCloudSaveProvider or PlayFabCloudSaveProvider
    /// once Firebase/PlayFab SDK is linked.
    /// </summary>
    public sealed class NullCloudSaveProvider : ICloudSaveProvider
    {
        public bool IsAuthenticated => false;
        public Task<bool> UploadSaveAsync(string playerId, string jsonPayload) => Task.FromResult(false);
        public Task<string> DownloadSaveAsync(string playerId) => Task.FromResult<string>(null);
    }

    [Serializable]
    public struct OfflineEarningsReport
    {
        public double ElapsedSeconds;
        public double CappedSeconds;
        public long GoldEarned;
        public long WoodEarned;
        public long StoneEarned;
        public long FoodEarned;

        public bool HasAnyReward => GoldEarned > 0 || WoodEarned > 0 || StoneEarned > 0 || FoodEarned > 0;
    }

    [Serializable]
    public sealed class BuildingSaveEntry
    {
        public string Id;
        public int Level = 1;
        public int AssignedWorkers = 1;
    }

    [Serializable]
    public sealed class TechSaveEntry
    {
        public string Id;
        public int Level;
    }

    [Serializable]
    public sealed class HeroSaveEntry
    {
        public string Id;
        public bool Unlocked;
        public int Level = 1;
        public int Stars = 1;
        public int Shards;
        public int WeaponEnhance;
        public int ArmorEnhance;
        public int RelicEnhance;
        public int GlovesEnhance;
        public int BootsEnhance;
        public int Skill0 = 1;
        public int Skill1;
        public int Skill2;
        public int Skill3;
    }

    [Serializable]
    public sealed class MailSaveEntry
    {
        public string Id;
        public string TitleTr;
        public string BodyTr;
        public string Kind;
        public bool Read;
        public bool Claimed;
        public long Gold;
        public long Wood;
        public long Stone;
        public long Food;
        public long Diamonds;
        public long HeroShards;
        public int SummonTickets;
        public int HeroXp;
        public int Energy;
        public int SpeedupMin5;
        public long CreatedUtcTicks;
    }

    [Serializable]
    public sealed class BagItemSaveEntry
    {
        public string Id;
        public int Count;
    }

    [Serializable]
    public sealed class BuildingPlotSaveEntry
    {
        public string Id;
        public float X;
        public float Z;
        public bool Placed;
    }

    [Serializable]
    public sealed class SpeedUpSaveEntry
    {
        public SpeedUpKind Kind;
        public int Count;
    }

    [Serializable]
    public sealed class WorldMarchSaveEntry
    {
        public string MarchId;
        public string NodeId;
        public string HeroIdsCsv;
        public int SquadPower;
        public long DepartUtcTicks;
        public long ArriveUtcTicks;
        public long BattleEndUtcTicks;
        public bool Resolved;
    }

    [Serializable]
    public sealed class RiverLordSaveData
    {
        public int SchemaVersion = 4;
        public string PlayerId = "local-lord";
        public long LastSavedUtcTicks;
        public long FirstSessionUtcTicks;
        public string LastDailyResetDate = "";
        public string LastDecreeClaimDate = "";
        public int StoryEra = 1;
        public int GuidedQuestIndex;

        // Economy
        public long Gold = 350;
        public long Wood = 180;
        public long Stone = 120;
        public long Food = 200;
        public long Fish = 50;
        public bool FishInitialized;
        public double FishFraction;
        public int WorkerLevel = 1;
        public int[] FurnitureLevels;
        public long Diamonds = 250;
        public long ForgeStones = 25;
        public long HeroShards = 25;

        // Progression
        public bool SecondBuilderUnlocked;
        public long BuilderLeaseUntilUtcTicks;
        public long MonthlyCardUntilUtcTicks;
        public string MonthlyCardLastClaimDate = "";
        public List<string> PurchasedProductIds = new List<string>();
        public List<string> FirstDoubleConsumedSkus = new List<string>();
        public int TerritoryStage;
        public int HighestExpeditionStage;
        public int DailyReplayRewardsUsed;
        public int NehirYoluPoints;
        public bool NehirYoluPremiumUnlocked;
        public List<int> ClaimedFreePassTiers = new List<int>();
        public List<int> ClaimedPremiumPassTiers = new List<int>();
        public List<string> CompletedCutsceneIds = new List<string>();
        public List<string> CompletedDailyQuestIds = new List<string>();

        // Collections
        public List<BuildingSaveEntry> Buildings = new List<BuildingSaveEntry>();
        public List<TechSaveEntry> Research = new List<TechSaveEntry>();
        public List<HeroSaveEntry> Heroes = new List<HeroSaveEntry>();
        public List<SpeedUpSaveEntry> SpeedUps = new List<SpeedUpSaveEntry>();
        public List<ActiveTimer> ActiveTimers = new List<ActiveTimer>();

        // Village HUD / live-ops
        public int Energy = 120;
        public int MaxEnergy = 120;
        public long LastEnergyRegenUtcTicks;
        public int VipLevel = 1;
        public int VipXp;
        public string VipDailyChestDate = "";
        public long HeroXp = 3300;
        public int SummonTickets = 3;
        public int EnergyPotions = 2;
        public int ResourceChests = 2;
        public bool AvatarFrameUnlocked;
        public bool StoreOpenedOnce;
        public List<MailSaveEntry> Mail = new List<MailSaveEntry>();
        public List<BagItemSaveEntry> BagItems = new List<BagItemSaveEntry>();
        public List<string> ClaimedGuidedQuestIds = new List<string>();
        public List<string> ClaimedAchievementIds = new List<string>();
        public List<int> ClaimedPowerMilestones = new List<int>();
        public long PowerEventEndUtcTicks;
        public string FirstPurchaseUtcDate = "";
        public List<int> ClaimedFirstPurchaseDays = new List<int>();
        public string ValuableBundleChosenSku = "";
        public List<int> ClaimedValuableBundleDays = new List<int>();
        public int NewcomerPathDay = 1;
        public int NewcomerPathPoints;
        public List<string> ClaimedNewcomerTasks = new List<string>();
        public List<int> ClaimedNewcomerMilestones = new List<int>();
        public string LastNewcomerLoginDate = "";
        public int NewcomerLoginDays;
        public bool RaidBannerActive;
        public long RaidBannerEndUtcTicks;
        public string RaidBannerHeroId = "lina";
        public List<string> UnlockedRuntimeHeroIds = new List<string>();
        public List<BuildingPlotSaveEntry> BuildingPlots = new List<BuildingPlotSaveEntry>();
        public int LordLevel = 1;
        public int LordExp;
        public int VillagePopulation = 8;
        public bool ThirdBuilderUnlocked;
        public bool FourthBuilderUnlocked;

        // Retention, settings, world map
        public string LordDisplayName = "Lord";
        public long LastPauseUtcTicks;
        public bool CatchUpPending;
        public double CatchUpElapsedSeconds;
        public double CatchUpCappedSeconds;
        public long CatchUpFood;
        public long CatchUpWood;
        public long CatchUpStone;
        public long CatchUpGold;
        public List<string> CatchUpNotes = new List<string>();
        public string LastDailyLoginDate = "";
        public string LastDailyLoginClaimDate = "";
        public int DailyLoginStreak = 1;
        public int DailyLoginTotalDays;
        public List<int> ClaimedLoginMilestones = new List<int>();
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public bool HapticsEnabled = true;
        public int GraphicsQuality = 1;
        public string ActiveDecreeId = "";
        public long DecreeEndUtcTicks;
        public long DecreeCooldownUntilUtcTicks;
        public List<WorldMarchSaveEntry> WorldMarches = new List<WorldMarchSaveEntry>();
        public List<string> ClearedWorldNodeIds = new List<string>();
    }

    public sealed class SaveManager : MonoBehaviour
    {
        public const double MaxOfflineHours = 8.0;
        private const string SaveFileName = "river_lord_save_v1.json";

        public static SaveManager Instance { get; private set; }

        public RiverLordSaveData Data { get; private set; } = new RiverLordSaveData();
        public ICloudSaveProvider CloudProvider { get; set; } = new NullCloudSaveProvider();

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private float _autoSaveTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadLocal();
        }

        private void Update()
        {
            _autoSaveTimer += Time.unscaledDeltaTime;
            if (_autoSaveTimer >= 30f)
            {
                _autoSaveTimer = 0f;
                SaveLocal();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                Data.LastPauseUtcTicks = UtcClock.UtcTicks;
                SaveLocal();
            }
            else
            {
                RiverLord.Retention.OfflineCatchUpManager.Instance?.SnapshotTimersBeforeProcess();
                GameManager.Instance?.Timers?.ProcessCompletedTimersNow();
                RiverLord.WorldMap.WorldMapManager.Instance?.ProcessCompletedMarches(offline: true);
                RiverLord.Retention.OfflineCatchUpManager.Instance?.PrepareOnReturn();
                RiverLord.UI.RetentionScreens.Instance?.TryAutoPrompt();
            }
        }

        private void OnApplicationQuit()
        {
            Data.LastPauseUtcTicks = UtcClock.UtcTicks;
            SaveLocal();
        }

        public void LoadLocal()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        var loaded = JsonUtility.FromJson<RiverLordSaveData>(json);
                        if (loaded != null)
                        {
                            Data = loaded;
                            EnsureListsInitialized();
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to load save, initializing fresh profile: {ex.Message}");
            }

            Data = CreateStarterSave();
        }

        public void SaveLocal()
        {
            try
            {
                EnsureListsInitialized();
                Data.LastSavedUtcTicks = UtcClock.UtcTicks;
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(SavePath, json);

                if (CloudProvider != null && CloudProvider.IsAuthenticated)
                {
                    _ = CloudProvider.UploadSaveAsync(Data.PlayerId, json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save locally: {ex.Message}");
            }
        }

        public OfflineEarningsReport CalculateAndApplyOfflineEarnings(
            float goldPerMin,
            float woodPerMin,
            float stonePerMin,
            float foodPerMin)
        {
            var report = new OfflineEarningsReport();
            if (Data.LastSavedUtcTicks <= 0)
            {
                Data.LastSavedUtcTicks = UtcClock.UtcTicks;
                return report;
            }

            double elapsedSec = UtcClock.SecondsSince(Data.LastSavedUtcTicks);
            if (elapsedSec < 60.0) return report;

            double maxSec = MaxOfflineHours * 3600.0;
            double cappedSec = Math.Min(elapsedSec, maxSec);
            double minutes = cappedSec / 60.0;

            report.ElapsedSeconds = elapsedSec;
            report.CappedSeconds = cappedSec;
            report.GoldEarned = (long)Math.Floor(goldPerMin * minutes);
            report.WoodEarned = (long)Math.Floor(woodPerMin * minutes);
            report.StoneEarned = (long)Math.Floor(stonePerMin * minutes);
            report.FoodEarned = (long)Math.Floor(foodPerMin * minutes);

            if (report.HasAnyReward)
            {
                Data.Gold += report.GoldEarned;
                Data.Wood += report.WoodEarned;
                Data.Stone += report.StoneEarned;
                Data.Food += report.FoodEarned;
                GameEvents.RaiseOfflineEarningsGranted(report);
            }

            Data.LastSavedUtcTicks = UtcClock.UtcTicks;
            return report;
        }

        public void ResetSaveForTesting()
        {
            Data = CreateStarterSave();
            SaveLocal();
        }

        private void EnsureListsInitialized()
        {
            Data.Buildings ??= new List<BuildingSaveEntry>();
            Data.Research ??= new List<TechSaveEntry>();
            Data.Heroes ??= new List<HeroSaveEntry>();
            Data.SpeedUps ??= new List<SpeedUpSaveEntry>();
            Data.ActiveTimers ??= new List<ActiveTimer>();
            Data.ClaimedFreePassTiers ??= new List<int>();
            Data.ClaimedPremiumPassTiers ??= new List<int>();
            Data.CompletedCutsceneIds ??= new List<string>();
            Data.CompletedDailyQuestIds ??= new List<string>();
            Data.PurchasedProductIds ??= new List<string>();
            Data.FirstDoubleConsumedSkus ??= new List<string>();
            Data.Mail ??= new List<MailSaveEntry>();
            Data.BagItems ??= new List<BagItemSaveEntry>();
            Data.ClaimedGuidedQuestIds ??= new List<string>();
            Data.ClaimedAchievementIds ??= new List<string>();
            Data.ClaimedPowerMilestones ??= new List<int>();
            Data.ClaimedFirstPurchaseDays ??= new List<int>();
            Data.ClaimedValuableBundleDays ??= new List<int>();
            Data.ClaimedNewcomerTasks ??= new List<string>();
            Data.ClaimedNewcomerMilestones ??= new List<int>();
            Data.UnlockedRuntimeHeroIds ??= new List<string>();
            Data.BuildingPlots ??= new List<BuildingPlotSaveEntry>();
            Data.CatchUpNotes ??= new List<string>();
            Data.ClaimedLoginMilestones ??= new List<int>();
            Data.WorldMarches ??= new List<WorldMarchSaveEntry>();
            Data.ClearedWorldNodeIds ??= new List<string>();
            RemoveRetiredHospitalData(Data);
            RiverLord.Buildings.BuildingManager.MigrateLegacyBuildingIds(Data);
            if (string.IsNullOrWhiteSpace(Data.LordDisplayName)) Data.LordDisplayName = "Lord";
            if (Data.LordDisplayName == "Nehir Beyi") Data.LordDisplayName = "Lord";
            if (Data.DailyLoginStreak <= 0) Data.DailyLoginStreak = 1;
            if (Data.GraphicsQuality < 0 || Data.GraphicsQuality > 2) Data.GraphicsQuality = 1;
            if (Data.MaxEnergy <= 0) Data.MaxEnergy = 120;
            if (Data.Energy <= 0 && Data.SchemaVersion < 3) Data.Energy = Data.MaxEnergy;
            if (Data.VipLevel <= 0) Data.VipLevel = 1;
            if (Data.LordLevel <= 0) Data.LordLevel = 1;
            if (Data.VillagePopulation <= 0) Data.VillagePopulation = 8;
            if (Data.HeroXp <= 0 && Data.SchemaVersion < 3) Data.HeroXp = 3300;
            if (Data.FirstSessionUtcTicks <= 0) Data.FirstSessionUtcTicks = UtcClock.UtcTicks;
            if (Data.LastEnergyRegenUtcTicks <= 0) Data.LastEnergyRegenUtcTicks = UtcClock.UtcTicks;
            if (Data.PowerEventEndUtcTicks <= 0)
            {
                Data.PowerEventEndUtcTicks = UtcClock.Now.AddDays(7).UtcTicks;
            }
            if (Data.SchemaVersion < 4)
            {
                Data.MusicEnabled = true;
                Data.SfxEnabled = true;
                Data.HapticsEnabled = true;
                Data.GraphicsQuality = 1;
                if (string.IsNullOrWhiteSpace(Data.LordDisplayName)) Data.LordDisplayName = "Lord";
                if (Data.DailyLoginStreak <= 0) Data.DailyLoginStreak = 1;
                Data.SchemaVersion = 4;
            }
        }

        /// <summary>Drops save data of the removed patient-healing loop (hospital queue timers).</summary>
        public static void RemoveRetiredHospitalData(RiverLordSaveData data)
        {
            if (data?.ActiveTimers == null) return;
            for (int i = data.ActiveTimers.Count - 1; i >= 0; i--)
            {
                var t = data.ActiveTimers[i];
                if (t == null || (int)t.QueueType == 4) data.ActiveTimers.RemoveAt(i);
            }
        }

        private static RiverLordSaveData CreateStarterSave()
        {
            return new RiverLordSaveData
            {
                LastSavedUtcTicks = UtcClock.UtcTicks,
                FirstSessionUtcTicks = UtcClock.UtcTicks,
                LastDailyResetDate = UtcClock.TodayKey,
                Energy = 120,
                MaxEnergy = 120,
                LastEnergyRegenUtcTicks = UtcClock.UtcTicks,
                VipLevel = 1,
                HeroXp = 3300,
                SummonTickets = 3,
                EnergyPotions = 2,
                ResourceChests = 2,
                PowerEventEndUtcTicks = UtcClock.Now.AddDays(7).UtcTicks,
                NewcomerPathDay = 1,
                LordDisplayName = "Lord",
                MusicEnabled = true,
                SfxEnabled = true,
                HapticsEnabled = true,
                GraphicsQuality = 1,
                DailyLoginStreak = 1,
                SpeedUps = new List<SpeedUpSaveEntry>
                {
                    new SpeedUpSaveEntry { Kind = SpeedUpKind.Min1, Count = 6 },
                    new SpeedUpSaveEntry { Kind = SpeedUpKind.Min5, Count = 4 },
                    new SpeedUpSaveEntry { Kind = SpeedUpKind.Min15, Count = 2 },
                    new SpeedUpSaveEntry { Kind = SpeedUpKind.Hour1, Count = 1 },
                }
            };
        }
    }
}
