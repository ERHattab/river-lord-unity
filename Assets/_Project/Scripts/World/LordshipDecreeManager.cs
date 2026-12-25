using UnityEngine;
using RiverLord.Core;
using RiverLord.Feel;
using RiverLord.Progression;

namespace RiverLord.WorldMap
{
    public sealed class DecreeDef
    {
        public string Id;
        public string TitleTr;
        public string DetailTr;
        public float DurationSeconds;
        public float CooldownSeconds;
    }

    /// <summary>
    /// Timed Beylik Fermanları: construction, production, and attack buffs on cooldown.
    /// </summary>
    public sealed class LordshipDecreeManager : MonoBehaviour
    {
        public static LordshipDecreeManager Instance { get; private set; }

        public static readonly DecreeDef[] Catalog =
        {
            new DecreeDef { Id = "insaat", TitleTr = "İmar Fermanı", DetailTr = "+%20 İnşaat Hızı", DurationSeconds = 1800f, CooldownSeconds = 7200f },
            new DecreeDef { Id = "uretim", TitleTr = "Bereket Fermanı", DetailTr = "+%25 Üretim", DurationSeconds = 1800f, CooldownSeconds = 7200f },
            new DecreeDef { Id = "saldiri", TitleTr = "Sefer Fermanı", DetailTr = "+%15 Saldırı", DurationSeconds = 1800f, CooldownSeconds = 7200f },
        };

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            Tick();
        }

        private void Update()
        {
            Tick();
        }

        public string ActiveDecreeId => IsActive ? _save.ActiveDecreeId : "";
        public bool IsActive => _save != null && !string.IsNullOrEmpty(_save.ActiveDecreeId) && UtcClock.RemainingSeconds(_save.DecreeEndUtcTicks) > 0.05;
        public double RemainingSeconds => IsActive ? UtcClock.RemainingSeconds(_save.DecreeEndUtcTicks) : 0.0;
        public double CooldownRemaining => _save != null ? UtcClock.RemainingSeconds(_save.DecreeCooldownUntilUtcTicks) : 0.0;

        public float BuildSpeedMultiplier => ActiveDecreeId == "insaat" ? 1.20f : 1f;
        public float ProductionMultiplier => ActiveDecreeId == "uretim" ? 1.25f : 1f;
        public float AttackMultiplier => ActiveDecreeId == "saldiri" ? 1.15f : 1f;

        public string ActiveSummaryTr()
        {
            if (!IsActive) return CooldownRemaining > 0.05 ? "Ferman soğumada." : "Ferman hazır.";
            var def = Find(ActiveDecreeId);
            return (def != null ? def.TitleTr + " · " + def.DetailTr : "Ferman") + "  " + Format(RemainingSeconds);
        }

        public bool TryEnact(string decreeId, out string reason)
        {
            reason = null;
            Tick();
            if (_save == null)
            {
                reason = "Ferman kaydı hazır değil.";
                return false;
            }

            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.Decrees))
            {
                reason = features.LockedReasonTr(FeatureId.Decrees);
                return false;
            }

            var def = Find(decreeId);
            if (def == null)
            {
                reason = "Ferman bulunamadı.";
                return false;
            }
            if (IsActive)
            {
                reason = "Önce mevcut fermanın süresi dolmalı.";
                return false;
            }
            if (CooldownRemaining > 0.05)
            {
                reason = "Ferman henüz soğumadı.";
                return false;
            }

            _save.ActiveDecreeId = def.Id;
            _save.DecreeEndUtcTicks = UtcClock.Now.AddSeconds(def.DurationSeconds).UtcTicks;
            _save.DecreeCooldownUntilUtcTicks = UtcClock.Now.AddSeconds(def.DurationSeconds + def.CooldownSeconds).UtcTicks;
            GameFeelManager.Instance?.Collect();
            GameEvents.RaiseToast(def.TitleTr + " yürürlüğe girdi: " + def.DetailTr);
            SaveManager.Instance?.SaveLocal();
            return true;
        }

        public void Tick()
        {
            if (_save == null) return;
            if (!string.IsNullOrEmpty(_save.ActiveDecreeId) && UtcClock.RemainingSeconds(_save.DecreeEndUtcTicks) <= 0.05)
            {
                _save.ActiveDecreeId = "";
                _save.DecreeEndUtcTicks = 0;
            }
        }

        public static DecreeDef Find(string id)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Id == id) return Catalog[i];
            }
            return null;
        }

        public static string Format(double seconds)
        {
            if (seconds <= 0) return "00:00";
            var ts = System.TimeSpan.FromSeconds(seconds);
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }
    }
}
