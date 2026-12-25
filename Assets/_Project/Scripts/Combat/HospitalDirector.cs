using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Progression;

namespace RiverLord.Combat
{
    /// <summary>
    /// Hero recovery queue. Early wounds clear in seconds; late campaigns stretch toward hours.
    /// </summary>
    public sealed class HospitalDirector : MonoBehaviour
    {
        private RiverLordSaveData _save;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
        }

        private void OnEnable()
        {
            GameEvents.OnExpeditionFinished += HandleExpedition;
            GameEvents.OnTimerCompleted += HandleTimer;
        }

        private void OnDisable()
        {
            GameEvents.OnExpeditionFinished -= HandleExpedition;
            GameEvents.OnTimerCompleted -= HandleTimer;
        }

        public bool TryStartRecovery(string heroId, int severity, out string reason)
        {
            reason = null;
            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.Hospital))
            {
                reason = features.LockedReasonTr(FeatureId.Hospital);
                return false;
            }

            var timers = GameManager.Instance?.Timers;
            if (timers == null || !timers.HasFreeSlot(TimerQueueType.Hospital))
            {
                reason = "Şifa ocağı dolu.";
                return false;
            }

            double duration = YearEconomyConfig.LoadOrFallback().HospitalSeconds(Mathf.Max(1, severity));
            var timer = timers.StartTimer(TimerQueueType.Hospital, heroId, severity, duration);
            if (timer == null)
            {
                reason = "İyileşme başlatılamadı.";
                return false;
            }

            GameManager.Instance?.Heroes?.SetWounded(heroId, true);
            GameEvents.RaiseToast($"{heroId} şifa ocağına alındı.");
            return true;
        }

        public bool TryStartHeroTraining(string heroId, out string reason)
        {
            reason = null;
            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.Barracks))
            {
                reason = features.LockedReasonTr(FeatureId.Barracks);
                return false;
            }

            var entry = GameManager.Instance?.Heroes?.GetEntry(heroId);
            if (entry == null || !entry.Unlocked)
            {
                reason = "Kahraman henüz açık değil.";
                return false;
            }

            var timers = GameManager.Instance.Timers;
            if (!timers.HasFreeSlot(TimerQueueType.HeroTraining))
            {
                reason = "Talim alanı dolu.";
                return false;
            }

            double duration = YearEconomyConfig.LoadOrFallback().HeroTrainingSeconds(entry.Level);
            if (timers.StartTimer(TimerQueueType.HeroTraining, heroId, entry.Level + 1, duration) == null)
            {
                reason = "Talim başlatılamadı.";
                return false;
            }

            GameEvents.RaiseToast("Kahraman talimi başladı.");
            return true;
        }

        private void HandleExpedition(int stage, bool victory)
        {
            if (victory || _save == null) return;
            TryStartRecovery("rowan", Mathf.Clamp(1 + stage / 8, 1, 18), out _);
        }

        private void HandleTimer(ActiveTimer timer)
        {
            if (timer == null) return;
            if (timer.QueueType == TimerQueueType.Hospital)
            {
                GameManager.Instance?.Heroes?.SetWounded(timer.TargetId, false);
                GameEvents.RaiseToast("Kahraman yeniden saflarda.");
            }
            else if (timer.QueueType == TimerQueueType.HeroTraining)
            {
                GameManager.Instance?.Heroes?.TryLevelUpHero(timer.TargetId, out _);
            }
        }
    }
}
