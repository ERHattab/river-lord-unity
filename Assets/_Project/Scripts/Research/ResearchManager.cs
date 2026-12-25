using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Research
{
    public sealed class ResearchManager : MonoBehaviour
    {
        [SerializeField] private List<TechNodeSO> techCatalog = new List<TechNodeSO>();

        private RiverLordSaveData _save;
        private readonly Dictionary<string, TechNodeSO> _techMap = new Dictionary<string, TechNodeSO>();

        public IReadOnlyList<TechNodeSO> Catalog => techCatalog;

        private void OnEnable()
        {
            GameEvents.OnTimerCompleted += HandleTimerCompleted;
        }

        private void OnDisable()
        {
            GameEvents.OnTimerCompleted -= HandleTimerCompleted;
        }

        public void SetCatalog(List<TechNodeSO> catalog)
        {
            techCatalog = catalog ?? new List<TechNodeSO>();
            RebuildMap();
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            RebuildMap();
            for (int i = 0; i < techCatalog.Count; i++)
            {
                var def = techCatalog[i];
                if (def != null && GetEntry(def.techId) == null)
                {
                    _save.Research.Add(new TechSaveEntry { Id = def.techId, Level = 0 });
                }
            }
        }

        public int GetLevel(string techId) => GetEntry(techId)?.Level ?? 0;

        public bool TryStartResearch(string techId, out string failReason)
        {
            failReason = null;
            RebuildMap();
            if (!_techMap.TryGetValue(techId, out var def))
            {
                failReason = "Araştırma bulunamadı.";
                return false;
            }

            int current = GetLevel(techId);
            if (current >= def.maxLevel)
            {
                failReason = "Bu teknoloji maksimum seviyede.";
                return false;
            }

            if (!string.IsNullOrEmpty(def.prerequisiteTechId))
            {
                if (GetLevel(def.prerequisiteTechId) < def.prerequisiteMinLevel)
                {
                    failReason = $"Önce ön koşul teknoloji Sv.{def.prerequisiteMinLevel} olmalı.";
                    return false;
                }
            }

            var features = GameManager.Instance.Features;
            if (features != null && !features.IsUnlocked(RiverLord.Progression.FeatureId.Research))
            {
                failReason = features.LockedReasonTr(RiverLord.Progression.FeatureId.Research);
                return false;
            }

            var timers = GameManager.Instance.Timers;
            if (!timers.HasFreeSlot(TimerQueueType.Research))
            {
                failReason = "Araştırma masası şu an dolu.";
                return false;
            }

            int targetLevel = current + 1;
            if (!GameManager.Instance.Resources.TrySpend(def.GetCost(targetLevel)))
            {
                failReason = "Yetersiz kaynak.";
                return false;
            }

            double duration = def.GetDurationSeconds(targetLevel, GetResearchSpeedMultiplier());
            var timer = timers.StartTimer(TimerQueueType.Research, techId, targetLevel, duration);
            if (timer == null)
            {
                failReason = "Araştırma başlatılamadı.";
                return false;
            }

            GameEvents.RaiseResearchStarted(techId, targetLevel);
            return true;
        }

        public float GetModifierSum(TechModifierType type)
        {
            if (_save == null) return 0f;
            RebuildMap();
            float sum = 0f;
            for (int i = 0; i < _save.Research.Count; i++)
            {
                var entry = _save.Research[i];
                if (entry.Level <= 0) continue;
                if (_techMap.TryGetValue(entry.Id, out var def) && def.modifierType == type)
                {
                    sum += def.bonusPerLevel * entry.Level;
                }
            }
            return sum;
        }

        public float GetProductionMultiplier() => 1f + GetModifierSum(TechModifierType.ProductionPct);
        public float GetBuildSpeedMultiplier() => 1f + GetModifierSum(TechModifierType.BuildSpeedPct);
        public float GetResearchSpeedMultiplier() => 1f + GetModifierSum(TechModifierType.ResearchSpeedPct);
        public float GetHeroAttackMultiplier() => 1f + GetModifierSum(TechModifierType.HeroAttackPct);
        public float GetHeroHpMultiplier() => 1f + GetModifierSum(TechModifierType.HeroHpPct);
        public float GetLootMultiplier() => 1f + GetModifierSum(TechModifierType.MarchLootPct);

        private void HandleTimerCompleted(ActiveTimer timer)
        {
            if (timer.QueueType != TimerQueueType.Research) return;
            var entry = GetEntry(timer.TargetId);
            if (entry == null) return;

            entry.Level = Math.Max(entry.Level + 1, timer.TargetLevel);
            GameManager.Instance.Audio?.PlaySfx("levelup");
            GameEvents.RaiseResearchCompleted(timer.TargetId, entry.Level);
            GameManager.Instance.Pass?.AddPoints(20);
        }

        private TechSaveEntry GetEntry(string techId)
        {
            if (_save?.Research == null) return null;
            for (int i = 0; i < _save.Research.Count; i++)
            {
                if (_save.Research[i].Id == techId) return _save.Research[i];
            }
            return null;
        }

        private void RebuildMap()
        {
            _techMap.Clear();
            if (techCatalog == null) return;
            for (int i = 0; i < techCatalog.Count; i++)
            {
                var def = techCatalog[i];
                if (def != null && !string.IsNullOrEmpty(def.techId))
                {
                    _techMap[def.techId] = def;
                }
            }
        }
    }
}
