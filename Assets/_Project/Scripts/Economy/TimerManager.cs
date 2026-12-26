using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Economy
{
    public enum TimerQueueType
    {
        Builder = 0,
        Research = 1,
        Forging = 2,
        HeroTraining = 3,
        // 4 was the removed hospital recovery queue; kept unused so saved timers keep their values.
        Expedition = 5
    }

    [Serializable]
    public sealed class ActiveTimer
    {
        public string TimerId;
        public TimerQueueType QueueType;
        public string TargetId;
        public int TargetLevel;
        public long StartUtcTicks;
        public long EndUtcTicks;
        public double TotalDurationSeconds;

        public double RemainingSeconds => UtcClock.RemainingSeconds(EndUtcTicks);

        public float NormalizedProgress
        {
            get
            {
                if (TotalDurationSeconds <= 0.01) return 1f;
                return Mathf.Clamp01((float)(1.0 - (RemainingSeconds / TotalDurationSeconds)));
            }
        }

        public bool IsFinished => RemainingSeconds <= 0.01;
    }

    /// <summary>
    /// Timestamp-based real-time timer system scaling cleanly from 5s -> 15s -> 45s -> 2m -> 30m -> 8h -> 24h-48h
    /// at Lv.76-100. Supports 2 Builder Queues (1 free + 1 unlockable), Research & Forging queues,
    /// < 180s Free Finish, Diamond instant finish, Speed-Up cards, and Rewarded Ad -30m reduction.
    /// </summary>
    public sealed class TimerManager : MonoBehaviour
    {
        public const double FreeFinishThresholdSeconds = 180.0;
        public const double RewardedAdReductionSeconds = 1800.0; // -30 min
        public const long SecondBuilderDiamondCost = 500;

        private RiverLordSaveData _save;
        private float _uiTickAccumulator;

        public IReadOnlyList<ActiveTimer> ActiveTimers =>
            _save != null ? _save.ActiveTimers : Array.Empty<ActiveTimer>();

        public int MaxBuilderQueues
        {
            get
            {
                if (_save == null) return 1;
                int queues = 1;
                if (_save.SecondBuilderUnlocked || _save.BuilderLeaseUntilUtcTicks > UtcClock.UtcTicks) queues = 2;
                if (queues >= 2 && _save.ThirdBuilderUnlocked) queues = 3;
                if (queues >= 3 && _save.FourthBuilderUnlocked) queues = 4;
                return queues;
            }
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            ProcessCompletedTimers();
        }

        private void Update()
        {
            if (_save == null || _save.ActiveTimers.Count == 0) return;

            _uiTickAccumulator += Time.unscaledDeltaTime;
            if (_uiTickAccumulator < 0.25f) return;
            _uiTickAccumulator = 0f;

            ProcessCompletedTimers();
            for (int i = 0; i < _save.ActiveTimers.Count; i++)
            {
                GameEvents.RaiseTimerUpdated(_save.ActiveTimers[i]);
            }
        }

        /// <summary>
        /// 1-Year progression timer curve:
        /// Lv.1: 3s, Lv.2: 6s, Lv.3: 9s, Lv.4: 12s, Lv.5: 15s, then a smooth climb
        /// through minutes and hours up to 24h-48h at the late empire tiers.
        /// </summary>
        public static double CalculateUpgradeDurationSeconds(int targetLevel, float speedMultiplier = 1f)
        {
            return RiverLord.Progression.YearEconomyConfig.LoadOrFallback()
                .BuildingUpgradeSeconds(targetLevel, speedMultiplier);
        }

        public int GetActiveCount(TimerQueueType queueType)
        {
            if (_save == null) return 0;
            int count = 0;
            for (int i = 0; i < _save.ActiveTimers.Count; i++)
            {
                if (_save.ActiveTimers[i].QueueType == queueType) count++;
            }
            return count;
        }

        public bool HasFreeSlot(TimerQueueType queueType)
        {
            int limit = queueType == TimerQueueType.Builder ? MaxBuilderQueues
                                : 1;
            return GetActiveCount(queueType) < limit;
        }

        public ActiveTimer GetTimerForTarget(TimerQueueType queueType, string targetId)
        {
            if (queueType == TimerQueueType.Builder) targetId = RiverLord.Buildings.BuildingIds.Canonical(targetId);
            if (_save == null) return null;
            for (int i = 0; i < _save.ActiveTimers.Count; i++)
            {
                var t = _save.ActiveTimers[i];
                if (t.QueueType == queueType && t.TargetId == targetId) return t;
            }
            return null;
        }

        public ActiveTimer StartTimer(TimerQueueType queueType, string targetId, int targetLevel, double durationSeconds)
        {
            if (queueType == TimerQueueType.Builder) targetId = RiverLord.Buildings.BuildingIds.Canonical(targetId);
            if (_save == null || !HasFreeSlot(queueType)) return null;
            if (GetTimerForTarget(queueType, targetId) != null) return null;

            var now = UtcClock.Now;
            var timer = new ActiveTimer
            {
                TimerId = $"{queueType}_{targetId}_{now.UtcTicks}",
                QueueType = queueType,
                TargetId = targetId,
                TargetLevel = targetLevel,
                StartUtcTicks = now.UtcTicks,
                EndUtcTicks = now.AddSeconds(durationSeconds).UtcTicks,
                TotalDurationSeconds = durationSeconds
            };

            _save.ActiveTimers.Add(timer);
            GameEvents.RaiseTimerStarted(timer);
            return timer;
        }

        public bool UnlockSecondBuilderQueue()
        {
            if (_save == null || _save.SecondBuilderUnlocked) return false;
            if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.Diamonds, SecondBuilderDiamondCost))
                return false;

            _save.SecondBuilderUnlocked = true;
            GameEvents.RaiseToast("2. İnşaat Ustası açıldı! Artık aynı anda iki bina yükseltebilirsin.");
            return true;
        }

        public bool GrantPermanentSecondBuilder()
        {
            if (_save == null) return false;
            _save.SecondBuilderUnlocked = true;
            GameEvents.RaiseToast("Kalıcı 2. İnşaatçı kuyruğu açıldı.");
            return true;
        }

        public bool GrantBuilderLeaseHours(double hours)
        {
            if (_save == null || hours <= 0) return false;
            long until = UtcClock.Now.AddHours(hours).UtcTicks;
            if (until > _save.BuilderLeaseUntilUtcTicks) _save.BuilderLeaseUntilUtcTicks = until;
            GameEvents.RaiseToast("Geçici 2. inşaatçı kiralandı.");
            return true;
        }

        public bool CanFreeFinish(ActiveTimer timer)
        {
            return timer != null && timer.RemainingSeconds <= FreeFinishThresholdSeconds;
        }

        public bool TryFreeFinish(string timerId)
        {
            var timer = FindById(timerId);
            if (!CanFreeFinish(timer)) return false;
            CompleteTimerImmediately(timer);
            return true;
        }

        public long GetInstantFinishDiamondCost(ActiveTimer timer)
        {
            if (timer == null) return 0;
            if (CanFreeFinish(timer)) return 0;
            // ~1 diamond per 2 minutes remaining, minimum 5
            return Math.Max(5L, (long)Math.Ceiling(timer.RemainingSeconds / 120.0));
        }

        public bool TryInstantFinishWithDiamonds(string timerId)
        {
            var timer = FindById(timerId);
            if (timer == null) return false;
            long cost = GetInstantFinishDiamondCost(timer);
            if (cost > 0 && !GameManager.Instance.Resources.TrySpendSingle(ResourceType.Diamonds, cost))
                return false;

            CompleteTimerImmediately(timer);
            return true;
        }

        public bool ApplySpeedUpCard(string timerId, SpeedUpKind kind, int quantity = 1)
        {
            var timer = FindById(timerId);
            if (timer == null) return false;
            if (!GameManager.Instance.SpeedUps.TryConsume(kind, quantity, out double seconds))
                return false;

            ReduceTimerSeconds(timer, seconds);
            return true;
        }

        public bool ApplyRewardedAdReduction(string timerId)
        {
            var timer = FindById(timerId);
            if (timer == null) return false;
            ReduceTimerSeconds(timer, RewardedAdReductionSeconds);
            GameEvents.RaiseToast("Reklam bonusu uygulandı: -30 dakika!");
            return true;
        }

        public bool CancelTimer(string timerId)
        {
            var timer = FindById(timerId);
            if (timer == null) return false;
            _save.ActiveTimers.Remove(timer);
            GameEvents.RaiseTimerCancelled(timerId);
            return true;
        }

        private void ReduceTimerSeconds(ActiveTimer timer, double seconds)
        {
            var newEnd = new DateTimeOffset(UtcClock.FromTicks(timer.EndUtcTicks), TimeSpan.Zero).AddSeconds(-seconds);
            timer.EndUtcTicks = newEnd.UtcTicks;
            if (timer.IsFinished)
            {
                CompleteTimerImmediately(timer);
            }
            else
            {
                GameEvents.RaiseTimerUpdated(timer);
            }
        }

        public void ProcessCompletedTimersNow() => ProcessCompletedTimers();

        private void ProcessCompletedTimers()
        {
            if (_save == null) return;
            for (int i = _save.ActiveTimers.Count - 1; i >= 0; i--)
            {
                if (_save.ActiveTimers[i].IsFinished)
                {
                    CompleteTimerImmediately(_save.ActiveTimers[i]);
                }
            }
        }

        private void CompleteTimerImmediately(ActiveTimer timer)
        {
            _save.ActiveTimers.Remove(timer);
            GameEvents.RaiseTimerCompleted(timer);
        }

        private ActiveTimer FindById(string timerId)
        {
            if (_save == null) return null;
            for (int i = 0; i < _save.ActiveTimers.Count; i++)
            {
                if (_save.ActiveTimers[i].TimerId == timerId) return _save.ActiveTimers[i];
            }
            return null;
        }

        public static string FormatCountdown(double seconds)
        {
            if (seconds <= 0.5) return "Hazır";
            TimeSpan ts = TimeSpan.FromSeconds(seconds);
            if (ts.TotalHours >= 24)
                return $"{(int)ts.TotalDays}g {ts.Hours:00}s {ts.Minutes:00}dk";
            if (ts.TotalHours >= 1)
                return $"{(int)ts.TotalHours}s {ts.Minutes:00}dk {ts.Seconds:00}sn";
            if (ts.TotalMinutes >= 1)
                return $"{ts.Minutes}dk {ts.Seconds:00}sn";
            return $"{Math.Ceiling(seconds):0}sn";
        }
    }
}
