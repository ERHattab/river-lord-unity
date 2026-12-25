using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Feel;

namespace RiverLord.Retention
{
    public sealed class DailyLoginReward
    {
        public int DayIndex;
        public string TitleTr;
        public string DetailTr;
        public long Diamonds;
        public int SummonTickets;
        public int SpeedupMin5;
        public int SpeedupMin15;
        public int ResourceChests;
        public long HeroShards;
        public string ShardLabelTr;
    }

    /// <summary>
    /// 7-day rolling login calendar plus 30-day milestones, keyed by UTC date.
    /// </summary>
    public sealed class DailyLoginManager : MonoBehaviour
    {
        public static DailyLoginManager Instance { get; private set; }

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            RefreshStreakForToday();
        }

        public int StreakDay => _save != null ? Mathf.Clamp(_save.DailyLoginStreak, 1, 7) : 1;
        public int TotalLoginDays => _save?.DailyLoginTotalDays ?? 0;
        public bool ClaimedToday => _save != null && _save.LastDailyLoginClaimDate == UtcClock.TodayKey;
        public bool HasUnclaimed => _save != null && !ClaimedToday;

        public DailyLoginReward GetRewardForDay(int dayIndex)
        {
            int day = Mathf.Clamp(dayIndex, 1, 7);
            switch (day)
            {
                case 1: return Reward(1, "1. Gün", "40 Elmas", diamonds: 40);
                case 2: return Reward(2, "2. Gün", "1 Çağrı Bileti", tickets: 1);
                case 3: return Reward(3, "3. Gün", "2× 5dk Hızlandırma", spd5: 2);
                case 4: return Reward(4, "4. Gün", "1× 15dk Hızlandırma", spd15: 1);
                case 5: return Reward(5, "5. Gün", "Kaynak Sandığı", chests: 1);
                case 6: return Reward(6, "6. Gün", "8 SSR Kahraman Parçası", shards: 8, shardLabel: "SSR");
                default: return Reward(7, "7. Gün", "4 UR Parça + 80 Elmas", diamonds: 80, shards: 4, shardLabel: "UR");
            }
        }

        public DailyLoginReward GetMilestoneReward(int totalDays)
        {
            switch (totalDays)
            {
                case 7: return Reward(7, "7 Gün Mührü", "100 Elmas", diamonds: 100);
                case 14: return Reward(14, "14 Gün Mührü", "2 Çağrı Bileti", tickets: 2);
                case 21: return Reward(21, "21 Gün Mührü", "15dk Hızlandırma + Sandık", spd15: 1, chests: 1);
                case 30: return Reward(30, "30 Gün Mührü", "10 UR Parça + 200 Elmas", diamonds: 200, shards: 10, shardLabel: "UR");
                default: return null;
            }
        }

        public bool MilestoneClaimed(int totalDays)
        {
            return _save?.ClaimedLoginMilestones != null && _save.ClaimedLoginMilestones.Contains(totalDays);
        }

        public bool TryClaimToday(out string reason)
        {
            reason = null;
            if (_save == null)
            {
                reason = "Giriş kaydı hazır değil.";
                return false;
            }

            RefreshStreakForToday();
            if (ClaimedToday)
            {
                reason = "Bugünün ödülü alındı.";
                return false;
            }

            Grant(GetRewardForDay(StreakDay));
            TryGrantMilestone(_save.DailyLoginTotalDays);
            _save.LastDailyLoginClaimDate = UtcClock.TodayKey;
            GameFeelManager.Instance?.Collect();
            GameEvents.RaiseToast("Günlük giriş ödülü alındı.");
            SaveManager.Instance?.SaveLocal();
            return true;
        }

        public void RefreshStreakForToday()
        {
            if (_save == null) return;
            string today = UtcClock.TodayKey;
            if (_save.LastDailyLoginDate == today) return;

            if (string.IsNullOrEmpty(_save.LastDailyLoginDate))
            {
                _save.DailyLoginStreak = 1;
                _save.DailyLoginTotalDays = Mathf.Max(1, _save.DailyLoginTotalDays);
            }
            else if (IsYesterday(_save.LastDailyLoginDate, today))
            {
                int next = _save.DailyLoginStreak + 1;
                _save.DailyLoginStreak = next > 7 ? 1 : next;
                _save.DailyLoginTotalDays++;
            }
            else
            {
                _save.DailyLoginStreak = 1;
                _save.DailyLoginTotalDays++;
            }

            _save.LastDailyLoginDate = today;
        }

        private void TryGrantMilestone(int totalDays)
        {
            var reward = GetMilestoneReward(totalDays);
            if (reward == null) return;
            _save.ClaimedLoginMilestones ??= new List<int>();
            if (_save.ClaimedLoginMilestones.Contains(totalDays)) return;
            Grant(reward);
            _save.ClaimedLoginMilestones.Add(totalDays);
            GameEvents.RaiseToast(reward.TitleTr + " açıldı.");
        }

        private void Grant(DailyLoginReward reward)
        {
            if (reward == null) return;
            var gm = GameManager.Instance;
            if (gm == null || _save == null) return;
            if (reward.Diamonds > 0) gm.Resources?.Add(ResourceType.Diamonds, reward.Diamonds);
            if (reward.HeroShards > 0) gm.Resources?.Add(ResourceType.HeroShards, reward.HeroShards);
            if (reward.SummonTickets > 0) _save.SummonTickets += reward.SummonTickets;
            if (reward.ResourceChests > 0) _save.ResourceChests += reward.ResourceChests;
            if (reward.SpeedupMin5 > 0) gm.SpeedUps?.Add(SpeedUpKind.Min5, reward.SpeedupMin5);
            if (reward.SpeedupMin15 > 0) gm.SpeedUps?.Add(SpeedUpKind.Min15, reward.SpeedupMin15);
        }

        private static DailyLoginReward Reward(int day, string title, string detail,
            long diamonds = 0, int tickets = 0, int spd5 = 0, int spd15 = 0, int chests = 0, long shards = 0, string shardLabel = "")
        {
            return new DailyLoginReward
            {
                DayIndex = day,
                TitleTr = title,
                DetailTr = detail,
                Diamonds = diamonds,
                SummonTickets = tickets,
                SpeedupMin5 = spd5,
                SpeedupMin15 = spd15,
                ResourceChests = chests,
                HeroShards = shards,
                ShardLabelTr = shardLabel
            };
        }

        private static bool IsYesterday(string previous, string today)
        {
            if (!System.DateTime.TryParseExact(previous, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var prev)) return false;
            if (!System.DateTime.TryParseExact(today, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var now)) return false;
            return (now.Date - prev.Date).TotalDays == 1.0;
        }
    }
}
