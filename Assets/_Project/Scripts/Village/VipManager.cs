using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Village
{
    public sealed class VipManager : MonoBehaviour
    {
        public static VipManager Instance { get; private set; }

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            RecalculateLevel();
        }

        public int Level => _save != null ? Mathf.Max(1, _save.VipLevel) : 1;
        public int Xp => _save?.VipXp ?? 0;
        public int XpForNext => 200 + (Level - 1) * 150;
        public bool CanClaimDaily => _save != null && _save.VipDailyChestDate != UtcClock.TodayKey;
        public bool HasNotice => CanClaimDaily;

        public float ConstructionSpeedBonus => 0.02f * Level;
        public float GatherBonus => 0.015f * Level;

        public void AddXp(int amount)
        {
            if (_save == null || amount <= 0) return;
            _save.VipXp += amount;
            RecalculateLevel();
        }

        public bool TryClaimDaily(out string reason)
        {
            reason = null;
            if (_save == null)
            {
                reason = "VIP kaydı hazır değil.";
                return false;
            }
            if (!CanClaimDaily)
            {
                reason = "Bugünün VIP sandığı alındı.";
                return false;
            }

            _save.VipDailyChestDate = UtcClock.TodayKey;
            var gm = GameManager.Instance;
            gm.Resources.AddBundle(new ResourceBundle(gold: 80 * Level, wood: 50 * Level, food: 60 * Level, diamonds: 8 + Level * 2));
            gm.SpeedUps.Add(SpeedUpKind.Min5, 1);
            _save.HeroXp += 200 * Level;
            AddXp(20);
            GameEvents.RaiseToast($"VIP {Level} günlük sandık açıldı.");
            gm.Audio?.PlaySfx("coin");
            return true;
        }

        public string PerkSummaryTr()
        {
            return
                $"VIP {Level}\n" +
                $"İnşa hızı +%{ConstructionSpeedBonus * 100f:0}\n" +
                $"Toplama verimi +%{GatherBonus * 100f:0}\n" +
                $"Günlük sandık: {(CanClaimDaily ? "Hazır" : "Alındı")}\n" +
                $"Sonraki seviye: {Xp}/{XpForNext} VIP puanı";
        }

        private void RecalculateLevel()
        {
            if (_save == null) return;
            int level = 1;
            int remain = _save.VipXp;
            while (level < 15)
            {
                int need = 200 + (level - 1) * 150;
                if (remain < need) break;
                remain -= need;
                level++;
            }
            _save.VipLevel = level;
        }
    }
}
