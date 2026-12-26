using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Buildings
{
    public sealed class BuildingVisualAnchor : MonoBehaviour
    {
        public string buildingId;
        public Transform visualRoot;
        public GameObject scaffoldObject;
        public Transform hammerPivot;

        private bool _underConstruction;

        private void Start()
        {
            GameManager.Instance?.Buildings?.RegisterVisualAnchor(this);
        }
        private float _progress;

        public void SetUnderConstruction(bool active, float progress)
        {
            _underConstruction = active;
            _progress = Mathf.Clamp01(progress);
            if (scaffoldObject != null) scaffoldObject.SetActive(active);
        }

        private void Update()
        {
            if (_underConstruction && hammerPivot != null)
            {
                float swing = Mathf.Sin(Time.time * 7f) * 28f;
                hammerPivot.localRotation = Quaternion.Euler(0f, 0f, swing);
            }
        }
    }

    public sealed class BuildingManager : MonoBehaviour
    {
        [SerializeField] private List<BuildingDataSO> buildingCatalog = new List<BuildingDataSO>();

        private RiverLordSaveData _save;
        private readonly Dictionary<string, BuildingDataSO> _catalogMap = new Dictionary<string, BuildingDataSO>();
        private readonly Dictionary<string, BuildingVisualAnchor> _visualAnchors = new Dictionary<string, BuildingVisualAnchor>();

        public IReadOnlyList<BuildingDataSO> Catalog => buildingCatalog;

        private void OnEnable()
        {
            GameEvents.OnTimerUpdated += HandleTimerUpdated;
            GameEvents.OnTimerCompleted += HandleTimerCompleted;
            GameEvents.OnTimerCancelled += HandleTimerCancelled;
        }

        private void OnDisable()
        {
            GameEvents.OnTimerUpdated -= HandleTimerUpdated;
            GameEvents.OnTimerCompleted -= HandleTimerCompleted;
            GameEvents.OnTimerCancelled -= HandleTimerCancelled;
        }

        public void SetCatalog(List<BuildingDataSO> catalog)
        {
            buildingCatalog = catalog ?? new List<BuildingDataSO>();
            RebuildCatalogMap();
        }

        public void AddRuntimeDefinition(BuildingDataSO def)
        {
            if (def == null || string.IsNullOrEmpty(def.buildingId)) return;
            if (buildingCatalog == null) buildingCatalog = new List<BuildingDataSO>();
            for (int i = 0; i < buildingCatalog.Count; i++)
            {
                if (buildingCatalog[i] != null && buildingCatalog[i].buildingId == def.buildingId) return;
            }
            buildingCatalog.Add(def);
            RebuildCatalogMap();
            if (_save != null && GetSaveEntry(def.buildingId) == null)
            {
                _save.Buildings.Add(new BuildingSaveEntry { Id = def.buildingId, Level = 0, AssignedWorkers = 0 });
            }
        }

        public void RegisterVisualAnchor(BuildingVisualAnchor anchor)
        {
            if (anchor == null || string.IsNullOrEmpty(anchor.buildingId)) return;
            anchor.buildingId = BuildingIds.Canonical(anchor.buildingId);
            _visualAnchors[anchor.buildingId] = anchor;
            RefreshBuildingVisual(anchor.buildingId);
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            MigrateLegacyBuildingIds(_save);
            RebuildCatalogMap();

            for (int i = 0; i < buildingCatalog.Count; i++)
            {
                var def = buildingCatalog[i];
                if (def == null) continue;
                if (GetSaveEntry(def.buildingId) == null)
                {
                    _save.Buildings.Add(new BuildingSaveEntry
                    {
                        Id = def.buildingId,
                        Level = BuildingIds.IsHeadquarters(def.buildingId) ? 1 : 0,
                        AssignedWorkers = BuildingIds.IsHeadquarters(def.buildingId) ? 1 : 0
                    });
                }
            }
        }

        /// <summary>Rewrites legacy ids (well, camp, mill, levee, forge) to the GDD ids.</summary>
        public static void MigrateLegacyBuildingIds(RiverLordSaveData save)
        {
            if (save == null) return;
            if (save.Buildings != null)
            {
                // The legacy "well" entry held the main level. The GDD main level is the Riverhold Inn,
                // and the well itself is Clearwell, which starts ruined.
                BuildingSaveEntry legacyWell = null;
                bool hasInn = false;
                for (int i = 0; i < save.Buildings.Count; i++)
                {
                    var e = save.Buildings[i];
                    if (e == null) continue;
                    if (e.Id == BuildingIds.LegacyWell) legacyWell = e;
                    if (e.Id == BuildingIds.RiverholdInn) hasInn = true;
                }
                if (legacyWell != null && !hasInn)
                {
                    save.Buildings.Add(new BuildingSaveEntry
                    {
                        Id = BuildingIds.RiverholdInn,
                        Level = Mathf.Max(1, legacyWell.Level),
                        AssignedWorkers = legacyWell.AssignedWorkers
                    });
                    legacyWell.Level = 0;
                    legacyWell.AssignedWorkers = 0;
                }
                else if (legacyWell == null && !hasInn && save.SchemaVersion < 5)
                {
                    save.Buildings.Add(new BuildingSaveEntry { Id = BuildingIds.RiverholdInn, Level = 1, AssignedWorkers = 1 });
                }

                for (int i = save.Buildings.Count - 1; i >= 0; i--)
                {
                    var e = save.Buildings[i];
                    if (e == null) { save.Buildings.RemoveAt(i); continue; }
                    string c = BuildingIds.Canonical(e.Id);
                    if (c == e.Id) continue;
                    BuildingSaveEntry existing = null;
                    for (int j = 0; j < save.Buildings.Count; j++)
                    {
                        if (j != i && save.Buildings[j] != null && save.Buildings[j].Id == c) { existing = save.Buildings[j]; break; }
                    }
                    if (existing != null)
                    {
                        existing.Level = Mathf.Max(existing.Level, e.Level);
                        existing.AssignedWorkers = Mathf.Max(existing.AssignedWorkers, e.AssignedWorkers);
                        save.Buildings.RemoveAt(i);
                    }
                    else e.Id = c;
                }
            }
            if (save.BuildingPlots != null)
            {
                for (int i = 0; i < save.BuildingPlots.Count; i++)
                {
                    if (save.BuildingPlots[i] != null) save.BuildingPlots[i].Id = BuildingIds.Canonical(save.BuildingPlots[i].Id);
                }
            }
            if (save.ActiveTimers != null)
            {
                for (int i = 0; i < save.ActiveTimers.Count; i++)
                {
                    var t = save.ActiveTimers[i];
                    if (t != null && t.QueueType == TimerQueueType.Builder) t.TargetId = BuildingIds.Canonical(t.TargetId);
                }
            }
        }

        public int GetLevel(string buildingId) => GetSaveEntry(buildingId)?.Level ?? 0;

        public int GetAssignedWorkers(string buildingId) => GetSaveEntry(buildingId)?.AssignedWorkers ?? 0;

        public int GetUnlockedWorkerSlots(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            var def = GetDefinition(buildingId);
            var entry = GetSaveEntry(buildingId);
            if (def == null || entry == null || entry.Level <= 0) return 0;
            return Mathf.Clamp(Mathf.Max(1, 1 + entry.Level / 4), 1, Mathf.Max(4, def.maxWorkerSlots));
        }

        public bool HasOpenWorkerSlot(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            int slots = GetUnlockedWorkerSlots(buildingId);
            return slots > 0 && GetAssignedWorkers(buildingId) < slots;
        }

        public bool CanAffordUpgrade(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            var def = GetDefinition(buildingId);
            var entry = GetSaveEntry(buildingId);
            if (def == null || entry == null || entry.Level >= BuildingDataSO.MaxLevel) return false;
            if (_save != null && _save.TerritoryStage < def.requiredTerritoryStage) return false;
            if (GameManager.Instance?.Timers != null && GameManager.Instance.Timers.GetTimerForTarget(TimerQueueType.Builder, buildingId) != null)
                return false;
            if (GameManager.Instance?.Resources == null) return false;
            var upCost = def.GetUpgradeCost(entry.Level + 1);
            upCost.Fish = FishLoop.UpgradeFishCost(buildingId, entry.Level, FishLoop.InnLevel(_save));
            return GameManager.Instance.Resources.CanAfford(upCost);
        }

        public int CountAffordableBuilds()
        {
            int n = 0;
            if (buildingCatalog == null) return 0;
            for (int i = 0; i < buildingCatalog.Count; i++)
            {
                var def = buildingCatalog[i];
                if (def != null && CanAffordUpgrade(def.buildingId)) n++;
            }
            return n;
        }

        public BuildingDataSO GetDefinition(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            RebuildCatalogMap();
            return _catalogMap.TryGetValue(buildingId, out var def) ? def : null;
        }

        public bool TryStartUpgrade(string buildingId, out string failReason)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            failReason = null;
            var def = GetDefinition(buildingId);
            var entry = GetSaveEntry(buildingId);
            if (def == null || entry == null)
            {
                failReason = "Bina bulunamadı.";
                return false;
            }
            if (entry.Level >= BuildingDataSO.MaxLevel)
            {
                failReason = "Maksimum seviyeye ulaşıldı.";
                return false;
            }
            if (_save.TerritoryStage < def.requiredTerritoryStage)
            {
                failReason = $"Önce {def.requiredTerritoryStage}. vadi bölgesini açmalısın.";
                return false;
            }

            var timers = GameManager.Instance.Timers;
            if (!timers.HasFreeSlot(TimerQueueType.Builder))
            {
                failReason = "Tüm inşaat ustaları meşgul. Hızlandır veya 2. Ustayı aç!";
                return false;
            }

            int targetLevel = entry.Level + 1;
            ResourceBundle cost = def.GetUpgradeCost(targetLevel);
            cost.Fish = FishLoop.UpgradeFishCost(buildingId, entry.Level, RiverLord.Economy.FishLoop.InnLevel(_save));
            if (!GameManager.Instance.Resources.TrySpend(cost))
            {
                failReason = "Yetersiz kaynak.";
                return false;
            }

            float buildSpeedMult = GameManager.Instance.Research != null
                ? GameManager.Instance.Research.GetBuildSpeedMultiplier()
                : 1f;
            if (RiverLord.WorldMap.LordshipDecreeManager.Instance != null)
            {
                buildSpeedMult *= RiverLord.WorldMap.LordshipDecreeManager.Instance.BuildSpeedMultiplier;
            }
            double duration = TimerManager.CalculateUpgradeDurationSeconds(targetLevel, buildSpeedMult);

            var timer = timers.StartTimer(TimerQueueType.Builder, buildingId, targetLevel, duration);
            if (timer == null)
            {
                failReason = "İnşaat sırası başlatılamadı.";
                return false;
            }

            if (_visualAnchors.TryGetValue(buildingId, out var anchor))
            {
                anchor.SetUnderConstruction(true, 0f);
            }

            GameManager.Instance.Audio?.PlaySfx("build");
            GameEvents.RaiseBuildingUpgradeStarted(buildingId, targetLevel);
            return true;
        }

        public bool TryAssignWorker(string buildingId, int delta)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            var def = GetDefinition(buildingId);
            var entry = GetSaveEntry(buildingId);
            if (def == null || entry == null || entry.Level <= 0) return false;

            int unlockedSlots = GetUnlockedWorkerSlots(buildingId);
            int next = Mathf.Clamp(entry.AssignedWorkers + delta, 0, unlockedSlots);
            if (next == entry.AssignedWorkers) return false;
            if (delta > 0 && GetAvailableVillagers() <= 0) return false;

            entry.AssignedWorkers = next;
            return true;
        }

        public static double MaxProductionSeconds(int level)
        {
            double hours = System.Math.Min(SaveManagerMaxOfflineHours(), 0.5 + System.Math.Max(1, level) * 0.15);
            return hours * 3600.0;
        }

        private static double SaveManagerMaxOfflineHours() => RiverLord.Core.SaveManager.MaxOfflineHours;

        public int GetAvailableVillagers()
        {
            int pop = SaveManager.Instance?.Data?.VillagePopulation ?? 8;
            int used = 0;
            if (_save?.Buildings != null)
            {
                for (int i = 0; i < _save.Buildings.Count; i++) used += Mathf.Max(0, _save.Buildings[i].AssignedWorkers);
            }
            return Mathf.Max(0, pop - used);
        }

        public int QuickAssignWorkers(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            int assigned = 0;
            while (HasOpenWorkerSlot(buildingId) && GetAvailableVillagers() > 0)
            {
                if (!TryAssignWorker(buildingId, 1)) break;
                assigned++;
            }
            return assigned;
        }

        public float GetHourlyProduction(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            var def = GetDefinition(buildingId);
            var entry = GetSaveEntry(buildingId);
            if (def == null || entry == null || entry.Level <= 0) return 0f;
            float research = GameManager.Instance?.Research != null ? GameManager.Instance.Research.GetProductionMultiplier() : 1f;
            float decree = RiverLord.WorldMap.LordshipDecreeManager.Instance != null
                ? RiverLord.WorldMap.LordshipDecreeManager.Instance.ProductionMultiplier
                : 1f;
            return def.GetProductionPerMin(entry.Level, entry.AssignedWorkers) * 60f * research * decree;
        }

        public int PreviewUpgradeLordExp(string buildingId)
        {
            int next = GetLevel(buildingId) + 1;
            return 40 + next * 12;
        }

        public int PreviewUpgradePower(string buildingId)
        {
            return 4200 + GetAssignedWorkers(buildingId) * 380;
        }

        public (float gold, float wood, float stone, float food) GetTotalProductionPerMinute(float researchMultiplier)
        {
            float gold = 0f, wood = 0f, stone = 0f, food = 0f;
            if (_save == null) return (0, 0, 0, 0);

            for (int i = 0; i < _save.Buildings.Count; i++)
            {
                var entry = _save.Buildings[i];
                var def = GetDefinition(entry.Id);
                if (def == null || entry.Level <= 0) continue;

                float decree = RiverLord.WorldMap.LordshipDecreeManager.Instance != null
                    ? RiverLord.WorldMap.LordshipDecreeManager.Instance.ProductionMultiplier
                    : 1f;
                if (def.producedResource == ResourceType.Fish) continue; // Driftnet Fishery is driven by FishLoop
                float rate = def.GetProductionPerMin(entry.Level, entry.AssignedWorkers) * researchMultiplier * decree;
                switch (def.producedResource)
                {
                    case ResourceType.Gold: gold += rate; break;
                    case ResourceType.Wood: wood += rate; break;
                    case ResourceType.Stone: stone += rate; break;
                    case ResourceType.Food: food += rate; break;
                }
            }
            return (gold, wood, stone, food);
        }

        private void HandleTimerUpdated(ActiveTimer timer)
        {
            if (timer.QueueType != TimerQueueType.Builder) return;
            if (_visualAnchors.TryGetValue(timer.TargetId, out var anchor))
            {
                anchor.SetUnderConstruction(true, timer.NormalizedProgress);
            }
        }

        private void HandleTimerCompleted(ActiveTimer timer)
        {
            if (timer.QueueType != TimerQueueType.Builder) return;
            var entry = GetSaveEntry(timer.TargetId);
            var def = GetDefinition(timer.TargetId);
            if (entry == null || def == null) return;

            entry.Level = Math.Max(entry.Level + 1, timer.TargetLevel);
            if (entry.Level == 1 && entry.AssignedWorkers == 0) entry.AssignedWorkers = 1;

            int visualTier = BuildingDataSO.GetVisualTierForLevel(entry.Level);
            RefreshBuildingVisual(timer.TargetId);

            RiverLord.Feel.GameFeelManager.Instance?.UpgradeComplete();
            GameEvents.RaiseBuildingUpgraded(timer.TargetId, entry.Level, visualTier);
            int lordExp = 40 + entry.Level * 12;
            int powerGain = 4200 + entry.AssignedWorkers * 380;
            int lordUps = RiverLord.Village.LordVitalsManager.Instance?.AddLordExp(lordExp) ?? 0;
            string lordNote = lordUps > 0 ? "  Lord seviye atladı, enerji doldu!" : "";
            GameEvents.RaiseToast($"+{lordExp} EXP  +{powerGain} Güç{lordNote}");
            RiverLord.UI.VillageHudDirector.Instance?.ShowFloatingReward($"+{lordExp} EXP", $"+{powerGain} Güç");
            GameManager.Instance.Pass?.AddPoints(15);
            GameManager.Instance.Features?.Recalculate();
            GameManager.Instance.Quests?.Refresh();

            if (BuildingDataSO.IsMilestoneLevel(entry.Level))
            {
                var reward = def.GetMilestoneReward(entry.Level);
                GameManager.Instance.Resources.AddBundle(reward);
                GameEvents.RaiseBuildingMilestoneReached(timer.TargetId, entry.Level);
                GameEvents.RaiseToast($"{def.displayNameTr} Sv.{entry.Level} dönüm noktası ödülü alındı!");
            }

            // Auto-expand territory when key village level thresholds are reached
            CheckTerritoryMilestones();
        }

        private void HandleTimerCancelled(string timerId)
        {
            foreach (var kv in _visualAnchors)
            {
                bool active = GameManager.Instance.Timers.GetTimerForTarget(TimerQueueType.Builder, kv.Key) != null;
                kv.Value.SetUnderConstruction(active, 0f);
            }
        }

        private void CheckTerritoryMilestones()
        {
            int totalLevels = 0;
            for (int i = 0; i < _save.Buildings.Count; i++) totalLevels += _save.Buildings[i].Level;

            int targetStage = 0;
            if (totalLevels >= 90) targetStage = 8;
            else if (totalLevels >= 72) targetStage = 7;
            else if (totalLevels >= 56) targetStage = 6;
            else if (totalLevels >= 40) targetStage = 5;
            else if (totalLevels >= 28) targetStage = 4;
            else if (totalLevels >= 18) targetStage = 3;
            else if (totalLevels >= 10) targetStage = 2;
            else if (totalLevels >= 4) targetStage = 1;

            if (targetStage > _save.TerritoryStage)
            {
                GameManager.Instance.Territory?.ExpandToStage(targetStage);
            }
        }

        private void RefreshBuildingVisual(string buildingId)
        {
            if (!_visualAnchors.TryGetValue(buildingId, out var anchor)) return;
            var activeTimer = GameManager.Instance?.Timers?.GetTimerForTarget(TimerQueueType.Builder, buildingId);
            anchor.SetUnderConstruction(activeTimer != null, activeTimer != null ? activeTimer.NormalizedProgress : 0f);
            if (activeTimer != null && anchor.scaffoldObject != null && anchor.scaffoldObject.transform.childCount == 0)
            {
                ProceduralBuildingFactory.BuildScaffold(anchor.scaffoldObject.transform);
            }

            var def = GetDefinition(buildingId);
            int level = GetLevel(buildingId);
            int tier = BuildingDataSO.GetVisualTierForLevel(level);
            if (anchor.visualRoot == null) return;

            if (def != null && def.tierPrefabs != null && tier < def.tierPrefabs.Length && def.tierPrefabs[tier] != null)
            {
                for (int i = anchor.visualRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(anchor.visualRoot.GetChild(i).gameObject);
                }
                Instantiate(def.tierPrefabs[tier], anchor.visualRoot);
                return;
            }

            ProceduralBuildingFactory.Rebuild(anchor.visualRoot, BuildingIds.LegacyVisual(buildingId), Mathf.Max(1, level));
        }

        private BuildingSaveEntry GetSaveEntry(string id)
        {
            if (_save?.Buildings == null) return null;
            id = BuildingIds.Canonical(id);
            for (int i = 0; i < _save.Buildings.Count; i++)
            {
                if (_save.Buildings[i].Id == id) return _save.Buildings[i];
            }
            return null;
        }

        private void RebuildCatalogMap()
        {
            _catalogMap.Clear();
            if (buildingCatalog == null) return;
            for (int i = 0; i < buildingCatalog.Count; i++)
            {
                var def = buildingCatalog[i];
                if (def != null && !string.IsNullOrEmpty(def.buildingId))
                {
                    _catalogMap[def.buildingId] = def;
                }
            }
        }
    }
}
