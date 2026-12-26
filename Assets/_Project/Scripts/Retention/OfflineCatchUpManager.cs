using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Feel;

namespace RiverLord.Retention
{
    [Serializable]
    public sealed class OfflineCatchUpReport
    {
        public double ElapsedSeconds;
        public double CappedSeconds;
        public long Food;
        public long Wood;
        public long Stone;
        public long Gold;
        public List<string> CompletedNotes = new List<string>();

        public bool HasAnyReward =>
            Food > 0 || Wood > 0 || Stone > 0 || Gold > 0 || (CompletedNotes != null && CompletedNotes.Count > 0);

        public bool ShouldPrompt => ElapsedSeconds >= OfflineCatchUpManager.PromptAfterSeconds && HasAnyReward;
    }

    /// <summary>
    /// UTC pause/quit catch-up: building + villager production capped by each building's
    /// max store duration, plus builds / training / expeditions that finished while away.
    /// </summary>
    public sealed class OfflineCatchUpManager : MonoBehaviour
    {
        public const double PromptAfterSeconds = 120.0;

        public static OfflineCatchUpManager Instance { get; private set; }

        public OfflineCatchUpReport Pending { get; private set; }
        public bool HasPendingPrompt => Pending != null && Pending.ShouldPrompt;

        private RiverLordSaveData _save;
        private List<ActiveTimer> _timerSnapshot = new List<ActiveTimer>();

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            RestorePendingFromSave();
        }

        public void SnapshotTimersBeforeProcess()
        {
            _timerSnapshot = new List<ActiveTimer>();
            if (_save?.ActiveTimers == null) return;
            for (int i = 0; i < _save.ActiveTimers.Count; i++)
            {
                var t = _save.ActiveTimers[i];
                if (t == null) continue;
                _timerSnapshot.Add(new ActiveTimer
                {
                    TimerId = t.TimerId,
                    QueueType = t.QueueType,
                    TargetId = t.TargetId,
                    TargetLevel = t.TargetLevel,
                    StartUtcTicks = t.StartUtcTicks,
                    EndUtcTicks = t.EndUtcTicks,
                    TotalDurationSeconds = t.TotalDurationSeconds
                });
            }
        }

        public void StampPause()
        {
            if (_save == null) return;
            _save.LastPauseUtcTicks = UtcClock.UtcTicks;
        }

        public void PrepareOnReturn(bool fromDebug = false)
        {
            if (_save == null) return;
            RestorePendingFromSave();
            if (_save.CatchUpPending && Pending != null && Pending.HasAnyReward && !fromDebug)
            {
                return;
            }

            long stamp = _save.LastPauseUtcTicks > 0 ? _save.LastPauseUtcTicks : _save.LastSavedUtcTicks;
            double elapsed = fromDebug ? Math.Max(PromptAfterSeconds, 600.0) : UtcClock.SecondsSince(stamp);
            var priorNotes = Pending?.CompletedNotes != null ? new List<string>(Pending.CompletedNotes) : new List<string>();
            var report = BuildReport(elapsed);
            // Fish loop keeps producing while away (balance sim: offline hours count, half rate after 8 h).
            RiverLord.Economy.FishLoop.Produce(_save, RiverLord.Economy.FishLoop.OfflineEffectiveSeconds(elapsed));
            CollectCompletedNotes(report);
            for (int i = 0; i < priorNotes.Count; i++)
            {
                if (!report.CompletedNotes.Contains(priorNotes[i])) report.CompletedNotes.Add(priorNotes[i]);
            }

            if (elapsed < PromptAfterSeconds && !fromDebug)
            {
                ApplyResources(report);
                ClearPending();
                Pending = null;
                _save.LastPauseUtcTicks = UtcClock.UtcTicks;
                return;
            }

            if (!report.HasAnyReward)
            {
                ClearPending();
                Pending = null;
                _save.LastPauseUtcTicks = UtcClock.UtcTicks;
                return;
            }

            Pending = report;
            PersistPending(report);
            _save.LastPauseUtcTicks = UtcClock.UtcTicks;
        }

        public void SimulateTenMinutesAway()
        {
            if (_save == null) return;
            _save.LastPauseUtcTicks = UtcClock.Now.AddMinutes(-10).UtcTicks;
            _save.CatchUpPending = false;
            PrepareOnReturn(fromDebug: true);
            GameEvents.RaiseToast("10 dakikalık yokluk hesaplandı.");
        }

        public bool TryCollect(out string reason)
        {
            reason = null;
            RestorePendingFromSave();
            if (Pending == null || !Pending.HasAnyReward)
            {
                reason = "Toplanacak yokluk kazancı yok.";
                return false;
            }

            ApplyResources(Pending);
            GameFeelManager.Instance?.Collect();
            GameEvents.RaiseToast("Yokluk kazançları toplandı.");
            ClearPending();
            Pending = null;
            SaveManager.Instance?.SaveLocal();
            return true;
        }

        public void NoteCompleted(string noteTr)
        {
            if (string.IsNullOrEmpty(noteTr)) return;
            if (Pending == null) Pending = new OfflineCatchUpReport();
            Pending.CompletedNotes ??= new List<string>();
            if (!Pending.CompletedNotes.Contains(noteTr)) Pending.CompletedNotes.Add(noteTr);
            if (_save != null && _save.CatchUpPending)
            {
                PersistPending(Pending);
            }
        }

        private OfflineCatchUpReport BuildReport(double elapsedSeconds)
        {
            var report = new OfflineCatchUpReport
            {
                ElapsedSeconds = Math.Max(0.0, elapsedSeconds),
                CompletedNotes = new List<string>()
            };

            var buildings = GameManager.Instance?.Buildings;
            var research = GameManager.Instance?.Research;
            if (buildings == null || _save?.Buildings == null) return report;

            float researchMult = research != null ? research.GetProductionMultiplier() : 1f;
            float decreeMult = RiverLord.WorldMap.LordshipDecreeManager.Instance != null
                ? RiverLord.WorldMap.LordshipDecreeManager.Instance.ProductionMultiplier
                : 1f;
            float mult = researchMult * decreeMult;
            double maxCap = 0.0;

            for (int i = 0; i < _save.Buildings.Count; i++)
            {
                var entry = _save.Buildings[i];
                var def = buildings.GetDefinition(entry.Id);
                if (def == null || entry.Level <= 0) continue;

                double cap = BuildingManager.MaxProductionSeconds(entry.Level);
                if (cap > maxCap) maxCap = cap;
                double used = Math.Min(elapsedSeconds, cap);
                double minutes = used / 60.0;
                float rate = def.GetProductionPerMin(entry.Level, entry.AssignedWorkers) * mult;
                long gained = (long)Math.Floor(rate * minutes);
                if (def.producedResource == ResourceType.Fish) continue; // fish loop handled below
                switch (def.producedResource)
                {
                    case ResourceType.Gold: report.Gold += gained; break;
                    case ResourceType.Wood: report.Wood += gained; break;
                    case ResourceType.Stone: report.Stone += gained; break;
                    case ResourceType.Food: report.Food += gained; break;
                }
            }

            report.CappedSeconds = Math.Min(elapsedSeconds, maxCap > 0 ? maxCap : SaveManager.MaxOfflineHours * 3600.0);
            return report;
        }

        private void CollectCompletedNotes(OfflineCatchUpReport report)
        {
            if (report == null) return;
            report.CompletedNotes ??= new List<string>();
            var buildings = GameManager.Instance?.Buildings;
            var heroes = GameManager.Instance?.Heroes;

            for (int i = 0; i < _timerSnapshot.Count; i++)
            {
                var snap = _timerSnapshot[i];
                if (snap == null || !snap.IsFinished) continue;
                bool stillActive = GameManager.Instance?.Timers?.GetTimerForTarget(snap.QueueType, snap.TargetId) != null;
                if (stillActive) continue;

                if (snap.QueueType == TimerQueueType.Builder)
                {
                    var def = buildings?.GetDefinition(snap.TargetId);
                    string name = def != null ? def.displayNameTr : snap.TargetId;
                    report.CompletedNotes.Add($"{name} Sv.{snap.TargetLevel} tamamlandı");
                }
                else if (snap.QueueType == TimerQueueType.HeroTraining)
                {
                    var def = heroes?.GetDefinition(snap.TargetId);
                    string name = def != null ? def.displayNameTr : snap.TargetId;
                    report.CompletedNotes.Add($"{name} talimi bitti");
                }
                else if (snap.QueueType == TimerQueueType.Research)
                {
                    report.CompletedNotes.Add("Araştırma tamamlandı");
                }
                else if (snap.QueueType == TimerQueueType.Expedition)
                {
                    report.CompletedNotes.Add("Sefer dönüşü tamamlandı");
                }
            }
        }

        private void ApplyResources(OfflineCatchUpReport report)
        {
            if (report == null) return;
            var res = GameManager.Instance?.Resources;
            if (res == null) return;
            res.AddBundle(new ResourceBundle(gold: report.Gold, wood: report.Wood, stone: report.Stone, food: report.Food));
        }

        private void PersistPending(OfflineCatchUpReport report)
        {
            if (_save == null || report == null) return;
            _save.CatchUpPending = true;
            _save.CatchUpElapsedSeconds = report.ElapsedSeconds;
            _save.CatchUpCappedSeconds = report.CappedSeconds;
            _save.CatchUpFood = report.Food;
            _save.CatchUpWood = report.Wood;
            _save.CatchUpStone = report.Stone;
            _save.CatchUpGold = report.Gold;
            _save.CatchUpNotes = report.CompletedNotes != null
                ? new List<string>(report.CompletedNotes)
                : new List<string>();
        }

        private void RestorePendingFromSave()
        {
            if (_save == null || !_save.CatchUpPending) return;
            Pending = new OfflineCatchUpReport
            {
                ElapsedSeconds = _save.CatchUpElapsedSeconds,
                CappedSeconds = _save.CatchUpCappedSeconds,
                Food = _save.CatchUpFood,
                Wood = _save.CatchUpWood,
                Stone = _save.CatchUpStone,
                Gold = _save.CatchUpGold,
                CompletedNotes = _save.CatchUpNotes != null ? new List<string>(_save.CatchUpNotes) : new List<string>()
            };
        }

        private void ClearPending()
        {
            if (_save == null) return;
            _save.CatchUpPending = false;
            _save.CatchUpElapsedSeconds = 0;
            _save.CatchUpCappedSeconds = 0;
            _save.CatchUpFood = 0;
            _save.CatchUpWood = 0;
            _save.CatchUpStone = 0;
            _save.CatchUpGold = 0;
            _save.CatchUpNotes = new List<string>();
        }
    }
}
