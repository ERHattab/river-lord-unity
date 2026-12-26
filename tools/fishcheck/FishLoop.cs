using System;
using UnityEngine;
using RiverLord.Buildings;
using RiverLord.Core;

namespace RiverLord.Economy
{
    [Serializable]
    public sealed class FishSpeciesDef
    {
        public string id;
        public string name;
        public string unlock;
    }

    [Serializable]
    public sealed class FisheryUpgradeDef
    {
        public int fromLevel;
        public long gold;
        public long wood;
        public double seconds;
    }

    /// <summary>Data for the fish loop, loaded from Resources/RiverLord/fish_loop.json (balance_sim.py / balance_levels.csv).</summary>
    [Serializable]
    public sealed class FishLoopData
    {
        public string source;
        public string producerBuildingId = "driftnet_fishery";
        public int producerUnlockInnLevel = 2;
        public double producerBasePerHour = 70.0;
        public double baseFishIncomePerHourAtInn1 = 42.0;
        public double baseFishIncomeExponent = 1.24;
        public double buildingLevelExponent = 1.18;
        public double buildingLevelDivisor = 320.0;
        public double workerLevelBonusPerLevel = 0.04;
        public int workerLevelCap = 30;
        public double[] slotMultipliers = { 0.0, 1.0, 1.7, 2.15, 2.45, 2.70, 2.90 };
        public int[] slotThresholds = { 1, 15, 40, 80, 160, 320 };
        public double storageBase = 1500.0;
        public double storagePerStorehouseLevel = 0.35;
        public double storageInnExponent = 1.28;
        public double storageSimFactor = 2.5;
        public long startingFish = 50;
        public int manualCatchNormalFillets = 4;
        public int manualCatchGoldscaleFillets = 8;
        public int manualCatchGoldscaleGold = 50;
        public int[] innUpgradeFishCost;
        public FisheryUpgradeDef[] fisheryUpgrade;
        public int[] furnitureFishCost;
        public int marketUpgradeFishBase = 10;
        public double provisionFishFactor = 5.0;
        public double provisionExponent = 1.1;
        public FishSpeciesDef[] species;
    }

    /// <summary>
    /// Fish loop (GDD section 5 "Balıkçılık döngüsü" and section 6 resources), data-driven from the balance files.
    /// Sources: base fish income 42 * inn^1.24 per hour, Driftnet Fishery production, rod / cast-net catches.
    /// Sinks: inn upgrades (balance_levels.csv "balik"), furniture, Riverside Market upgrades, inn provisions.
    /// </summary>
    public static class FishLoop
    {
        public const string ResourcePath = "RiverLord/fish_loop";
        private static FishLoopData _data;

        public static FishLoopData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            var ta = Resources.Load<TextAsset>(ResourcePath);
            _data = ta != null ? JsonUtility.FromJson<FishLoopData>(ta.text) : null;
            if (_data == null) _data = new FishLoopData();
            if (_data.innUpgradeFishCost == null || _data.innUpgradeFishCost.Length == 0)
                _data.innUpgradeFishCost = FallbackInnFish();
        }

        public static void OverrideDataForTests(FishLoopData data) => _data = data;

        private static int[] FallbackInnFish()
        {
            // balance_levels.csv formula, used only if the JSON is missing.
            var early = new[] { 18, 30, 34, 85 };
            var arr = new int[999];
            for (int L = 1; L <= 999; L++)
                arr[L - 1] = L <= 4 ? early[L - 1] : (int)Math.Round(18 * Math.Pow(L, 1.32) * (1.0 + L / 300.0), MidpointRounding.ToEven);
            return arr;
        }

        public static void EnsureSave(RiverLordSaveData save)
        {
            if (save == null) return;
            if (!save.FishInitialized)
            {
                save.Fish = Data.startingFish;
                save.FishInitialized = true;
            }
            if (save.WorkerLevel <= 0) save.WorkerLevel = 1;
        }

        public static int InnLevel(RiverLordSaveData save)
        {
            if (save?.Buildings == null) return 1;
            for (int i = 0; i < save.Buildings.Count; i++)
            {
                var e = save.Buildings[i];
                if (e != null && BuildingIds.Canonical(e.Id) == BuildingIds.RiverholdInn) return Math.Max(1, e.Level);
            }
            return 1;
        }

        public static int StorehouseLevel(RiverLordSaveData save)
        {
            if (save?.Buildings == null) return 0;
            for (int i = 0; i < save.Buildings.Count; i++)
            {
                var e = save.Buildings[i];
                if (e != null && (e.Id == BuildingIds.Storehouse || e.Id == "warehouse")) return Math.Max(0, e.Level);
            }
            return 0;
        }

        private static BuildingSaveEntry Find(RiverLordSaveData save, string id)
        {
            if (save?.Buildings == null) return null;
            for (int i = 0; i < save.Buildings.Count; i++)
            {
                var e = save.Buildings[i];
                if (e != null && BuildingIds.Canonical(e.Id) == id) return e;
            }
            return null;
        }

        public static int FisheryLevel(RiverLordSaveData save) => Math.Max(0, Find(save, BuildingIds.DriftnetFishery)?.Level ?? 0);
        public static int FisheryWorkers(RiverLordSaveData save) => Math.Max(0, Find(save, BuildingIds.DriftnetFishery)?.AssignedWorkers ?? 0);

        /// <summary>Worker places by building level (balance_sim.b_slots).</summary>
        public static int SlotsForBuildingLevel(int bl)
        {
            var t = Data.slotThresholds;
            if (bl <= 0) return 0;
            int slots = 1;
            for (int i = 1; i < t.Length; i++) if (bl >= t[i]) slots = i + 1;
            return Math.Min(slots, Data.slotMultipliers.Length - 1);
        }

        public static double BuildingLevelMultiplier(int bl)
        {
            int l = Math.Max(1, bl);
            return Math.Pow(l, Data.buildingLevelExponent) * (1.0 + l / Data.buildingLevelDivisor);
        }

        public static double WorkerMultiplier(int workerLevel)
        {
            int wl = Math.Max(1, Math.Min(Data.workerLevelCap, workerLevel));
            return 1.0 + Data.workerLevelBonusPerLevel * (wl - 1);
        }

        /// <summary>Base fish income per hour, present from the start (rod fishing on the shore).</summary>
        public static double BaseFishPerHour(int innLevel)
        {
            return Data.baseFishIncomePerHourAtInn1 * Math.Pow(Math.Max(1, innLevel), Data.baseFishIncomeExponent);
        }

        /// <summary>Driftnet Fishery output per hour.</summary>
        public static double FisheryPerHour(int fisheryLevel, int assignedWorkers, int workerLevel, int innLevel)
        {
            if (fisheryLevel <= 0 || innLevel < Data.producerUnlockInnLevel) return 0.0;
            int s = Math.Min(SlotsForBuildingLevel(fisheryLevel), Math.Max(0, assignedWorkers));
            s = Math.Min(s, Data.slotMultipliers.Length - 1);
            return Data.producerBasePerHour * BuildingLevelMultiplier(fisheryLevel) * Data.slotMultipliers[s] * WorkerMultiplier(workerLevel);
        }

        public static double TotalFishPerHour(RiverLordSaveData save)
        {
            int inn = InnLevel(save);
            return BaseFishPerHour(inn) + FisheryPerHour(FisheryLevel(save), FisheryWorkers(save), save?.WorkerLevel ?? 1, inn);
        }

        public static long StorageCap(int innLevel, int storehouseLevel)
        {
            int inn = Math.Max(1, innLevel);
            double cap = Data.storageBase * (1.0 + Data.storagePerStorehouseLevel * Math.Max(0, storehouseLevel - 1))
                         * (1.0 + Math.Pow(inn, Data.storageInnExponent)) * Data.storageSimFactor;
            return (long)Math.Floor(cap);
        }

        /// <summary>Fish cost of upgrading the inn from innLevel to innLevel + 1 (balance_levels.csv "balik").</summary>
        public static long InnUpgradeFishCost(int innLevel)
        {
            var arr = Data.innUpgradeFishCost;
            int idx = Math.Max(1, Math.Min(arr.Length, innLevel)) - 1;
            return arr[idx];
        }

        public static long FurnitureFishCost(int furnitureLevel)
        {
            var arr = Data.furnitureFishCost;
            if (arr == null || arr.Length == 0)
            {
                double sc = Math.Pow(furnitureLevel + 1, 1.18) * (1.0 + furnitureLevel / 350.0);
                return (long)Math.Round(8 * sc, MidpointRounding.ToEven);
            }
            return arr[Math.Max(0, Math.Min(arr.Length - 1, furnitureLevel))];
        }

        public static long MarketUpgradeFishCost(int marketLevel)
        {
            double sc = Math.Pow(Math.Max(1, marketLevel), 1.18) * (1.0 + marketLevel / 350.0);
            return (long)Math.Round(Data.marketUpgradeFishBase * sc, MidpointRounding.ToEven);
        }

        public static long ProvisionFishCost(int innLevel)
        {
            return (long)Math.Round(Data.provisionFishFactor * Math.Pow(Math.Max(1, innLevel), Data.provisionExponent), MidpointRounding.ToEven);
        }

        public static int CatchFillets(bool goldscale) => goldscale ? Data.manualCatchGoldscaleFillets : Data.manualCatchNormalFillets;

        /// <summary>Fish part of a building upgrade cost. Inn upgrades use balance_levels.csv; fishery and market use sim building costs.</summary>
        public static long UpgradeFishCost(string buildingId, int currentLevel, int innLevel)
        {
            string id = BuildingIds.Canonical(buildingId);
            if (id == BuildingIds.RiverholdInn) return InnUpgradeFishCost(Math.Max(1, currentLevel));
            if (id == BuildingIds.RiversideMarket) return MarketUpgradeFishCost(currentLevel + 1);
            return 0;
        }

        /// <summary>balance_sim.offline_eff_hours: full for 8 h, half for the next 8 h, nothing after 16 h.</summary>
        public static double OfflineEffectiveSeconds(double elapsedSeconds)
        {
            double h = Math.Max(0.0, elapsedSeconds) / 3600.0;
            const double full = 8.0, half = 8.0;
            if (h <= full) return h * 3600.0;
            double extra = Math.Min(h - full, half);
            return (full + 0.5 * extra) * 3600.0;
        }

        /// <summary>Rod / cast-net catch: normal fish 4 fillets, rare Goldscale 8 fillets + 50 gold. Returns fillets added.</summary>
        public static long Catch(RiverLordSaveData save, bool goldscale)
        {
            if (save == null) return 0;
            EnsureSave(save);
            int fillets = CatchFillets(goldscale);
            long before = save.Fish;
            var res = GameManager.Instance?.Resources;
            if (res != null)
            {
                res.Add(ResourceType.Fish, fillets);
                if (goldscale) res.Add(ResourceType.Gold, Data.manualCatchGoldscaleGold);
            }
            else
            {
                long cap = StorageCap(InnLevel(save), StorehouseLevel(save));
                save.Fish = before >= cap ? before : Math.Min(cap, before + fillets);
                if (goldscale) save.Gold += Data.manualCatchGoldscaleGold;
            }
            return save.Fish - before;
        }

        /// <summary>Inn kitchen / provisions sink. Spends up to the provision cost; returns fish spent.</summary>
        public static long ConsumeForKitchen(RiverLordSaveData save, long amount)
        {
            if (save == null || amount <= 0) return 0;
            long spent = Math.Min(save.Fish, amount);
            save.Fish -= spent;
            return spent;
        }

        /// <summary>Adds passive fish for elapsed seconds, honouring the storage cap. Returns fish actually added.</summary>
        public static long Produce(RiverLordSaveData save, double seconds)
        {
            if (save == null || seconds <= 0) return 0;
            EnsureSave(save);
            double gain = TotalFishPerHour(save) * seconds / 3600.0;
            save.FishFraction += gain;
            long whole = (long)Math.Floor(save.FishFraction);
            if (whole <= 0) return 0;
            save.FishFraction -= whole;
            long cap = StorageCap(InnLevel(save), StorehouseLevel(save));
            long before = save.Fish;
            if (before >= cap) return 0;
            save.Fish = Math.Min(cap, before + whole);
            return save.Fish - before;
        }
    }

    /// <summary>Runtime ticker for passive fish production (online).</summary>
    public sealed class FishLoopDirector : MonoBehaviour
    {
        private float _acc;

        private void Update()
        {
            var save = SaveManager.Instance?.Data;
            if (save == null) return;
            _acc += Time.deltaTime;
            if (_acc < 1f) return;
            float dt = _acc;
            _acc = 0f;
            long added = FishLoop.Produce(save, dt);
            if (added > 0 && GameManager.Instance?.Resources != null)
                GameEvents.RaiseResourceChanged(ResourceType.Fish, save.Fish - added, save.Fish);
        }
    }
}
