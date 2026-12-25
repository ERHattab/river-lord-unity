using UnityEngine;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Presentation;
using RiverLord.World;

namespace RiverLord.Village
{
    /// <summary>
    /// Timed village rescue / raid banner. Tap flies the camera to the event and starts the encounter.
    /// </summary>
    public sealed class VillageRaidDirector : MonoBehaviour
    {
        public static VillageRaidDirector Instance { get; private set; }

        public Vector3 EventWorldPosition { get; private set; } = new Vector3(6.8f, 0f, 4.2f);

        private RiverLordSaveData _save;
        private float _armDelay = 8f;
        private bool _armed;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
        }

        private void Update()
        {
            if (_save == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Cutscene) return;

            if (!_armed)
            {
                _armDelay -= Time.unscaledDeltaTime;
                if (_armDelay <= 0f)
                {
                    _armed = true;
                    if (!_save.RaidBannerActive)
                    {
                        BeginRaid(45);
                    }
                }
            }

            if (_save.RaidBannerActive && UtcClock.RemainingSeconds(_save.RaidBannerEndUtcTicks) <= 0.05)
            {
                ResolveRaid(timeout: true);
            }
        }

        public bool IsActive => _save != null && _save.RaidBannerActive;

        public string CountdownLabel
        {
            get
            {
                if (!IsActive) return "00:00:00";
                var ts = System.TimeSpan.FromSeconds(UtcClock.RemainingSeconds(_save.RaidBannerEndUtcTicks));
                return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
            }
        }

        public string HeroId => string.IsNullOrEmpty(_save?.RaidBannerHeroId) ? "lina" : _save.RaidBannerHeroId;

        public void BeginRaid(int seconds)
        {
            if (_save == null) return;
            _save.RaidBannerActive = true;
            _save.RaidBannerEndUtcTicks = UtcClock.Now.AddSeconds(Mathf.Max(15, seconds)).UtcTicks;
            _save.RaidBannerHeroId = "lina";
            EventWorldPosition = new Vector3(6.8f, 0f, 4.2f);
            Object.FindFirstObjectByType<VillageLifeDirector>()?.SetRaidPanic(true);
            GameEvents.RaiseToast("Köyden yardım çığlığı yükseldi!");
        }

        public void HandleBannerTap()
        {
            if (!IsActive)
            {
                BeginRaid(45);
            }

            VillageCameraController.Instance?.FocusOn(EventWorldPosition);
            var boss = Object.FindFirstObjectByType<BossEncounterDirector>();
            if (boss != null && !boss.IsFighting)
            {
                int stage = Mathf.Max(1, (GameManager.Instance?.Expeditions?.HighestClearedStage ?? 0) + 1);
                boss.StartEncounter(stage);
            }
            else
            {
                GameManager.Instance?.Expeditions?.RunExpeditionOrEncounter(
                    Mathf.Max(1, (GameManager.Instance?.Expeditions?.HighestClearedStage ?? 0) + 1));
            }

            ResolveRaid(timeout: false);
        }

        private void ResolveRaid(bool timeout)
        {
            if (_save == null || !_save.RaidBannerActive) return;
            _save.RaidBannerActive = false;
            Object.FindFirstObjectByType<VillageLifeDirector>()?.SetRaidPanic(false);
            if (timeout)
            {
                GameEvents.RaiseToast("Yardım çağrısı gecikti. Köylüler siper aldı.");
                MailInboxManager.Instance?.PushSystem(
                    "Geciken yardım",
                    "Çığlık dindi ama kıyı yaralı. Küçük bir erzak sandığı bıraktılar.",
                    new Economy.ResourceBundle(food: 40, wood: 20));
            }
            else
            {
                GameEvents.RaiseToast("Kurtarma başladı — birlikler kıyıya indi.");
            }
        }
    }
}
