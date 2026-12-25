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
    }

    [Serializable]
    public sealed class SpeedUpSaveEntry
    {
        public SpeedUpKind Kind;
        public int Count;
    }

    [Serializable]
    public sealed class RiverLordSaveData
    {
        public int SchemaVersion = 2;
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
            if (pauseStatus) SaveLocal();
        }

        private void OnApplicationQuit()
        {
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
            if (Data.FirstSessionUtcTicks <= 0) Data.FirstSessionUtcTicks = UtcClock.UtcTicks;
            if (Data.SchemaVersion < 2) Data.SchemaVersion = 2;
        }

        private static RiverLordSaveData CreateStarterSave()
        {
            return new RiverLordSaveData
            {
                LastSavedUtcTicks = UtcClock.UtcTicks,
                FirstSessionUtcTicks = UtcClock.UtcTicks,
                LastDailyResetDate = UtcClock.TodayKey,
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
